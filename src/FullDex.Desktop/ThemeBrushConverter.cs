using System.Globalization;
using Avalonia;
using Avalonia.Data.Converters;
using Avalonia.Media;

namespace FullDex.Desktop;

/// <summary>
/// Converts a theme resource key to the brush it names, so view models can choose colors without referencing them.
/// </summary>
/// <remarks>
/// The brush is looked up once, so a binding doesn't follow a theme change. Use it only for colors that are the same in
/// both themes, such as the type badges.
/// </remarks>
internal sealed class ThemeBrushConverter : IValueConverter
{
    /// <summary>
    /// Gets the shared converter instance.
    /// </summary>
    public static ThemeBrushConverter Instance { get; } = new();

    /// <inheritdoc />
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var application = Avalonia.Application.Current;
        return value is string key
            && application is not null
            && application.TryGetResource(key, application.ActualThemeVariant, out var resource)
            && resource is IBrush brush
                ? brush
                : AvaloniaProperty.UnsetValue;
    }

    /// <inheritdoc />
    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
