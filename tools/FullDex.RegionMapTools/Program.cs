using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using FullDex.Application;
using FullDex.Desktop;
using FullDex.Domain;
using FullDex.Infrastructure;
using PKHeX.Core;

namespace FullDex.RegionMapTools;

/// <summary>
/// Runs the developer commands used to draw and check FullDex's region maps.
/// </summary>
/// <remarks>
/// The commands only read PKHeX.Core data and FullDex's own maps, and write images of them. They never read or write
/// game files. See the region-maps skill in <c>.claude/skills/region-maps</c> for the workflow.
/// </remarks>
internal static class Program
{
    private const string Usage = """
        Usage: dotnet run --project tools/FullDex.RegionMapTools -- <command> <game> [arguments]

        <game> is a GameFamily value: FireRedLeafGreen, RubySapphireEmerald, DiamondPearl, Platinum,
        HeartGoldSoulSilver, BlackWhite, Black2White2, XY, OmegaRubyAlphaSapphire, SunMoon, or UltraSunUltraMoon.

        Commands:
          places <game>                              List every place with encounters, its species count, and
                                                     whether the map has it.
          locations <game> [text]                    List the game's location numbers and names, optionally
                                                     only those whose name contains the text.
          preview <game> <species> <out.png> [width] Draw the map with a species' places highlighted. Species 0
                                                     highlights nothing. Width defaults to 900.
          compare <game> <screenshot.png> <out.png>  Draw the map over an in-game town map screenshot, scaled to
                                                     the map's coordinate space, to check positions.
          compare <game> <screenshot.png> <out.png> <x> <y>
                                                     Draw the map over a screenshot of one part of the region,
                                                     placed unscaled at x, y of the map's coordinate space.
          labels <screenshot.png> <points.txt> <out.png>
                                                     Number points on a screenshot. Each line of points.txt is
                                                     "<label> <x> <y>" in screenshot pixels.
          circles <screenshot.png> <#rrggbb> [tolerance]
                                                     List the centre and pixel count of each patch of the color,
                                                     such as the fill of the town map's circles. Tolerance is the
                                                     largest difference allowed in each channel, 40 by default.
          enlarge <screenshot.png> <factor> <out.png> [grid]
                                                     Enlarge a screenshot with nearest-neighbor scaling, for
                                                     compare. A grid spacing, in screenshot pixels, adds a
                                                     numbered grid for reading positions.
        """;

    // Patches larger than this are background, such as the sea, rather than a circle's fill.
    private const int LargestCircle = 400;

    private static readonly IBrush Background = new SolidColorBrush(Color.Parse("#141414"));

    /// <summary>
    /// Runs a command.
    /// </summary>
    /// <param name="args">The command and its arguments.</param>
    /// <returns>Zero on success, or one for a usage error.</returns>
    public static int Main(string[] args)
    {
        try
        {
            return args switch
            {
                ["places", var game] => Places(ParseGame(game)),
                ["locations", var game] => Locations(ParseGame(game), null),
                ["locations", var game, var text] => Locations(ParseGame(game), text),
                ["preview", var game, var species, var output] => Preview(ParseGame(game), int.Parse(species, CultureInfo.InvariantCulture), output, 900),
                ["preview", var game, var species, var output, var width] => Preview(ParseGame(game), int.Parse(species, CultureInfo.InvariantCulture), output, double.Parse(width, CultureInfo.InvariantCulture)),
                ["compare", var game, var screenshot, var output] => Compare(ParseGame(game), screenshot, output, null),
                ["compare", var game, var screenshot, var output, var x, var y] => Compare(
                    ParseGame(game),
                    screenshot,
                    output,
                    new Point(double.Parse(x, CultureInfo.InvariantCulture), double.Parse(y, CultureInfo.InvariantCulture))),
                ["labels", var screenshot, var points, var output] => Labels(screenshot, points, output),
                ["circles", var screenshot, var color] => Circles(screenshot, Color.Parse(color), 40),
                ["circles", var screenshot, var color, var tolerance] => Circles(screenshot, Color.Parse(color), int.Parse(tolerance, CultureInfo.InvariantCulture)),
                ["enlarge", var screenshot, var factor, var output] => Enlarge(screenshot, int.Parse(factor, CultureInfo.InvariantCulture), output, 0),
                ["enlarge", var screenshot, var factor, var output, var grid] => Enlarge(
                    screenshot,
                    int.Parse(factor, CultureInfo.InvariantCulture),
                    output,
                    int.Parse(grid, CultureInfo.InvariantCulture)),
                _ => Fail(Usage)
            };
        }
        catch (Exception exception) when (exception is ArgumentException or FormatException or IOException)
        {
            return Fail(exception.Message);
        }
    }

