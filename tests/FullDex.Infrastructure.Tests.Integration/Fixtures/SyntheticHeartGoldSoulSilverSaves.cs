using System.Buffers.Binary;
using PKHeX.Core;

namespace FullDex.Infrastructure.Tests.Integration.Fixtures;

/// <summary>
/// Builds synthetic HeartGold and SoulSilver saves that the parser reads as real ones.
/// </summary>
/// <remarks>
/// PKHeX.Core can't write a Generation IV save that it creates from scratch, so these saves start from a full-size
/// buffer of erased memory and get the footers that identify the trainer data and PC box blocks of both copies.
/// </remarks>
internal static class SyntheticHeartGoldSoulSilverSaves
{
    private const int SaveLength = 0x80000;
    private const int CopyLength = 0x40000;
    private const int StorageOffset = 0xF700;
    private const int StorageLength = 0x12310;

    /// <summary>
    /// Creates the bytes of a parser-valid save.
    /// </summary>
    /// <param name="version">The game to record in the save's trainer data.</param>
    /// <returns>The save file's bytes.</returns>
    public static byte[] Create(GameVersion version)
    {
        var bytes = new byte[SaveLength];
        Array.Fill(bytes, byte.MaxValue);
        foreach (var copy in new[] { 0, CopyLength })
        {
            WriteBlock(bytes.AsSpan(copy, SAV4HGSS.GeneralSize));
            WriteBlock(bytes.AsSpan(copy + StorageOffset, StorageLength));
        }

        var save = new SAV4HGSS(bytes) { Version = version };
        return save.Write().ToArray();
    }

    // The footer ends with the block's size, a build date that is the same in every save but Korean ones, and the checksum,
    // which PKHeX.Core writes.
    private static void WriteBlock(Span<byte> block)
    {
        block.Clear();
        BinaryPrimitives.WriteInt32LittleEndian(block[^0xC..], block.Length);
        BinaryPrimitives.WriteUInt32LittleEndian(block[^8..], SAV4.MAGIC_JAPAN_INTL);
    }
}
