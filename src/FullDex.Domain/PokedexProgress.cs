namespace FullDex.Domain;

public sealed record PokedexProgress(
    int SeenCount,
    int CaughtCount,
    int TotalSpecies,
    IReadOnlySet<int> SeenSpecies,
    IReadOnlySet<int> CaughtSpecies);
