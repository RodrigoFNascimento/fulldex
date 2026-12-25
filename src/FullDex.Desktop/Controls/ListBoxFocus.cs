using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;

namespace FullDex.Desktop;

/// <summary>
/// Moves keyboard focus to the selected item of a list, and lets Enter on an item reach the window.
/// </summary>
internal static class ListBoxFocus
{
    /// <summary>
    /// Scrolls the selected item into view and focuses it.
    /// </summary>
    /// <remarks>
    /// Focus moved by a key draws the focus ring; focus moved after a click or tap doesn't, as the theme intends.
    /// </remarks>
    /// <param name="listBox">The list.</param>
    /// <param name="method">How focus moves, which decides whether the focus ring is drawn.</param>
    /// <returns>Whether focus moved. It doesn't when the list is hidden or has no selected item.</returns>
    internal static bool FocusSelectedItem(this ListBox listBox, NavigationMethod method = NavigationMethod.Tab)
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

    /// <summary>
    /// Lets Enter reach the window after it selects the focused item, so that the window can open the item.
    /// </summary>
    /// <remarks>
    /// Since Avalonia 12, a list item marks Enter as handled when it selects itself, which stops the key there.
    /// </remarks>
    /// <param name="listBox">The list.</param>
    internal static void PassEnterToWindow(this ListBox listBox) =>
        listBox.AddHandler(
            InputElement.KeyDownEvent,
            (_, e) =>
            {
                if (e.Key == Key.Enter)
                {
                    e.Handled = false;
                }
            },
            RoutingStrategies.Bubble,
            handledEventsToo: true);
}
