using Avalonia.Controls;
using Avalonia.Interactivity;

namespace FullDex.Desktop;

/// <summary>
/// Shows the latest status message at the bottom of a screen, and offers to undo a removal from the player's games or a cleared search.
/// </summary>
public partial class StatusLineView : UserControl
{
    /// <summary>
    /// Identifies the event raised when the player asks to undo what the message describes. It bubbles, so the window handles it for every
    /// screen.
    /// </summary>
    internal static readonly RoutedEvent<RoutedEventArgs> UndoRequestedEvent =
        RoutedEvent.Register<StatusLineView, RoutedEventArgs>("UndoRequested", RoutingStrategies.Bubble);

    /// <summary>
    /// Initializes a new instance of the <see cref="StatusLineView"/> class.
    /// </summary>
    public StatusLineView() => InitializeComponent();

    private void UndoButton_OnClick(object? sender, RoutedEventArgs e)
    {
        e.Handled = true;
        RaiseEvent(new RoutedEventArgs(UndoRequestedEvent));
    }
}
