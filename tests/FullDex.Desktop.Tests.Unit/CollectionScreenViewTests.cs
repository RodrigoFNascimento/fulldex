using System.Globalization;
using FullDex.Application;
using FullDex.Desktop.Resources;
using FullDex.Domain;
using NSubstitute;
using Xunit;

namespace FullDex.Desktop.Tests.Unit;

/// <summary>
/// Verifies the Collection screen: how many of each species the player owns, where they are, and the forms owned.
/// </summary>
public sealed class CollectionScreenViewTests
{
    private const int TotalSpecies = 420;
    private const int Burmy = 412;

    /// <summary>
    /// Verifies that each row counts the Pokémon of its species and names each place once, in the game's order.
    /// </summary>
    [Fact]
    public void Rows_count_the_pokemon_and_name_each_place_once()
    {
        // Arrange
        var viewModel = CreateViewModel();
        StoredPokemon[] stored =
        [
            new(2, 0, StoragePlace.Party),
            new(2, 0, StoragePlace.Box, 2, 4),
            new(2, 0, StoragePlace.Box, 2, 5),
            new(2, 0, StoragePlace.DayCare)
        ];

        // Act
        viewModel.ShowProgress(CreateResult(caught: [1, 2], stored));

        // Assert
        var row = viewModel.Collection.Rows.Single(row => row.SpeciesId == 2);
        Assert.Equal(4, row.OwnedCount);
        Assert.Equal("4", row.CountText);
        Assert.Equal(
            string.Join(" · ", UiText.CollectionPlaceParty, BoxName(3), UiText.CollectionPlaceDayCare),
            row.PlacesText);
        var notOwned = viewModel.Collection.Rows.Single(row => row.SpeciesId == 1);
        Assert.True(notOwned.IsNotOwned);
        Assert.Empty(notOwned.CountText);
        Assert.Empty(notOwned.PlacesText);
    }

    /// <summary>
    /// Verifies that the where column names three places and counts the others.
    /// </summary>
    [Fact]
    public void Where_column_counts_the_places_that_do_not_fit()
    {
        // Arrange
        var viewModel = CreateViewModel();
        StoredPokemon[] stored = [.. Enumerable.Range(0, 5).Select(box => new StoredPokemon(1, 0, StoragePlace.Box, box))];

        // Act
        viewModel.ShowProgress(CreateResult(caught: [1], stored));

        // Assert
        Assert.Equal(
            $"{BoxName(1)} · {BoxName(2)} · {BoxName(3)} {string.Format(CultureInfo.CurrentCulture, UiText.CollectionMoreFormat, 2)}",
            viewModel.Collection.Rows[0].PlacesText);
    }

    /// <summary>
    /// Verifies that the header counts the owned species of the view and the Pokémon the player owns.
    /// </summary>
    [Fact]
    public void Summary_counts_owned_species_and_pokemon()
    {
        // Arrange
        var viewModel = CreateViewModel();

        // Act
        viewModel.ShowProgress(CreateResult(caught: [1, 2, 3], [new(1, 0, StoragePlace.Party), new(3, 0, StoragePlace.Box), new(3, 0, StoragePlace.Box, 0, 1)]));

        // Assert
        Assert.Equal(
            string.Format(CultureInfo.CurrentCulture, UiText.CollectionSummaryFormat, 2, TotalSpecies, 3),
            viewModel.Collection.Summary);
    }

    /// <summary>
    /// Verifies that the Owned and Not owned buttons list the owned species or the others, whatever their marker.
    /// </summary>
    [Fact]
    public void Owned_and_not_owned_buttons_filter_the_rows()
    {
        // Arrange
        var viewModel = CreateViewModel();
        viewModel.ShowProgress(CreateResult(caught: [1, 2, 3], [new(1, 0, StoragePlace.Box), new(3, 0, StoragePlace.Box)]));
        var collection = viewModel.Collection;

        // Act
        collection.SelectedFilter = collection.Filters.Single(option => option.Value == CollectionFilter.Owned);
        var owned = collection.Rows.Select(row => row.SpeciesId).ToArray();
        collection.SelectedFilter = collection.Filters.Single(option => option.Value == CollectionFilter.NotOwned);
        var notOwned = collection.Rows.Select(row => row.SpeciesId).ToArray();

        // Assert
        Assert.Equal([1, 3], owned);
        Assert.Equal(TotalSpecies - 2, notOwned.Length);
        Assert.DoesNotContain(1, notOwned);
        Assert.Contains(2, notOwned);
        Assert.Equal(2, collection.SelectedRow?.SpeciesId);
    }

