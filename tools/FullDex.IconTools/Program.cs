using System.Buffers.Binary;
using System.IO.Compression;
using System.Text;

namespace FullDex.IconTools;

/// <summary>
/// Draws the FullDex app icon from its geometry and writes its SVG, PNG, and ICO files.
/// </summary>
/// <remarks>
/// The icon is FullDex's own design, described in the App icon section of <c>docs/ui-design.md</c>. The tool draws it
/// on a 64-unit grid: the 16, 24, and 32 pixel sizes sample one point per pixel, so their edges stay sharp, and the
/// larger sizes average 8 × 8 samples per pixel, so their diagonal and corners are smooth.
/// </remarks>
internal static class Program
{
    private const string Usage = """
        Usage: dotnet run --project tools/FullDex.IconTools -- <output folder>

        Writes FullDex.svg, FullDex.ico, and FullDex-<size>.png for each size to the folder.
        """;

    // Sizes drawn as pixel art, one sample per pixel.
    private static readonly int[] PixelSizes = [16, 24, 32];

    // Sizes drawn from the vector shapes with smoothed edges.
    private static readonly int[] SmoothSizes = [48, 64, 128, 256, 512, 1024];

    // Sizes stored in the Windows icon file.
    private static readonly int[] IcoSizes = [16, 24, 32, 48, 64, 256];

    private const int Samples = 8;

    private static int Main(string[] args)
    {
        if (args.Length != 1)
        {
            Console.Error.WriteLine(Usage);
            return 1;
        }

        var folder = args[0];
        Directory.CreateDirectory(folder);
        File.WriteAllText(Path.Combine(folder, "FullDex.svg"), IconShape.Svg, new UTF8Encoding(false));

        var images = new Dictionary<int, Rgba[]>();
        foreach (var size in PixelSizes)
        {
            images[size] = DrawPixels(size);
        }

        foreach (var size in SmoothSizes)
        {
            images[size] = DrawSmooth(size);
        }

        foreach (var (size, pixels) in images)
        {
            File.WriteAllBytes(Path.Combine(folder, $"FullDex-{size}.png"), Png.Encode(size, pixels));
        }

        File.WriteAllBytes(
            Path.Combine(folder, "FullDex.ico"),
            Ico.Encode(IcoSizes.Select(size => (size, images[size])).ToList()));
        Console.WriteLine($"Wrote the icon to {Path.GetFullPath(folder)}.");
        return 0;
    }

    /// <summary>
    /// Draws a small size by sampling the center of each pixel.
    /// </summary>
    /// <param name="size">The width and height in pixels: 16, 24, or 32.</param>
    /// <returns>The pixels, row by row from the top.</returns>
    private static Rgba[] DrawPixels(int size)
    {
        var pixels = new Rgba[size * size];
        for (var y = 0; y < size; y++)
        {
            for (var x = 0; x < size; x++)
            {
                pixels[(y * size) + x] = IconShape.ColorAt(PixelToUnit(size, x), PixelToUnit(size, y)) ?? default;
            }
        }

        return pixels;
    }

    /// <summary>
    /// Converts a pixel's center to the icon's 64-unit grid for the pixel-art sizes.
    /// </summary>
    /// <param name="size">The width and height in pixels.</param>
    /// <param name="pixel">The pixel's column or row.</param>
    /// <returns>The position on the 64-unit grid.</returns>
    /// <remarks>
    /// At 16 and 32 pixels the 64-unit grid scales by a whole number, so every edge lands between pixels. At 24 pixels
    /// it doesn't, so the body fills 22 pixels with 1 pixel of margin, which gives a 5-pixel border and a 12-pixel
    /// screen.
    /// </remarks>
    private static double PixelToUnit(int size, int pixel) => size == 24
        ? IconShape.BodyStart + ((pixel - 0.5) * (IconShape.BodyEnd - IconShape.BodyStart) / 22.0)
        : (pixel + 0.5) * IconShape.Grid / size;

