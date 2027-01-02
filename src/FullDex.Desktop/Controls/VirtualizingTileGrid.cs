using System.Collections.Specialized;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.VisualTree;

namespace FullDex.Desktop;

/// <summary>
/// Arranges the tiles of the species grid in rows of equal columns, and creates tiles only for the rows in view, so
/// that a grid of a thousand species scrolls as cheaply as the list.
/// </summary>
/// <remarks>
/// The columns are at least <see cref="MinItemWidth"/> wide and share the available width, and every tile is
/// <see cref="ItemHeight"/> tall. Up and Down move by a row, Left and Right move to the previous or next tile, across
/// rows, and Home, End, Page Up, and Page Down move as they do in the list.
/// </remarks>
internal sealed class VirtualizingTileGrid : VirtualizingPanel
{
    /// <summary>
    /// Identifies the <see cref="MinItemWidth"/> property.
    /// </summary>
    public static readonly StyledProperty<double> MinItemWidthProperty =
        AvaloniaProperty.Register<VirtualizingTileGrid, double>(nameof(MinItemWidth), 148);

    /// <summary>
    /// Identifies the <see cref="ItemHeight"/> property.
    /// </summary>
    public static readonly StyledProperty<double> ItemHeightProperty =
        AvaloniaProperty.Register<VirtualizingTileGrid, double>(nameof(ItemHeight), 168);

    /// <summary>
    /// Identifies the <see cref="Spacing"/> property.
    /// </summary>
    public static readonly StyledProperty<double> SpacingProperty =
        AvaloniaProperty.Register<VirtualizingTileGrid, double>(nameof(Spacing), 10);

    // Rows created above and below the viewport, so that a short scroll doesn't show empty space.
    private const int BufferRows = 1;

    // The number of rows created before the panel knows its viewport.
    private const int InitialRows = 4;

    private static readonly AttachedProperty<object?> RecycleKeyProperty =
        AvaloniaProperty.RegisterAttached<VirtualizingTileGrid, Control, object?>("RecycleKey");

    private static readonly object ItemIsOwnContainer = new();

    private readonly Dictionary<int, Control> realized = [];
    private readonly Dictionary<object, Stack<Control>> recyclePool = [];
    private Rect viewport;
    private int columns = 1;
    private double itemWidth;
    private int firstRealizedRow = -1;
    private int lastRealizedRow = -1;
    private Control? focusedElement;
    private int focusedIndex = -1;

    static VirtualizingTileGrid() =>
        AffectsMeasure<VirtualizingTileGrid>(MinItemWidthProperty, ItemHeightProperty, SpacingProperty);

    /// <summary>
    /// Initializes a new instance of the <see cref="VirtualizingTileGrid"/> class.
    /// </summary>
    public VirtualizingTileGrid() => EffectiveViewportChanged += OnEffectiveViewportChanged;

    /// <summary>
    /// Gets or sets the smallest width of a column. Wider space is shared between the columns.
    /// </summary>
    public double MinItemWidth
    {
        get => GetValue(MinItemWidthProperty);
        set => SetValue(MinItemWidthProperty, value);
    }

    /// <summary>
    /// Gets or sets the height of every tile.
    /// </summary>
    public double ItemHeight
    {
        get => GetValue(ItemHeightProperty);
        set => SetValue(ItemHeightProperty, value);
    }

    /// <summary>
    /// Gets or sets the space between columns and between rows.
    /// </summary>
    public double Spacing
    {
        get => GetValue(SpacingProperty);
        set => SetValue(SpacingProperty, value);
    }

    /// <summary>
    /// Gets the number of tiles in the rows that fit in view, at least one row.
    /// </summary>
    internal int ItemsPerPage => RowsPerPage * columns;

    private int RowsPerPage => Math.Max(1, (int)(viewport.Height / RowStride));

    private double RowStride => ItemHeight + Spacing;

    /// <inheritdoc/>
    protected override Size MeasureOverride(Size availableSize)
    {
        var items = Items;
        var width = double.IsFinite(availableSize.Width) ? availableSize.Width : MinItemWidth;
        columns = GetColumnCount(width, MinItemWidth, Spacing);
        itemWidth = GetItemWidth(width);
        var rowCount = (items.Count + columns - 1) / columns;

        RecycleUnfocusedElement();
        if (rowCount == 0)
        {
            RecycleRealizedElements();
            firstRealizedRow = lastRealizedRow = -1;
            return new Size(width, 0);
        }

        (firstRealizedRow, lastRealizedRow) = GetRowsInView(rowCount, availableSize.Height);
        var firstIndex = firstRealizedRow * columns;
        var lastIndex = Math.Min(items.Count - 1, ((lastRealizedRow + 1) * columns) - 1);

        foreach (var (index, element) in realized.ToArray())
        {
            if (index < firstIndex || index > lastIndex)
            {
                realized.Remove(index);
                Recycle(element, index);
            }
        }

        var tileSize = new Size(itemWidth, ItemHeight);
        for (var index = firstIndex; index <= lastIndex; index++)
        {
            if (!realized.TryGetValue(index, out var element))
            {
                element = Realize(items[index], index);
                realized[index] = element;
            }

            element.Measure(tileSize);
        }

        focusedElement?.Measure(tileSize);
        return new Size(width, (rowCount * RowStride) - Spacing);
    }

