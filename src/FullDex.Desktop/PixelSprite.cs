using Avalonia;
using Avalonia.Controls;

namespace FullDex.Desktop;

/// <summary>
/// Shows a pixel-art sprite at the largest whole-number scale that fits, up to <see cref="MaxScale"/>, so its pixels stay square.
/// </summary>
/// <remarks>
/// Set <c>RenderOptions.BitmapInterpolationMode</c> to <c>None</c> as well, so the pixels aren't blurred.
/// </remarks>
internal sealed class PixelSprite : Image
{
    /// <summary>
    /// Defines the <see cref="MaxScale"/> property.
    /// </summary>
    public static readonly StyledProperty<int> MaxScaleProperty =
        AvaloniaProperty.Register<PixelSprite, int>(nameof(MaxScale), 1);

    static PixelSprite()
    {
        AffectsMeasure<PixelSprite>(MaxScaleProperty);
    }

    /// <summary>
    /// Gets or sets the largest scale the sprite is drawn at.
    /// </summary>
    public int MaxScale
    {
        get => GetValue(MaxScaleProperty);
        set => SetValue(MaxScaleProperty, value);
    }

    /// <summary>
    /// Chooses the largest whole-number scale at which a sprite fits the available space.
    /// </summary>
    /// <param name="source">The sprite's own size.</param>
    /// <param name="available">The space available for it.</param>
    /// <param name="maxScale">The largest scale allowed.</param>
    /// <returns>A scale between 1 and <paramref name="maxScale"/>; 1 when even that doesn't fit.</returns>
    public static int ChooseScale(Size source, Size available, int maxScale)
    {
        var scale = Math.Max(1, maxScale);
        if (source.Width > 0)
        {
            scale = Math.Min(scale, (int)Math.Floor(available.Width / source.Width));
        }

        if (source.Height > 0)
        {
            scale = Math.Min(scale, (int)Math.Floor(available.Height / source.Height));
        }

        return Math.Max(1, scale);
    }

    /// <inheritdoc />
    protected override Size MeasureOverride(Size availableSize) => ScaledSize(availableSize);

    /// <inheritdoc />
    protected override Size ArrangeOverride(Size finalSize) => ScaledSize(finalSize);

    private Size ScaledSize(Size available)
    {
        if (Source is not { } source)
        {
            return default;
        }

        var size = source.Size;
        var scale = ChooseScale(size, available, MaxScale);
        return new Size(size.Width * scale, size.Height * scale);
    }
}
