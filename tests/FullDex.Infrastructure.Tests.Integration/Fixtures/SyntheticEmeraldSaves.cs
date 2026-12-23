using System.Buffers.Binary;
using PKHeX.Core;

namespace FullDex.Infrastructure.Tests.Integration.Fixtures;

/// <summary>
/// Builds synthetic Emerald saves that the parser reads as real ones.
/// </summary>
/// <remarks>
/// PKHeX.Core can't write a Generation III save that it creates from scratch, so these saves start from an empty buffer
/// and get the section numbers of the first copy and the two values that tell Emerald from the other games.
/// </remarks>
internal static class SyntheticEmeraldSaves
{
    private const int SectionLength = 0x1000;
    private const int SectionCount = 14;
    private const int SectionNumberOffset = 0xFF4;
    private const int SecurityKeyOffset = 0xAC;

    // The trainer data of Ruby and Sapphire ends before this byte.
    private const int LastTrainerDataOffset = 0xF2B;

    /// <summary>
    /// Creates a parser-valid save that tests can change before writing it.
    /// </summary>
    /// <returns>The save.</returns>
    public static SAV3E Create()
    {
        var bytes = new byte[SyntheticSaveFixtures.GbaContainerLength];
        for (var section = 0; section < SectionCount; section++)
        {
            BinaryPrimitives.WriteInt16LittleEndian(
                bytes.AsSpan((section * SectionLength) + SectionNumberOffset),
                (short)section);
        }

        // A key of 0 or 1 would read as Ruby and Sapphire or as FireRed and LeafGreen.
        BinaryPrimitives.WriteUInt32LittleEndian(bytes.AsSpan(SecurityKeyOffset), 0x12345678);
        bytes[LastTrainerDataOffset] = 1;
        return new SAV3E(bytes);
    }
}