    /// <summary>
    /// Draws a large size by averaging a grid of samples in each pixel.
    /// </summary>
    /// <param name="size">The width and height in pixels.</param>
    /// <returns>The pixels, row by row from the top.</returns>
    private static Rgba[] DrawSmooth(int size)
    {
        var pixels = new Rgba[size * size];
        var scale = (double)IconShape.Grid / size;
        for (var y = 0; y < size; y++)
        {
            for (var x = 0; x < size; x++)
            {
                int red = 0, green = 0, blue = 0, covered = 0;
                for (var sy = 0; sy < Samples; sy++)
                {
                    for (var sx = 0; sx < Samples; sx++)
                    {
                        var u = (x + ((sx + 0.5) / Samples)) * scale;
                        var v = (y + ((sy + 0.5) / Samples)) * scale;
                        if (IconShape.ColorAt(u, v) is { } color)
                        {
                            red += color.R;
                            green += color.G;
                            blue += color.B;
                            covered++;
                        }
                    }
                }

                if (covered > 0)
                {
                    pixels[(y * size) + x] = new Rgba(
                        (byte)Math.Round((double)red / covered),
                        (byte)Math.Round((double)green / covered),
                        (byte)Math.Round((double)blue / covered),
                        (byte)Math.Round(255.0 * covered / (Samples * Samples)));
                }
            }
        }

        return pixels;
    }
}

/// <summary>
/// A pixel color with straight, not premultiplied, alpha.
/// </summary>
/// <param name="R">The red channel.</param>
/// <param name="G">The green channel.</param>
/// <param name="B">The blue channel.</param>
/// <param name="A">The opacity, from 0 for transparent to 255 for opaque.</param>
internal readonly record struct Rgba(byte R, byte G, byte B, byte A);

/// <summary>
/// The icon's geometry on a 64-unit grid: a red rounded square split corner to corner into black and red, a white
/// screen inside an even border, and a black bar from the left edge to the diagonal.
/// </summary>
internal static class IconShape
{
    /// <summary>
    /// The width and height of the grid the icon is drawn on.
    /// </summary>
    internal const int Grid = 64;

    /// <summary>
    /// Where the body starts, on both axes.
    /// </summary>
    internal const double BodyStart = 4;

    /// <summary>
    /// Where the body ends, on both axes.
    /// </summary>
    internal const double BodyEnd = 60;

    private const double BodyRadius = 14;
    private const double ScreenStart = 16;
    private const double ScreenEnd = 48;
    private const double ScreenRadius = 4;
    private const double BarTop = 24;
    private const double BarBottom = 36;

    private static readonly Rgba Shell = new(0xD7, 0x36, 0x3E, 0xFF);
    private static readonly Rgba Ink = new(0x1B, 0x1C, 0x20, 0xFF);
    private static readonly Rgba Screen = new(0xFF, 0xFF, 0xFF, 0xFF);

    /// <summary>
    /// The icon as an SVG document, the vector master for every size.
    /// </summary>
    internal const string Svg = """
        <svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 64 64" width="64" height="64">
          <title>FullDex</title>
          <defs>
            <clipPath id="body">
              <rect x="4" y="4" width="56" height="56" rx="14"/>
            </clipPath>
          </defs>
          <rect x="4" y="4" width="56" height="56" rx="14" fill="#D7363E"/>
          <g clip-path="url(#body)">
            <path d="M4 4H60L4 60Z" fill="#1B1C20"/>
            <rect x="16" y="16" width="32" height="32" rx="4" fill="#FFFFFF"/>
            <path d="M4 24H40L28 36H4Z" fill="#1B1C20"/>
          </g>
        </svg>

        """;

