using Xunit;

namespace FullDex.Infrastructure.Tests.Unit;

/// <summary>
/// Tests validated block and bitfield access for save data.
/// </summary>
public sealed class ValidatedSaveReaderTests
{
    /// <summary>
    /// Verifies that blocks are bounded and returned independently of the source.
    /// </summary>
    [Fact]
    public void Reads_a_bounded_copy_of_a_block()
    {
        // Arrange
        var source = new byte[] { 0x10, 0x20, 0x30, 0x40 };
        var reader = new ValidatedSaveReader(source);
        source[1] = 0xFF;

        // Act
        var block = reader.ReadBlock(1, 2);
        block[0] = 0xEE;
        var rereadBlock = reader.ReadBlock(1, 2);

        // Assert
        Assert.Equal([0xEE, 0x30], block);
        Assert.Equal([0x20, 0x30], rereadBlock);
        Assert.Throws<InvalidDataException>(() => reader.ReadBlock(3, 2));
    }

    /// <summary>
    /// Verifies that bitfields are read least-significant bit first.
    /// </summary>
    [Fact]
    public void Reads_a_bitfield_in_least_significant_bit_order()
    {
        // Arrange
        var reader = new ValidatedSaveReader([0b_1000_0101, 0b_0000_0010]);

        // Act
        var bits = reader.ReadBitfield(0, 10);

        // Assert
        Assert.Equal(
            [true, false, true, false, false, false, false, true, false, true],
            bits);
    }

    /// <summary>
    /// Verifies that invalid bitfield ranges are rejected before reading.
    /// </summary>
    [Fact]
    public void Rejects_invalid_bitfield_ranges()
    {
        // Arrange
        var reader = new ValidatedSaveReader([0x01]);

        // Act
        var empty = Record.Exception(() => reader.ReadBitfield(0, 0));
        var truncated = Record.Exception(() => reader.ReadBitfield(0, 9));
        var negativeOffset = Record.Exception(() => reader.ReadBitfield(-1, 1));

        // Assert
        Assert.IsType<InvalidDataException>(empty);
        Assert.IsType<InvalidDataException>(truncated);
        Assert.IsType<InvalidDataException>(negativeOffset);
    }

    /// <summary>
    /// Verifies that empty save data is rejected.
    /// </summary>
    [Fact]
    public void Rejects_empty_save_data()
    {
        // Arrange
        var emptyData = Array.Empty<byte>();

        // Act
        var exception = Record.Exception(() => new ValidatedSaveReader(emptyData));

        // Assert
        Assert.IsType<InvalidDataException>(exception);
    }
}