    /// <inheritdoc/>
    protected override Size ArrangeOverride(Size finalSize)
    {
        itemWidth = GetItemWidth(finalSize.Width);
        foreach (var (index, element) in realized)
        {
            element.Arrange(GetItemRect(index));
        }

        focusedElement?.Arrange(GetItemRect(focusedIndex));
        return finalSize;
    }

    /// <inheritdoc/>
    protected override void OnItemsChanged(IReadOnlyList<object?> items, NotifyCollectionChangedEventArgs e)
    {
        // The species list is replaced as a whole when it changes, so every change starts again from new tiles.
        RecycleAllElements();
        InvalidateMeasure();
    }

    /// <inheritdoc/>
    protected override void OnItemsControlChanged(ItemsControl? oldValue)
    {
        base.OnItemsControlChanged(oldValue);
        realized.Clear();
        recyclePool.Clear();
        focusedElement = null;
        focusedIndex = -1;
    }

    /// <inheritdoc/>
    protected override Control? ScrollIntoView(int index)
    {
        if (index < 0 || index >= Items.Count || ItemContainerGenerator is null)
        {
            return null;
        }

        var rect = GetItemRect(index);
        var element = ContainerFromIndex(index);
        if (element is null)
        {
            // Create the tile now, so that the caller can focus it before the next layout pass.
            element = Realize(Items[index], index);
            realized[index] = element;
            element.Measure(rect.Size);
            element.Arrange(rect);
        }

        this.BringIntoView(rect);
        return element;
    }

    /// <inheritdoc/>
    protected override Control? ContainerFromIndex(int index) =>
        realized.TryGetValue(index, out var element)
            ? element
            : index == focusedIndex ? focusedElement : null;

    /// <inheritdoc/>
    protected override int IndexFromContainer(Control container)
    {
        if (container == focusedElement)
        {
            return focusedIndex;
        }

        foreach (var (index, element) in realized)
        {
            if (element == container)
            {
                return index;
            }
        }

        return -1;
    }

    /// <inheritdoc/>
    protected override IEnumerable<Control>? GetRealizedContainers() =>
        focusedElement is null ? realized.Values : [.. realized.Values, focusedElement];

    /// <inheritdoc/>
    protected override IInputElement? GetControl(NavigationDirection direction, IInputElement? from, bool wrap)
    {
        var count = Items.Count;
        if (count == 0)
        {
            return null;
        }

        var fromIndex = FindIndex(from);
        var target = GetTargetIndex(direction, fromIndex, count, columns, RowsPerPage);
        if (target < 0 || target >= count || target == fromIndex)
        {
            return null;
        }

        return ScrollIntoView(target);
    }

    /// <summary>
    /// Gets the number of columns that fit in a width.
    /// </summary>
    /// <param name="width">The available width.</param>
    /// <param name="minItemWidth">The smallest width of a column.</param>
    /// <param name="spacing">The space between columns.</param>
    /// <returns>The number of columns, at least one.</returns>
    internal static int GetColumnCount(double width, double minItemWidth, double spacing) =>
        Math.Max(1, (int)((width + spacing) / (minItemWidth + spacing)));

    /// <summary>
    /// Gets the index of the tile that a navigation key moves to.
    /// </summary>
    /// <param name="direction">The direction of the key.</param>
    /// <param name="fromIndex">The index of the focused tile, or -1 when no tile has focus.</param>
    /// <param name="count">The number of tiles.</param>
    /// <param name="columns">The number of columns.</param>
    /// <param name="rowsPerPage">The number of rows that Page Up and Page Down move.</param>
    /// <returns>The index of the tile to move to, or -1 when the key moves past the first or last row.</returns>
    internal static int GetTargetIndex(NavigationDirection direction, int fromIndex, int count, int columns, int rowsPerPage)
    {
        if (direction == NavigationDirection.First)
        {
            return 0;
        }

        if (direction == NavigationDirection.Last)
        {
            return count - 1;
        }

        if (fromIndex < 0)
        {
            return 0;
        }

        var lastRow = (count - 1) / columns;
        return direction switch
        {
            NavigationDirection.Left or NavigationDirection.Previous => fromIndex - 1,
            NavigationDirection.Right or NavigationDirection.Next => fromIndex + 1 < count ? fromIndex + 1 : -1,
            NavigationDirection.Up => fromIndex - columns,
            // A tile above the gap at the end of a short last row moves down to the last tile.
            NavigationDirection.Down => fromIndex / columns < lastRow ? Math.Min(fromIndex + columns, count - 1) : -1,
            NavigationDirection.PageUp => Math.Max(fromIndex - (rowsPerPage * columns), 0),
            NavigationDirection.PageDown => Math.Min(fromIndex + (rowsPerPage * columns), count - 1),
            _ => -1
        };
    }