    private static int Places(GameFamily game)
    {
        var provider = new PkhexSpeciesGameDataProvider();
        var map = provider.GetRegionMap(game);
        var towns = map?.Stops.Where(stop => stop.IsTown).SelectMany(stop => stop.LocationIds).ToHashSet() ?? [];
        var places = map?.Lines.SelectMany(line => line.LocationIds)
            .Concat(map.Stops.Where(stop => !stop.IsTown).SelectMany(stop => stop.LocationIds))
            .ToHashSet() ?? [];
        var found = Enumerable.Range(1, 1025)
            .Select(speciesId => (SpeciesId: speciesId, Locations: provider.GetLocations(speciesId, game, "en")))
            .TakeWhile(item => item.Locations is not null)
            .SelectMany(item => item.Locations!.Select(location => (item.SpeciesId, location.LocationId, location.AreaName)))
            .GroupBy(item => (item.LocationId, item.AreaName))
            .OrderBy(group => group.Key.LocationId);
        Console.WriteLine(map is null ? "FullDex has no map of this game yet." : "Status: town, place, or MISSING from the map.");
        foreach (var group in found)
        {
            var status = map is null ? string.Empty
                : towns.Contains(group.Key.LocationId) ? "town"
                : places.Contains(group.Key.LocationId) ? "place"
                : "MISSING";
            var species = group.Select(item => item.SpeciesId).Distinct().ToArray();
            Console.WriteLine($"{group.Key.LocationId,6}  {group.Key.AreaName,-28} {species.Length,3} species  {status,-7}  e.g. {string.Join(", ", species.Take(6))}");
        }

        return 0;
    }

    private static int Locations(GameFamily game, string? text)
    {
        var (generation, version) = GetGeneration(game);
        var strings = GameInfo.GetStrings("en");
        for (var id = 0; id < 1000; id++)
        {
            var name = strings.GetLocationName(false, (ushort)id, generation, generation, version);
            if (!string.IsNullOrWhiteSpace(name) && name != "----"
                && (text is null || name.Contains(text, StringComparison.OrdinalIgnoreCase)))
            {
                Console.WriteLine($"{id,4}  {name}");
            }
        }

        return 0;
    }

    private static int Preview(GameFamily game, int speciesId, string output, double width)
    {
        var provider = new PkhexSpeciesGameDataProvider();
        var map = provider.GetRegionMap(game) ?? throw new ArgumentException($"FullDex has no map of {game}.");
        IReadOnlyList<SpeciesLocation> locations = speciesId == 0 ? [] : provider.GetLocations(speciesId, game, "en") ?? [];
        foreach (var location in locations)
        {
            Console.WriteLine($"{location.LocationId,6}  {location.AreaName}");
        }

        StartAvalonia();
        var view = new RegionMapView { Map = SpeciesLocationsViewModel.FromLocations(locations, CultureInfo.InvariantCulture, map).Map };
        var root = new Border { Background = Background, Padding = new Thickness(16, 10), Width = width, Child = view };
        Save(root, new Size(width, double.PositiveInfinity), 2, output);
        return 0;
    }

    private static int Compare(GameFamily game, string screenshot, string output, Point? offset)
    {
        var map = new PkhexSpeciesGameDataProvider().GetRegionMap(game) ?? throw new ArgumentException($"FullDex has no map of {game}.");
        StartAvalonia();
        using var image = new Bitmap(screenshot);
        var picture = offset is { } at
            ? new Image { Source = image, Width = image.Size.Width, Height = image.Size.Height, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(at.X, at.Y, 0, 0) }
            : new Image { Source = image, Stretch = Stretch.Fill };
        var root = new Panel
        {
            Width = map.Width,
            Height = map.Height,
            Background = Background,
            Children =
            {
                picture,
                new RegionMapView { Map = new SpeciesAreaMap(map, new HashSet<int>()), Opacity = 0.8 }
            }
        };
        Save(root, new Size(map.Width, map.Height), 1, output);
        return 0;
    }