    /// <summary>
    /// Verifies that the search matches names the screen shows, and never a hidden name.
    /// </summary>
    [Fact]
    public void Search_never_matches_a_hidden_name()
    {
        // Arrange
        var viewModel = CreateViewModel();
        viewModel.ShowProgress(CreateResult(caught: [1], []));

        // Act
        viewModel.Collection.SearchText = "Species 2";
        var hidden = viewModel.Collection.Rows.Count;
        viewModel.ShowUnseenSpecies = true;
        var revealed = viewModel.Collection.Rows.Select(row => row.SpeciesId).ToArray();

        // Assert
        Assert.Equal(0, hidden);
        Assert.Contains(2, revealed);
    }

    /// <summary>
    /// Verifies the panel's notes for a species the player doesn't own, which follow its marker.
    /// </summary>
    [Fact]
    public void Panel_explains_why_the_player_has_none()
    {
        // Arrange
        var viewModel = CreateViewModel();

        // Act
        viewModel.ShowProgress(CreateResult(caught: [1], [], seen: [2]));

        // Assert
        var rows = viewModel.Collection.Rows;
        Assert.Equal(string.Format(CultureInfo.CurrentCulture, UiText.CollectionCaughtNotHeldFormat, "Species 1"), rows[0].NotOwnedNote);
        Assert.Equal(string.Format(CultureInfo.CurrentCulture, UiText.CollectionNotCaughtFormat, "Species 2"), rows[1].NotOwnedNote);
        Assert.Equal(UiText.CollectionNotSeen, rows[2].NotOwnedNote);
        Assert.Equal(UiText.UnknownSpeciesName, rows[2].Species.DisplayName);
        Assert.Equal(UiText.CollectionYouHaveNone, rows[0].HaveText);
    }

    /// <summary>
    /// Verifies that a reload updates the rows and keeps the search, the button, and the selected species.
    /// </summary>
    [Fact]
    public void Reloading_updates_the_rows_and_keeps_the_selection()
    {
        // Arrange
        var viewModel = CreateViewModel();
        viewModel.ShowProgress(CreateResult(caught: [1, 2], [new(1, 0, StoragePlace.Box)]));
        viewModel.Collection.SelectedRow = viewModel.Collection.Rows.Single(row => row.SpeciesId == 2);

        // Act
        viewModel.ReloadProgress(CreateResult(caught: [1, 2], [new(2, 0, StoragePlace.Box), new(2, 0, StoragePlace.Party)]));

        // Assert
        Assert.False(viewModel.Collection.Rows.Single(row => row.SpeciesId == 1).IsOwned);
        Assert.Equal(2, viewModel.Collection.SelectedRow?.SpeciesId);
        Assert.Equal(2, viewModel.Collection.SelectedRow?.OwnedCount);
    }

    /// <summary>
    /// Verifies that every save offers the Collection screen, and that opening a species shows it in the Pokédex.
    /// </summary>
    [Fact]
    public void Collection_screen_opens_a_species_in_the_pokedex()
    {
        // Arrange
        var viewModel = CreateViewModel();
        viewModel.ShowProgress(CreateResult(caught: [5], [new(5, 0, StoragePlace.Box)]));
        viewModel.ShowsCollection = true;
        var shownCollection = viewModel.ShowsCollection && !viewModel.ShowsPokedex;

        // Act
        var opened = viewModel.OpenInPokedex(5);

        // Assert
        Assert.True(viewModel.HasNavigation);
        Assert.True(shownCollection);
        Assert.True(opened);
        Assert.True(viewModel.ShowsPokedex);
        Assert.False(viewModel.ShowsCollection);
        Assert.Equal(5, viewModel.SelectedSpecies?.SpeciesId);
    }

    /// <summary>
    /// Verifies the Where it is lines: the party, a box by the name the player gave it with its row and column, the form,
    /// whether the Pokémon is shiny, and the Day Care.
    /// </summary>
    [Fact]
    public void Where_it_is_names_the_box_the_slot_the_form_and_shiny()
    {
        // Arrange
        var collection = new CollectionViewModel();
        var burmy = new SpeciesStateViewModel(Burmy, "Burmy", SpeciesProgressState.Caught);
        var forms = new SpeciesForms([0, 1, 2], new HashSet<int> { 0, 1, 2 });
        var progress = CreateProgress([Burmy], [
            new(Burmy, 0, StoragePlace.Party),
            new(Burmy, 1, StoragePlace.Box, 1, 7, IsShiny: true),
            new(Burmy, 0, StoragePlace.Box, 2, 0),
            new(Burmy, 1, StoragePlace.DayCare)
        ]) with
        {
            Forms = new Dictionary<int, SpeciesForms> { [Burmy] = forms },
            BoxNames = ["", "Bugs", ""]
        };

        // Act
        collection.Show([burmy], progress, GameFamily.DiamondPearl, (_, form) => form switch { 0 => "Plant Cloak", 1 => "Sandy Cloak", _ => "Trash Cloak" });

        // Assert
        var row = Assert.Single(collection.Rows);
        Assert.Equal(
            [
                new CollectionPlace(UiText.WhereParty, "Plant Cloak"),
                new CollectionPlace("Bugs", $"{GridSlot(2, 2)} · Sandy Cloak · {UiText.CollectionShiny}"),
                new CollectionPlace(BoxName(3), $"{GridSlot(1, 1)} · Plant Cloak"),
                new CollectionPlace(UiText.WhereDayCare, "Sandy Cloak")
            ],
            row.Places);
        Assert.Equal(string.Format(CultureInfo.CurrentCulture, UiText.CollectionFormsFormat, 2, 3), row.FormsText);
        Assert.Equal(
            $"{string.Format(CultureInfo.CurrentCulture, UiText.CollectionYouHaveFormat, 4)} · {row.FormsText}",
            row.HaveText);
    }