    /// <summary>
    /// Gets the color of the icon at a point.
    /// </summary>
    /// <param name="u">The horizontal position on the 64-unit grid.</param>
    /// <param name="v">The vertical position on the 64-unit grid.</param>
    /// <returns>The color, or <see langword="null"/> outside the body.</returns>
    internal static Rgba? ColorAt(double u, double v)
    {
        if (!InRoundedSquare(u, v, BodyStart, BodyEnd, BodyRadius))
        {
            return null;
        }

        var aboveDiagonal = u + v < Grid;
        var inBar = v >= BarTop && v < BarBottom && aboveDiagonal;
        if (!inBar && InRoundedSquare(u, v, ScreenStart, ScreenEnd, ScreenRadius))
        {
            return Screen;
        }

        return aboveDiagonal ? Ink : Shell;
    }

    /// <summary>
    /// Tells whether a point is inside a square with rounded corners.
    /// </summary>
    /// <param name="u">The horizontal position.</param>
    /// <param name="v">The vertical position.</param>
    /// <param name="start">Where the square starts, on both axes.</param>
    /// <param name="end">Where the square ends, on both axes.</param>
    /// <param name="radius">The corner radius.</param>
    /// <returns><see langword="true"/> if the point is inside.</returns>
    private static bool InRoundedSquare(double u, double v, double start, double end, double radius)
    {
        if (u < start || u > end || v < start || v > end)
        {
            return false;
        }

        var fromSideU = Math.Min(u - start, end - u);
        var fromSideV = Math.Min(v - start, end - v);
        if (fromSideU >= radius || fromSideV >= radius)
        {
            return true;
        }

        return Math.Sqrt(Math.Pow(radius - fromSideU, 2) + Math.Pow(radius - fromSideV, 2)) <= radius;
    }
}

/// <summary>
/// Encodes images as PNG files.
/// </summary>
internal static class Png
{
    private static readonly uint[] CrcTable = BuildCrcTable();

    /// <summary>
    /// Encodes a square image as an 8-bit RGBA PNG.
    /// </summary>
    /// <param name="size">The width and height in pixels.</param>
    /// <param name="pixels">The pixels, row by row from the top.</param>
    /// <returns>The PNG file's bytes.</returns>
    internal static byte[] Encode(int size, Rgba[] pixels)
    {
        var raw = new byte[size * ((size * 4) + 1)];
        var index = 0;
        for (var y = 0; y < size; y++)
        {
            raw[index++] = 0;
            for (var x = 0; x < size; x++)
            {
                var pixel = pixels[(y * size) + x];
                raw[index++] = pixel.R;
                raw[index++] = pixel.G;
                raw[index++] = pixel.B;
                raw[index++] = pixel.A;
            }
        }

        using var compressed = new MemoryStream();
        using (var zlib = new ZLibStream(compressed, CompressionLevel.SmallestSize, leaveOpen: true))
        {
            zlib.Write(raw);
        }

        var header = new byte[13];
        BinaryPrimitives.WriteInt32BigEndian(header, size);
        BinaryPrimitives.WriteInt32BigEndian(header.AsSpan(4), size);
        header[8] = 8;
        header[9] = 6;

        using var png = new MemoryStream();
        png.Write([0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]);
        WriteChunk(png, "IHDR", header);
        WriteChunk(png, "IDAT", compressed.ToArray());
        WriteChunk(png, "IEND", []);
        return png.ToArray();
    }

    /// <summary>
    /// Writes one PNG chunk with its length and checksum.
    /// </summary>
    /// <param name="stream">The stream to write to.</param>
    /// <param name="type">The four-letter chunk type.</param>
    /// <param name="data">The chunk's data.</param>
    private static void WriteChunk(Stream stream, string type, byte[] data)
    {
        Span<byte> number = stackalloc byte[4];
        BinaryPrimitives.WriteInt32BigEndian(number, data.Length);
        stream.Write(number);

        var typed = new byte[4 + data.Length];
        Encoding.ASCII.GetBytes(type, typed);
        data.CopyTo(typed, 4);
        stream.Write(typed);

        BinaryPrimitives.WriteUInt32BigEndian(number, Crc(typed));
        stream.Write(number);
    }

