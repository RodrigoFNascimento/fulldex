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
    public MainWindow(SaveFileReader saveFileReader, ISpeciesNameProvider speciesNameProvider)
    {
        this.saveFileReader = saveFileReader;
        DataContext = new MainWindowViewModel(speciesNameProvider);
        InitializeComponent();
    }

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
            ((MainWindowViewModel)DataContext!).ShowProgress(result);
            StatusText.Text = string.Format(UiText.LoadedSaveFormat, result.Kind);
        }
        else
        {
            ((MainWindowViewModel)DataContext!).ShowDiagnostic(outcome);
            StatusText.Text = outcome.ErrorMessage;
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
        StatusText.Text = string.Format(UiText.ReadingFileFormat, file.Name);

        await using var saveFile = await file.OpenReadAsync();
        await LoadSaveFileAsync(saveFile);
    }
}
