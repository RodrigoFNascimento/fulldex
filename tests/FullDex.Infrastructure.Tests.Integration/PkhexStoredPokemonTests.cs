using FullDex.Domain;
using FullDex.Infrastructure.Tests.Integration.Fixtures;
using PKHeX.Core;
using Xunit;

namespace FullDex.Infrastructure.Tests.Integration;

/// <summary>
/// Verifies the Pokémon read from the places of a save that count as owned.
/// </summary>
public sealed class PkhexStoredPokemonTests
{
    /// <summary>
    /// Verifies that a Red or Blue save reports the Pokémon in a box other than the current one.
    /// </summary>
    [Fact]
    public async Task Reads_the_boxes_of_a_red_or_blue_save()
    {
        // Arrange
        var parser = new PkhexSaveFileParser();
        var save = SyntheticGameBoySaves.Create(isYellow: false);
        save.SetBoxSlotAtIndex(CreatePokemon(save, Species.Kadabra), 3, 0);
        save.SetBoxSlotAtIndex(CreatePokemon(save, Species.Pikachu), 3, 1);
        await using var saveFile = new MemoryStream(SyntheticGameBoySaves.Write(save));

        // Act
        var result = await parser.ParseAsync(saveFile, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(
            [
                new StoredPokemon((int)Species.Kadabra, 0, StoragePlace.Box, 3, 0),
                new StoredPokemon((int)Species.Pikachu, 0, StoragePlace.Box, 3, 1)
            ],
            result.Progress.StoredPokemon);
    }

    /// <summary>
    /// Verifies that a Gold, Silver, or Crystal save reports the Pokémon in its boxes, which are lists with no gaps, so a
    /// Pokémon put in the third slot of an empty box is its first.
    /// </summary>
    [Fact]
    public async Task Reads_the_boxes_of_a_crystal_save()
    {
        // Arrange
        var parser = new PkhexSaveFileParser();
        var save = SyntheticGameBoySaves.CreateGameBoyColor(isCrystal: true);
        save.SetBoxSlotAtIndex(CreatePokemon(save, Species.Chikorita), 5, 2);
        await using var saveFile = new MemoryStream(SyntheticGameBoySaves.Write(save));

        // Act
        var result = await parser.ParseAsync(saveFile, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal([new StoredPokemon((int)Species.Chikorita, 0, StoragePlace.Box, 5, 0)], result.Progress.StoredPokemon);
    }

    /// <summary>
    /// Verifies that the party comes first, then the boxes in order, then the Day Care.
    /// </summary>
    [Fact]
    public void Lists_the_places_in_the_game_order()
    {
        // Arrange
        var save = new SAV4HGSS();
        save.SetBoxSlotAtIndex(CreatePokemon(save, Species.Togepi), 1, 4);
        save.SetBoxSlotAtIndex(CreatePokemon(save, Species.Unown, form: 5), 0, 0);
        save.SetPartySlotAtIndex(CreatePokemon(save, Species.Cyndaquil), 0);
        PutInDayCare(save, CreatePokemon(save, Species.Ditto), 1);

        // Act
        var pokemon = PkhexStoredPokemon.Read(save);

        // Assert
        Assert.Equal(
            [
                new StoredPokemon((int)Species.Cyndaquil, 0, StoragePlace.Party, 0, 0),
                new StoredPokemon((int)Species.Unown, 5, StoragePlace.Box, 0, 0),
                new StoredPokemon((int)Species.Togepi, 0, StoragePlace.Box, 1, 4),
                new StoredPokemon((int)Species.Ditto, 0, StoragePlace.DayCare, 0, 1)
            ],
            pokemon);
    }

    /// <summary>
    /// Verifies that a Red or Blue save reports the Pokémon in its one-slot Day Care.
    /// </summary>
    [Fact]
    public void Reads_the_day_care_of_a_red_or_blue_save()
    {
        // Arrange
        var save = SyntheticGameBoySaves.Create(isYellow: false);
        PutInDayCare(save, CreatePokemon(save, Species.Eevee), 0);

        // Act
        var pokemon = PkhexStoredPokemon.Read(save);

        // Assert
        Assert.Equal([new StoredPokemon((int)Species.Eevee, 0, StoragePlace.DayCare, 0, 0)], pokemon);
    }

    /// <summary>
    /// Verifies that Omega Ruby and Alpha Sapphire report both Day Cares, the Battle Resort one second.
    /// </summary>
    [Fact]
    public void Reads_both_day_cares_of_omega_ruby_and_alpha_sapphire()
    {
        // Arrange
        var save = new SAV6AO();
        var dayCares = (IDaycareMulti)save;
        PutInDayCare(dayCares[0], CreatePokemon(save, Species.Treecko), 0);
        PutInDayCare(dayCares[1], CreatePokemon(save, Species.Mudkip), 1);

        // Act
        var pokemon = PkhexStoredPokemon.Read(save);

        // Assert
        Assert.Equal(
            [
                new StoredPokemon((int)Species.Treecko, 0, StoragePlace.DayCare, 0, 0),
                new StoredPokemon((int)Species.Mudkip, 0, StoragePlace.DayCare, 1, 1)
            ],
            pokemon);
    }

    /// <summary>
    /// Verifies that a Black 2 or White 2 save reports its Battle Box and the Pokémon fused with Kyurem.
    /// </summary>
    [Fact]
    public void Reads_the_battle_box_and_the_fused_pokemon()
    {
        // Arrange
        var save = new SAV5B2W2();
        var reshiram = CreatePokemon(save, Species.Reshiram);
        reshiram.WriteEncryptedDataStored(save.Forest.Fused.Span);
        var lucario = CreatePokemon(save, Species.Lucario);
        lucario.WriteEncryptedDataStored(save.BattleBox[2].Span);

        // Act
        var pokemon = PkhexStoredPokemon.Read(save);

        // Assert
        Assert.Contains(new StoredPokemon((int)Species.Reshiram, 0, StoragePlace.FusedWithKyurem, 0, 0), pokemon);
        Assert.Contains(new StoredPokemon((int)Species.Lucario, 0, StoragePlace.BattleBox, 0, 2), pokemon);
        Assert.Equal(2, pokemon.Count);
    }

    /// <summary>
    /// Verifies that a Sun or Moon save reports the Pokémon at Poké Pelago.
    /// </summary>
    [Fact]
    public void Reads_poke_pelago()
    {
        // Arrange
        var save = new SAV7SM();
        CreatePokemon(save, Species.Rowlet).WriteEncryptedDataStored(save.ResortSave[4].Span);

        // Act
        var pokemon = PkhexStoredPokemon.Read(save);

        // Assert
        Assert.Equal([new StoredPokemon((int)Species.Rowlet, 0, StoragePlace.PokePelago, 0, 4)], pokemon);
    }

    /// <summary>
    /// Verifies that a Pokémon uploaded to the GTS doesn't count, because the online service has closed.
    /// </summary>
    [Fact]
    public void Leaves_out_the_gts()
    {
        // Arrange
        var save = new SAV5B2W2();
        CreatePokemon(save, Species.Zorua).WriteEncryptedDataStored(save.GTS.Upload.Span);

        // Act
        var pokemon = PkhexStoredPokemon.Read(save);

        // Assert
        Assert.Empty(pokemon);
    }

    /// <summary>
    /// Verifies that an egg isn't counted, because it hasn't hatched.
    /// </summary>
    [Fact]
    public void Leaves_out_eggs()
    {
        // Arrange
        var save = new SAV5B2W2();
        var egg = CreatePokemon(save, Species.Riolu);
        egg.IsEgg = true;
        egg.RefreshChecksum();
        save.SetBoxSlotAtIndex(egg, 0, 0);
        save.SetBoxSlotAtIndex(CreatePokemon(save, Species.Lucario), 0, 1);

        // Act
        var pokemon = PkhexStoredPokemon.Read(save);

        // Assert
        Assert.Equal([new StoredPokemon((int)Species.Lucario, 0, StoragePlace.Box, 0, 1)], pokemon);
    }

    /// <summary>
    /// Verifies that a Pokémon whose data fails its checksum, such as a Bad Egg, isn't counted.
    /// </summary>
    [Fact]
    public void Leaves_out_pokemon_that_fail_their_checksum()
    {
        // Arrange
        var save = new SAV3E();
        save.SetBoxSlotAtIndex(CreatePokemon(save, Species.Treecko), 0, 0);
        save.SetBoxSlotAtIndex(CreatePokemon(save, Species.Mudkip), 0, 1);
        var corrupted = save.GetBoxSlotAtIndex(0, 1);
        corrupted.Data[0x20] ^= 0xFF;
        save.SetBoxSlotAtIndex(corrupted, 0, 1, EntityImportSettings.None);

        // Act
        var pokemon = PkhexStoredPokemon.Read(save);

        // Assert
        Assert.Equal([new StoredPokemon((int)Species.Treecko, 0, StoragePlace.Box, 0, 0)], pokemon);
    }

    /// <summary>
    /// Verifies that an Ultra Sun or Ultra Moon save reports a Pokémon's form, such as an Alolan form.
    /// </summary>
    [Fact]
    public void Reads_the_form_of_an_ultra_sun_or_ultra_moon_pokemon()
    {
        // Arrange
        var save = new SAV7USUM();
        save.SetBoxSlotAtIndex(CreatePokemon(save, Species.Vulpix, form: 1), 31, 29);

        // Act
        var pokemon = PkhexStoredPokemon.Read(save);

        // Assert
        Assert.Equal([new StoredPokemon((int)Species.Vulpix, 1, StoragePlace.Box, 31, 29)], pokemon);
    }

    /// <summary>
    /// Verifies that a shiny Pokémon is reported as shiny.
    /// </summary>
    [Fact]
    public void Reads_whether_a_pokemon_is_shiny()
    {
        // Arrange
        var save = new SAV4HGSS();
        var shiny = CreatePokemon(save, Species.Gyarados);
        shiny.SetShiny();
        shiny.RefreshChecksum();
        save.SetBoxSlotAtIndex(shiny, 0, 0);
        save.SetBoxSlotAtIndex(CreatePokemon(save, Species.Magikarp), 0, 1);

        // Act
        var pokemon = PkhexStoredPokemon.Read(save);

        // Assert
        Assert.Equal(
            [
                new StoredPokemon((int)Species.Gyarados, 0, StoragePlace.Box, 0, 0, IsShiny: true),
                new StoredPokemon((int)Species.Magikarp, 0, StoragePlace.Box, 0, 1)
            ],
            pokemon);
    }

    /// <summary>
    /// Verifies that a Red or Blue Pokémon isn't reported as shiny, even with the values that make it shiny once it's
    /// traded to Gold, Silver, or Crystal, because its own game doesn't show shiny Pokémon.
    /// </summary>
    [Fact]
    public void Red_and_blue_pokemon_are_not_shiny()
    {
        // Arrange
        var save = SyntheticGameBoySaves.Create(isYellow: false);
        var gyarados = CreatePokemon(save, Species.Gyarados);
        gyarados.IV_ATK = 15;
        gyarados.IV_DEF = 10;
        gyarados.IV_SPE = 10;
        gyarados.IV_SPA = 10;
        save.SetBoxSlotAtIndex(gyarados, 0, 0);

        // Act
        var pokemon = PkhexStoredPokemon.Read(save);

        // Assert
        var stored = Assert.Single(pokemon, stored => stored.SpeciesId == (int)Species.Gyarados);
        Assert.False(stored.IsShiny);
    }

    /// <summary>
    /// Verifies that each Pokémon comes with the item it holds.
    /// </summary>
    [Fact]
    public void Reads_the_held_items()
    {
        // Arrange
        const int metalCoat = 233;
        var save = new SAV4HGSS();
        var onix = CreatePokemon(save, Species.Onix);
        onix.HeldItem = metalCoat;
        onix.RefreshChecksum();
        save.SetPartySlotAtIndex(onix, 0);
        save.SetBoxSlotAtIndex(CreatePokemon(save, Species.Pikachu), 0, 0);

        // Act
        var pokemon = PkhexStoredPokemon.Read(save);

        // Assert
        Assert.Equal(
            [
                new StoredPokemon((int)Species.Onix, 0, StoragePlace.Party, 0, 0, HeldItemId: metalCoat),
                new StoredPokemon((int)Species.Pikachu, 0, StoragePlace.Box, 0, 0)
            ],
            pokemon);
    }

    /// <summary>
    /// Verifies that a Red or Blue Pokémon holds no item, because those games keep the catch rate where later games keep
    /// the held item.
    /// </summary>
    [Fact]
    public void Red_and_blue_pokemon_hold_no_items()
    {
        // Arrange
        var save = SyntheticGameBoySaves.Create(isYellow: false);
        var pikachu = (PK1)CreatePokemon(save, Species.Pikachu);
        pikachu.CatchRate = 190;
        save.SetBoxSlotAtIndex(pikachu, 0, 0);

        // Act
        var pokemon = PkhexStoredPokemon.Read(save);

        // Assert
        Assert.Equal(0, Assert.Single(pokemon).HeldItemId);
    }

    /// <summary>
    /// Verifies that a Crystal save reports the items in its bag and in the PC, in the Generation II numbering.
    /// </summary>
    [Fact]
    public async Task Reads_the_bag_and_pc_items_of_a_crystal_save()
    {
        // Arrange
        const int thunderStone = 23;
        const int metalCoat = 143;
        var parser = new PkhexSaveFileParser();
        var save = SyntheticGameBoySaves.CreateGameBoyColor(isCrystal: true);
        var bag = save.Inventory;
        bag.GetPouch(InventoryType.Items).GiveItem(bag, thunderStone, 2);
        bag.GetPouch(InventoryType.PCItems).GiveItem(bag, metalCoat, 1);
        bag.GetPouch(InventoryType.PCItems).GiveItem(bag, thunderStone, 1);
        bag.CopyTo(save);
        await using var saveFile = new MemoryStream(SyntheticGameBoySaves.Write(save));

        // Act
        var result = await parser.ParseAsync(saveFile, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(new Dictionary<int, int> { [thunderStone] = 3, [metalCoat] = 1 }, result.Progress.Items);
    }

    /// <summary>
    /// Verifies that the box names come as the player set them, with an empty name for a box left blank.
    /// </summary>
    [Fact]
    public void Reads_the_box_names()
    {
        // Arrange
        var save = new SAV5B2W2();
        ((IBoxDetailName)save).SetBoxName(1, "Legends");

        // Act
        var names = PkhexStoredPokemon.ReadBoxNames(save);

        // Assert
        Assert.Equal(save.BoxCount, names.Count);
        Assert.Equal(string.Empty, names[0]);
        Assert.Equal("Legends", names[1]);
    }

    /// <summary>
    /// Verifies that a Red or Blue save has no box names, because those games can't name their boxes.
    /// </summary>
    [Fact]
    public void Red_and_blue_have_no_box_names()
    {
        // Arrange
        var save = SyntheticGameBoySaves.Create(isYellow: false);

        // Act
        var names = PkhexStoredPokemon.ReadBoxNames(save);

        // Assert
        Assert.Empty(names);
    }

    private static PKM CreatePokemon(SaveFile save, Species species, byte form = 0)
    {
        var pokemon = save.BlankPKM;
        pokemon.Species = (ushort)species;
        pokemon.Form = form;
        pokemon.CurrentLevel = 5;

        // A blank Pokémon's personality value and trainer ID are all zeros, which makes it shiny.
        pokemon.SetUnshiny();
        pokemon.RefreshChecksum();
        return pokemon;
    }

    private static void PutInDayCare(IDaycareStorage dayCare, PKM pokemon, int slot)
    {
        pokemon.WriteEncryptedDataStored(dayCare.GetDaycareSlot(slot).Span);
        dayCare.SetDaycareOccupied(slot, true);
    }
}
