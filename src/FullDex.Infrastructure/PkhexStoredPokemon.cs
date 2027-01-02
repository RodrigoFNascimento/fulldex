using FullDex.Domain;
using PKHeX.Core;

namespace FullDex.Infrastructure;

/// <summary>
/// Reads the Pokémon a save holds in the places of the game that count as owned, with their held items, and the items
/// the save holds.
/// </summary>
/// <remarks>
/// <para>
/// PKHeX.Core unpacks every box of every supported game, including the boxes that Red, Blue, Yellow, Gold, Silver, and
/// Crystal keep in separate banks, and reports species by their national Pokédex number in every generation. The Day
/// Cares come from the save itself, two in Omega Ruby and Alpha Sapphire, and the other places from PKHeX.Core's extra
/// slots: the Route 5 Day Care of FireRed and LeafGreen, the Battle Box, Poké Pelago, and the Pokémon fused with Kyurem or
/// Necrozma.
/// </para>
/// <para>
/// The extra slots also hold the GTS, the Pokémon Global Link, the Pokéwalker, the Battle Agency's rentals, the egg of the
/// Gold, Silver, and Crystal Day Care, and a Pokémon a character holds during an event in X, Y, Omega Ruby, and Alpha
/// Sapphire. They don't count, because the player can't always take a Pokémon back from them or it isn't the player's.
/// Empty slots, eggs, and Pokémon whose data fails its checksum, such as a Generation III Bad Egg, are left out.
/// </para>
/// </remarks>
internal static class PkhexStoredPokemon
{
    /// <summary>
    /// Reads the Pokémon the player owns.
    /// </summary>
    /// <param name="save">The parsed save file.</param>
    /// <returns>The Pokémon in the game's order: the party, each box in order, then the other places.</returns>
    public static IReadOnlyList<StoredPokemon> Read(SaveFile save)
    {
        ArgumentNullException.ThrowIfNull(save);

        var pokemon = new List<StoredPokemon>();
        for (var slot = 0; slot < save.PartyCount; slot++)
        {
            Add(pokemon, save, save.GetPartySlotAtIndex(slot), StoragePlace.Party, 0, slot);
        }

        for (var box = 0; box < save.BoxCount; box++)
        {
            for (var slot = 0; slot < save.BoxSlotCount; slot++)
            {
                Add(pokemon, save, save.GetBoxSlotAtIndex(box, slot), StoragePlace.Box, box, slot);
            }
        }

        var dayCares = save switch
        {
            IDaycareMulti multi => Enumerable.Range(0, multi.DaycareCount).Select(index => multi[index]).ToArray(),
            IDaycareStorage single => [single],
            _ => []
        };
        for (var dayCare = 0; dayCare < dayCares.Length; dayCare++)
        {
            for (var slot = 0; slot < dayCares[dayCare].DaycareSlotCount; slot++)
            {
                if (dayCares[dayCare].IsDaycareOccupied(slot))
                {
                    var data = dayCares[dayCare].GetDaycareSlot(slot).Span.ToArray();
                    Add(pokemon, save, save.GetStoredSlot(data), StoragePlace.DayCare, dayCare, slot);
                }
            }
        }

        foreach (var extra in save.GetExtraSlots(all: true))
        {
            if (GetPlace(save, extra.Type) is { } place)
            {
                // The Route 5 Day Care follows the Four Island one.
                var group = place == StoragePlace.DayCare ? dayCares.Length : 0;
                Add(pokemon, save, extra.Read(save), place, group, extra.Slot);
            }
        }

        return pokemon;
    }

    private static StoragePlace? GetPlace(SaveFile save, StorageSlotType type) => type switch
    {
        // Gold, Silver, and Crystal keep the Day Care's egg in this slot; only FireRed and LeafGreen keep a Pokémon there.
        StorageSlotType.Daycare when save is SAV3FRLG => StoragePlace.DayCare,
        StorageSlotType.BattleBox => StoragePlace.BattleBox,
        StorageSlotType.Resort => StoragePlace.PokePelago,
        StorageSlotType.FusedKyurem => StoragePlace.FusedWithKyurem,
        StorageSlotType.FusedNecrozmaS or StorageSlotType.FusedNecrozmaM => StoragePlace.FusedWithNecrozma,
        _ => null
    };

    private static void Add(List<StoredPokemon> pokemon, SaveFile save, PKM stored, StoragePlace place, int group, int slot)
    {
        if (stored.Species is 0 || stored.Species > save.MaxSpeciesID || stored.IsEgg || !stored.ChecksumValid)
        {
            return;
        }

        // Generation I Pokémon keep their catch rate where later games keep the held item.
        var heldItem = save.Generation > 1 ? stored.HeldItem : 0;

        // PKHeX.Core reports a Generation I Pokémon as shiny when it would be shiny once traded to Generation II, but Red,
        // Blue, and Yellow don't show shiny Pokémon.
        var isShiny = save.Generation > 1 && stored.IsShiny;
        pokemon.Add(new StoredPokemon(stored.Species, stored.Form, place, group, slot, isShiny, heldItem));
    }

    /// <summary>
    /// Reads the items in the bag and in the PC's item storage.
    /// </summary>
    /// <param name="save">The parsed save file.</param>
    /// <returns>The count of each item, keyed by item identifier in the item numbering of the save's game.</returns>
    /// <remarks>The PC's items count because the player can take them out at any PC, as with the boxes' Pokémon.</remarks>
    public static IReadOnlyDictionary<int, int> ReadItems(SaveFile save)
    {
        ArgumentNullException.ThrowIfNull(save);

        var items = new Dictionary<int, int>();
        foreach (var item in save.Inventory.Pouches.SelectMany(pouch => pouch.Items))
        {
            if (item.Index > 0 && item.Count > 0)
            {
                items[item.Index] = items.GetValueOrDefault(item.Index) + item.Count;
            }
        }

        return items;
    }

    /// <summary>
    /// Reads the names the player gave the PC boxes.
    /// </summary>
    /// <param name="save">The parsed save file.</param>
    /// <returns>
    /// One name per box, in box order, with an empty name for a box whose name is blank or unreadable, or no names when
    /// the game's boxes can't be named.
    /// </returns>
    /// <remarks>
    /// A box the player never renamed may read as blank or as unused characters rather than the game's default name, so
    /// the caller shows its own default for an empty name.
    /// </remarks>
    public static IReadOnlyList<string> ReadBoxNames(SaveFile save)
    {
        ArgumentNullException.ThrowIfNull(save);

        // Red, Blue, and Yellow can't name their boxes, but PKHeX.Core reads them with its English default names.
        if (save is not (IBoxDetailName and IBoxDetailNameRead named))
        {
            return [];
        }

        return [.. Enumerable.Range(0, save.BoxCount).Select(box => CleanBoxName(named.GetBoxName(box)))];
    }

    // Unused characters read as U+FFFF in Generation IV and as nothing or spaces in other games.
    private static string CleanBoxName(string name) =>
        new string([.. name.Where(character => character != '￿' && !char.IsControl(character))]).Trim();
}
