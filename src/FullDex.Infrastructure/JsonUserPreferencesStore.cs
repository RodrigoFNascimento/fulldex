using System.Text.Json;
using FullDex.Application;
using FullDex.Domain;

namespace FullDex.Infrastructure;

/// <summary>
/// Stores the user's preferences in a JSON file.
/// </summary>
/// <remarks>
/// A missing, unreadable, or invalid file loads the default preferences, a chosen game that isn't a known game is
/// left out, a theme that isn't a known theme loads <see cref="AppTheme.System"/>, and an interface size that isn't a known
/// size loads <see cref="InterfaceSize.Normal"/>. A failed save leaves the previous file in place.
/// The file is written to a temporary file first and then moved, so an interrupted save never leaves a partial file.
/// </remarks>
public sealed class JsonUserPreferencesStore : IUserPreferencesStore
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true
    };

    private readonly string filePath;

    /// <summary>
    /// Initializes a new instance of the <see cref="JsonUserPreferencesStore"/> class.
    /// </summary>
    /// <param name="filePath">The path of the JSON file that stores the preferences.</param>
    public JsonUserPreferencesStore(string filePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);
        this.filePath = filePath;
    }

    /// <inheritdoc/>
    public UserPreferences Load()
    {
        try
        {
            var json = File.ReadAllText(filePath);
            var document = JsonSerializer.Deserialize<PreferencesDocument>(json, SerializerOptions);
            return new UserPreferences(
                document?.ShowUnseenSpecies ?? UserPreferences.Default.ShowUnseenSpecies,
                document?.ShowAllSpeciesData ?? UserPreferences.Default.ShowAllSpeciesData,
                ReadPaths(document?.RecentSaves),
                ReadSaveGames(document?.SaveGames),
                ReadName(document?.Theme, UserPreferences.Default.Theme),
                document?.ShowSpeciesGrid ?? UserPreferences.Default.ShowSpeciesGrid,
                ReadPaths(document?.CollectionSaves),
                document?.CheckForUpdatesOnStartup ?? UserPreferences.Default.CheckForUpdatesOnStartup,
                document?.SkippedVersion,
                ReadName(document?.InterfaceSize, UserPreferences.Default.InterfaceSize),
                document?.ShowAllMyGames ?? UserPreferences.Default.ShowAllMyGames);
        }
        catch (Exception exception) when (exception is IOException
            or UnauthorizedAccessException
            or JsonException)
        {
            return UserPreferences.Default;
        }
    }

    /// <inheritdoc/>
    public void Save(UserPreferences preferences)
    {
        ArgumentNullException.ThrowIfNull(preferences);

        var json = JsonSerializer.Serialize(
            new PreferencesDocument(
                preferences.ShowUnseenSpecies,
                preferences.ShowAllSpeciesData,
                preferences.RecentSaves.ToArray(),
                preferences.SaveGames.ToDictionary(entry => entry.Key, entry => (string?)entry.Value.ToString()),
                preferences.Theme.ToString(),
                preferences.ShowSpeciesGrid,
                preferences.CollectionSaves.ToArray(),
                preferences.CheckForUpdatesOnStartup,
                preferences.SkippedVersion,
                preferences.InterfaceSize.ToString(),
                preferences.ShowAllMyGames),
            SerializerOptions);
        var temporaryPath = $"{filePath}.{Guid.NewGuid():N}.tmp";
        try
        {
            var directory = Path.GetDirectoryName(Path.GetFullPath(filePath));
            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }

            File.WriteAllText(temporaryPath, json);
            File.Move(temporaryPath, filePath, overwrite: true);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            TryDelete(temporaryPath);
        }
    }

    private static string[]? ReadPaths(string?[]? paths) =>
        paths?.OfType<string>().Where(path => !string.IsNullOrWhiteSpace(path)).ToArray();

    private static Dictionary<string, SaveGame> ReadSaveGames(Dictionary<string, string?>? saveGames)
    {
        var games = new Dictionary<string, SaveGame>(StringComparer.Ordinal);
        foreach (var (key, value) in saveGames ?? [])
        {
            if (!string.IsNullOrWhiteSpace(key)
                && Enum.TryParse<SaveGame>(value, ignoreCase: false, out var game)
                && Enum.IsDefined(game)
                && !int.TryParse(value, out _))
            {
                games[key] = game;
            }
        }

        return games;
    }

    private static T ReadName<T>(string? value, T defaultValue)
        where T : struct, Enum =>
        Enum.TryParse<T>(value, ignoreCase: false, out var result)
        && Enum.IsDefined(result)
        && !int.TryParse(value, out _)
            ? result
            : defaultValue;

    private static void TryDelete(string path)
    {
        try
        {
            File.Delete(path);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
        }
    }

    private sealed record PreferencesDocument(
        bool? ShowUnseenSpecies,
        bool? ShowAllSpeciesData,
        string?[]? RecentSaves,
        Dictionary<string, string?>? SaveGames,
        string? Theme,
        bool? ShowSpeciesGrid,
        string?[]? CollectionSaves,
        bool? CheckForUpdatesOnStartup,
        string? SkippedVersion,
        string? InterfaceSize,
        bool? ShowAllMyGames);
}
