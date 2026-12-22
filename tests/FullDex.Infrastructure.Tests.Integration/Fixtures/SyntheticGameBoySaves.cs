using PKHeX.Core;

namespace FullDex.Infrastructure.Tests.Integration.Fixtures;

/// <summary>
/// Writes synthetic international Red, Blue, Yellow, Gold, Silver, and Crystal saves that PKHeX.Core's save-format
/// detector identifies.
/// </summary>
/// <remarks>
/// The detector checks that the party list and the current box list each end with an end marker after their last
/// Pokémon. A save that PKHeX.Core creates from scratch leaves both lists without the marker, so this helper adds it
/// before PKHeX.Core writes the checksum. A Gold, Silver, or Crystal save that PKHeX.Core creates from scratch has the
/// Japanese length of <c>0x10000</c> bytes, so this helper builds them on an international <c>0x8000</c>-byte buffer.
/// </remarks>
internal static class SyntheticGameBoySaves
{
    private const int PartyListOffset = 0x2F2C;
    private const int CurrentBoxListOffset = 0x30C0;
    private const int GoldSilverPartyListOffset = 0x288A;
    private const int GoldSilverCurrentBoxListOffset = 0x2D6C;
    private const int CrystalPartyListOffset = 0x2865;
    private const int CrystalCurrentBoxListOffset = 0x2D10;
    private const int GameBoyColorSaveLength = 0x8000;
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
    /// Creates an international save of Gold and Silver or of Crystal.
    /// </summary>
    /// <param name="isCrystal">Whether the save is a Crystal save.</param>
    /// <returns>The save, ready for the Pokédex flags the test needs.</returns>
    public static SAV2 CreateGameBoyColor(bool isCrystal) =>
        new(new byte[GameBoyColorSaveLength], LanguageID.English, isCrystal ? GameVersion.C : GameVersion.GS);

    /// <summary>
    /// Gets the bytes of a synthetic Gold, Silver, or Crystal save with well-formed party and box lists.
    /// </summary>
    /// <param name="save">The save created by <see cref="CreateGameBoyColor"/>, with the Pokédex flags the test needs.</param>
    /// <returns>The save bytes, which the detector identifies and whose checksums validate.</returns>
    public static byte[] Write(SAV2 save)
    {
        var isCrystal = save.Version == GameVersion.C;
        var data = save.Data;
        data[(isCrystal ? CrystalPartyListOffset : GoldSilverPartyListOffset) + 1] = ListEnd;
        data[(isCrystal ? CrystalCurrentBoxListOffset : GoldSilverCurrentBoxListOffset) + 1] = ListEnd;
        return save.Write().ToArray();
    }

    /// <summary>
    /// Gets the bytes of a synthetic Red, Blue, or Yellow save with well-formed party and box lists.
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
