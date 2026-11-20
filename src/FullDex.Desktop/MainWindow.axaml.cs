using Avalonia.Input;
using Avalonia.Controls;
using Avalonia.Platform.Storage;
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
    public MainWindow(
        SaveFileReader saveFileReader,
        ISpeciesNameProvider speciesNameProvider,
        IRegionalPokedexProvider regionalPokedexProvider,
        ISpeciesDetailsProvider speciesDetailsProvider,
        IUserPreferencesStore preferencesStore,
        ISpeciesGameDataProvider gameDataProvider,
        IGameTextProvider gameTextProvider,
        IMoveDataProvider moveDataProvider)
    {
        this.saveFileReader = saveFileReader;
        DataContext = new MainWindowViewModel(
            speciesNameProvider,
            regionalPokedexProvider,
            speciesDetailsProvider: speciesDetailsProvider,
            preferencesStore: preferencesStore,
            gameDataProvider: gameDataProvider,
            gameTextProvider: gameTextProvider,
            moveDataProvider: moveDataProvider);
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
    /// Moves focus to the species search box when the user presses Ctrl+F (Cmd+F on macOS), and switches detail tabs
    /// when the user presses Ctrl+Tab or Ctrl+Shift+Tab.
    /// </summary>
    /// <param name="e">The key event data.</param>
    protected override void OnKeyDown(KeyEventArgs e)
    {
        var isTabShortcut = e.Key == Key.Tab
            && (e.KeyModifiers == KeyModifiers.Control || e.KeyModifiers == (KeyModifiers.Control | KeyModifiers.Shift));
        if (isTabShortcut && ViewModel.HasProgress
            && ViewModel.SelectAdjacentDetailTab(forward: !e.KeyModifiers.HasFlag(KeyModifiers.Shift)))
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

    private void SearchBox_OnKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape && !string.IsNullOrEmpty(SearchBox.Text))
        {
            SearchBox.Text = string.Empty;
            e.Handled = true;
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
