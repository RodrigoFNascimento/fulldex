using System.Text.Json;
using FullDex.Application;

namespace FullDex.Infrastructure;

/// <summary>
/// Stores the user's preferences in a JSON file.
/// </summary>
/// <remarks>
/// A missing, unreadable, or invalid file loads the default preferences. A failed save leaves the previous file in place.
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
                document?.RecentSaves?.OfType<string>().Where(path => !string.IsNullOrWhiteSpace(path)).ToArray());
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
                preferences.RecentSaves.ToArray()),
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

    private sealed record PreferencesDocument(bool? ShowUnseenSpecies, bool? ShowAllSpeciesData, string?[]? RecentSaves);
}
