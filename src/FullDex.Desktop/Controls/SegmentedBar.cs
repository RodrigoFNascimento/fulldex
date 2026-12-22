using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace FullDex.Desktop;

/// <summary>
/// Draws a value as a row of square-ended segments, like a game's HP bar.
/// </summary>
internal sealed class SegmentedBar : Control
{
    /// <summary>
    /// Defines the <see cref="Value"/> property.
    /// </summary>
    public static readonly StyledProperty<double> ValueProperty =
        AvaloniaProperty.Register<SegmentedBar, double>(nameof(Value));

    /// <summary>
    /// Defines the <see cref="Maximum"/> property.
    /// </summary>
    public static readonly StyledProperty<double> MaximumProperty =
        AvaloniaProperty.Register<SegmentedBar, double>(nameof(Maximum), 100);

    /// <summary>
    /// Defines the <see cref="SegmentCount"/> property.
    /// </summary>
    public static readonly StyledProperty<int> SegmentCountProperty =
        AvaloniaProperty.Register<SegmentedBar, int>(nameof(SegmentCount), 32);

    /// <summary>
    /// Defines the <see cref="SegmentGap"/> property.
    /// </summary>
    public static readonly StyledProperty<double> SegmentGapProperty =
        AvaloniaProperty.Register<SegmentedBar, double>(nameof(SegmentGap), 2);

    /// <summary>
    /// Defines the <see cref="MaxSegmentWidth"/> property.
    /// </summary>
    public static readonly StyledProperty<double> MaxSegmentWidthProperty =
        AvaloniaProperty.Register<SegmentedBar, double>(nameof(MaxSegmentWidth), 6);

    /// <summary>
    /// Defines the <see cref="Fill"/> property.
    /// </summary>
    public static readonly StyledProperty<IBrush?> FillProperty =
        AvaloniaProperty.Register<SegmentedBar, IBrush?>(nameof(Fill));

    /// <summary>
    /// Defines the <see cref="SecondaryValue"/> property.
    /// </summary>
    public static readonly StyledProperty<double> SecondaryValueProperty =
        AvaloniaProperty.Register<SegmentedBar, double>(nameof(SecondaryValue));

    /// <summary>
    /// Defines the <see cref="SecondaryFill"/> property.
    /// </summary>
    public static readonly StyledProperty<IBrush?> SecondaryFillProperty =
        AvaloniaProperty.Register<SegmentedBar, IBrush?>(nameof(SecondaryFill));

    /// <summary>
    /// Defines the <see cref="Track"/> property.
    /// </summary>
    public static readonly StyledProperty<IBrush?> TrackProperty =
        AvaloniaProperty.Register<SegmentedBar, IBrush?>(nameof(Track));

    static SegmentedBar()
    {
        AffectsRender<SegmentedBar>(
            ValueProperty,
            MaximumProperty,
            SegmentCountProperty,
            SegmentGapProperty,
            MaxSegmentWidthProperty,
            FillProperty,
            SecondaryValueProperty,
            SecondaryFillProperty,
            TrackProperty);
    }

    /// <summary>
    /// Gets or sets the value shown by the filled segments.
    /// </summary>
    public double Value
    {
        get => GetValue(ValueProperty);
        set => SetValue(ValueProperty, value);
    }

    /// <summary>
    /// Gets or sets the value that fills every segment.
    /// </summary>
    public double Maximum
    {
        get => GetValue(MaximumProperty);
        set => SetValue(MaximumProperty, value);
    }

    /// <summary>
    /// Gets or sets the number of segments.
    /// </summary>
    public int SegmentCount
    {
        get => GetValue(SegmentCountProperty);
        set => SetValue(SegmentCountProperty, value);
    }

    /// <summary>
    /// Gets or sets the space between segments.
    /// </summary>
    public double SegmentGap
    {
        get => GetValue(SegmentGapProperty);
        set => SetValue(SegmentGapProperty, value);
    }

    /// <summary>
    /// Gets or sets the widest a segment is drawn; narrower bars use narrower whole-pixel segments.
    /// </summary>
    public double MaxSegmentWidth
    {
        get => GetValue(MaxSegmentWidthProperty);
        set => SetValue(MaxSegmentWidthProperty, value);
    }

    /// <summary>
    /// Gets or sets the brush of the filled segments.
    /// </summary>
    public IBrush? Fill
    {
        get => GetValue(FillProperty);
        set => SetValue(FillProperty, value);
    }

    /// <summary>
    /// Gets or sets a second value, drawn in <see cref="SecondaryFill"/> after the segments of <see cref="Value"/>,
    /// such as the seen species after the caught ones.
    /// </summary>
    public double SecondaryValue
    {
        get => GetValue(SecondaryValueProperty);
        set => SetValue(SecondaryValueProperty, value);
    }

    /// <summary>
    /// Gets or sets the brush of the segments of <see cref="SecondaryValue"/>.
    /// </summary>
    public IBrush? SecondaryFill
    {
        get => GetValue(SecondaryFillProperty);
        set => SetValue(SecondaryFillProperty, value);
    }

    /// <summary>
    /// Gets or sets the brush of the empty segments.
    /// </summary>
    public IBrush? Track
    {
        get => GetValue(TrackProperty);
        set => SetValue(TrackProperty, value);
    }

    /// <summary>
    /// Returns how many segments a value fills: at least one for any value above zero, so a small value still shows.
    /// </summary>
    /// <param name="value">The value shown.</param>
    /// <param name="maximum">The value that fills every segment.</param>
    /// <param name="count">The number of segments.</param>
    /// <returns>The number of filled segments, between 0 and <paramref name="count"/>.</returns>
    public static int FilledSegments(double value, double maximum, int count)
    {
        if (count <= 0 || maximum <= 0 || value <= 0)
        {
            return 0;
        }

        var filled = (int)Math.Round(value / maximum * count, MidpointRounding.AwayFromZero);
        return Math.Clamp(filled, 1, count);
    }

    /// <inheritdoc />
    public override void Render(DrawingContext context)
    {
        var count = SegmentCount;
        if (count <= 0)
        {
            return;
        }

        var gap = SegmentGap;
        var width = Math.Floor((Bounds.Width - (gap * (count - 1))) / count);
        width = Math.Clamp(width, 1, Math.Max(1, MaxSegmentWidth));
        var filled = FilledSegments(Value, Maximum, count);
        var secondary = Math.Max(filled, FilledSegments(Value + SecondaryValue, Maximum, count));
        for (var index = 0; index < count; index++)
        {
            var segmentBrush = index < filled ? Fill : index < secondary ? SecondaryFill : Track;
            if (segmentBrush is { } brush)
            {
                context.FillRectangle(brush, new Rect(index * (width + gap), 0, width, Bounds.Height));
            }
        }
    }

    /// <inheritdoc />
    protected override Size MeasureOverride(Size availableSize) => default;
}
