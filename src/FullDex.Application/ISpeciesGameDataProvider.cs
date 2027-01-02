using FullDex.Domain;

namespace FullDex.Application;

/// <summary>
/// Provides species reference data as the save's game defines it, rather than as later games changed it.
/// </summary>
/// <remarks>
/// A game family can include games that disagree on a value, such as Deoxys in FireRed and LeafGreen. The save
/// doesn't say which of those games created it, so each method returns <see langword="null"/> when they disagree.
/// For a species whose regional form the game uses, such as Alolan Vulpix in Sun and Moon, the data is that form's.
/// </remarks>
public interface ISpeciesGameDataProvider
{
    /// <summary>
    /// Gets the base stats of a species in the save's game.
    /// </summary>
    /// <param name="speciesId">The stable national species identifier.</param>
    /// <param name="game">The family of the save's game, which selects that game's stats.</param>
    /// <returns>
    /// The base stats, or <see langword="null"/> when the game doesn't have the species or the games of the
    /// family disagree on its stats.
    /// </returns>
    SpeciesBaseStats? GetBaseStats(int speciesId, GameFamily game);

    /// <summary>
    /// Gets the types of a species in the save's game.
    /// </summary>
    /// <param name="speciesId">The stable national species identifier.</param>
    /// <param name="game">The family of the save's game, which selects that generation's types.</param>
    /// <returns>
    /// The types, or <see langword="null"/> when the game doesn't have the species or the games of the
    /// family disagree on its types.
    /// </returns>
    SpeciesTypes? GetTypes(int speciesId, GameFamily game);

    /// <summary>
    /// Gets the abilities of a species in the save's game.
    /// </summary>
    /// <param name="speciesId">The stable national species identifier.</param>
    /// <param name="game">The family of the save's game, which selects that game's abilities.</param>
    /// <returns>
    /// The abilities, or <see langword="null"/> when the game doesn't have the species or the games of the
    /// family disagree on its abilities.
    /// </returns>
    SpeciesAbilities? GetAbilities(int speciesId, GameFamily game);

    /// <summary>
    /// Gets the localized name of an ability from the text bundled with the provider, without a network request.
    /// </summary>
    /// <param name="abilityId">The ability identifier in the games' internal numbering.</param>
    /// <param name="languageCode">The two-letter code of the preferred language. English is used when the language has no text.</param>
    /// <returns>The ability name, or <see langword="null"/> when the provider has no ability with that identifier.</returns>
    string? GetAbilityName(int abilityId, string languageCode);

    /// <summary>
    /// Gets the catching and training values of a species in the save's game.
    /// </summary>
    /// <param name="speciesId">The stable national species identifier.</param>
    /// <param name="game">The family of the save's game, which selects that game's values.</param>
    /// <returns>
    /// The values, or <see langword="null"/> when the game doesn't have the species. A value the games of the
    /// family disagree on is <see langword="null"/>.
    /// </returns>
    SpeciesTrainingData? GetTrainingData(int speciesId, GameFamily game);

    /// <summary>
    /// Gets the gender ratio of a species in the save's game.
    /// </summary>
    /// <param name="speciesId">The stable national species identifier.</param>
    /// <param name="game">The family of the save's game, which selects that game's ratio.</param>
    /// <returns>
    /// The gender ratio, or <see langword="null"/> when the game doesn't have the species or the games of the
    /// family disagree on its ratio.
    /// </returns>
    GenderRatio? GetGenderRatio(int speciesId, GameFamily game);

    /// <summary>
    /// Gets the breeding data of a species in the save's game.
    /// </summary>
    /// <param name="speciesId">The stable national species identifier.</param>
    /// <param name="game">The family of the save's game, which selects that game's egg groups and step count.</param>
    /// <returns>
    /// The breeding data, or <see langword="null"/> when the game doesn't have the species. A value the games of the
    /// family disagree on is <see langword="null"/>.
    /// </returns>
    SpeciesBreedingData? GetBreedingData(int speciesId, GameFamily game);

    /// <summary>
    /// Gets the evolution family of a species in the save's game, limited to the species and methods that game has.
    /// </summary>
    /// <param name="speciesId">The stable national species identifier.</param>
    /// <param name="game">The family of the save's game, which selects that generation's evolutions.</param>
    /// <param name="languageCode">The two-letter code of the preferred language of item and move names. English is used when the language has no text.</param>
    /// <param name="saveGame">
    /// The single game that created the save, which limits the evolutions to that game's, such as Cosmoem's, or
    /// <see langword="null"/> for the evolutions of every game of the family.
    /// </param>
    /// <returns>The family, which has one stage for a species that doesn't evolve, or <see langword="null"/> when the game doesn't have the species.</returns>
    EvolutionChain? GetEvolutionChain(int speciesId, GameFamily game, string languageCode, SaveGame? saveGame = null);

    /// <summary>
    /// Gets the moves a species learns in the save's game.
    /// </summary>
    /// <param name="speciesId">The stable national species identifier.</param>
    /// <param name="game">The family of the save's game, which selects that game's learnset and move types.</param>
    /// <param name="languageCode">The two-letter code of the preferred language of move names. English is used when the language has no text.</param>
    /// <returns>
    /// The learnset, or <see langword="null"/> when the game doesn't have the species. A learn method the games of the
    /// family disagree on is <see langword="null"/>.
    /// </returns>
    SpeciesLearnset? GetLearnset(int speciesId, GameFamily game, string languageCode);

