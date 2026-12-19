using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Input;
using Avalonia.Controls;
using Avalonia.Platform.Storage;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using FullDex.Application;
using FullDex.Desktop.Resources;

namespace FullDex.Desktop;

/// <summary>
/// Displays the application's save-file progress window.
/// </summary>
public partial class MainWindow : Window
{
    /// <summary>
    /// The address of FullDex's source code repository, shown below the settings menu's source code item.
    /// </summary>
    public const string SourceCodeDisplayAddress = "github.com/RodrigoFNascimento/fulldex";

    private const double CompactWidth = 1000;
    private const double ShortHeight = 640;
    private const double SpriteRowMinHeight = 64;
    private const double SpriteRowMaxHeight = 150;
    private const double ShortCardGap = 14;
    private const int SaveReloadAttempts = 4;
    private static readonly TimeSpan SaveSettleDelay = TimeSpan.FromMilliseconds(500);
    private static readonly TimeSpan SaveRetryDelay = TimeSpan.FromSeconds(1);

    private readonly SaveFileReader saveFileReader;
    private readonly ISaveFileLocator saveFileLocator;
    private readonly List<WatchedSave> watchedSaves = [];
    private CancellationTokenSource? reloadCancellation;

    /// <summary>
    /// Initializes a new instance of the <see cref="MainWindow"/> class.
    /// </summary>
    /// <param name="saveFileReader">The service used to read save files.</param>
    /// <param name="speciesNameProvider">The provider used to resolve species display names.</param>
    /// <param name="regionalPokedexProvider">The provider of regional Pokédex numbering.</param>
    /// <param name="speciesDetailsProvider">The provider of Pokédex entries.</param>
    /// <param name="preferencesStore">The store that remembers display options between launches.</param>
    /// <param name="gameDataProvider">The provider of per-game species reference data.</param>
    /// <param name="gameTextProvider">The provider of localized ability names.</param>
    /// <param name="moveDataProvider">The provider of move power and categories.</param>
    /// <param name="encounterChanceProvider">The provider of encounter chances.</param>
    /// <param name="saveHistoryStore">The store that remembers each save's progress between launches.</param>
    /// <param name="saveFileLocator">The locator of saves in the save folders of common emulators.</param>
    /// <param name="appUpdater">The service that finds and installs newer versions of FullDex.</param>
    public MainWindow(
        SaveFileReader saveFileReader,
        ISpeciesNameProvider speciesNameProvider,
        IRegionalPokedexProvider regionalPokedexProvider,
        ISpeciesDetailsProvider speciesDetailsProvider,
        IUserPreferencesStore preferencesStore,
        ISpeciesGameDataProvider gameDataProvider,
        IGameTextProvider gameTextProvider,
        IMoveDataProvider moveDataProvider,
        IEncounterChanceProvider encounterChanceProvider,
        ISaveHistoryStore saveHistoryStore,
        ISaveFileLocator saveFileLocator,
        IAppUpdater appUpdater)
    {
        this.saveFileReader = saveFileReader;
        this.saveFileLocator = saveFileLocator;
        DataContext = new MainWindowViewModel(
            speciesNameProvider,
            regionalPokedexProvider,
            speciesDetailsProvider: speciesDetailsProvider,
            preferencesStore: preferencesStore,
            gameDataProvider: gameDataProvider,
            gameTextProvider: gameTextProvider,
            moveDataProvider: moveDataProvider,
            encounterChanceProvider: encounterChanceProvider,
            saveHistoryStore: saveHistoryStore,
            appUpdater: appUpdater);
        InitializeComponent();
        // The window may already be marked short, since its size can change while the markup loads.
        ShowSpriteRow(!Classes.Contains("short"));

        ApplyTheme(ViewModel.Theme);
        ViewModel.PropertyChanged += (_, args) =>
        {
            if (args.PropertyName == nameof(MainWindowViewModel.Theme))
            {
                ApplyTheme(ViewModel.Theme);
            }
            else if (args.PropertyName == nameof(MainWindowViewModel.ShowsSpeciesGrid))
            {
                ScrollSelectionIntoView();
            }
        };
    }

