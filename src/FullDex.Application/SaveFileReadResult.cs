using FullDex.Domain;

namespace FullDex.Application;

public sealed record SaveFileReadResult(
    SaveFileKind Kind,
    PokedexProgress Progress);