    private static int Labels(string screenshot, string pointsFile, string output)
    {
        var points = File.ReadAllLines(pointsFile)
            .Where(line => line.Trim().Length > 0 && !line.TrimStart().StartsWith('#'))
            .Select(line => line.Split(' ', StringSplitOptions.RemoveEmptyEntries))
            .Select(parts => (Label: parts[0], X: double.Parse(parts[1], CultureInfo.InvariantCulture), Y: double.Parse(parts[2], CultureInfo.InvariantCulture)))
            .ToArray();
        StartAvalonia();
        using var image = new Bitmap(screenshot);
        var canvas = new Canvas { Width = image.Size.Width, Height = image.Size.Height };
        canvas.Children.Add(new Image { Source = image, Width = image.Size.Width, Height = image.Size.Height });
        foreach (var (label, x, y) in points)
        {
            var marker = new Border
            {
                Background = Brushes.Red,
                BorderBrush = Brushes.White,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(3),
                Padding = new Thickness(2, 0),
                Child = new TextBlock { Text = label, Foreground = Brushes.White, FontSize = 11, FontWeight = FontWeight.Bold }
            };
            Canvas.SetLeft(marker, x + 4);
            Canvas.SetTop(marker, y - 16);
            canvas.Children.Add(marker);
            var dot = new Avalonia.Controls.Shapes.Ellipse { Width = 5, Height = 5, Fill = Brushes.Red };
            Canvas.SetLeft(dot, x - 2.5);
            Canvas.SetTop(dot, y - 2.5);
            canvas.Children.Add(dot);
        }

        Save(canvas, image.Size, 1, output);
        return 0;
    }

    private static int Circles(string screenshot, Color color, int tolerance)
    {
        StartAvalonia();
        var (pixels, width, height) = ReadPixels(screenshot);
        bool Matches(int index) =>
            Math.Abs(pixels[index * 4 + 2] - color.R) <= tolerance
            && Math.Abs(pixels[index * 4 + 1] - color.G) <= tolerance
            && Math.Abs(pixels[index * 4] - color.B) <= tolerance;

        var visited = new bool[width * height];
        var pending = new Stack<int>();
        for (var start = 0; start < visited.Length; start++)
        {
            if (visited[start] || !Matches(start))
            {
                continue;
            }

            visited[start] = true;
            pending.Push(start);
            var (count, sumX, sumY) = (0, 0.0, 0.0);
            while (pending.TryPop(out var index))
            {
                var (x, y) = (index % width, index / width);
                (count, sumX, sumY) = (count + 1, sumX + x, sumY + y);
                foreach (var (nextX, nextY) in new[] { (x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1) })
                {
                    var next = nextY * width + nextX;
                    if (nextX >= 0 && nextX < width && nextY >= 0 && nextY < height && !visited[next] && Matches(next))
                    {
                        visited[next] = true;
                        pending.Push(next);
                    }
                }
            }

            if (count is >= 4 and <= LargestCircle)
            {
                Console.WriteLine(string.Create(CultureInfo.InvariantCulture, $"{sumX / count,7:0.0} {sumY / count,7:0.0}  {count,4} pixels"));
            }
        }

        return 0;
    }

    private static int Enlarge(string screenshot, int factor, string output, int grid)
    {
        StartAvalonia();
        using var image = new Bitmap(screenshot);
        var (width, height) = (image.PixelSize.Width, image.PixelSize.Height);
        var canvas = new Canvas { Width = width * factor, Height = height * factor };
        var picture = new Image { Source = image, Width = canvas.Width, Height = canvas.Height, Stretch = Stretch.Fill };
        RenderOptions.SetBitmapInterpolationMode(picture, BitmapInterpolationMode.None);
        canvas.Children.Add(picture);
        if (grid > 0)
        {
            var pen = new SolidColorBrush(Color.FromArgb(110, 255, 0, 255));
            for (var x = grid; x < width; x += grid)
            {
                AddGridLine(canvas, pen, new Point(x * factor, 0), new Point(x * factor, canvas.Height), x, new Point(x * factor + 1, 0));
            }

            for (var y = grid; y < height; y += grid)
            {
                AddGridLine(canvas, pen, new Point(0, y * factor), new Point(canvas.Width, y * factor), y, new Point(1, y * factor + 1));
            }
        }

        Save(canvas, new Size(canvas.Width, canvas.Height), 1, output);
        return 0;
    }