    /// <summary>
    /// Computes the CRC-32 checksum that PNG chunks use.
    /// </summary>
    /// <param name="data">The chunk type and data.</param>
    /// <returns>The checksum.</returns>
    private static uint Crc(byte[] data)
    {
        var crc = 0xFFFFFFFFu;
        foreach (var value in data)
        {
            crc = CrcTable[(crc ^ value) & 0xFF] ^ (crc >> 8);
        }

        return crc ^ 0xFFFFFFFFu;
    }

    /// <summary>
    /// Builds the lookup table for the CRC-32 checksum.
    /// </summary>
    /// <returns>The table.</returns>
    private static uint[] BuildCrcTable()
    {
        var table = new uint[256];
        for (var n = 0u; n < 256; n++)
        {
            var c = n;
            for (var k = 0; k < 8; k++)
            {
                c = (c & 1) != 0 ? 0xEDB88320u ^ (c >> 1) : c >> 1;
            }

            table[n] = c;
        }

        return table;
    }
}

/// <summary>
/// Encodes images as a Windows ICO file.
/// </summary>
internal static class Ico
{
    /// <summary>
    /// Encodes several sizes in one ICO file: 256 pixels as PNG, and the smaller sizes as 32-bit bitmaps, which every
    /// Windows version reads.
    /// </summary>
    /// <param name="images">The sizes and their pixels, row by row from the top.</param>
    /// <returns>The ICO file's bytes.</returns>
    internal static byte[] Encode(IReadOnlyList<(int Size, Rgba[] Pixels)> images)
    {
        var entries = images.Select(image => image.Size >= 256 ? Png.Encode(image.Size, image.Pixels) : Bitmap(image.Size, image.Pixels)).ToList();

        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        writer.Write((short)0);
        writer.Write((short)1);
        writer.Write((short)images.Count);

        var offset = 6 + (16 * images.Count);
        for (var i = 0; i < images.Count; i++)
        {
            var size = images[i].Size;
            writer.Write((byte)(size >= 256 ? 0 : size));
            writer.Write((byte)(size >= 256 ? 0 : size));
            writer.Write((byte)0);
            writer.Write((byte)0);
            writer.Write((short)1);
            writer.Write((short)32);
            writer.Write(entries[i].Length);
            writer.Write(offset);
            offset += entries[i].Length;
        }

        foreach (var entry in entries)
        {
            writer.Write(entry);
        }

        writer.Flush();
        return stream.ToArray();
    }

    /// <summary>
    /// Encodes one size as an ICO bitmap: a header, the BGRA pixels from the bottom row up, and an empty mask, since
    /// the alpha channel gives the transparency.
    /// </summary>
    /// <param name="size">The width and height in pixels.</param>
    /// <param name="pixels">The pixels, row by row from the top.</param>
    /// <returns>The bitmap's bytes.</returns>
    private static byte[] Bitmap(int size, Rgba[] pixels)
    {
        var maskRow = ((size + 31) / 32) * 4;
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        writer.Write(40);
        writer.Write(size);
        writer.Write(size * 2);
        writer.Write((short)1);
        writer.Write((short)32);
        writer.Write(0);
        writer.Write((size * size * 4) + (maskRow * size));
        writer.Write(0);
        writer.Write(0);
        writer.Write(0);
        writer.Write(0);

        for (var y = size - 1; y >= 0; y--)
        {
            for (var x = 0; x < size; x++)
            {
                var pixel = pixels[(y * size) + x];
                writer.Write(pixel.B);
                writer.Write(pixel.G);
                writer.Write(pixel.R);
                writer.Write(pixel.A);
            }
        }

        writer.Write(new byte[maskRow * size]);
        writer.Flush();
        return stream.ToArray();
    }
}
