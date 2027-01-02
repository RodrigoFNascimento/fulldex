using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Input;
using Avalonia.Controls;
using Avalonia.Media;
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

    private readonly SaveSession saveSession;
    private bool announcesStatus;
    private readonly ISaveFileLocator saveFileLocator;

    // What had focus before the help opened, to return to it.
    private Control? focusedBeforeHelp;

    // How focus moves into the menu that opens, which decides whether it shows the focus ring.
    private NavigationMethod menuFocusMethod = NavigationMethod.Tab;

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
    /// <param name="spriteProvider">The provider of the species' sprites.</param>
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
        IAppUpdater appUpdater,
        ISpriteProvider spriteProvider)
    {
        this.saveFileLocator = saveFileLocator;
        DataContext = new MainWindowViewModel(
            speciesNameProvider,
            regionalPokedexProvider,
            spriteLoader: new PokespriteImageLoader(spriteProvider),
            speciesDetailsProvider: speciesDetailsProvider,
            preferencesStore: preferencesStore,
            gameDataProvider: gameDataProvider,
            gameTextProvider: gameTextProvider,
            moveDataProvider: moveDataProvider,
            encounterChanceProvider: encounterChanceProvider,
            saveHistoryStore: saveHistoryStore,
            appUpdater: appUpdater);
        saveSession = new SaveSession(ViewModel, saveFileReader, action => Dispatcher.UIThread.Post(action));
        InitializeComponent();
        AddHandler(StatusLineView.UndoRequestedEvent, (_, _) => Undo());
        // The window may already be marked short, since its size can change while the markup loads.
        PokedexScreen.ShowSpriteRow(!Classes.Contains("short"));
        WelcomeScreen.SelectFileRequested += async () => await OpenFilePickerAsync();
        WelcomeScreen.SaveChosen += async save => await saveSession.OpenPathAsync(save.Path, forgetWhenMissing: false);
        PlannerScreen.SpeciesOpened += OpenInPokedex;
        CollectionScreen.SpeciesOpened += OpenInPokedex;
        HelpScreen.CloseRequested += CloseHelp;
        HelpScreen.GuideRequested += async () => await OpenInBrowserAsync(
            new Uri("https://" + SourceCodeDisplayAddress + "#features"),
            UiText.HelpOnGitHubFailedFormat);

        ApplyTheme(ViewModel.Theme);
        UpdateSize();
        ViewModel.PropertyChanged += (_, args) =>
        {
            if (args.PropertyName == nameof(MainWindowViewModel.Theme))
            {
                ApplyTheme(ViewModel.Theme);
            }
            else if (args.PropertyName == nameof(MainWindowViewModel.InterfaceSize))
            {
                UpdateSize();
            }
            else if (args.PropertyName == nameof(MainWindowViewModel.ShowsSpeciesGrid))
            {
                PokedexScreen.ScrollSelectionIntoView();
            }
            else if (args.PropertyName == nameof(MainWindowViewModel.StatusMessage))
            {
                AnnounceStatus();
            }
        };
    }

    // Announces the status message once the action behind it has moved the focus, because a screen reader stops reading
    // when the focus moves. Of several messages in a row, such as "Reading…" and "Loaded…", only the last is news.
    private void AnnounceStatus()
    {
        if (announcesStatus)
        {
            return;
        }

        announcesStatus = true;
        DispatcherTimer.RunOnce(
            () =>
            {
                announcesStatus = false;
                ScreenReader.Announce(this, ViewModel.StatusMessage, isUrgent: false, source: ViewModel);
            },
            ScreenReader.Delay);
    }

    /// <summary>
    /// Fits the interface size and the layout to the window when its size changes.
    /// </summary>
    /// <param name="change">The property change.</param>
    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == ClientSizeProperty)
        {
            UpdateSize();
        }
    }

    // Enlarges the content for the chosen interface size, as far as the window has room. Then marks the window as compact
    // when the content has a width of up to 1,000 pixels, and as short at a height of up to 640 pixels, where the theme
    // switches to the small-window layout. A larger interface leaves less room, so the content's own pixels count.
    private void UpdateSize()
    {
        // The size can change while InitializeComponent loads the markup, before the fields are set. The constructor calls
        // this again, and sizes the row, once it's loaded.
        if (ScaledContent is null)
        {
            return;
        }

        var size = InterfaceScale.Fit(ViewModel.InterfaceSize, ClientSize);
        var scale = InterfaceScale.GetFactor(size);
        if (ViewModel.ShownInterfaceSize != size || ScaledContent.LayoutTransform is null)
        {
            ScaledContent.LayoutTransform = new ScaleTransform(scale, scale);
            ViewModel.ShownInterfaceSize = size;
        }

        Classes.Set("compact", ClientSize.Width / scale <= CompactWidth);
        var isShort = ClientSize.Height / scale <= ShortHeight;
        if (Classes.Contains("short") != isShort)
        {
            Classes.Set("short", isShort);
            PokedexScreen.ShowSpriteRow(!isShort);
        }
    }

    private MainWindowViewModel ViewModel => (MainWindowViewModel)DataContext!;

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
        saveSession.Dispose();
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
        await saveSession.ResumeAsync(saveFileLocator);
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
    /// F1 shows or closes the help, and Escape closes it.
    /// </remarks>
    /// <param name="e">The key event data.</param>
    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (HandleHelpKey(e) || (ViewModel.HasProgress && !ViewModel.Help.IsShown && HandleProgressKey(e)))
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

        // A text box undoes its own typing.
        if (isCommand && e.Key == Key.Z && ViewModel.CanUndo && FocusManager?.GetFocusedElement() is not TextBox)
        {
            e.Handled = true;
            Undo();
            return;
        }

        if (isCommand && ViewModel.HasNavigation && GetShortcutScreen(e.Key) is { } shortcutScreen)
        {
            ShowScreen(shortcutScreen);
            e.Handled = true;
            return;
        }

        if (isCommand && e.Key == Key.F && (CollectionScreen.FocusSearchBox() || PokedexScreen.FocusSearchBox()))
        {
            e.Handled = true;
            return;
        }

        base.OnKeyDown(e);
    }

    private bool HandleHelpKey(KeyEventArgs e)
    {
        if (e.KeyModifiers != KeyModifiers.None)
        {
            return false;
        }

        if (e.Key == Key.F1 && !ViewModel.Help.IsShown)
        {
            ShowHelp(null);
            return true;
        }

        if (!ViewModel.Help.IsShown)
        {
            return false;
        }

        if (e.Key is Key.F1 or Key.Escape)
        {
            CloseHelp();
            return true;
        }

        return ScrollFocusedContent(e);
    }

    // The help covers the screens, so focus moves into it, and back to where it was once the help closes.
    private void ShowHelp(HelpTopicId? topic)
    {
        var method = GetNavigationMethod();
        focusedBeforeHelp = FocusManager?.GetFocusedElement() as Control;
        ViewModel.Help.Show(topic);
        Dispatcher.UIThread.Post(() => HelpScreen.FocusSelectedTopic(method), DispatcherPriority.Loaded);
    }

    private void CloseHelp()
    {
        var method = GetNavigationMethod();
        ViewModel.Help.IsShown = false;
        Dispatcher.UIThread.Post(
            () =>
            {
                // The control may be gone, such as an item of a menu that has closed.
                if (focusedBeforeHelp is not { IsEffectivelyVisible: true } control
                    || TopLevel.GetTopLevel(control) != this
                    || !control.Focus(method))
                {
                    HelpButton.Focus(method);
                }

                focusedBeforeHelp = null;
            },
            DispatcherPriority.Loaded);
    }

    // The focus ring stays shown for a player who uses the keyboard, and hidden for one who clicks. A key always shows it.
    private NavigationMethod GetNavigationMethod() =>
        FocusManager?.GetFocusedElement() is Control focused && !focused.Classes.Contains(":focus-visible")
            ? NavigationMethod.Pointer
            : NavigationMethod.Tab;

    // Each screen handles its own keys, and any screen's focused detail tab or panel scrolls.
    private bool HandleProgressKey(KeyEventArgs e)
    {
        var focused = FocusManager?.GetFocusedElement() as Visual;
        return PokedexScreen.HandleKey(e, focused)
            || PlannerScreen.HandleKey(e, focused)
            || CollectionScreen.HandleKey(e, focused)
            || ScrollFocusedContent(e);
    }

    private bool ScrollFocusedContent(KeyEventArgs e) =>
        e.KeyModifiers == KeyModifiers.None
        && FocusManager?.GetFocusedElement() is ScrollViewer scrollViewer
        && scrollViewer.Classes.Contains("tabContent")
        && Scroll(scrollViewer, e.Key);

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

    private AppScreen? GetShortcutScreen(Key key) => key switch
    {
        Key.D1 or Key.NumPad1 => AppScreen.Pokedex,
        Key.D2 or Key.NumPad2 when ViewModel.Planner.HasGoals => AppScreen.Planner,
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
                switch (screen)
                {
                    case AppScreen.Planner:
                        PlannerScreen.FocusSelectedGoal();
                        break;
                    case AppScreen.Collection:
                        CollectionScreen.FocusSelectedSpecies();
                        break;
                    default:
                        PokedexScreen.FocusSelectedSpecies();
                        break;
                }
            },
            DispatcherPriority.Loaded);
    }

    private void OpenInPokedex(SpeciesStateViewModel species, NavigationMethod method)
    {
        if (!ViewModel.OpenInPokedex(species.SpeciesId))
        {
            return;
        }

        // The Pokédex list lays out once its screen is shown, so wait for that layout pass before focusing the species.
        Dispatcher.UIThread.Post(() => PokedexScreen.FocusSelectedSpecies(method), DispatcherPriority.Loaded);
    }

    private async void OpenAnotherSaveButton_OnClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        SaveButton.Flyout?.Hide();
        await OpenFilePickerAsync();
    }

    private async void AllMyGamesButton_OnClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        e.Handled = true;
        SaveButton.Flyout?.Hide();
        await saveSession.OpenAllMyGamesAsync();
    }

    private async void MyGameButton_OnClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        if (sender is Button { DataContext: RecentSaveViewModel save })
        {
            e.Handled = true;
            SaveButton.Flyout?.Hide();
            if (save.IsOpen)
            {
                CloseSaveMenu();
                return;
            }

            // An added save stays added when it's missing, because it may be on a drive that isn't connected.
            await saveSession.OpenPathAsync(save.Path, forgetWhenMissing: false);
        }
    }

    private void AddToMyGamesButton_OnClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        e.Handled = true;
        ViewModel.AddToMyGames();
        CloseSaveMenu();
    }

    private async void AddOtherGamesButton_OnClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        e.Handled = true;
        CloseSaveMenu();
        await saveSession.AddToMyGamesAsync(ChooseFiles(await PickFilesAsync()));
    }

    private async void RemoveGameButton_OnClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        if (sender is Button { DataContext: RecentSaveViewModel save })
        {
            e.Handled = true;
            CloseSaveMenu();
            await saveSession.RemoveFromMyGamesAsync(save.Path);
        }
    }

    // The Undo button hides once it's used, so focus moves to the species list that the filters apply to, or to the menu
    // that lists the game again.
    private void Undo()
    {
        var method = GetNavigationMethod();
        if (ViewModel.CanRestoreFilters)
        {
            ViewModel.ShowsPokedex = true;
            ViewModel.RestoreFilters();
            Dispatcher.UIThread.Post(() => PokedexScreen.FocusSelectedSpecies(method), DispatcherPriority.Loaded);
            return;
        }

        SaveButton.Focus(method);
        BackgroundTask.Observe(saveSession.UndoRemoveFromMyGamesAsync());
    }

    // The item that was chosen may hide itself, so return focus to the save button rather than lose it. The help has no
    // status line, so it closes to show what happened.
    private void CloseSaveMenu()
    {
        var method = GetNavigationMethod();
        ViewModel.Help.IsShown = false;
        SaveButton.Flyout?.Hide();
        FocusAfterMenu(SaveButton, method);
    }

    private async void RecentSaveButton_OnClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        if (sender is Button { DataContext: RecentSaveViewModel save })
        {
            e.Handled = true;
            SaveButton.Flyout?.Hide();
            await saveSession.OpenPathAsync(save.Path, forgetWhenMissing: true);
        }
    }

    // The button that opens the menu still has focus here, and shows whether the player uses the keyboard.
    private void Menu_OnOpening(object? sender, EventArgs e) => menuFocusMethod = GetNavigationMethod();

    // A menu moves the focus by itself when it opens and closes, without the focus ring. Focusing the same control again
    // does nothing, so take its focus away first.
    private static void FocusAfterMenu(Control control, NavigationMethod method)
    {
        if (control.IsFocused)
        {
            TopLevel.GetTopLevel(control)?.FocusManager?.Focus(null);
        }

        control.Focus(method);
    }

    private void SaveFlyout_OnOpened(object? sender, EventArgs e) =>
        // Start on the chosen game or the first item, which is never a button that removes a game.
        Dispatcher.UIThread.Post(() =>
        {
            if (GameChoiceList.IsEffectivelyVisible && GameChoiceList.SelectedItem is { } game
                && GameChoiceList.ContainerFromItem(game) is { } container)
            {
                FocusAfterMenu(container, menuFocusMethod);
                return;
            }

            if (SaveMenuPanel.GetVisualDescendants().OfType<Button>().FirstOrDefault(button => button.IsEffectivelyVisible) is { } first)
            {
                FocusAfterMenu(first, menuFocusMethod);
            }
        });

    private void SaveMenu_OnKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            // Close the menu and return focus to its button, so keyboard users keep their place in the top bar.
            SaveButton.Flyout?.Hide();
            FocusAfterMenu(SaveButton, NavigationMethod.Tab);
            e.Handled = true;
        }
    }

    private async Task OpenFilePickerAsync() => await OpenStorageFilesAsync(await PickFilesAsync());

    private Task<IReadOnlyList<IStorageFile>> PickFilesAsync() => StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
    {
        AllowMultiple = true,
        Title = UiText.SaveFilePickerTitle
    });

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
        // Start on the chosen theme.
        Dispatcher.UIThread.Post(() =>
        {
            var selected = ThemeList.SelectedItem is { } item ? ThemeList.ContainerFromItem(item) : null;
            FocusAfterMenu(selected ?? ThemeList, menuFocusMethod);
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

    private void HelpButton_OnClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        e.Handled = true;
        if (ViewModel.Help.IsShown)
        {
            CloseHelp();
        }
        else
        {
            ShowHelp(null);
        }
    }

    private void FindSaveButton_OnClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        e.Handled = true;
        ShowHelp(HelpTopicId.SaveFile);
    }

    // The button of the screen behind the help is checked already, so choosing it changes nothing but the help.
    private void NavigationButton_OnClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e) =>
        ViewModel.Help.IsShown = false;

    private async void ChooseAnotherFileButton_OnClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        e.Handled = true;
        await OpenFilePickerAsync();
    }

    private void DismissDiagnosticButton_OnClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        ViewModel.DismissDiagnostic();
        e.Handled = true;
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

    private async void WhatsNewButton_OnClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        e.Handled = true;
        if (ViewModel.Updates.ReleaseNotesPage is { } page)
        {
            await OpenInBrowserAsync(page, UiText.WhatsNewOpenFailedFormat);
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
            FocusAfterMenu(SettingsButton, NavigationMethod.Tab);
            e.Handled = true;
        }
    }

    private void Window_OnDragOver(object? sender, DragEventArgs e)
    {
        var fileCount = e.DataTransfer.TryGetFiles()?.OfType<IStorageFile>().Count() ?? 0;
        e.DragEffects = fileCount > 0 ? DragDropEffects.Copy : DragDropEffects.None;
        DropText.Text = fileCount > 1 ? UiText.DropOverlaySeveralText : UiText.DropOverlayText;
        DropOverlay.IsVisible = fileCount > 0;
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
        e.Handled = true;
        await OpenStorageFilesAsync(e.DataTransfer.TryGetFiles()?.OfType<IStorageFile>() ?? []);
    }

    private Task OpenStorageFilesAsync(IEnumerable<IStorageFile> files) =>
        saveSession.OpenFilesAsync(ChooseFiles(files));

    private static IReadOnlyList<ChosenFile> ChooseFiles(IEnumerable<IStorageFile> files) =>
        [.. files.Select(file => new ChosenFile(file.Name, file.TryGetLocalPath(), file.OpenReadAsync))];
}
