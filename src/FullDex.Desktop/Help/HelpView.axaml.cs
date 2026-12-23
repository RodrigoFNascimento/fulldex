using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;

namespace FullDex.Desktop;

/// <summary>
/// Shows the help topics in place of the other screens.
/// </summary>
public partial class HelpView : UserControl
{
    /// <summary>
    /// Occurs when the player closes the help.
    /// </summary>
    internal event Action? CloseRequested;

    /// <summary>
    /// Occurs when the player asks for the full guide.
    /// </summary>
    internal event Action? GuideRequested;

    /// <summary>
    /// Initializes a new instance of the <see cref="HelpView"/> class.
    /// </summary>
    public HelpView()
    {
        InitializeComponent();
        // Each topic starts at its top, whatever part of the last one was read.
        HelpTopicList.SelectionChanged += (_, _) => HelpContent.ScrollToHome();
    }

    /// <summary>
    /// Moves focus to the chosen topic.
    /// </summary>
    /// <param name="method">How focus moves, which decides whether the focus ring is drawn.</param>
    internal void FocusSelectedTopic(NavigationMethod method) => HelpTopicList.FocusSelectedItem(method);

    private void CloseButton_OnClick(object? sender, RoutedEventArgs e)
    {
        e.Handled = true;
        CloseRequested?.Invoke();
    }

    private void GuideButton_OnClick(object? sender, RoutedEventArgs e)
    {
        e.Handled = true;
        GuideRequested?.Invoke();
    }
}
