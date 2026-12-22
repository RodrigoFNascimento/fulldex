namespace FullDex.Infrastructure.Tests.Integration.Fixtures;

/// <summary>
/// Describes a deterministic synthetic save container used by infrastructure tests.
/// </summary>
internal sealed class SyntheticSaveFixture
{
    /// <summary>
    /// Initializes a synthetic save fixture.
    /// </summary>
    /// <param name="name">The fixture name.</param>
    /// <param name="expectedLength">The length required by the format contract.</param>
    /// <param name="bytes">The generated fixture bytes.</param>
    public SyntheticSaveFixture(string name, int expectedLength, byte[] bytes)
    {
        Name = name;
        ExpectedLength = expectedLength;
        Bytes = bytes;
    }

    /// <summary>
    /// Gets the fixture name.
    /// </summary>
    public string Name { get; }

    /// <summary>
    /// Gets the length required by the format contract.
    /// </summary>
    public int ExpectedLength { get; }

    /// <summary>
    /// Gets the generated fixture bytes.
    /// </summary>
    public byte[] Bytes { get; }
}

/// <summary>
/// Provides synthetic save containers for format-boundary tests.
/// </summary>
internal static class SyntheticSaveFixtures
{
    /// <summary>
    /// Gets the Generation III container length defined by the GBA support contract.
    /// </summary>
    public const int GbaContainerLength = 0x20000;

    /// <summary>
    /// Gets the Nintendo DS container length defined by the DS support contract.
    /// </summary>
    public const int NintendoDsContainerLength = 0x80000;

    /// <summary>
    /// Gets the X and Y save length defined by the Nintendo 3DS support contract.
    /// </summary>
    public const int XYContainerLength = 0x65600;

    /// <summary>
    /// Gets the Omega Ruby and Alpha Sapphire save length defined by the Nintendo 3DS support contract.
    /// </summary>
    public const int OmegaRubyAlphaSapphireContainerLength = 0x76000;

    /// <summary>
    /// Gets the Sun and Moon save length defined by the Nintendo 3DS support contract.
    /// </summary>
    public const int SunMoonContainerLength = 0x6BE00;

    /// <summary>
    /// Gets the Ultra Sun and Ultra Moon save length defined by the Nintendo 3DS support contract.
    /// </summary>
    public const int UltraSunUltraMoonContainerLength = 0x6CC00;

    /// <summary>
    /// Gets one synthetic shape fixture for each documented supported family.
    /// </summary>
    public static IReadOnlyList<SyntheticSaveFixture> SupportedFamilies { get; } =
    [
        CreateFixture("gba-ruby-sapphire-shape", GbaContainerLength, 0x31),
        CreateFixture("gba-emerald-shape", GbaContainerLength, 0x32),
        CreateFixture("gba-fire-red-leaf-green-shape", GbaContainerLength, 0x33),
        CreateFixture("nds-diamond-pearl-shape", NintendoDsContainerLength, 0x41),
        CreateFixture("nds-platinum-shape", NintendoDsContainerLength, 0x42),
        CreateFixture("nds-heart-gold-soul-silver-shape", NintendoDsContainerLength, 0x43),
        CreateFixture("nds-black-white-shape", NintendoDsContainerLength, 0x51),
        CreateFixture("nds-black-2-white-2-shape", NintendoDsContainerLength, 0x52),
        CreateFixture("3ds-x-y-shape", XYContainerLength, 0x61),
        CreateFixture("3ds-omega-ruby-alpha-sapphire-shape", OmegaRubyAlphaSapphireContainerLength, 0x62),
        CreateFixture("3ds-sun-moon-shape", SunMoonContainerLength, 0x71),
        CreateFixture("3ds-ultra-sun-ultra-moon-shape", UltraSunUltraMoonContainerLength, 0x72)
    ];

    /// <summary>
    /// Gets synthetic inputs that violate the documented container-size rules.
    /// </summary>
    public static IReadOnlyList<SyntheticSaveFixture> InvalidContainerSizes { get; } =
    [
        CreateFixture("gba-truncated", GbaContainerLength - 1, GbaContainerLength, 0x61),
        CreateFixture("gba-oversized", GbaContainerLength + 1, GbaContainerLength, 0x62),
        CreateFixture("nds-truncated", NintendoDsContainerLength - 1, NintendoDsContainerLength, 0x71),
        CreateFixture("nds-oversized", NintendoDsContainerLength + 1, NintendoDsContainerLength, 0x72),
        CreateFixture("3ds-x-y-truncated", XYContainerLength - 1, XYContainerLength, 0x81),
        CreateFixture("3ds-x-y-oversized", XYContainerLength + 1, XYContainerLength, 0x82),
        CreateFixture("3ds-omega-ruby-alpha-sapphire-truncated", OmegaRubyAlphaSapphireContainerLength - 1, OmegaRubyAlphaSapphireContainerLength, 0x83),
        CreateFixture("3ds-omega-ruby-alpha-sapphire-oversized", OmegaRubyAlphaSapphireContainerLength + 1, OmegaRubyAlphaSapphireContainerLength, 0x84),
        CreateFixture("3ds-sun-moon-truncated", SunMoonContainerLength - 1, SunMoonContainerLength, 0x85),
        CreateFixture("3ds-sun-moon-oversized", SunMoonContainerLength + 1, SunMoonContainerLength, 0x86),
        CreateFixture("3ds-ultra-sun-ultra-moon-truncated", UltraSunUltraMoonContainerLength - 1, UltraSunUltraMoonContainerLength, 0x87),
        CreateFixture("3ds-ultra-sun-ultra-moon-oversized", UltraSunUltraMoonContainerLength + 1, UltraSunUltraMoonContainerLength, 0x88)
    ];

    private static SyntheticSaveFixture CreateFixture(string name, int length, byte marker) =>
        CreateFixture(name, length, length, marker);

    private static SyntheticSaveFixture CreateFixture(
        string name,
        int length,
        int expectedLength,
        byte marker)
    {
        var bytes = new byte[length];
        bytes[0] = marker;
        return new SyntheticSaveFixture(name, expectedLength, bytes);
    }
}
