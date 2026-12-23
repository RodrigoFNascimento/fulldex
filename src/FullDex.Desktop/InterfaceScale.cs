using Avalonia;
using FullDex.Application;

namespace FullDex.Desktop;

/// <summary>
/// Chooses how much the window enlarges its content for the chosen interface size.
/// </summary>
internal static class InterfaceScale
{
    /// <summary>
    /// The least width the layout supports, which is also the window's least width.
    /// </summary>
    public const double MinWidth = 760;

    /// <summary>
    /// The least height the layout supports, which is also the window's least height.
    /// </summary>
    public const double MinHeight = 520;

    /// <summary>
    /// Gets the number that an interface size multiplies every length by.
    /// </summary>
    /// <param name="size">The interface size.</param>
    /// <returns>The scale, 1 for the normal size.</returns>
    public static double GetFactor(InterfaceSize size) => size switch
    {
        InterfaceSize.Large => 1.25,
        InterfaceSize.ExtraLarge => 1.5,
        _ => 1
    };

    /// <summary>
    /// Finds the largest interface size, up to the chosen one, that leaves the layout the room it needs.
    /// </summary>
    /// <param name="chosen">The size the player chose.</param>
    /// <param name="window">The size of the window's content.</param>
    /// <returns>The size to show, <see cref="InterfaceSize.Normal"/> when no larger one fits.</returns>
    public static InterfaceSize Fit(InterfaceSize chosen, Size window)
    {
        var size = chosen;
        while (size > InterfaceSize.Normal
            && (window.Width < MinWidth * GetFactor(size) || window.Height < MinHeight * GetFactor(size)))
        {
            size--;
        }

        return size;
    }
}
