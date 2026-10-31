namespace FullDex.Infrastructure;

/// <summary>
/// Provides bounds-checked access to an immutable save-file byte sequence.
/// </summary>
internal sealed class ValidatedSaveReader
{
    private readonly byte[] bytes;

    /// <summary>
    /// Initializes a reader with a private copy of the save bytes.
    /// </summary>
    /// <param name="bytes">The save bytes to read.</param>
    public ValidatedSaveReader(ReadOnlySpan<byte> bytes)
    {
        if (bytes.IsEmpty)
        {
            throw new InvalidDataException("The save data cannot be empty.");
        }

        this.bytes = bytes.ToArray();
    }

    /// <summary>
    /// Reads a contiguous block after validating that it is wholly within the save data.
    /// </summary>
    /// <param name="offset">The zero-based byte offset of the block.</param>
    /// <param name="length">The number of bytes in the block.</param>
    /// <returns>A copy of the requested block.</returns>
    /// <exception cref="InvalidDataException">Thrown when the requested range is invalid.</exception>
    public byte[] ReadBlock(int offset, int length)
    {
        ValidateRange(offset, length);
        return bytes.AsSpan(offset, length).ToArray();
    }

    /// <summary>
    /// Reads a bitfield using least-significant-bit-first ordering within each byte.
    /// </summary>
    /// <param name="offset">The zero-based byte offset of the bitfield.</param>
    /// <param name="bitCount">The number of bits to read.</param>
    /// <returns>An immutable snapshot containing one entry per requested bit.</returns>
    /// <exception cref="InvalidDataException">Thrown when the requested bit range is invalid.</exception>
    public IReadOnlyList<bool> ReadBitfield(int offset, int bitCount)
    {
        if (bitCount <= 0)
        {
            throw new InvalidDataException("The bitfield length must be positive.");
        }

        var byteLength = (bitCount + 7) / 8;
        ValidateRange(offset, byteLength);

        var result = new bool[bitCount];
        for (var bit = 0; bit < bitCount; bit++)
        {
            result[bit] = (bytes[offset + bit / 8] & (1 << (bit % 8))) != 0;
        }

        return result;
    }

    private void ValidateRange(int offset, int length)
    {
        if (offset < 0 || length <= 0 || offset > bytes.Length - length)
        {
            throw new InvalidDataException(
                $"The requested save range (offset {offset}, length {length}) is outside the validated data.");
        }
    }
}
