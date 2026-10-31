using Avalonia.Controls;
using FullDex.Application;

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
    public MainWindow(SaveFileReader saveFileReader)
    {
        this.saveFileReader = saveFileReader;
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

        StatusText.Text = outcome.Succeeded
            ? $"Loaded {outcome.Result!.Kind} save file."
            : outcome.ErrorMessage;
    }
}
