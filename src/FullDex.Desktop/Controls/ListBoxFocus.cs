using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;

namespace FullDex.Desktop;

/// <summary>
/// Moves keyboard focus to the selected item of a list, pages through a list, and lets Enter on an item reach the window.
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

    /// <summary>
    /// Makes Page Up and Page Down move the selection and the focus by a page, as the arrow keys move them by an item.
    /// </summary>
    /// <remarks>
    /// Otherwise the list's scroll viewer takes the keys first and only scrolls, so the next arrow key jumps back to the
    /// item that was selected before.
    /// </remarks>
    /// <param name="listBox">The list.</param>
    internal static void PageWithSelection(this ListBox listBox) =>
        listBox.AddHandler(
            InputElement.KeyDownEvent,
            (_, e) =>
            {
                if (e.KeyModifiers == KeyModifiers.None
                    && e.Key is Key.PageUp or Key.PageDown
                    && (e.Source as Visual)?.FindAncestorOfType<ListBoxItem>(includeSelf: true) is { } item
                    && listBox.IndexFromContainer(item) is var index and >= 0)
                {
                    var page = GetItemsPerPage(listBox, item);
                    var target = e.Key == Key.PageDown ? index + page : index - page;
                    listBox.SelectedIndex = Math.Clamp(target, 0, listBox.ItemCount - 1);
                    listBox.FocusSelectedItem();
                    e.Handled = true;
                }
            },
            RoutingStrategies.Tunnel);

    private static int GetItemsPerPage(ListBox listBox, ListBoxItem item) =>
        listBox.ItemsPanelRoot is VirtualizingTileGrid grid
            ? grid.ItemsPerPage
            : Math.Max(1, (int)((listBox.Scroll?.Viewport.Height ?? 0) / (item.Bounds.Height + item.Margin.Top + item.Margin.Bottom)));
}