    /// <summary>
    /// Marks the window as compact at widths up to 1,000 pixels, and as short at heights up to 640 pixels, where the theme
    /// switches to the small-window layout.
    /// </summary>
    /// <param name="change">The property change.</param>
    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == ClientSizeProperty)
        {
            Classes.Set("compact", ClientSize.Width <= CompactWidth);
            var isShort = ClientSize.Height <= ShortHeight;
            if (Classes.Contains("short") != isShort)
            {
                Classes.Set("short", isShort);
                ShowSpriteRow(!isShort);
            }
        }
    }

    /// <summary>
    /// Sizes the detail panel's first row for the sprite above the card, or, once the theme moves the sprite into the card
    /// in a short window, to a gap above it. A row definition can't be styled, so the window sets it.
    /// </summary>
    /// <param name="showsSprite">Whether the sprite is drawn above the card.</param>
    private void ShowSpriteRow(bool showsSprite)
    {
        // The size can change while InitializeComponent loads the markup, before the grid's field is set. The constructor
        // sizes the row once it's loaded.
        if (DetailGrid?.RowDefinitions[0] is not { } row)
        {
            return;
        }

        row.MinHeight = showsSprite ? SpriteRowMinHeight : ShortCardGap;
        row.MaxHeight = showsSprite ? SpriteRowMaxHeight : ShortCardGap;
    }

    private MainWindowViewModel ViewModel => (MainWindowViewModel)DataContext!;

    private ListBox VisibleSpeciesList => ViewModel.ShowsSpeciesGrid ? SpeciesGrid : SpeciesList;

    /// <summary>
    /// Loads a save file and updates the window status.
    /// </summary>
    /// <param name="saveFile">The stream containing the save file.</param>
    /// <param name="cancellationToken">The token used to cancel the read.</param>
    /// <returns><see langword="true"/> when the save was read.</returns>
    internal async Task<bool> LoadSaveFileAsync(Stream saveFile, CancellationToken cancellationToken = default)
    {
        var outcome = await saveFileReader.ReadAsync(saveFile, cancellationToken);

        if (outcome.Succeeded)
        {
            var result = outcome.Result!;
            ViewModel.ShowProgress(result);
            var loaded = string.Format(UiText.LoadedSaveFormat, PlatformDisplayNames.Get(result.Kind));
            ViewModel.StatusMessage = ViewModel.ChangeSinceLastSession is { Length: > 0 } change
                ? $"{loaded} {change}"
                : loaded;
        }
        else
        {
            ViewModel.ShowDiagnostic(outcome);
            ViewModel.StatusMessage = outcome.ErrorMessage ?? string.Empty;
        }

        return outcome.Succeeded;
    }

    /// <summary>
    /// Shows the banner about an unexpected error.
    /// </summary>
    /// <param name="message">The message to show.</param>
    internal void ShowUnexpectedError(string message)
    {
        ViewModel.UnexpectedErrorMessage = message;
        // The status may describe work that the error interrupted, such as reading a file.
        ViewModel.StatusMessage = string.Empty;
    }

    /// <summary>
    /// Stops watching the save when the window closes.
    /// </summary>
    /// <param name="e">The event data.</param>
    protected override void OnClosed(EventArgs e)
    {
        StopWatchingSave();
        base.OnClosed(e);
    }

    /// <summary>
    /// Reopens the save opened last, if any, once the window is shown. When none opens, lists the recent saves and the
    /// saves in the save folders of common emulators on the welcome screen instead. Checks for updates meanwhile.
    /// </summary>
    /// <param name="e">The event data.</param>
    protected override async void OnOpened(EventArgs e)
    {
        base.OnOpened(e);
        BackgroundTask.Observe(ViewModel.Updates.CheckAtStartupAsync());
        if (ViewModel.RecentSaves.LastPath is { } path)
        {
            await OpenRecentSaveAsync(path, forgetWhenMissing: false);
            if (ViewModel.HasProgress)
            {
                return;
            }
        }

        try
        {
            await ViewModel.FoundSaves.FindAsync(
                ViewModel.RecentSaves.Paths,
                saveFileLocator,
                async (candidate, token) => await ReadSaveAsync(candidate, token) is { Succeeded: true } outcome
                    ? outcome.Result
                    : null);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or OperationCanceledException)
        {
            // Finding saves is a convenience, so a failure only leaves the list empty.
        }
    }

    /// <summary>
    /// Handles the window's keyboard shortcuts for keys that the focused control leaves unhandled.
    /// </summary>
    /// <remarks>
    /// Ctrl+O (Cmd+O on macOS) opens the file picker, and Ctrl+F (Cmd+F) focuses the search box. Ctrl+1 (Cmd+1) shows
    /// the Pokédex screen and Ctrl+2 (Cmd+2) the Planner screen, moving focus to the selected species or goal. Ctrl+Tab and
    /// Ctrl+Shift+Tab switch detail tabs anywhere, and
    /// Left and Right switch them from the species list, but not from the grid, where they move between tiles. Enter in
    /// the species list or grid moves to the detail tabs, and Escape returns to the list or grid. Enter in the Planner's
    /// species list opens the species in the Pokédex screen. Arrow, page, Home, and End keys scroll a focused detail tab.
    /// </remarks>
    /// <param name="e">The key event data.</param>
    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (ViewModel.HasProgress && HandleProgressKey(e))
        {
            e.Handled = true;
            return;
        }

        var isCommand = e.KeyModifiers == KeyModifiers.Control || e.KeyModifiers == KeyModifiers.Meta;
        if (isCommand && e.Key == Key.O)
        {
            e.Handled = true;
            BackgroundTask.Observe(OpenFilePickerAsync());
            return;
        }

        if (isCommand && ViewModel.HasNavigation && GetShortcutScreen(e.Key) is { } shortcutScreen)
        {
            ShowScreen(shortcutScreen);
            e.Handled = true;
            return;
        }

        var searchBox = CollectionSearchBox.IsEffectivelyVisible ? CollectionSearchBox : SearchBox;
        if (isCommand && e.Key == Key.F && searchBox.IsEffectivelyVisible)
        {
            searchBox.Focus(NavigationMethod.Tab);
            searchBox.SelectAll();
            e.Handled = true;
            return;
        }

        base.OnKeyDown(e);
    }

    private bool HandleProgressKey(KeyEventArgs e)
    {
        var focused = FocusManager?.GetFocusedElement() as Visual;
        var inSpeciesRows = focused is not null && SpeciesList.IsVisualAncestorOf(focused);
        var inSpeciesList = inSpeciesRows || (focused is not null && SpeciesGrid.IsVisualAncestorOf(focused));
        var inDetailTabs = focused is not null && DetailTabList.IsVisualAncestorOf(focused);

        var isTabShortcut = e.Key == Key.Tab
            && (e.KeyModifiers == KeyModifiers.Control || e.KeyModifiers == (KeyModifiers.Control | KeyModifiers.Shift));
        var isListArrow = inSpeciesRows && e.KeyModifiers == KeyModifiers.None && e.Key is Key.Left or Key.Right;
        if (isTabShortcut || isListArrow)
        {
            var forward = isTabShortcut ? !e.KeyModifiers.HasFlag(KeyModifiers.Shift) : e.Key == Key.Right;
            if (!ViewModel.SelectAdjacentDetailTab(forward))
            {
                return false;
            }

            if (inDetailTabs)
            {
                FocusSelectedItem(DetailTabList);
            }

            return true;
        }

        if (e.KeyModifiers != KeyModifiers.None)
        {
            return false;
        }

        if (e.Key == Key.Enter && inSpeciesList)
        {
            return FocusSelectedItem(DetailTabList);
        }

        if (e.Key == Key.Enter
            && focused is not null
            && PlannerList.IsVisualAncestorOf(focused)
            && ViewModel.SelectedPlannerSpecies is { } plannerSpecies)
        {
            OpenInPokedex(plannerSpecies);
            return true;
        }

        if (e.Key == Key.Enter
            && focused is not null
            && CollectionList.IsVisualAncestorOf(focused)
            && ViewModel.Collection.SelectedRow is { } collectionRow)
        {
            OpenInPokedex(collectionRow.Species);
            return true;
        }

        if (e.Key == Key.Escape && !inSpeciesList && ViewModel.ShowsPokedex)
        {
            return FocusSelectedItem(VisibleSpeciesList);
        }

        return focused is ScrollViewer scrollViewer
            && scrollViewer.Classes.Contains("tabContent")
            && Scroll(scrollViewer, e.Key);
    }

    private static bool Scroll(ScrollViewer scrollViewer, Key key)
    {
        switch (key)
        {
            case Key.Up:
                scrollViewer.LineUp();
                return true;
            case Key.Down:
                scrollViewer.LineDown();
                return true;
            case Key.PageUp:
                scrollViewer.PageUp();
                return true;
            case Key.PageDown:
                scrollViewer.PageDown();
                return true;
            case Key.Home:
                scrollViewer.ScrollToHome();
                return true;
            case Key.End:
                scrollViewer.ScrollToEnd();
                return true;
            default:
                return false;
        }
    }

    // Focus moved by a key draws the focus ring; focus moved after a click or tap doesn't, as the theme intends.
    private static bool FocusSelectedItem(ListBox listBox, NavigationMethod method = NavigationMethod.Tab)
    {
        if (!listBox.IsEffectivelyVisible || listBox.SelectedItem is not { } item)
        {
            return false;
        }

        listBox.ScrollIntoView(item);
        return listBox.ContainerFromItem(item) is { } container
            ? container.Focus(method)
            : listBox.Focus(method);
    }

    private AppScreen? GetShortcutScreen(Key key) => key switch
    {
        Key.D1 or Key.NumPad1 => AppScreen.Pokedex,
        Key.D2 or Key.NumPad2 when ViewModel.HasPlanner => AppScreen.Planner,
        Key.D3 or Key.NumPad3 => AppScreen.Collection,
        _ => null
    };

    // A shortcut moves focus to the screen it shows, because the control that had focus is hidden with the other screen.
    private void ShowScreen(AppScreen screen)
    {
        switch (screen)
        {
            case AppScreen.Planner:
                ViewModel.ShowsPlanner = true;
                break;
            case AppScreen.Collection:
                ViewModel.ShowsCollection = true;
                break;
            default:
                ViewModel.ShowsPokedex = true;
                break;
        }

        Dispatcher.UIThread.Post(
            () =>
            {
                if (screen == AppScreen.Pokedex)
                {
                    FocusSelectedItem(VisibleSpeciesList);
                    return;
                }

                if (screen == AppScreen.Collection)
                {
                    FocusSelectedItem(CollectionList);
                    return;
                }

                this.GetVisualDescendants()
                    .OfType<ListBoxItem>()
                    .FirstOrDefault(item => item.IsSelected && item.DataContext is SpeciesGoalOption && item.IsEffectivelyVisible)
                    ?.Focus(NavigationMethod.Tab);
            },
            DispatcherPriority.Loaded);
    }

    private void OpenInPokedex(SpeciesStateViewModel species, NavigationMethod method = NavigationMethod.Tab)
    {
        if (!ViewModel.OpenInPokedex(species.SpeciesId))
        {
            return;
        }

        // The Pokédex list lays out once its screen is shown, so wait for that layout pass before focusing the species.
        Dispatcher.UIThread.Post(() => FocusSelectedItem(VisibleSpeciesList, method), DispatcherPriority.Loaded);
    }

    private void PlannerList_OnTapped(object? sender, TappedEventArgs e)
    {
        if (e.Source is Visual source
            && source.FindAncestorOfType<ListBoxItem>(includeSelf: true) is { DataContext: SpeciesStateViewModel species })
        {
            e.Handled = true;
            OpenInPokedex(species, NavigationMethod.Pointer);
        }
    }

    private void OpenCollectionSpeciesButton_OnClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        e.Handled = true;
        if (ViewModel.Collection.SelectedRow is { } row)
        {
            // A click leaves the focus ring off; Space or Enter on the focused button keeps it.
            OpenInPokedex(row.Species, sender is Button { IsPointerOver: true } ? NavigationMethod.Pointer : NavigationMethod.Tab);
        }
    }

    private void CollectionSearchBox_OnKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape && !string.IsNullOrEmpty(CollectionSearchBox.Text))
        {
            CollectionSearchBox.Text = string.Empty;
            e.Handled = true;
        }
        else if (e.Key == Key.Enter && e.KeyModifiers == KeyModifiers.None)
        {
            e.Handled = FocusSelectedItem(CollectionList);
        }
    }

    private void TurnOnHiddenSpeciesButton_OnClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        e.Handled = true;
        ViewModel.TurnOnHiddenSpecies();
    }

    private void ScrollSelectionIntoView() =>
        // The view that was hidden lays out its items only once it's shown, so wait for that layout pass.
        Dispatcher.UIThread.Post(
            () =>
            {
                var speciesList = VisibleSpeciesList;
                if (speciesList.SelectedItem is { } item)
                {
                    speciesList.ScrollIntoView(item);
                }
            },
            DispatcherPriority.Loaded);

    private void SearchBox_OnKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape && !string.IsNullOrEmpty(SearchBox.Text))
        {
            SearchBox.Text = string.Empty;
            e.Handled = true;
        }
        else if (e.Key == Key.Enter && e.KeyModifiers == KeyModifiers.None)
        {
            e.Handled = FocusSelectedItem(VisibleSpeciesList);
        }
    }

    private async void SelectFileButton_OnClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e) =>
        await OpenFilePickerAsync();

    private async void OpenAnotherSaveButton_OnClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        SaveButton.Flyout?.Hide();
        await OpenFilePickerAsync();
    }

    private async void AllMyGamesButton_OnClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        e.Handled = true;
        SaveButton.Flyout?.Hide();
        await ShowAllMyGamesAsync();
    }

    private async void MyGameButton_OnClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        if (sender is Button { DataContext: RecentSaveViewModel save })
        {
            e.Handled = true;
            SaveButton.Flyout?.Hide();
            // An added save stays added when it's missing, because it may be on a drive that isn't connected.
            await OpenRecentSaveAsync(save.Path, forgetWhenMissing: false);
        }
    }

    private void AddToMyGamesButton_OnClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        e.Handled = true;
        ViewModel.AddToMyGames();
        CloseSaveMenu();
    }

    private void RemoveFromMyGamesButton_OnClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        e.Handled = true;
        ViewModel.RemoveFromMyGames();
        CloseSaveMenu();
    }

    // The item that was chosen hides itself, so return focus to the save button rather than lose it.
    private void CloseSaveMenu()
    {
        SaveButton.Flyout?.Hide();
        SaveButton.Focus(NavigationMethod.Tab);
    }

    private async void RecentSaveButton_OnClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        if (sender is Button { DataContext: RecentSaveViewModel save })
        {
            e.Handled = true;
            SaveButton.Flyout?.Hide();
            await OpenRecentSaveAsync(save.Path, forgetWhenMissing: true);
        }
    }

    private void SaveFlyout_OnOpened(object? sender, EventArgs e) =>
        // A flyout doesn't take focus when it opens, so move it to the chosen game or the first item for keyboard users.
        Dispatcher.UIThread.Post(() =>
        {
            if (GameChoiceList.IsEffectivelyVisible && GameChoiceList.SelectedItem is { } game
                && GameChoiceList.ContainerFromItem(game) is { } container)
            {
                container.Focus(NavigationMethod.Tab);
                return;
            }

            SaveMenuPanel.GetVisualDescendants()
                .OfType<Button>()
                .FirstOrDefault(button => button.IsEffectivelyVisible)
                ?.Focus(NavigationMethod.Tab);
        });

    private void SaveMenu_OnKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            // Close the menu and return focus to its button, so keyboard users keep their place in the top bar.
            SaveButton.Flyout?.Hide();
            SaveButton.Focus(NavigationMethod.Tab);
            e.Handled = true;
        }
    }

    private void AddFilterItem_OnClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        if (sender is not MenuItem { Tag: SpeciesFilterChip filter })
        {
            return;
        }

        e.Handled = true;
        ViewModel.AddFilter(filter);
        // The new chip's drop-down opens at once, so choosing the filter and its value is one step.
        var picker = filter switch
        {
            SpeciesFilterChip.Type => TypeChipPicker,
            SpeciesFilterChip.Generation => GenerationChipPicker,
            SpeciesFilterChip.Move => MoveChipPicker,
            _ => AbilityChipPicker
        };
        Dispatcher.UIThread.Post(() =>
        {
            picker.Focus(NavigationMethod.Tab);
            picker.IsDropDownOpen = true;
        });
    }

    private void RemoveFilterButton_OnClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        if (sender is not Button { Tag: SpeciesFilterChip filter })
        {
            return;
        }

        e.Handled = true;
        ViewModel.RemoveFilter(filter);
        // The removed chip's button disappears, so keep keyboard focus in the toolbar.
        Dispatcher.UIThread.Post(() =>
        {
            if (AddFilterButton.IsEffectivelyVisible)
            {
                AddFilterButton.Focus(NavigationMethod.Tab);
            }
            else
            {
                SearchBox.Focus(NavigationMethod.Tab);
            }
        });
    }

    private async Task OpenFilePickerAsync()
    {
        var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            AllowMultiple = false,
            Title = UiText.SaveFilePickerTitle
        });

        if (files.Count > 0)
        {
            await LoadStorageFileAsync(files[0]);
        }
    }

    private async void ExportMissingButton_OnClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        var missing = ViewModel.MissingSpecies;
        if (missing.Count == 0)
        {
            ViewModel.StatusMessage = UiText.NothingMissing;
            return;
        }

        var file = await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = UiText.ExportMissingTitle,
            SuggestedFileName = UiText.ExportMissingFileName,
            DefaultExtension = "csv",
            ShowOverwritePrompt = true,
            FileTypeChoices =
            [
                new FilePickerFileType(UiText.CsvFileType) { Patterns = ["*.csv"], MimeTypes = ["text/csv"] },
                new FilePickerFileType(UiText.PlainTextFileType) { Patterns = ["*.txt"], MimeTypes = ["text/plain"] }
            ]
        });
        if (file is null)
        {
            return;
        }

        using (file)
        {
            // CSV starts with a byte order mark so spreadsheet apps read accented names, such as Flabébé, as UTF-8.
            var plainText = MissingSpeciesExport.IsPlainText(file.Name);
            var text = plainText ? MissingSpeciesExport.ToPlainText(missing) : MissingSpeciesExport.ToCsv(missing);
            try
            {
                await using var stream = await file.OpenWriteAsync();
                if (stream.CanSeek)
                {
                    stream.SetLength(0);
                }

                await using var writer = new StreamWriter(stream, new System.Text.UTF8Encoding(encoderShouldEmitUTF8Identifier: !plainText));
                await writer.WriteAsync(text);
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                ViewModel.StatusMessage = string.Format(UiText.ExportFailedFormat, file.Name);
                return;
            }

            ViewModel.StatusMessage = string.Format(UiText.ExportedMissingFormat, missing.Count, file.Name);
        }
    }

    private async void FoundSaveButton_OnClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        if (sender is Button { DataContext: FoundSaveViewModel save })
        {
            e.Handled = true;
            await OpenRecentSaveAsync(save.Path, forgetWhenMissing: false);
        }
    }

    private void EvolutionStage_OnClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        if (sender is Button { DataContext: EvolutionStageViewModel stage })
        {
            ViewModel.SelectEvolutionStage(stage.SpeciesId);
            e.Handled = true;
        }
    }

    private static void ApplyTheme(AppTheme theme)
    {
        if (Avalonia.Application.Current is { } application)
        {
            application.RequestedThemeVariant = theme switch
            {
                AppTheme.Light => ThemeVariant.Light,
                AppTheme.Dark => ThemeVariant.Dark,
                _ => ThemeVariant.Default
            };
        }
    }

    private void SettingsFlyout_OnOpened(object? sender, EventArgs e) =>
        // A flyout doesn't take focus when it opens, so move it to the chosen theme for keyboard users.
        Dispatcher.UIThread.Post(() =>
        {
            var selected = ThemeList.SelectedItem is { } item ? ThemeList.ContainerFromItem(item) : null;
            (selected ?? ThemeList).Focus(NavigationMethod.Tab);
        });

    private async void SourceCodeButton_OnClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        e.Handled = true;
        await OpenInBrowserAsync(new Uri("https://" + SourceCodeDisplayAddress), UiText.SourceCodeOpenFailedFormat);
    }

    private async void ReportProblemButton_OnClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        e.Handled = true;
        await OpenInBrowserAsync(
            ProblemReport.CreateAddress(CompositionRoot.Version, RuntimeInformation.OSDescription),
            UiText.ReportProblemOpenFailedFormat);
    }

    private async void OpenErrorLogButton_OnClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        e.Handled = true;
        var path = CompositionRoot.ErrorLog.Path;
        if (!File.Exists(path) || !await Launcher.LaunchFileInfoAsync(new FileInfo(path)))
        {
            ViewModel.StatusMessage = string.Format(UiText.ErrorLogOpenFailedFormat, path);
        }
    }

    private void DismissUnexpectedErrorButton_OnClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        ViewModel.UnexpectedErrorMessage = string.Empty;
        e.Handled = true;
    }

    private async void UpdateButton_OnClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        // The settings menu stays open for a check or a download, because it shows how they go.
        e.Handled = true;
        switch (ViewModel.Updates.Update)
        {
            case null:
                await ViewModel.Updates.CheckAsync();
                break;
            case { CanInstall: true }:
                await ViewModel.Updates.InstallAsync();
                break;
            case { ReleasePage: var page }:
                await OpenInBrowserAsync(page, UiText.DownloadPageOpenFailedFormat);
                break;
        }
    }

    private void SkipUpdateButton_OnClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        ViewModel.Updates.Skip();
        e.Handled = true;
    }

    private async Task OpenInBrowserAsync(Uri address, string failureFormat)
    {
        SettingsButton.Flyout?.Hide();
        if (!await Launcher.LaunchUriAsync(address))
        {
            ViewModel.StatusMessage = string.Format(failureFormat, address);
        }
    }

    private void SettingsMenu_OnKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            // Close the menu and return focus to its button, so keyboard users keep their place in the top bar.
            SettingsButton.Flyout?.Hide();
            SettingsButton.Focus(NavigationMethod.Tab);
            e.Handled = true;
        }
    }

    private void PlannerMap_OnPlaceClicked(object? sender, RegionMapPlaceClickedEventArgs e)
    {
        e.Handled = ViewModel.SelectPlaceOnMap(e.LocationIds);
    }

    private void Window_OnDragOver(object? sender, DragEventArgs e)
    {
        var hasFile = e.DataTransfer.TryGetFiles() is { Length: > 0 } files && files[0] is IStorageFile;
        e.DragEffects = hasFile ? DragDropEffects.Copy : DragDropEffects.None;
        DropOverlay.IsVisible = hasFile;
        e.Handled = true;
    }

    private void Window_OnDragLeave(object? sender, DragEventArgs e)
    {
        // Moving between the window's controls leaves one and enters the next in the same step, and DragEnter, which
        // Window_OnDragOver handles too, shows the overlay again before it's drawn.
        DropOverlay.IsVisible = false;
    }

    private async void Window_OnDrop(object? sender, DragEventArgs e)
    {
        DropOverlay.IsVisible = false;
        var files = e.DataTransfer.TryGetFiles();
        if (files is { Length: > 0 } && files[0] is IStorageFile file)
        {
            await LoadStorageFileAsync(file);
        }

        e.Handled = true;
    }

    private async Task OpenRecentSaveAsync(string path, bool forgetWhenMissing)
    {
        IStorageFile? file;
        try
        {
            file = await StorageProvider.TryGetFileFromPathAsync(path);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or ArgumentException)
        {
            file = null;
        }

        if (file is null)
        {
            var name = Path.GetFileName(path);
            if (forgetWhenMissing)
            {
                ViewModel.RecentSaves.Forget(path);
                ViewModel.StatusMessage = string.Format(UiText.RecentSaveRemovedFormat, name);
            }
            else
            {
                ViewModel.StatusMessage = string.Format(UiText.SaveFileNotFoundFormat, name);
            }

            return;
        }

        using (file)
        {
            await LoadStorageFileAsync(file);
        }
    }

    private async Task LoadStorageFileAsync(IStorageFile file)
    {
        ViewModel.StatusMessage = string.Format(UiText.ReadingFileFormat, file.Name);

        // Keep the local path, which the stream doesn't carry, so the save can be reopened later.
        var path = file.TryGetLocalPath();
        bool loaded;
        try
        {
            await using var saveFile = await file.OpenReadAsync();
            loaded = await LoadSaveFileAsync(saveFile);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            var format = exception is FileNotFoundException or DirectoryNotFoundException
                ? UiText.SaveFileNotFoundFormat
                : UiText.SaveFileOpenFailedFormat;
            ViewModel.StatusMessage = string.Format(format, file.Name);
            return;
        }

        if (!loaded)
        {
            return;
        }

        ViewModel.SetSavePath(path);
        StartWatchingSaves(path is null ? [] : [path]);
        if (path is not null)
        {
            ViewModel.RecentSaves.Remember(path);
        }

        await ShowMyOtherGamesAsync(path);
    }

    // Reads every added save and shows them combined. A save that's missing or can't be read is left out and named in
    // the status line, and stays added.
    private async Task ShowAllMyGamesAsync()
    {
        var saves = new List<(string Path, SaveFileReadResult Result)>();
        var leftOut = new List<string>();
        foreach (var path in ViewModel.MyGames.Paths)
        {
            if (await ReadSaveAsync(path, CancellationToken.None) is { Succeeded: true, Result: { } result })
            {
                saves.Add((path, result));
            }
            else
            {
                leftOut.Add(Path.GetFileName(path));
            }
        }

        if (!ViewModel.ShowAllMyGames(saves))
        {
            ViewModel.StatusMessage = UiText.MyGamesUnreadable;
            return;
        }

        StartWatchingSaves(saves.Select(save => save.Path));
        var shown = string.Format(UiText.ShowingAllMyGamesFormat, saves.Count);
        ViewModel.StatusMessage = leftOut.Count > 0
            ? $"{shown} {string.Format(UiText.MyGamesLeftOutFormat, string.Join(UiText.ListSeparator, leftOut))}"
            : shown;
    }

    // Reads the other added saves, so the Planner can say which of them can get the species the open save can't. A save
    // that can't be read is left out quietly, because the open save is what's shown.
    private async Task ShowMyOtherGamesAsync(string? openPath)
    {
        var comparer = RecentSavesViewModel.PathComparer;
        var paths = ViewModel.MyGames.Paths.Where(added => openPath is null || !comparer.Equals(added, openPath)).ToArray();
        if (paths.Length == 0)
        {
            return;
        }

        var saves = new List<(string Path, SaveFileReadResult Result)>();
        foreach (var added in paths)
        {
            if (await ReadSaveAsync(added, CancellationToken.None) is { Succeeded: true, Result: { } result })
            {
                saves.Add((added, result));
            }
        }

        // Another save or All my games may have opened while the saves were read.
        if (!ViewModel.ShowsAllMyGames && comparer.Equals(ViewModel.SavePath ?? string.Empty, openPath ?? string.Empty))
        {
            ViewModel.ShowMyOtherGames(saves);
        }
    }

    // Watches the shown saves: the open save, or every save of All my games.
    private void StartWatchingSaves(IEnumerable<string> paths)
    {
        StopWatchingSave();
        reloadCancellation = new CancellationTokenSource();
        foreach (var path in paths)
        {
            try
            {
                WatchedSave? watched = null;
                var watcher = new SaveFileWatcher(
                    path,
                    SaveSettleDelay,
                    () => Dispatcher.UIThread.Post(() =>
                    {
                        if (watched is not null)
                        {
                            BackgroundTask.Observe(ReloadWatchedSaveAsync(watched));
                        }
                    }));
                watched = new WatchedSave(watcher);
                watchedSaves.Add(watched);
            }
            catch (Exception exception) when (exception is IOException
                or ArgumentException
                or UnauthorizedAccessException
                or PlatformNotSupportedException)
            {
                // Reloading is a convenience, so a folder that can't be watched only leaves it off for that save.
            }
        }

        ViewModel.IsWatchingSave = watchedSaves.Count > 0;
    }

    private void StopWatchingSave()
    {
        foreach (var watched in watchedSaves)
        {
            watched.Watcher.Dispose();
        }

        watchedSaves.Clear();
        ViewModel.IsWatchingSave = false;
        reloadCancellation?.Cancel();
        reloadCancellation?.Dispose();
        reloadCancellation = null;
    }

    private async Task ReloadWatchedSaveAsync(WatchedSave watched)
    {
        if (watched.IsReloading)
        {
            watched.IsReloadPending = true;
            return;
        }

        watched.IsReloading = true;
        try
        {
            do
            {
                watched.IsReloadPending = false;
                if (!watchedSaves.Contains(watched) || reloadCancellation is not { } cancellation)
                {
                    return;
                }

                var path = watched.Watcher.Path;
                var reloader = new SaveFileReloader(token => ReadSaveAsync(path, token), SaveReloadAttempts, SaveRetryDelay);
                SaveFileReadResult? result;
                try
                {
                    result = await reloader.ReloadAsync(cancellation.Token);
                }
                catch (OperationCanceledException)
                {
                    return;
                }

                if (!watchedSaves.Contains(watched))
                {
                    return;
                }

                var name = Path.GetFileName(path);
                if (result is null)
                {
                    ViewModel.StatusMessage = string.Format(UiText.SaveReloadFailedFormat, name);
                    continue;
                }

                if (ViewModel.ShowsAllMyGames)
                {
                    ViewModel.ReloadMyGamesSave(path, result);
                    ViewModel.StatusMessage = string.Format(UiText.SaveReloadedFormat, name);
                    continue;
                }

                var newlyCaught = ViewModel.ReloadProgress(result);
                ViewModel.StatusMessage = newlyCaught > 0
                    ? string.Format(UiText.SaveReloadedWithCatchesFormat, name, newlyCaught)
                    : string.Format(UiText.SaveReloadedFormat, name);
            }
            while (watched.IsReloadPending);
        }
        finally
        {
            watched.IsReloading = false;
        }
    }

    private async Task<SaveFileReadOutcome?> ReadSaveAsync(string path, CancellationToken cancellationToken)
    {
        try
        {
            // Share writes and deletes so the emulator can keep saving while FullDex reads.
            await using var saveFile = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            return await saveFileReader.ReadAsync(saveFile, cancellationToken);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    // A watched save, with whether a reload is running and whether another change arrived meanwhile.
    private sealed class WatchedSave(SaveFileWatcher watcher)
    {
        /// <summary>Gets the watcher of the save's file.</summary>
        public SaveFileWatcher Watcher { get; } = watcher;

        /// <summary>Gets or sets a value indicating whether the save is being read again.</summary>
        public bool IsReloading { get; set; }

        /// <summary>Gets or sets a value indicating whether the file changed again while it was being read.</summary>
        public bool IsReloadPending { get; set; }
    }
}
