using System.Globalization;
using FullDex.Desktop.Resources;
using FullDex.Domain;

namespace FullDex.Desktop;

/// <summary>
/// Describes where the player keeps a Pokémon, in the words the Collection screen shows.
/// </summary>
/// <param name="boxNames">The box names as the player set them, with an empty name for a box that keeps its default name.</param>
/// <param name="game">The save's game, which decides how box slots are counted and which Day Care is which.</param>
/// <param name="saveName">
/// The save's name, which starts each place in All my games, for example "LeafGreen", or <see langword="null"/> when
/// one save is shown.
/// </param>
internal sealed class StoredPokemonPlaces(IReadOnlyList<string> boxNames, GameFamily? game, string? saveName = null)
{
    // Red, Blue, Yellow, Gold, Silver, and Crystal keep each box as a list of 20, and later games as a grid of 6 by 5.
    private const int BoxColumns = 6;

    /// <summary>
    /// Gets the short name of the place that holds a Pokémon, for the Collection list's where column, for example
    /// "Party" or "Box 3", or "LeafGreen: Box 3" in All my games.
    /// </summary>
    /// <param name="pokemon">The stored Pokémon.</param>
    /// <returns>The place's short name.</returns>
    public string GetShortName(StoredPokemon pokemon)
    {
        ArgumentNullException.ThrowIfNull(pokemon);

        var place = pokemon.Place switch
        {
            StoragePlace.Party => UiText.CollectionPlaceParty,
            StoragePlace.Box => GetBoxName(pokemon.Group),
            StoragePlace.DayCare => UiText.CollectionPlaceDayCare,
            StoragePlace.BattleBox => UiText.CollectionPlaceBattleBox,
            StoragePlace.PokePelago => UiText.CollectionPlacePokePelago,
            _ => UiText.CollectionPlaceFused
        };
        // The column joins places with " · ", so a colon ties each place to its save.
        return saveName is null ? place : string.Format(CultureInfo.CurrentCulture, UiText.CollectionSavePlaceShortFormat, saveName, place);
    }

    /// <summary>
    /// Describes where a Pokémon is, for the Collection panel's Where it is list.
    /// </summary>
    /// <param name="pokemon">The stored Pokémon.</param>
    /// <param name="formName">The name of its form, or <see langword="null"/> when the form isn't worth naming.</param>
    /// <returns>
    /// The place, for example "Box 7", or "LeafGreen · Box 7" in All my games, and the details, for example
    /// "row 2, column 6 · Sandy Cloak · Shiny".
    /// </returns>
    public CollectionPlace Describe(StoredPokemon pokemon, string? formName)
    {
        ArgumentNullException.ThrowIfNull(pokemon);

        var details = new List<string>();
        if (pokemon.Place == StoragePlace.Box)
        {
            details.Add(GetBoxSlot(pokemon.Slot));
        }

        if (formName is not null)
        {
            details.Add(formName);
        }

        if (pokemon.IsShiny)
        {
            details.Add(UiText.CollectionShiny);
        }

        var title = saveName is null
            ? GetTitle(pokemon)
            : string.Format(CultureInfo.CurrentCulture, UiText.CollectionSavePlaceFormat, saveName, GetTitle(pokemon));
        return new CollectionPlace(title, string.Join(" · ", details));
    }

    private string GetTitle(StoredPokemon pokemon) => pokemon.Place switch
    {
        StoragePlace.Party => UiText.WhereParty,
        StoragePlace.Box => GetBoxName(pokemon.Group),
        StoragePlace.DayCare when pokemon.Group == 1 && game == GameFamily.FireRedLeafGreen => UiText.WhereRoute5DayCare,
        StoragePlace.DayCare when pokemon.Group == 1 && game == GameFamily.OmegaRubyAlphaSapphire => UiText.WhereBattleResortDayCare,
        StoragePlace.DayCare => UiText.WhereDayCare,
        StoragePlace.BattleBox => UiText.WhereBattleBox,
        StoragePlace.PokePelago => UiText.WherePokePelago,
        StoragePlace.FusedWithKyurem => UiText.WhereFusedWithKyurem,
        _ => UiText.WhereFusedWithNecrozma
    };

    private string GetBoxName(int box) => box < boxNames.Count && boxNames[box].Length > 0
        ? boxNames[box]
        : string.Format(CultureInfo.CurrentCulture, UiText.BoxDefaultNameFormat, box + 1);

    private string GetBoxSlot(int slot) => game?.GetGeneration() <= 2
        ? FormatOrdinal(slot + 1)
        : string.Format(CultureInfo.CurrentCulture, UiText.BoxSlotGridFormat, (slot / BoxColumns) + 1, (slot % BoxColumns) + 1);

    /// <summary>
    /// Formats a position as an ordinal, for example "12th" in English or "12.º" in Spanish.
    /// </summary>
    /// <param name="number">The position, counting from 1.</param>
    /// <returns>The ordinal.</returns>
    internal static string FormatOrdinal(int number)
    {
        var format = (number % 100) is >= 11 and <= 13
            ? UiText.OrdinalOtherFormat
            : (number % 10) switch
            {
                1 => UiText.OrdinalOneFormat,
                2 => UiText.OrdinalTwoFormat,
                3 => UiText.OrdinalFewFormat,
                _ => UiText.OrdinalOtherFormat
            };
        return string.Format(CultureInfo.CurrentCulture, format, number);
    }
}

/// <summary>
/// Describes where one Pokémon of the selected species is, as a line of the Collection panel's Where it is list.
/// </summary>
/// <param name="Title">The place, for example "In the party" or the box's name.</param>
/// <param name="Detail">The slot, the form, and whether it's shiny, or an empty string when there's nothing to add.</param>
internal sealed record CollectionPlace(string Title, string Detail)
{
    /// <summary>
    /// Gets a value indicating whether the line has details below the place.
    /// </summary>
    public bool HasDetail => Detail.Length > 0;

    /// <summary>
    /// Gets the line as a screen reader announces it.
    /// </summary>
    public string AccessibleName => HasDetail ? $"{Title}, {Detail}" : Title;
}