    /// <summary>
    /// Gets the areas and encounter methods where a species is found in the save's game.
    /// </summary>
    /// <param name="speciesId">The stable national species identifier.</param>
    /// <param name="game">The family of the save's game, which selects that game's encounters.</param>
    /// <param name="languageCode">The two-letter code of the preferred language of area and game names. English is used when the language has no text.</param>
    /// <param name="saveGame">
    /// The single game that created the save, which limits the locations to that game's encounters, or
    /// <see langword="null"/> for the encounters of every game of the family.
    /// </param>
    /// <returns>
    /// The locations, which are empty when the species can't be found in the game, or <see langword="null"/> when the
    /// game doesn't have the species.
    /// </returns>
    IReadOnlyList<SpeciesLocation>? GetLocations(int speciesId, GameFamily game, string languageCode, SaveGame? saveGame = null);

    /// <summary>
    /// Returns a value indicating whether an event distribution, such as a Mystery Gift, gives a species to the save's game.
    /// </summary>
    /// <param name="speciesId">The stable national species identifier.</param>
    /// <param name="game">The family of the save's game.</param>
    /// <param name="saveGame">
    /// The single game that created the save, which limits the events to that game's, or <see langword="null"/> for the
    /// events of every game of the family.
    /// </param>
    /// <returns>
    /// <see langword="true"/> when a known event distributes the species to the game. Events the provider has no record
    /// of, such as those of Gold, Silver, and Crystal, return <see langword="false"/>.
    /// </returns>
    bool HasEvent(int speciesId, GameFamily game, SaveGame? saveGame = null);

    /// <summary>
    /// Returns a value indicating whether the save's game gives a species, or an earlier stage of its family, only in ways
    /// that can never be shiny, such as Mewtwo in X and Y.
    /// </summary>
    /// <param name="speciesId">The stable national species identifier.</param>
    /// <param name="game">The family of the save's game.</param>
    /// <param name="saveGame">
    /// The single game that created the save, which limits the check to that game's encounters, or <see langword="null"/>
    /// for the encounters of every game of the family.
    /// </param>
    /// <returns>
    /// <see langword="true"/> when the game has the species but never as a shiny Pokémon. A shiny one may still come from
    /// another game or an event, which this check leaves out. <see langword="false"/> also when the game doesn't give the
    /// species at all.
    /// </returns>
    bool IsShinyLocked(int speciesId, GameFamily game, SaveGame? saveGame = null);

    /// <summary>
    /// Gets the regional form the save's game uses for a species, whose data every other method returns.
    /// </summary>
    /// <param name="speciesId">The stable national species identifier.</param>
    /// <param name="game">The family of the save's game.</param>
    /// <returns>
    /// The regional form, such as Alolan Rattata in Sun and Moon, or <see langword="null"/> when the game uses the
    /// regular form.
    /// </returns>
    RegionalForm? GetRegionalForm(int speciesId, GameFamily game);

    /// <summary>
    /// Gets the localized name of a species' form from the text bundled with the provider, without a network request.
    /// </summary>
    /// <param name="speciesId">The stable national species identifier.</param>
    /// <param name="form">The form number, as <see cref="SpeciesForms.Forms"/> lists it.</param>
    /// <param name="game">The family of the save's game, whose generation names some forms differently, such as Pikachu's.</param>
    /// <param name="languageCode">The two-letter code of the preferred language. English is used when the language has no text.</param>
    /// <returns>The form name, for example "Sandy Cloak" or "B", or <see langword="null"/> when the provider has no name for the form.</returns>
    string? GetFormName(int speciesId, int form, GameFamily game, string languageCode);

    /// <summary>
    /// Gets the schematic map of the save's region.
    /// </summary>
    /// <param name="game">The family of the save's game.</param>
    /// <returns>The map, or <see langword="null"/> when FullDex has no map of the region.</returns>
    RegionMap? GetRegionMap(GameFamily game);
}

/// <summary>
/// Contains the ability identifiers of a species in one game.
/// </summary>
/// <param name="Regular">The one or two abilities a species can have in the wild, first ability first.</param>
/// <param name="HiddenAbilityId">
/// The hidden ability, or <see langword="null"/> when the species has none or the game is older than Generation V.
/// </param>
/// <remarks>
/// Ability identifiers follow the games' internal numbering, which starts at 1 with Stench.
/// </remarks>
public sealed record SpeciesAbilities(IReadOnlyList<int> Regular, int? HiddenAbilityId)
{
    /// <inheritdoc />
    public bool Equals(SpeciesAbilities? other) =>
        other is not null && Regular.SequenceEqual(other.Regular) && HiddenAbilityId == other.HiddenAbilityId;

    /// <inheritdoc />
    public override int GetHashCode() => HashCode.Combine(Regular.Count, HiddenAbilityId);
}

/// <summary>
/// Contains the one or two types of a species in one game.
/// </summary>
/// <param name="Primary">The primary type.</param>
/// <param name="Secondary">The secondary type, or <see langword="null"/> for a single-type species.</param>
public sealed record SpeciesTypes(PokemonType Primary, PokemonType? Secondary = null)
{
    /// <summary>
    /// Gets the types in order, primary type first.
    /// </summary>
    public IReadOnlyList<PokemonType> All => Secondary is { } secondary ? [Primary, secondary] : [Primary];
}
