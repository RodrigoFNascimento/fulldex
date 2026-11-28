using System.Text.Json;
using FullDex.Application;
using FullDex.Domain;

namespace FullDex.Infrastructure;

/// <summary>
/// Stores the Pokédex progress of each save the last time it was read in a JSON file.
/// </summary>
/// <remarks>
/// A missing, unreadable, or invalid file loads no history. A failed save leaves the previous file in place. The file is
/// written to a temporary file first and then moved, so an interrupted save never leaves a partial file.
/// </remarks>
public sealed class JsonSaveHistoryStore : ISaveHistoryStore
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true
    };

    private readonly string filePath;

    /// <summary>
    /// Initializes a new instance of the <see cref="JsonSaveHistoryStore"/> class.
    /// </summary>
    /// <param name="filePath">The path of the JSON file that stores the history.</param>
    public JsonSaveHistoryStore(string filePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);
        this.filePath = filePath;
    }

    /// <inheritdoc/>
    public PokedexProgress? Load(SaveIdentity identity)
    {
        ArgumentNullException.ThrowIfNull(identity);

        return ReadHistory().TryGetValue(identity.Key, out var entry) && entry is { TotalSpecies: > 0 }
            ? ToProgress(entry)
            : null;
    }

    /// <inheritdoc/>
    public void Save(SaveIdentity identity, PokedexProgress progress)
    {
        ArgumentNullException.ThrowIfNull(identity);
        ArgumentNullException.ThrowIfNull(progress);

        var history = ReadHistory();
        history[identity.Key] = new HistoryEntry(
            progress.TotalSpecies,
            progress.SeenSpecies.Order().ToArray(),
            progress.CaughtSpecies.Order().ToArray());
        var json = JsonSerializer.Serialize(history, SerializerOptions);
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

    private static PokedexProgress ToProgress(HistoryEntry entry)
    {
        var seen = (entry.Seen ?? []).Where(species => species > 0 && species <= entry.TotalSpecies).ToHashSet();
        var caught = (entry.Caught ?? []).Where(species => species > 0 && species <= entry.TotalSpecies).ToHashSet();
        return new PokedexProgress(seen.Count, caught.Count, entry.TotalSpecies, seen, caught);
    }

    private Dictionary<string, HistoryEntry?> ReadHistory()
    {
        try
        {
            var json = File.ReadAllText(filePath);
            return JsonSerializer.Deserialize<Dictionary<string, HistoryEntry?>>(json, SerializerOptions) ?? [];
        }
        catch (Exception exception) when (exception is IOException
            or UnauthorizedAccessException
            or JsonException)
        {
            return [];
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

    private sealed record HistoryEntry(int TotalSpecies, int[]? Seen, int[]? Caught);
}
