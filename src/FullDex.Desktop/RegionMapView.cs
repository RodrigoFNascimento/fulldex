using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using FullDex.Application;

namespace FullDex.Desktop;

/// <summary>
/// Draws a schematic, subway-style region map and marks its places, such as the areas where the selected species is
/// found or the places with missing species.
/// </summary>
/// <remarks>
/// The map scales to the available width and keeps its aspect ratio, and it shrinks and centers itself when a
/// maximum height leaves less room. Like the town map of the in-game Pokédex, it has no names: marked places are
/// drawn in the accent color, and a list names them. Clicking a line or stop raises <see cref="PlaceClickedEvent"/>.
/// </remarks>
internal sealed class RegionMapView : Control
{
    /// <summary>
    /// Identifies the <see cref="Map"/> property.
    /// </summary>
    public static readonly StyledProperty<RegionMapOverlay?> MapProperty =
        AvaloniaProperty.Register<RegionMapView, RegionMapOverlay?>(nameof(Map));

    /// <summary>
    /// Identifies the event raised when a line or stop of the map is clicked.
    /// </summary>
    public static readonly RoutedEvent<RegionMapPlaceClickedEventArgs> PlaceClickedEvent =
        RoutedEvent.Register<RegionMapView, RegionMapPlaceClickedEventArgs>(nameof(PlaceClicked), RoutingStrategies.Bubble);

    private const double HitSlop = 4;

    private static readonly IBrush FallbackInk = new SolidColorBrush(Color.Parse("#141414"));
    private static readonly IBrush FallbackAccent = new SolidColorBrush(Color.Parse("#E8B923"));
    private static readonly IBrush FallbackFew = new SolidColorBrush(Color.Parse("#A07A10"));
    private static readonly IBrush FallbackMany = new SolidColorBrush(Color.Parse("#FFF1B0"));
    private static readonly IBrush FallbackSelected = new SolidColorBrush(Color.Parse("#E2504A"));
    private static readonly IBrush LineBrush = new SolidColorBrush(Color.Parse("#5E5E5E"));
    private static readonly IBrush AreaBrush = new SolidColorBrush(Color.Parse("#8A8A8A"));

    static RegionMapView()
    {
        AffectsRender<RegionMapView>(MapProperty);
        AffectsMeasure<RegionMapView>(MapProperty);
    }

    /// <summary>
    /// Occurs when a line or stop of the map is clicked.
    /// </summary>
    public event EventHandler<RegionMapPlaceClickedEventArgs>? PlaceClicked
    {
        add => AddHandler(PlaceClickedEvent, value);
        remove => RemoveHandler(PlaceClickedEvent, value);
    }

    /// <summary>
    /// Gets or sets the map and how its places are marked.
    /// </summary>
    public RegionMapOverlay? Map
    {
        get => GetValue(MapProperty);
        set => SetValue(MapProperty, value);
    }

    /// <inheritdoc />
    protected override Size MeasureOverride(Size availableSize)
    {
        if (Map is not { } overlay)
        {
            return default;
        }

        var width = double.IsInfinity(availableSize.Width) ? overlay.Map.Width * 0.4 : availableSize.Width;
        var height = width * overlay.Map.Height / overlay.Map.Width;
        return new Size(width, double.IsInfinity(availableSize.Height) ? height : Math.Min(height, availableSize.Height));
    }

    /// <inheritdoc />
    public override void Render(DrawingContext context)
    {
        if (Map is not { } overlay || Bounds.Width <= 0 || Bounds.Height <= 0)
        {
            return;
        }

        var map = overlay.Map;
        var layout = GetLayout(map);
        var ink = FindBrush("PokedexInkBrush", FallbackInk);
        var selectedBrush = FindBrush("PokedexBallRedBrush", FallbackSelected);
        var lineWidth = Math.Max(2, 7 * layout.Scale);

        // Marked lines are drawn after the others, the strongest last, so that a crossing shows the stronger mark.
        foreach (var line in map.Lines.OrderBy(line => overlay.GetMark(line.LocationIds)))
        {
            var mark = overlay.GetMark(line.LocationIds);
            if (overlay.IsSelected(line.LocationIds))
            {
                DrawLine(context, line, layout, selectedBrush, lineWidth + 6);
            }

            DrawLine(context, line, layout, GetMarkBrush(mark, LineBrush), mark == RegionMapMark.None ? lineWidth : lineWidth + 1);
        }

        var townRadius = Math.Max(3.5, 10 * layout.Scale);
        var areaRadius = Math.Max(2, 5 * layout.Scale);
        foreach (var stop in map.Stops)
        {
            var center = layout.ToScreen(stop.Position);
            var mark = overlay.GetMark(stop.LocationIds);
            if (overlay.IsSelected(stop.LocationIds))
            {
                var radius = (stop.IsTown ? townRadius : areaRadius) + 6;
                context.DrawEllipse(null, new Pen(selectedBrush, 3), center, radius, radius);
            }

            if (stop.IsTown)
            {
                context.DrawEllipse(GetMarkBrush(mark, ink), new Pen(Brushes.White, Math.Max(1.5, 4 * layout.Scale)), center, townRadius, townRadius);
            }
            else if (mark != RegionMapMark.None)
            {
                var brush = GetMarkBrush(mark, AreaBrush);
                context.DrawEllipse(null, new Pen(brush, 1.5), center, areaRadius + 4, areaRadius + 4);
                context.DrawEllipse(brush, null, center, areaRadius + 1.5, areaRadius + 1.5);
            }
            else
            {
                context.DrawEllipse(AreaBrush, null, center, areaRadius, areaRadius);
            }
        }
    }