    private static void AddGridLine(Canvas canvas, IBrush brush, Point start, Point end, int number, Point labelAt)
    {
        canvas.Children.Add(new Avalonia.Controls.Shapes.Line { StartPoint = start, EndPoint = end, Stroke = brush, StrokeThickness = 1 });
        var label = new TextBlock { Text = number.ToString(CultureInfo.InvariantCulture), Foreground = Brushes.Yellow, FontSize = 9 };
        Canvas.SetLeft(label, labelAt.X);
        Canvas.SetTop(label, labelAt.Y);
        canvas.Children.Add(label);
    }

    private static (byte[] Pixels, int Width, int Height) ReadPixels(string screenshot)
    {
        using var image = new Bitmap(screenshot);
        using var copy = new WriteableBitmap(image.PixelSize, image.Dpi, PixelFormat.Bgra8888, AlphaFormat.Opaque);
        using var buffer = copy.Lock();
        image.CopyPixels(buffer);
        var pixels = new byte[image.PixelSize.Width * image.PixelSize.Height * 4];
        for (var row = 0; row < image.PixelSize.Height; row++)
        {
            System.Runtime.InteropServices.Marshal.Copy(buffer.Address + row * buffer.RowBytes, pixels, row * image.PixelSize.Width * 4, image.PixelSize.Width * 4);
        }

        return (pixels, image.PixelSize.Width, image.PixelSize.Height);
    }

    private static void StartAvalonia() =>
        AppBuilder.Configure<Avalonia.Application>()
            .UseSkia()
            .UseHarfBuzz()
            .WithInterFont()
            .UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false })
            .SetupWithoutStarting();

    private static void Save(Control root, Size available, double scale, string output)
    {
        var window = new Window { Content = root, SizeToContent = SizeToContent.WidthAndHeight };
        window.Show();
        root.Measure(available);
        root.Arrange(new Rect(root.DesiredSize));
        var size = root.DesiredSize;
        using var bitmap = new RenderTargetBitmap(
            new PixelSize((int)Math.Ceiling(size.Width * scale), (int)Math.Ceiling(size.Height * scale)),
            new Vector(96 * scale, 96 * scale));
        bitmap.Render(root);
        bitmap.Save(output, PngBitmapEncoderOptions.Default);
        Console.WriteLine($"Saved {output}");
    }

    private static (byte Generation, GameVersion Version) GetGeneration(GameFamily game) => game switch
    {
        GameFamily.RedBlue => (1, GameVersion.RD),
        GameFamily.Yellow => (1, GameVersion.YW),
        GameFamily.GoldSilver => (2, GameVersion.GD),
        GameFamily.Crystal => (2, GameVersion.C),
        GameFamily.FireRedLeafGreen => (3, GameVersion.FR),
        GameFamily.RubySapphireEmerald => (3, GameVersion.E),
        GameFamily.DiamondPearl => (4, GameVersion.D),
        GameFamily.Platinum => (4, GameVersion.Pt),
        GameFamily.HeartGoldSoulSilver => (4, GameVersion.HG),
        GameFamily.BlackWhite => (5, GameVersion.W),
        GameFamily.Black2White2 => (5, GameVersion.W2),
        GameFamily.XY => (6, GameVersion.Y),
        GameFamily.OmegaRubyAlphaSapphire => (6, GameVersion.AS),
        GameFamily.SunMoon => (7, GameVersion.MN),
        GameFamily.UltraSunUltraMoon => (7, GameVersion.UM),
        _ => throw new ArgumentException($"{game} is not supported.")
    };

    private static GameFamily ParseGame(string value) =>
        Enum.TryParse<GameFamily>(value, ignoreCase: true, out var game)
            ? game
            : throw new ArgumentException($"Unknown game \"{value}\".{Environment.NewLine}{Usage}");

    private static int Fail(string message)
    {
        Console.Error.WriteLine(message);
        return 1;
    }
}
