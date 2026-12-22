using Avalonia.Controls;
using Avalonia.Interactivity;

namespace FullDex.Desktop;

/// <summary>
/// Shows how to open a save and the saves found on this computer, until a save is open.
/// </summary>
public partial class WelcomeView : UserControl
{
    /// <summary>
    /// Occurs when the player asks to choose a save file.
    /// </summary>
    internal event Action? SelectFileRequested;

    /// <summary>
    /// Occurs when the player chooses a save found on this computer.
    /// </summary>
    internal event Action<FoundSaveViewModel>? SaveChosen;

    /// <summary>
    /// Initializes a new instance of the <see cref="WelcomeView"/> class.
    /// </summary>
    public WelcomeView() => InitializeComponent();

    private void SelectFileButton_OnClick(object? sender, RoutedEventArgs e) => SelectFileRequested?.Invoke();

    private void FoundSaveButton_OnClick(object? sender, RoutedEventArgs e)
    {
        if (sender is Button { DataContext: FoundSaveViewModel save })
        {
            e.Handled = true;
            SaveChosen?.Invoke(save);
        }
    }
}
