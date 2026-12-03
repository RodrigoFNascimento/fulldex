using FullDex.Domain;

namespace FullDex.Application;

/// <summary>
/// Builds the <see cref="SpeciesGameIndex"/> of each save of a <see cref="SaveCollection"/> in the background, and keeps
/// each index for as long as the cache lives.
/// </summary>
/// <remarks>
/// The index depends only on the save's game and the number of species it tracks, not on its progress, so saves of the
/// same game share one index, and a save read again keeps it. Call the cache from one thread, such as the UI thread.
/// </remarks>
public sealed class SpeciesGameIndexCache
{
    private readonly ISpeciesGameDataProvider provider;
    private readonly string languageCode;
    private readonly Dictionary<(GameFamily Family, SaveGame? Game, int TotalSpecies), Task<SpeciesGameIndex>> builds = [];

    /// <summary>
    /// Initializes a new instance of the <see cref="SpeciesGameIndexCache"/> class.
    /// </summary>
    /// <param name="provider">The provider of per-game species reference data.</param>
    /// <param name="languageCode">The two-letter code of the preferred language of area, game, item, move, and ability names.</param>
    public SpeciesGameIndexCache(ISpeciesGameDataProvider provider, string languageCode)
    {
        ArgumentNullException.ThrowIfNull(provider);
        ArgumentException.ThrowIfNullOrWhiteSpace(languageCode);
        this.provider = provider;
        this.languageCode = languageCode;
    }

    /// <summary>
    /// Gets the index of a save's game, and starts building it in the background the first time that game is asked for.
    /// </summary>
    /// <param name="save">The save.</param>
    /// <returns>The task that builds the index, or <see langword="null"/> when the save's game family isn't known.</returns>
    public Task<SpeciesGameIndex>? Get(LoadedSave save)
    {
        ArgumentNullException.ThrowIfNull(save);
        if (GetKey(save) is not { } key)
        {
            return null;
        }

        if (!builds.TryGetValue(key, out var build))
        {
            build = Task.Run(() => SpeciesGameIndex.Build(
                provider,
                Enumerable.Range(1, key.TotalSpecies),
                key.Family,
                languageCode,
                key.Game));
            builds[key] = build;
        }

        return build;
    }

    /// <summary>
    /// Gets the index of a save's game when it's already built.
    /// </summary>
    /// <param name="save">The save.</param>
    /// <returns>The index, or <see langword="null"/> while it's being built, when it failed, or when the game isn't known.</returns>
    public SpeciesGameIndex? GetBuilt(LoadedSave save)
    {
        ArgumentNullException.ThrowIfNull(save);
        return GetKey(save) is { } key && builds.TryGetValue(key, out var build) && build.IsCompletedSuccessfully
            ? build.Result
            : null;
    }

    private static (GameFamily Family, SaveGame? Game, int TotalSpecies)? GetKey(LoadedSave save) =>
        save.Family is { } family ? (family, save.Game, save.Result.Progress.TotalSpecies) : null;
}
