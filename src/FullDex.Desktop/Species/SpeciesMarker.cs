namespace FullDex.Desktop;

/// <summary>
/// Shows the marker of a progress state on its own, to explain it or to name a filter, rather than for one species.
/// </summary>
/// <param name="State">The progress state.</param>
internal sealed record SpeciesMarker(SpeciesProgressState State) : ISpeciesProgressMarker
{
    public bool IsCaught => State == SpeciesProgressState.Caught;

    public bool IsSeenOnly => State == SpeciesProgressState.Seen;

    public bool IsNotSeen => State == SpeciesProgressState.NotSeen;
}
