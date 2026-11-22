using Avalonia;
using Avalonia.Input;
using Avalonia.Controls;
using Avalonia.Platform.Storage;
using Avalonia.VisualTree;
using FullDex.Application;
using FullDex.Desktop.Resources;

namespace FullDex.Desktop;

/// <summary>
/// Displays the application's save-file progress window.
/// </summary>
public partial class MainWindow : Window
{
    private readonly SaveFileReader saveFileReader;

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
    public MainWindow(
        SaveFileReader saveFileReader,
        ISpeciesNameProvider speciesNameProvider,
        IRegionalPokedexProvider regionalPokedexProvider,
        ISpeciesDetailsProvider speciesDetailsProvider,
        IUserPreferencesStore preferencesStore,
        ISpeciesGameDataProvider gameDataProvider,
        IGameTextProvider gameTextProvider,
        IMoveDataProvider moveDataProvider,
        IEncounterChanceProvider encounterChanceProvider)
    {
        this.saveFileReader = saveFileReader;
        DataContext = new MainWindowViewModel(
            speciesNameProvider,
            regionalPokedexProvider,
            speciesDetailsProvider: speciesDetailsProvider,
            preferencesStore: preferencesStore,
            gameDataProvider: gameDataProvider,
            gameTextProvider: gameTextProvider,
            moveDataProvider: moveDataProvider,
            encounterChanceProvider: encounterChanceProvider);
        InitializeComponent();
    }

    private MainWindowViewModel ViewModel => (MainWindowViewModel)DataContext!;

    /// <summary>
    /// Loads a save file and updates the window status.
    /// </summary>
    /// <param name="saveFile">The stream containing the save file.</param>
    /// <param name="cancellationToken">The token used to cancel the read.</param>
    internal async Task LoadSaveFileAsync(Stream saveFile, CancellationToken cancellationToken = default)
    {
        var outcome = await saveFileReader.ReadAsync(saveFile, cancellationToken);

        if (outcome.Succeeded)
        {
            var result = outcome.Result!;
            ViewModel.ShowProgress(result);
            ViewModel.StatusMessage = string.Format(UiText.LoadedSaveFormat, PlatformDisplayNames.Get(result.Kind));
        }
        else
        {
            ViewModel.ShowDiagnostic(outcome);
            ViewModel.StatusMessage = outcome.ErrorMessage ?? string.Empty;
        }
    }

    /// <summary>
    /// Handles the window's keyboard shortcuts for keys that the focused control leaves unhandled.
    /// </summary>
    /// <remarks>
    /// Ctrl+F (Cmd+F on macOS) focuses the search box. Ctrl+Tab and Ctrl+Shift+Tab switch detail tabs anywhere, and
    /// Left and Right switch them from the species list. Enter in the species list moves to the detail tabs, and
    /// Escape returns to the species list. Arrow, page, Home, and End keys scroll a focused detail tab.
    /// </remarks>
    /// <param name="e">The key event data.</param>
    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (ViewModel.HasProgress && HandleProgressKey(e))
        {
            e.Handled = true;
            return;
        }

        var isFindShortcut = e.Key == Key.F
            && (e.KeyModifiers == KeyModifiers.Control || e.KeyModifiers == KeyModifiers.Meta);
        if (isFindShortcut && SearchBox.IsVisible)
        {
            SearchBox.Focus(NavigationMethod.Tab);
            SearchBox.SelectAll();
            e.Handled = true;
            return;
        }

        base.OnKeyDown(e);
    }

    private bool HandleProgressKey(KeyEventArgs e)
    {
        var focused = FocusManager?.GetFocusedElement() as Visual;
        var inSpeciesList = focused is not null && SpeciesList.IsVisualAncestorOf(focused);
        var inDetailTabs = focused is not null && DetailTabList.IsVisualAncestorOf(focused);

        var isTabShortcut = e.Key == Key.Tab
            && (e.KeyModifiers == KeyModifiers.Control || e.KeyModifiers == (KeyModifiers.Control | KeyModifiers.Shift));
        var isListArrow = inSpeciesList && e.KeyModifiers == KeyModifiers.None && e.Key is Key.Left or Key.Right;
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

        if (e.Key == Key.Escape && !inSpeciesList)
        {
            return FocusSelectedItem(SpeciesList);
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

    private static bool FocusSelectedItem(ListBox listBox)
    {
        if (!listBox.IsEffectivelyVisible || listBox.SelectedItem is not { } item)
        {
            return false;
        }

        listBox.ScrollIntoView(item);
        return listBox.ContainerFromItem(item) is { } container
            ? container.Focus(NavigationMethod.Tab)
            : listBox.Focus(NavigationMethod.Tab);
    }

    private void SearchBox_OnKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape && !string.IsNullOrEmpty(SearchBox.Text))
        {
            SearchBox.Text = string.Empty;
            e.Handled = true;
        }
        else if (e.Key == Key.Enter && e.KeyModifiers == KeyModifiers.None)
        {
            e.Handled = FocusSelectedItem(SpeciesList);
        }
    }

    private async void SelectFileButton_OnClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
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

    private void EvolutionStage_OnClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        if (sender is Button { DataContext: EvolutionStageViewModel stage })
        {
            ViewModel.SelectEvolutionStage(stage.SpeciesId);
            e.Handled = true;
        }
    }

    private void Window_OnDragOver(object? sender, DragEventArgs e)
    {
        var files = e.DataTransfer.TryGetFiles();
        e.DragEffects = files is { Length: > 0 } && files[0] is IStorageFile
            ? DragDropEffects.Copy
            : DragDropEffects.None;
        e.Handled = true;
    }

    private async void Window_OnDrop(object? sender, DragEventArgs e)
    {
        var files = e.DataTransfer.TryGetFiles();
        if (files is { Length: > 0 } && files[0] is IStorageFile file)
        {
            await LoadStorageFileAsync(file);
        }

        e.Handled = true;
    }

    private async Task LoadStorageFileAsync(IStorageFile file)
    {
        ViewModel.StatusMessage = string.Format(UiText.ReadingFileFormat, file.Name);

        await using var saveFile = await file.OpenReadAsync();
        await LoadSaveFileAsync(saveFile);
    }
}
