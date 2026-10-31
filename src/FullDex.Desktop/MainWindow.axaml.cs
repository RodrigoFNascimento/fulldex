using Avalonia.Controls;
using FullDex.Application;

namespace FullDex.Desktop;

public partial class MainWindow : Window
{
    private readonly SaveFileReader saveFileReader;

    public MainWindow(SaveFileReader saveFileReader)
    {
        this.saveFileReader = saveFileReader;
        InitializeComponent();
    }

    internal async Task LoadSaveFileAsync(Stream saveFile, CancellationToken cancellationToken = default)
    {
        var outcome = await saveFileReader.ReadAsync(saveFile, cancellationToken);

        StatusText.Text = outcome.Succeeded
            ? $"Loaded {outcome.Result!.Kind} save file."
            : outcome.ErrorMessage;
    }
}