    /// <summary>
    /// Verifies that a species whose forms the game doesn't record names no form, and that Gold, Silver, and Crystal
    /// boxes count their slots as a list.
    /// </summary>
    [Fact]
    public void Generation_two_boxes_count_slots_as_a_list()
    {
        // Arrange
        var collection = new CollectionViewModel();
        var togepi = new SpeciesStateViewModel(175, "Togepi", SpeciesProgressState.Caught);

        // Act
        collection.Show([togepi], CreateProgress([175], [new(175, 0, StoragePlace.Box, 0, 11)]), GameFamily.Crystal, (_, _) => "Togepi");

        // Assert
        Assert.Equal([new CollectionPlace(BoxName(1), string.Format(CultureInfo.CurrentCulture, UiText.OrdinalOtherFormat, 12))], collection.Rows[0].Places);
        Assert.Empty(collection.Rows[0].FormsText);
    }

    /// <summary>
    /// Verifies that the second Day Care of FireRed and LeafGreen is the one on Route 5.
    /// </summary>
    [Fact]
    public void Second_day_care_of_firered_and_leafgreen_is_named_route_5()
    {
        // Arrange
        var collection = new CollectionViewModel();
        var eevee = new SpeciesStateViewModel(133, "Eevee", SpeciesProgressState.Caught);

        // Act
        collection.Show([eevee], CreateProgress([133], [new(133, 0, StoragePlace.DayCare, 1)]), GameFamily.FireRedLeafGreen, (_, _) => null);

        // Assert
        Assert.Equal([new CollectionPlace(UiText.WhereRoute5DayCare, string.Empty)], collection.Rows[0].Places);
    }

    /// <summary>
    /// Verifies that the panel lists each form the game records with how many the player has, dims the forms the player
    /// doesn't own, and hides a form that isn't seen unless the player owns one.
    /// </summary>
    [Fact]
    public void Panel_lists_the_forms_with_how_many_the_player_has()
    {
        // Arrange
        var viewModel = CreateViewModelWithForms();
        var result = CreateResult(caught: [Burmy], [
            new(Burmy, 0, StoragePlace.Party),
            new(Burmy, 0, StoragePlace.Box, 1, 2),
            new(Burmy, 2, StoragePlace.Box, 1, 3)
        ]);
        result = result with
        {
            Progress = result.Progress with
            {
                Forms = new Dictionary<int, SpeciesForms> { [Burmy] = new([0, 1, 2], new HashSet<int> { 0 }) }
            }
        };

        // Act
        viewModel.ShowProgress(result);
        viewModel.Collection.SelectedRow = viewModel.Collection.Rows.Single(row => row.SpeciesId == Burmy);

        // Assert
        var forms = viewModel.CollectionForms.Forms;
        Assert.True(viewModel.CollectionForms.HasForms);
        Assert.Equal(["Plant Cloak", UiText.UnknownSpeciesName, "Trash Cloak"], forms.Select(form => form.DisplayName));
        Assert.Equal([2, 0, 1], forms.Select(form => form.OwnedCount));
        Assert.Equal([false, true, false], forms.Select(form => form.IsNotOwned));
        Assert.Equal(
            [
                string.Format(CultureInfo.CurrentCulture, UiText.CollectionYouHaveFormat, 2),
                UiText.CollectionYouHaveNone,
                string.Format(CultureInfo.CurrentCulture, UiText.CollectionYouHaveFormat, 1)
            ],
            forms.Select(form => form.OwnedText));
        Assert.EndsWith(forms[0].OwnedText, forms[0].AccessibleName, StringComparison.Ordinal);
    }

