using FullDex.Application;
using FullDex.Domain;

namespace FullDex.Desktop;

/// <summary>
/// Describes a species the player can hatch now: a first stage not caught yet that a Pokémon the player owns can breed.
/// </summary>
/// <param name="ParentSpeciesId">The owned species that breeds it.</param>
/// <param name="Partner">Whether the parent needs a Ditto, and whether the player owns one.</param>
internal sealed record ReadyBreeding(int ParentSpeciesId, BreedingPartner Partner);

/// <summary>
/// Identifies the partner a breeding parent needs.
/// </summary>
internal enum BreedingPartner
{
    /// <summary>
    /// The parent breeds with a Pokémon of its own egg group, so no Ditto is needed.
    /// </summary>
    Any,

    /// <summary>
    /// The parent is genderless or male only and needs a Ditto, which the player owns.
    /// </summary>
    Ditto,

    /// <summary>
    /// The parent is genderless or male only and needs a Ditto, which the player doesn't own.
    /// </summary>
    MissingDitto
}

/// <summary>
/// Finds the species the player can hatch now from the Pokémon they own.
/// </summary>
internal static class ReadyBreedings
{
    /// <summary>
    /// The national Pokédex number of Ditto.
    /// </summary>
    public const int Ditto = 132;

    /// <summary>
    /// Finds the first stages that aren't caught but that an owned Pokémon of their family can breed.
    /// </summary>
    /// <remarks>
    /// A parent in the Undiscovered egg group can't breed. A genderless or male-only parent needs a Ditto, and a parent
    /// that doesn't is preferred, then the earlier stage. Incense babies aren't told apart, as in the species index.
    /// </remarks>
    /// <param name="speciesIds">The species of the save.</param>
    /// <param name="getState">Gets how far the save has progressed with a species.</param>
    /// <param name="ownedSpeciesIds">The species the player owns now.</param>
    /// <param name="getChain">Gets the evolution family of a species in the save's game, or <see langword="null"/>.</param>
    /// <param name="getParent">
    /// Gets whether a species can breed and whether it needs a Ditto, or <see langword="null"/> when it can't breed.
    /// </param>
    /// <returns>The species ready to breed, by the species they hatch into.</returns>
    public static IReadOnlyDictionary<int, ReadyBreeding> Find(
        IEnumerable<int> speciesIds,
        Func<int, SpeciesProgressState> getState,
        IReadOnlySet<int> ownedSpeciesIds,
        Func<int, EvolutionChain?> getChain,
        Func<int, BreedingParent?> getParent)
    {
        ArgumentNullException.ThrowIfNull(speciesIds);
        ArgumentNullException.ThrowIfNull(getState);
        ArgumentNullException.ThrowIfNull(ownedSpeciesIds);
        ArgumentNullException.ThrowIfNull(getChain);
        ArgumentNullException.ThrowIfNull(getParent);

        var species = speciesIds.ToHashSet();
        var ownsDitto = ownedSpeciesIds.Contains(Ditto);
        var ready = new Dictionary<int, ReadyBreeding>();
        foreach (var ownedId in ownedSpeciesIds.Order())
        {
            if (getChain(ownedId) is not { } chain || getParent(ownedId) is not { } parent)
            {
                continue;
            }

            var partner = !parent.NeedsDitto ? BreedingPartner.Any : ownsDitto ? BreedingPartner.Ditto : BreedingPartner.MissingDitto;
            foreach (var root in chain.Stages.Where(stage => stage.Depth == 0))
            {
                if (!species.Contains(root.SpeciesId)
                    || getState(root.SpeciesId) == SpeciesProgressState.Caught
                    || ownedSpeciesIds.Contains(root.SpeciesId)
                    || (ready.TryGetValue(root.SpeciesId, out var found) && !IsBetter(partner, ownedId, found, chain)))
                {
                    continue;
                }

                ready[root.SpeciesId] = new ReadyBreeding(ownedId, partner);
            }
        }

        return ready;
    }

    // A parent that needs no Ditto, or whose Ditto the player owns, is better; otherwise the earlier stage is.
    private static bool IsBetter(BreedingPartner partner, int speciesId, ReadyBreeding found, EvolutionChain chain)
    {
        if (partner != found.Partner)
        {
            return partner < found.Partner;
        }

        var stages = chain.Stages.Select(stage => stage.SpeciesId).ToList();
        return stages.IndexOf(speciesId) < stages.IndexOf(found.ParentSpeciesId);
    }
}

/// <summary>
/// Describes how a species breeds.
/// </summary>
/// <param name="NeedsDitto">Whether the species is genderless or male only, so it breeds only with a Ditto.</param>
internal sealed record BreedingParent(bool NeedsDitto)
{
    /// <summary>
    /// Describes how a species breeds from its egg groups and gender ratio.
    /// </summary>
    /// <param name="eggGroups">The species' egg groups, or <see langword="null"/> when they aren't known.</param>
    /// <param name="genderRatio">The species' gender ratio, or <see langword="null"/> when it isn't known.</param>
    /// <returns>
    /// How the species breeds, or <see langword="null"/> when its egg groups aren't known or include Undiscovered. A
    /// species whose gender ratio isn't known is treated as one that needs a Ditto, as in the species index.
    /// </returns>
    public static BreedingParent? Create(SpeciesEggGroups? eggGroups, GenderRatio? genderRatio) =>
        eggGroups is null || eggGroups.All.Contains(EggGroup.Undiscovered)
            ? null
            : new BreedingParent(genderRatio?.FemaleFraction is null or 0m);
}
