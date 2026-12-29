using System.Globalization;
using Avalonia;
using FullDex.Application;

namespace FullDex.UiCheck;

/// <summary>
/// Names the screens a check can start on.
/// </summary>
internal enum CheckState
{
    /// <summary>
    /// The welcome screen without any save.
    /// </summary>
    Welcome,

    /// <summary>
    /// The welcome screen with two saves found on the computer.
    /// </summary>
    Saves,

    /// <summary>
    /// The Pokédex screen with the species list.
    /// </summary>
    Pokedex,

    /// <summary>
    /// The Pokédex screen with the species grid.
    /// </summary>
    Grid,

    /// <summary>
    /// The Planner screen.
    /// </summary>
    Planner,

    /// <summary>
    /// The Collection screen.
    /// </summary>
    Collection,

    /// <summary>
    /// All my games, with two added saves.
    /// </summary>
    AllGames
}

/// <summary>
/// Holds what a check shows and does.
/// </summary>
internal sealed class CheckOptions
{
    /// <summary>
    /// Gets the screen to start on.
    /// </summary>
    public CheckState State { get; private set; } = CheckState.Pokedex;

    /// <summary>
    /// Gets the game of the made-up save.
    /// </summary>
    public string Game { get; private set; } = "FireRed";

    /// <summary>
    /// Gets the path of a real save to open instead of a made-up one, or <see langword="null"/>.
    /// </summary>
    public string? SavePath { get; private set; }

    /// <summary>
    /// Gets the size of the window.
    /// </summary>
    public Size Size { get; private set; } = new(1280, 800);

    /// <summary>
    /// Gets the theme.
    /// </summary>
    public AppTheme Theme { get; private set; } = AppTheme.Light;

    /// <summary>
    /// Gets the chosen interface size.
    /// </summary>
    public InterfaceSize InterfaceSize { get; private set; }

    /// <summary>
    /// Gets the language of the interface.
    /// </summary>
    public CultureInfo Language { get; private set; } = CultureInfo.GetCultureInfo("en");

    /// <summary>
    /// Gets the newer version of FullDex that the window offers, or <see langword="null"/> for none.
    /// </summary>
    public string? UpdateVersion { get; private set; }

    /// <summary>
    /// Gets a value indicating whether species the save hasn't seen are shown, with all their data.
    /// </summary>
    public bool ShowsAll { get; private set; }

    /// <summary>
    /// Gets a value indicating whether sprites and PokéAPI data are downloaded.
    /// </summary>
    public bool IsOnline { get; private set; }

    /// <summary>
    /// Gets a value indicating whether the report has every item of a long list.
    /// </summary>
    public bool IsFull { get; private set; }

    /// <summary>
    /// Gets a value indicating whether only the final focus and the problems are written, without the steps and
    /// controls.
    /// </summary>
    public bool ShowsOnlyProblems { get; private set; }

    /// <summary>
    /// Gets the folder for the images.
    /// </summary>
    public string Output { get; private set; } = Path.Combine(Path.GetTempPath(), "FullDex.UiCheck");

    /// <summary>
    /// Gets the steps to do, in order, each with the text after its colon.
    /// </summary>
    public IReadOnlyList<(string Name, string Argument)> Steps { get; private set; } = [];

    /// <summary>
    /// Reads the options of a command line.
    /// </summary>
    /// <param name="args">The command line.</param>
    /// <returns>The options.</returns>
    /// <exception cref="ArgumentException">An option is unknown, or its value isn't valid.</exception>
    public static CheckOptions Parse(IReadOnlyList<string> args)
    {
        var options = new CheckOptions();
        var steps = new List<(string, string)>();
        for (var i = 0; i < args.Count; i++)
        {
            var name = args[i];
            string Value() => ++i < args.Count ? args[i] : throw new ArgumentException($"{name} needs a value.");
            switch (name)
            {
                case "--state": options.State = ParseName<CheckState>(Value()); break;
                case "--game": options.Game = Value(); break;
                case "--save": options.SavePath = Path.GetFullPath(Value()); break;
                case "--size": options.Size = ParseSize(Value()); break;
                case "--theme": options.Theme = ParseName<AppTheme>(Value()); break;
                case "--interface": options.InterfaceSize = ParseName<InterfaceSize>(Value()); break;
                case "--lang": options.Language = CultureInfo.GetCultureInfo(Value()); break;
                case "--out": options.Output = Path.GetFullPath(Value()); break;
                case "--do": steps.AddRange(ParseSteps(Value())); break;
                case "--update": options.UpdateVersion = Value(); break;
                case "--all": options.ShowsAll = true; break;
                case "--online": options.IsOnline = true; break;
                case "--full": options.IsFull = true; break;
                case "--problems": options.ShowsOnlyProblems = true; break;
                default: throw new ArgumentException($"Unknown option \"{name}\".");
            }
        }

        if (options.IsFull && options.ShowsOnlyProblems)
        {
            throw new ArgumentException("--full lists the controls, which --problems leaves out. Use one of them.");
        }

        if (options.SavePath is { } path && !File.Exists(path))
        {
            throw new ArgumentException($"There's no save at {path}.");
        }

        if (options.SavePath is not null && options.State is CheckState.Welcome or CheckState.Saves or CheckState.AllGames)
        {
            throw new ArgumentException($"--save can't be used with the {options.State} state.");
        }

        options.Steps = steps;
        return options;
    }

    /// <summary>
    /// Reads a window size.
    /// </summary>
    /// <param name="value">The width and height, such as <c>760x520</c>.</param>
    /// <returns>The size.</returns>
    /// <exception cref="ArgumentException">The value isn't a size.</exception>
    public static Size ParseSize(string value) =>
        value.Split('x') is [var width, var height]
        && int.TryParse(width, NumberStyles.None, CultureInfo.InvariantCulture, out var w) && w > 0
        && int.TryParse(height, NumberStyles.None, CultureInfo.InvariantCulture, out var h) && h > 0
            ? new Size(w, h)
            : throw new ArgumentException($"\"{value}\" isn't a size such as 760x520.");

    /// <summary>
    /// Reads the name of an enumeration's value, in any case.
    /// </summary>
    /// <typeparam name="T">The enumeration.</typeparam>
    /// <param name="value">The name.</param>
    /// <returns>The value.</returns>
    /// <exception cref="ArgumentException">The enumeration has no such name.</exception>
    public static T ParseName<T>(string value)
        where T : struct, Enum =>
        Enum.TryParse<T>(value, ignoreCase: true, out var result) && Enum.IsDefined(result)
            ? result
            : throw new ArgumentException($"\"{value}\" isn't one of {string.Join(", ", Enum.GetNames<T>())}.");

    private static IEnumerable<(string Name, string Argument)> ParseSteps(string value) =>
        value.Split(';', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
            .Select(step => step.Split(':', 2))
            .Select(parts => (parts[0].Trim().ToLowerInvariant(), parts.Length > 1 ? parts[1] : string.Empty));
}
