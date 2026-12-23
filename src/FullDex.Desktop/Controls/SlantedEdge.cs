using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Media;

namespace FullDex.Desktop;

/// <summary>
/// Fills a triangle that slants from the full width at the top to nothing at the bottom, such as the end of the title
/// tab, at whatever height the layout gives it.
/// </summary>
/// <remarks>
/// A <see cref="Path"/> with <see cref="Stretch.Fill"/> asks for all the height it's offered, which makes a bar that
/// holds it as tall as the window. This control asks for no height, so the rest of the bar decides it. The fill starts
/// one pixel before the control, over the shape it continues, because an enlarged interface can put the edge between them
/// inside a pixel, where a gap would show.
/// </remarks>
internal sealed class SlantedEdge : Control
{
    /// <summary>
    /// Identifies the <see cref="Fill"/> property.
    /// </summary>
    public static readonly StyledProperty<IBrush?> FillProperty = Shape.FillProperty.AddOwner<SlantedEdge>();

    static SlantedEdge() => AffectsRender<SlantedEdge>(FillProperty);

    /// <summary>
    /// Gets or sets the brush that fills the triangle.
    /// </summary>
    public IBrush? Fill
    {
        get => GetValue(FillProperty);
        set => SetValue(FillProperty, value);
    }

    /// <inheritdoc/>
    public override void Render(DrawingContext context)
    {
        var size = Bounds.Size;
        if (Fill is null || size.Width <= 0 || size.Height <= 0)
        {
            return;
        }

        var geometry = new PolylineGeometry([new Point(-1, 0), new Point(size.Width, 0), new Point(0, size.Height), new Point(-1, size.Height)], isFilled: true);
        context.DrawGeometry(Fill, null, geometry);
    }

    /// <inheritdoc/>
    protected override Size MeasureOverride(Size availableSize) => default;
}
