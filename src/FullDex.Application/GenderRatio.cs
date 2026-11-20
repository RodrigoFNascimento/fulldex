namespace FullDex.Application;

/// <summary>
/// Describes how likely a species is to be female or male, or that it has no gender.
/// </summary>
/// <param name="FemaleFraction">
/// The share of females from 0 to 1, or <see langword="null"/> when the species is genderless.
/// </param>
public sealed record GenderRatio(decimal? FemaleFraction)
{
    private const byte MaleOnlyValue = 0;
    private const byte FemaleOnlyValue = 254;
    private const byte GenderlessValue = 255;

    /// <summary>
    /// Gets the ratio of a genderless species.
    /// </summary>
    public static GenderRatio Genderless { get; } = new((decimal?)null);

    /// <summary>
    /// Creates the ratio from the gender value the games store for a species.
    /// </summary>
    /// <param name="value">
    /// The stored value: 0 for male only, 254 for female only, 255 for genderless, and otherwise a female threshold
    /// out of 256, such as 31 for one female in eight.
    /// </param>
    /// <returns>The gender ratio.</returns>
    public static GenderRatio FromGameValue(byte value) => value switch
    {
        GenderlessValue => Genderless,
        FemaleOnlyValue => new(1m),
        MaleOnlyValue => new(0m),
        _ => new((value + 1) / 256m)
    };
}
