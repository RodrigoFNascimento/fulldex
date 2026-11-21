using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using FullDex.Application;

namespace FullDex.Desktop;

/// <summary>
/// Draws a schematic, subway-style region map and highlights the areas where the selected species is found.
/// </summary>
/// <remarks>
/// The map scales to the available width and keeps its aspect ratio. Like the town map of the in-game Pokédex, it has
/// no names: the places where the species is found are drawn in the accent color, and the list below the map names
/// them.
/// </remarks>
internal sealed class RegionMapView : Control
{
    /// <summary>
    /// Identifies the <see cref="Map"/> property.
    /// </summary>
    public static readonly StyledProperty<SpeciesAreaMap?> MapProperty =
        AvaloniaProperty.Register<RegionMapView, SpeciesAreaMap?>(nameof(Map));

    private static readonly IBrush FallbackInk = new SolidColorBrush(Color.Parse("#141414"));
    private static readonly IBrush FallbackAccent = new SolidColorBrush(Color.Parse("#E8B923"));
    private static readonly IBrush LineBrush = new SolidColorBrush(Color.Parse("#5E5E5E"));
    private static readonly IBrush AreaBrush = new SolidColorBrush(Color.Parse("#8A8A8A"));

    static RegionMapView()
    {
        AffectsRender<RegionMapView>(MapProperty);
        AffectsMeasure<RegionMapView>(MapProperty);
    }

    /// <summary>
    /// Gets or sets the map and the areas to highlight.
    /// </summary>
    public SpeciesAreaMap? Map
    {
        get => GetValue(MapProperty);
        set => SetValue(MapProperty, value);
    }

    /// <inheritdoc />
    protected override Size MeasureOverride(Size availableSize)
    {
        if (Map is not { } areaMap)
        {
            return default;
        }

        var width = double.IsInfinity(availableSize.Width) ? areaMap.Map.Width * 0.4 : availableSize.Width;
        return new Size(width, width * areaMap.Map.Height / areaMap.Map.Width);
    }

    /// <inheritdoc />
    public override void Render(DrawingContext context)
    {
        if (Map is not { } areaMap || Bounds.Width <= 0)
        {
            return;
        }

        var map = areaMap.Map;
        var scale = Bounds.Width / map.Width;
        var ink = FindBrush("PokedexInkBrush", FallbackInk);
        var accent = FindBrush("PokedexAccentBrush", FallbackAccent);
        var lineWidth = Math.Max(2, 7 * scale);

        foreach (var line in map.Lines.Where(line => !areaMap.IsHighlighted(line.LocationIds)))
        {
            DrawLine(context, line, scale, LineBrush, lineWidth);
        }

        foreach (var line in map.Lines.Where(line => areaMap.IsHighlighted(line.LocationIds)))
        {
            DrawLine(context, line, scale, accent, lineWidth + 1);
        }

        var townRadius = Math.Max(3.5, 10 * scale);
        var areaRadius = Math.Max(2, 5 * scale);
        foreach (var stop in map.Stops)
        {
            var center = ToScreen(stop.Position, scale);
            var highlighted = areaMap.IsHighlighted(stop.LocationIds);
            if (stop.IsTown)
            {
                context.DrawEllipse(highlighted ? accent : ink, new Pen(Brushes.White, Math.Max(1.5, 4 * scale)), center, townRadius, townRadius);
            }
            else if (highlighted)
            {
                context.DrawEllipse(null, new Pen(accent, 1.5), center, areaRadius + 4, areaRadius + 4);
                context.DrawEllipse(accent, null, center, areaRadius + 1.5, areaRadius + 1.5);
            }
            else
            {
                context.DrawEllipse(AreaBrush, null, center, areaRadius, areaRadius);
            }
        }
    }

    private static Point ToScreen(MapPoint point, double scale) => new(point.X * scale, point.Y * scale);

    private static void DrawLine(DrawingContext context, RegionMapLine line, double scale, IBrush brush, double width)
    {
        var pen = line.IsPassage
            ? new Pen(brush, width, new DashStyle([0.01, 2], 0), PenLineCap.Round, PenLineJoin.Round)
            : new Pen(brush, width, null, PenLineCap.Round, PenLineJoin.Round);
        var geometry = new StreamGeometry();
        using (var stream = geometry.Open())
        {
            stream.BeginFigure(ToScreen(line.Points[0], scale), false);
            foreach (var point in line.Points.Skip(1))
            {
                stream.LineTo(ToScreen(point, scale));
            }

            stream.EndFigure(false);
        }

        context.DrawGeometry(null, pen, geometry);
    }

    private IBrush FindBrush(string key, IBrush fallback) =>
        this.TryFindResource(key, ActualThemeVariant, out var value) && value is IBrush brush ? brush : fallback;
}
