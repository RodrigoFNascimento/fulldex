using System.Buffers.Binary;
using PKHeX.Core;

namespace FullDex.Infrastructure.Tests.Integration.Fixtures;

/// <summary>
/// Writes synthetic Nintendo 3DS saves that PKHeX.Core's save-format detector identifies.
/// </summary>
/// <remarks>
/// A save that PKHeX.Core creates from scratch writes only the checksums of its block table. A save from a console
/// also has the <c>BEEF</c> magic number and the length and identifier of each block, which the detector checks, so
/// this helper adds them. The block table isn't part of any checksummed block, so the checksums stay valid.
/// </remarks>
internal static class Synthetic3dsSaves
{
    private const int BlockTableLength = 0x200;
    private const int MagicOffset = 0x10;
    private const int FirstEntryOffset = 0x14;
    private const int EntryLength = 8;
    private const uint BeefMagic = 0x42454546;

    /// <summary>
    /// Gets the bytes of a synthetic save with a complete block table.
    /// </summary>
    /// <param name="save">The save created by PKHeX.Core, with the game and Pokédex flags the test needs.</param>
    /// <returns>The save bytes, which the detector identifies and whose checksums validate.</returns>
    public static byte[] Write(SAV_BEEF save)
    {
        var bytes = save.Write().ToArray();
        var table = bytes.AsSpan(bytes.Length - BlockTableLength);
        BinaryPrimitives.WriteUInt32LittleEndian(table[MagicOffset..], BeefMagic);
        for (var index = 0; index < save.AllBlocks.Count; index++)
        {
            var entry = table[(FirstEntryOffset + (index * EntryLength))..];
            BinaryPrimitives.WriteUInt32LittleEndian(entry, (uint)save.AllBlocks[index].Length);
            BinaryPrimitives.WriteUInt16LittleEndian(entry[4..], (ushort)save.AllBlocks[index].ID);
        }
        return bytes;
    }
}
