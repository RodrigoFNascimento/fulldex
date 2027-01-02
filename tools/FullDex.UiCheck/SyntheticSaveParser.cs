using FullDex.Application;
using FullDex.Domain;
using FullDex.Infrastructure;

namespace FullDex.UiCheck;

/// <summary>
/// Reads the made-up saves that <see cref="Write"/> creates, and any other file with FullDex's own parser.
/// </summary>
/// <remarks>
/// A made-up save is a text file that names a game. It holds no game data, and its progress is the same on every run.
/// </remarks>
internal sealed class SyntheticSaveParser : ISaveFileParser
{
    private const string Marker = "FullDex.UiCheck:";

    private readonly PkhexSaveFileParser parser = new();

    /// <summary>
    /// Writes a made-up save of a game.
    /// </summary>
    /// <param name="folder">The folder to write the file in.</param>
    /// <param name="game">The game, as a <see cref="SaveGame"/> or <see cref="GameFamily"/> name.</param>
    /// <returns>The path of the file.</returns>
    /// <exception cref="ArgumentException">The game isn't supported.</exception>
    public static string Write(string folder, string game)
    {
        var (family, _) = ParseGame(game);
        var path = Path.Combine(folder, $"{game.ToLowerInvariant()}.sav");
        File.WriteAllText(path, Marker + game);
        // The welcome screen shows when a save was changed, so the time is fixed to keep the images the same.
        File.SetLastWriteTimeUtc(path, new DateTime(2026, 1, family.GetGeneration(), 12, 0, 0, DateTimeKind.Utc));
        return path;
    }

    /// <summary>
    /// Creates the progress of a made-up save.
    /// </summary>
    /// <param name="game">The game, as a <see cref="SaveGame"/> or <see cref="GameFamily"/> name.</param>
    /// <returns>A save with caught, seen, and unseen species, duplicates, shiny Pokémon, and an incomplete set of forms.</returns>
    /// <exception cref="ArgumentException">The game isn't supported.</exception>
    public static SaveFileReadResult Create(string game)
    {
        var (family, saveGame) = ParseGame(game);
        var (kind, total) = family.GetGeneration() switch
        {
            1 => (SaveFileKind.GameBoy, 151),
            2 => (SaveFileKind.GameBoyColor, 251),
            3 => (SaveFileKind.GameBoyAdvance, 386),
            4 => (SaveFileKind.NintendoDs, 493),
            5 => (SaveFileKind.NintendoDs, 649),
            6 => (SaveFileKind.Nintendo3ds, 721),
            _ => (SaveFileKind.Nintendo3ds, family == GameFamily.SunMoon ? 802 : 807)
        };
        var species = Enumerable.Range(1, total).ToArray();
        var seen = species.Where(id => id % 5 != 0).ToHashSet();
        var caught = species.Where(id => id % 5 is 1 or 2).ToHashSet();
        var stored = caught.Order().Take(60).Select((id, index) => index < 6
            ? new StoredPokemon(id, 0, StoragePlace.Party, Slot: index)
            : new StoredPokemon(id, 0, StoragePlace.Box, Group: index / 20, Slot: index % 20, IsShiny: index == 7));
        return new SaveFileReadResult(
            kind,
            new PokedexProgress(seen.Count, caught.Count, total, seen, caught)
            {
                // The second shiny Pidgeotto is a spare that can evolve, and the only shiny Bulbasaur isn't.
                StoredPokemon =
                [
                    .. stored,
                    new StoredPokemon(1, 0, StoragePlace.Box, Group: 4),
                    new StoredPokemon(17, 0, StoragePlace.Box, Group: 4, Slot: 1, IsShiny: true),
                    new StoredPokemon(1, 0, StoragePlace.Box, Group: 4, Slot: 2, IsShiny: true)
                ],
                Forms = total >= 201
                    ? new Dictionary<int, SpeciesForms> { [201] = new([.. Enumerable.Range(0, 26)], new HashSet<int> { 0, 1, 5 }) }
                    : new Dictionary<int, SpeciesForms>()
            },
            family,
            saveGame);
    }

    public async ValueTask<SaveFileReadResult> ParseAsync(Stream saveFile, CancellationToken cancellationToken = default)
    {
        using var content = new MemoryStream();
        await saveFile.CopyToAsync(content, cancellationToken);
        var bytes = content.ToArray();
        if (bytes.AsSpan().StartsWith(System.Text.Encoding.UTF8.GetBytes(Marker)))
        {
            return Create(System.Text.Encoding.UTF8.GetString(bytes)[Marker.Length..]);
        }

        content.Position = 0;
        return await parser.ParseAsync(content, cancellationToken);
    }

    private static (GameFamily Family, SaveGame? Game) ParseGame(string name)
    {
        if (Enum.TryParse<SaveGame>(name, ignoreCase: true, out var game) && Enum.IsDefined(game))
        {
            return (Enum.GetValues<GameFamily>().Single(family => family.GetGames().Contains(game)), game);
        }

        return Enum.TryParse<GameFamily>(name, ignoreCase: true, out var family) && Enum.IsDefined(family)
            ? (family, null)
            : throw new ArgumentException($"Unknown game \"{name}\".");
    }
}
