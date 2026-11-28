using PKHeX.Core;

namespace FullDex.Infrastructure.Tests.Fixtures;

/// <summary>
/// Writes synthetic Red, Blue, and Yellow saves that PKHeX.Core's save-format detector identifies.
/// </summary>
/// <remarks>
/// The detector checks that the party list and the current box list each end with an end marker after their last
/// Pokémon. A save that PKHeX.Core creates from scratch leaves both lists without the marker, so this helper adds it
/// before PKHeX.Core writes the checksum, which covers both lists.
/// </remarks>
internal static class SyntheticGameBoySaves
{
    private const int PartyListOffset = 0x2F2C;
    private const int CurrentBoxListOffset = 0x30C0;
    private const byte ListEnd = 0xFF;

    // The cartridge's own number for Pikachu, which only Yellow gives as the starter.
    private const byte PikachuIndex = 0x54;

    /// <summary>
    /// Creates an international save of Red and Blue or of Yellow.
    /// </summary>
    /// <param name="isYellow">Whether the save is a Yellow save, whose starter is Pikachu.</param>
    /// <returns>The save, ready for the Pokédex flags the test needs.</returns>
    public static SAV1 Create(bool isYellow)
    {
        var save = new SAV1(LanguageID.English, isYellow ? GameVersion.YW : GameVersion.RB);
        if (isYellow)
        {
            save.Starter = PikachuIndex;
        }

        return save;
    }

    /// <summary>
    /// Gets the bytes of a synthetic save with well-formed party and box lists.
    /// </summary>
    /// <param name="save">The save created by <see cref="Create"/>, with the Pokédex flags the test needs.</param>
    /// <returns>The save bytes, which the detector identifies and whose checksum validates.</returns>
    public static byte[] Write(SAV1 save)
    {
        var data = save.Data;
        data[PartyListOffset + 1] = ListEnd;
        data[CurrentBoxListOffset + 1] = ListEnd;
        return save.Write().ToArray();
    }
}