    private int FindIndex(IInputElement? from)
    {
        for (var visual = from as Visual; visual is not null && visual != this; visual = visual.GetVisualParent())
        {
            if (visual is Control control && IndexFromContainer(control) is var index and >= 0)
            {
                return index;
            }
        }

        return -1;
    }

    private (int First, int Last) GetRowsInView(int rowCount, double availableHeight)
    {
        if (viewport.Height <= 0)
        {
            var rows = double.IsFinite(availableHeight) && availableHeight > 0
                ? (int)Math.Ceiling(availableHeight / RowStride)
                : InitialRows;
            return (0, Math.Min(rowCount - 1, rows));
        }

        var first = Math.Max(0, (int)(viewport.Top / RowStride) - BufferRows);
        var last = Math.Min(rowCount - 1, (int)(viewport.Bottom / RowStride) + BufferRows);
        return (Math.Min(first, last), last);
    }

    private double GetItemWidth(double width) => Math.Max(0, (width - (Spacing * (columns - 1))) / columns);

    private Rect GetItemRect(int index)
    {
        var row = index / columns;
        var column = index % columns;
        return new Rect(column * (itemWidth + Spacing), row * RowStride, itemWidth, ItemHeight);
    }

    private void OnEffectiveViewportChanged(object? sender, EffectiveViewportChangedEventArgs e)
    {
        viewport = e.EffectiveViewport;
        var rowCount = (Items.Count + columns - 1) / columns;
        if (rowCount > 0 && GetRowsInView(rowCount, double.PositiveInfinity) != (firstRealizedRow, lastRealizedRow))
        {
            InvalidateMeasure();
        }
    }

    private Control Realize(object? item, int index)
    {
        if (index == focusedIndex && focusedElement is { } focused)
        {
            focusedElement = null;
            focusedIndex = -1;
            return focused;
        }

        var generator = ItemContainerGenerator!;
        if (!generator.NeedsContainer(item, index, out var recycleKey))
        {
            var control = (Control)item!;
            control.SetValue(RecycleKeyProperty, ItemIsOwnContainer);
            generator.PrepareItemContainer(control, control, index);
            AddInternalChild(control);
            generator.ItemContainerPrepared(control, control, index);
            return control;
        }

        if (recycleKey is not null && recyclePool.TryGetValue(recycleKey, out var pool) && pool.TryPop(out var recycled))
        {
            recycled.IsVisible = true;
            generator.PrepareItemContainer(recycled, item, index);
            generator.ItemContainerPrepared(recycled, item, index);
            return recycled;
        }

        var container = generator.CreateContainer(item, index, recycleKey);
        container.SetValue(RecycleKeyProperty, recycleKey);
        generator.PrepareItemContainer(container, item, index);
        AddInternalChild(container);
        generator.ItemContainerPrepared(container, item, index);
        return container;
    }

    private void Recycle(Control element, int index)
    {
        // The tile that keeps the list's place for Tab stays, so that focus returns to it after scrolling.
        if (ItemsControl is { } itemsControl && KeyboardNavigation.GetTabOnceActiveElement(itemsControl) == element)
        {
            if (focusedElement is { } previous && previous != element)
            {
                Discard(previous);
            }

            focusedElement = element;
            focusedIndex = index;
            return;
        }

        Discard(element);
    }

    private void Discard(Control element)
    {
        var recycleKey = element.GetValue(RecycleKeyProperty);
        if (recycleKey == ItemIsOwnContainer)
        {
            RemoveInternalChild(element);
            return;
        }

        ItemContainerGenerator!.ClearItemContainer(element);
        if (recycleKey is null)
        {
            RemoveInternalChild(element);
            return;
        }

        element.IsVisible = false;
        if (!recyclePool.TryGetValue(recycleKey, out var pool))
        {
            pool = new Stack<Control>();
            recyclePool[recycleKey] = pool;
        }

        pool.Push(element);
    }

    private void RecycleUnfocusedElement()
    {
        if (focusedElement is { } element
            && (ItemsControl is null || KeyboardNavigation.GetTabOnceActiveElement(ItemsControl) != element))
        {
            focusedElement = null;
            focusedIndex = -1;
            Discard(element);
        }
    }

    private void RecycleRealizedElements()
    {
        foreach (var element in realized.Values)
        {
            Discard(element);
        }

        realized.Clear();
    }

    private void RecycleAllElements()
    {
        RecycleRealizedElements();
        if (focusedElement is { } element)
        {
            focusedElement = null;
            focusedIndex = -1;
            Discard(element);
        }

        firstRealizedRow = lastRealizedRow = -1;
    }
}