    /// <summary>
    /// Finds the line or stop at a point of the control, preferring stops, which are drawn over the lines.
    /// </summary>
    /// <param name="point">The point, in the control's coordinates.</param>
    /// <returns>The location numbers of the line or stop, or <see langword="null"/> when the point is on neither.</returns>
    internal IReadOnlyList<int>? FindLocationsAt(Point point)
    {
        if (Map is not { } overlay || Bounds.Width <= 0 || Bounds.Height <= 0)
        {
            return null;
        }

        var map = overlay.Map;
        var layout = GetLayout(map);
        var stopReach = Math.Max(3.5, 10 * layout.Scale) + HitSlop;
        var stop = map.Stops
            .Where(stop => stop.LocationIds.Count > 0)
            .Select(stop => (Stop: stop, Distance: Distance(point, layout.ToScreen(stop.Position))))
            .Where(item => item.Distance <= stopReach)
            .OrderBy(item => item.Distance)
            .Select(item => item.Stop)
            .FirstOrDefault();
        if (stop is not null)
        {
            return stop.LocationIds;
        }

        var lineReach = (Math.Max(2, 7 * layout.Scale) / 2) + HitSlop;
        return map.Lines
            .Where(line => line.LocationIds.Count > 0)
            .Select(line => (Line: line, Distance: DistanceToLine(point, line, layout)))
            .Where(item => item.Distance <= lineReach)
            .OrderBy(item => item.Distance)
            .Select(item => item.Line.LocationIds)
            .FirstOrDefault();
    }

    /// <inheritdoc />
    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        if (e.GetCurrentPoint(this).Properties.IsLeftButtonPressed
            && FindLocationsAt(e.GetPosition(this)) is { } locationIds)
        {
            RaiseEvent(new RegionMapPlaceClickedEventArgs(PlaceClickedEvent, locationIds));
        }
    }

    private IBrush GetMarkBrush(RegionMapMark mark, IBrush unmarked) => mark switch
    {
        RegionMapMark.Few => FindBrush("PokedexMapFewBrush", FallbackFew),
        RegionMapMark.Some => FindBrush("PokedexAccentBrush", FallbackAccent),
        RegionMapMark.Many => FindBrush("PokedexMapManyBrush", FallbackMany),
        _ => unmarked
    };

    private MapLayout GetLayout(RegionMap map)
    {
        var scale = Math.Min(Bounds.Width / map.Width, Bounds.Height / map.Height);
        return new MapLayout(scale, (Bounds.Width - (map.Width * scale)) / 2, (Bounds.Height - (map.Height * scale)) / 2);
    }

    private static double Distance(Point a, Point b) => Math.Sqrt(((a.X - b.X) * (a.X - b.X)) + ((a.Y - b.Y) * (a.Y - b.Y)));

    private static double DistanceToLine(Point point, RegionMapLine line, MapLayout layout)
    {
        var nearest = double.PositiveInfinity;
        for (var index = 1; index < line.Points.Count; index++)
        {
            var start = layout.ToScreen(line.Points[index - 1]);
            var end = layout.ToScreen(line.Points[index]);
            var dx = end.X - start.X;
            var dy = end.Y - start.Y;
            var lengthSquared = (dx * dx) + (dy * dy);
            var t = lengthSquared == 0 ? 0 : Math.Clamp((((point.X - start.X) * dx) + ((point.Y - start.Y) * dy)) / lengthSquared, 0, 1);
            nearest = Math.Min(nearest, Distance(point, new Point(start.X + (t * dx), start.Y + (t * dy))));
        }

        return nearest;
    }

    private static void DrawLine(DrawingContext context, RegionMapLine line, MapLayout layout, IBrush brush, double width)
    {
        var pen = line.IsPassage
            ? new Pen(brush, width, new DashStyle([0.01, 2], 0), PenLineCap.Round, PenLineJoin.Round)
            : new Pen(brush, width, null, PenLineCap.Round, PenLineJoin.Round);
        var geometry = new StreamGeometry();
        using (var stream = geometry.Open())
        {
            stream.BeginFigure(layout.ToScreen(line.Points[0]), false);
            foreach (var point in line.Points.Skip(1))
            {
                stream.LineTo(layout.ToScreen(point));
            }

            stream.EndFigure(false);
        }

        context.DrawGeometry(null, pen, geometry);
    }

    private IBrush FindBrush(string key, IBrush fallback) =>
        this.TryFindResource(key, ActualThemeVariant, out var value) && value is IBrush brush ? brush : fallback;

    private readonly record struct MapLayout(double Scale, double OffsetX, double OffsetY)
    {
        public Point ToScreen(MapPoint point) => new(OffsetX + (point.X * Scale), OffsetY + (point.Y * Scale));
    }
}

/// <summary>
/// Provides the location numbers of the line or stop that was clicked on a region map.
/// </summary>
internal sealed class RegionMapPlaceClickedEventArgs : RoutedEventArgs
{
    /// <summary>
    /// Initializes a new instance of the <see cref="RegionMapPlaceClickedEventArgs"/> class.
    /// </summary>
    /// <param name="routedEvent">The event being raised.</param>
    /// <param name="locationIds">The location numbers of the line or stop.</param>
    public RegionMapPlaceClickedEventArgs(RoutedEvent routedEvent, IReadOnlyList<int> locationIds)
        : base(routedEvent)
    {
        LocationIds = locationIds;
    }

    /// <summary>
    /// Gets the location numbers of the line or stop that was clicked.
    /// </summary>
    public IReadOnlyList<int> LocationIds { get; }
}