    /// <summary>
    /// Verifies that the panel lists no forms for a species hidden as ?????, or one whose forms the game doesn't record,
    /// and that the Forms tab doesn't say how many of a form the player has.
    /// </summary>
    [Fact]
    public void Panel_lists_no_forms_for_hidden_species_or_species_without_forms()
    {
        // Arrange
        var viewModel = CreateViewModelWithForms();
        var result = CreateResult(caught: [1], [new(1, 0, StoragePlace.Party)]);
        result = result with
        {
            Progress = result.Progress with
            {
                Forms = new Dictionary<int, SpeciesForms> { [Burmy] = new([0, 1, 2], new HashSet<int>()) }
            }
        };
        viewModel.ShowProgress(result);

        // Act
        viewModel.Collection.SelectedRow = viewModel.Collection.Rows.Single(row => row.SpeciesId == Burmy);
        var hidden = viewModel.CollectionForms.HasForms;
        viewModel.Collection.SelectedRow = viewModel.Collection.Rows.Single(row => row.SpeciesId == 1);
        var withoutForms = viewModel.CollectionForms.HasForms;
        viewModel.Collection.SelectedRow = viewModel.Collection.Rows.Single(row => row.SpeciesId == Burmy);
        viewModel.ShowUnseenSpecies = true;
        viewModel.SelectedSpecies = viewModel.Species.Single(species => species.SpeciesId == Burmy);

        // Assert
        Assert.False(hidden);
        Assert.False(withoutForms);
        Assert.Equal(["Plant Cloak", "Sandy Cloak", "Trash Cloak"], viewModel.CollectionForms.Forms.Select(form => form.DisplayName));
        Assert.All(viewModel.FormsTab.Forms, form => Assert.False(form.ShowsOwned));
    }

    /// <summary>
    /// Verifies that ordinals pick the format of their last digits, with 11 to 13 as exceptions.
    /// </summary>
    [Theory]
    [InlineData(1, nameof(UiText.OrdinalOneFormat))]
    [InlineData(2, nameof(UiText.OrdinalTwoFormat))]
    [InlineData(3, nameof(UiText.OrdinalFewFormat))]
    [InlineData(4, nameof(UiText.OrdinalOtherFormat))]
    [InlineData(11, nameof(UiText.OrdinalOtherFormat))]
    [InlineData(12, nameof(UiText.OrdinalOtherFormat))]
    [InlineData(13, nameof(UiText.OrdinalOtherFormat))]
    [InlineData(21, nameof(UiText.OrdinalOneFormat))]
    public void Formats_ordinals(int number, string formatKey)
    {
        // Arrange
        var expected = string.Format(CultureInfo.CurrentCulture, UiText.Get(formatKey), number);

        // Act
        var ordinal = StoredPokemonPlaces.FormatOrdinal(number);

        // Assert
        Assert.Equal(expected, ordinal);
    }

    private static string BoxName(int number) => string.Format(CultureInfo.CurrentCulture, UiText.BoxDefaultNameFormat, number);

    private static string GridSlot(int row, int column) => string.Format(CultureInfo.CurrentCulture, UiText.BoxSlotGridFormat, row, column);

    private static MainWindowViewModel CreateViewModel()
    {
        var names = Substitute.For<ISpeciesNameProvider>();
        names.GetName(Arg.Any<int>()).Returns(call => $"Species {call.Arg<int>()}");
        return new MainWindowViewModel(names);
    }

    private static MainWindowViewModel CreateViewModelWithForms()
    {
        var names = Substitute.For<ISpeciesNameProvider>();
        names.GetName(Arg.Any<int>()).Returns(call => call.Arg<int>() == Burmy ? "Burmy" : $"Species {call.Arg<int>()}");
        var gameDataProvider = Substitute.For<ISpeciesGameDataProvider>();
        string[] cloaks = ["Plant Cloak", "Sandy Cloak", "Trash Cloak"];
        for (var form = 0; form < cloaks.Length; form++)
        {
            gameDataProvider.GetFormName(Burmy, form, GameFamily.DiamondPearl, Arg.Any<string>()).Returns(cloaks[form]);
        }

        return new MainWindowViewModel(names, gameDataProvider: gameDataProvider);
    }

    private static PokedexProgress CreateProgress(int[] caught, StoredPokemon[] stored, int[]? seen = null)
    {
        var caughtSpecies = caught.ToHashSet();
        var seenSpecies = caughtSpecies.Union(seen ?? []).ToHashSet();
        return new PokedexProgress(seenSpecies.Count, caughtSpecies.Count, TotalSpecies, seenSpecies, caughtSpecies)
        {
            StoredPokemon = stored
        };
    }

    private static SaveFileReadResult CreateResult(int[] caught, StoredPokemon[] stored, int[]? seen = null) =>
        new(
            SaveFileKind.NintendoDs,
            CreateProgress(caught, stored, seen),
            GameFamily.DiamondPearl,
            null,
            new SaveIdentity(SaveFileKind.NintendoDs, GameFamily.DiamondPearl, "Lucas", 1));
}
