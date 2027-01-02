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
    private const int Eevee = 133;
    private const int Vaporeon = 134;
    private const int Jolteon = 135;
    private const int Mewtwo = 150;
    private const int Arceus = 493;
    private const int Victini = 494;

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
    /// Verifies that the Shiny toggle makes the header, the buttons, and the rows count only shiny Pokémon, and that
    /// turning it off counts every Pokémon again.
    /// </summary>
    [Fact]
    public void Shiny_toggle_counts_only_shiny_pokemon()
    {
        // Arrange
        var viewModel = CreateViewModel();
        viewModel.ShowProgress(CreateResult(caught: [1, 2], [
            new(1, 0, StoragePlace.Party),
            new(2, 0, StoragePlace.Party),
            new(2, 0, StoragePlace.Box, 2, 4, IsShiny: true)
        ]));
        var collection = viewModel.Collection;
        var before = collection.Summary;

        // Act
        collection.ShowsShinyOnly = true;
        var summary = collection.Summary;
        var shiny = collection.Rows.Single(row => row.SpeciesId == 2);
        collection.SelectedFilter = collection.Filters.Single(filter => filter.Value == CollectionFilter.Owned);
        var owned = collection.Rows.Select(row => row.SpeciesId).ToArray();
        collection.SelectedFilter = collection.Filters.Single(filter => filter.Value == CollectionFilter.NotOwned);
        var notOwned = collection.Rows.Select(row => row.SpeciesId).ToArray();
        collection.ShowsShinyOnly = false;

        // Assert
        Assert.Equal(string.Format(CultureInfo.CurrentCulture, UiText.CollectionShinySummaryFormat, 1, TotalSpecies - 1) + " · " + string.Format(CultureInfo.CurrentCulture, UiText.CollectionShinyUnobtainableFormat, 1), summary);
        Assert.Equal("1", shiny.CountText);
        Assert.Equal(BoxName(3), shiny.PlacesText);
        Assert.Single(shiny.Places);
        Assert.Equal(string.Format(CultureInfo.CurrentCulture, UiText.CollectionYouHaveShinyFormat, 1), shiny.HaveText);
        Assert.Equal(
            string.Format(CultureInfo.CurrentCulture, UiText.CollectionRowShinyAccessibleFormat, shiny.Species.AccessibleIdentity, 1, BoxName(3)),
            shiny.AccessibleName);
        Assert.Equal([2], owned);
        Assert.Contains(1, notOwned);
        Assert.DoesNotContain(2, notOwned);
        Assert.Equal(before, collection.Summary);
    }

    /// <summary>
    /// Verifies the panel's notes while only shiny Pokémon count: a species the player owns says that none is shiny, and
    /// the others keep their notes.
    /// </summary>
    [Fact]
    public void Panel_says_when_none_of_the_owned_pokemon_is_shiny()
    {
        // Arrange
        var viewModel = CreateViewModel();
        viewModel.ShowProgress(CreateResult(caught: [1, 2, 3], [
            new(1, 0, StoragePlace.Party),
            new(2, 0, StoragePlace.Party),
            new(2, 0, StoragePlace.Box)
        ]));

        // Act
        viewModel.Collection.ShowsShinyOnly = true;

        // Assert
        var rows = viewModel.Collection.Rows;
        Assert.Equal(string.Format(CultureInfo.CurrentCulture, UiText.CollectionOneNotShinyFormat, "Species 1"), rows[0].NotOwnedNote);
        Assert.Equal(string.Format(CultureInfo.CurrentCulture, UiText.CollectionNoneShinyFormat, 2, "Species 2"), rows[1].NotOwnedNote);
        Assert.Equal(string.Format(CultureInfo.CurrentCulture, UiText.CollectionCaughtNotHeldFormat, "Species 3"), rows[2].NotOwnedNote);
        Assert.Equal(UiText.CollectionNotSeen, rows[3].NotOwnedNote);
        Assert.Equal(UiText.CollectionYouHaveNoShiny, rows[0].HaveText);
        Assert.Equal(
            string.Format(CultureInfo.CurrentCulture, UiText.CollectionRowNoShinyAccessibleFormat, rows[0].Species.AccessibleIdentity),
            rows[0].AccessibleName);
    }

    /// <summary>
    /// Verifies that the forms column and the panel's forms count only shiny Pokémon while the toggle is on, and that a
    /// form the player owns keeps its name when none of them is shiny.
    /// </summary>
    [Fact]
    public void Shiny_toggle_counts_only_the_shiny_pokemon_of_each_form()
    {
        // Arrange
        var viewModel = CreateViewModelWithForms();
        var result = CreateResult(caught: [Burmy], [
            new(Burmy, 0, StoragePlace.Party, IsShiny: true),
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
        viewModel.ShowProgress(result);
        viewModel.Collection.SelectedRow = viewModel.Collection.Rows.Single(row => row.SpeciesId == Burmy);

        // Act
        viewModel.Collection.ShowsShinyOnly = true;

        // Assert
        var forms = viewModel.CollectionForms.Forms;
        Assert.Equal(Burmy, viewModel.Collection.SelectedRow?.SpeciesId);
        Assert.Equal(string.Format(CultureInfo.CurrentCulture, UiText.CollectionFormsFormat, 1, 3), viewModel.Collection.SelectedRow?.FormsText);
        Assert.Equal(["Plant Cloak", UiText.UnknownSpeciesName, "Trash Cloak"], forms.Select(form => form.DisplayName));
        Assert.Equal(
            [string.Format(CultureInfo.CurrentCulture, UiText.CollectionFormShinyFormat, 1), UiText.CollectionFormNoShiny, UiText.CollectionFormNoShiny],
            forms.Select(form => form.OwnedText));
        Assert.Equal([false, true, true], forms.Select(form => form.IsNotOwned));
    }

    /// <summary>
    /// Verifies that a reload keeps the Shiny toggle on and that opening a save turns it off.
    /// </summary>
    [Fact]
    public void Reloading_keeps_the_shiny_toggle_and_a_new_save_turns_it_off()
    {
        // Arrange
        var viewModel = CreateViewModel();
        viewModel.ShowProgress(CreateResult(caught: [1], [new(1, 0, StoragePlace.Party)]));
        viewModel.Collection.ShowsShinyOnly = true;

        // Act
        viewModel.ReloadProgress(CreateResult(caught: [1], [new(1, 0, StoragePlace.Party, IsShiny: true)]));
        var afterReload = viewModel.Collection.ShowsShinyOnly;
        var shinyAfterReload = viewModel.Collection.Rows[0].OwnedCount;
        viewModel.ShowProgress(CreateResult(caught: [1], [new(1, 0, StoragePlace.Party)]));

        // Assert
        Assert.True(afterReload);
        Assert.Equal(1, shinyAfterReload);
        Assert.False(viewModel.Collection.ShowsShinyOnly);
        Assert.Equal(1, viewModel.Collection.Rows[0].OwnedCount);
    }

    /// <summary>
    /// Verifies that the Shiny toggle is hidden when every save is from Red, Blue, or Yellow, which don't show shiny
    /// Pokémon, and that hiding it also turns it off.
    /// </summary>
    [Fact]
    public void Shiny_toggle_is_hidden_when_no_game_shows_shiny_pokemon()
    {
        // Arrange
        var collection = new CollectionViewModel();
        var eevee = new SpeciesStateViewModel(133, "Eevee", SpeciesProgressState.Caught);
        var progress = CreateProgress([133], [new(133, 0, StoragePlace.Party)]);
        var red = new CollectionSave("Red", progress, GameFamily.RedBlue, (_, _) => null);
        var crystal = new CollectionSave("Crystal", progress, GameFamily.Crystal, (_, _) => null);

        // Act
        collection.ShowCombined([eevee], [red, crystal]);
        var shownForBoth = collection.HasShinyToggle;
        collection.ShowsShinyOnly = true;
        var shinyCount = collection.Rows[0].OwnedCount;
        collection.ShowCombined([eevee], [red]);

        // Assert
        Assert.True(shownForBoth);
        Assert.Equal(0, shinyCount);
        Assert.False(collection.HasShinyToggle);
        Assert.False(collection.ShowsShinyOnly);
        Assert.Equal(1, collection.Rows[0].OwnedCount);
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

    /// <summary>
    /// Verifies that the buttons say that only shiny Pokémon count while the toggle is on, and that the chosen one stays.
    /// </summary>
    [Fact]
    public void Buttons_name_shiny_pokemon_while_the_toggle_is_on()
    {
        // Arrange
        var collection = new CollectionViewModel();
        collection.Show(CreateSpecies(Eevee), CreateProgress([Eevee], []), GameFamily.XY, (_, _) => null);
        collection.SelectedFilter = collection.Filters.Single(filter => filter.Value == CollectionFilter.NotOwned);

        // Act
        collection.ShowsShinyOnly = true;
        var shinyNames = collection.Filters.Select(filter => filter.Label).ToArray();
        var chosen = collection.SelectedFilter;
        collection.ShowsShinyOnly = false;

        // Assert
        Assert.Equal([UiText.AllSpecies, UiText.CollectionHaveShiny, UiText.CollectionNeedShiny], shinyNames);
        Assert.Equal(UiText.CollectionNeedShiny, chosen?.Label);
        Assert.Equal([UiText.AllSpecies, UiText.OwnedOnly, UiText.NotOwned], collection.Filters.Select(filter => filter.Label));
        Assert.Equal(UiText.NotOwned, collection.SelectedFilter?.Label);
    }

    /// <summary>
    /// Verifies that a species no game or event of the generation gave as shiny leaves the total and the species still
    /// needed, and that a species the game alone never gives as shiny stays in both.
    /// </summary>
    [Fact]
    public void Species_that_cannot_be_shiny_leave_the_total()
    {
        // Arrange
        var collection = new CollectionViewModel();
        collection.Show(CreateSpecies(Eevee, Mewtwo, Victini), CreateProgress([Eevee, Mewtwo, Victini], [], totalSpecies: 721), GameFamily.XY, (_, _) => null);
        collection.UseGameIndex(CreateIndex(GameFamily.XY, [Eevee, Mewtwo, Victini], locked: Mewtwo), GetName);

        // Act
        collection.ShowsShinyOnly = true;
        var rows = collection.Rows;
        collection.SelectedFilter = collection.Filters.Single(filter => filter.Value == CollectionFilter.NotOwned);

        // Assert
        Assert.Equal([string.Empty, UiText.ShinyLocked, UiText.ShinyUnobtainable], rows.Select(row => row.PlacesText));
        Assert.Equal(string.Format(CultureInfo.CurrentCulture, UiText.ShinyUnobtainableNoteFormat, GetName(Victini)), rows[2].ShinyNote);
        Assert.Equal(
            string.Format(CultureInfo.CurrentCulture, UiText.CollectionRowNoShinyHintAccessibleFormat, rows[1].Species.AccessibleIdentity, UiText.ShinyLocked),
            rows[1].AccessibleName);
        Assert.Equal(
            $"{string.Format(CultureInfo.CurrentCulture, UiText.CollectionShinySummaryFormat, 0, 2)} · {string.Format(CultureInfo.CurrentCulture, UiText.CollectionShinyUnobtainableFormat, 1)}",
            collection.Summary);
        Assert.Equal([Eevee, Mewtwo], collection.Rows.Select(row => row.SpeciesId));
    }

    /// <summary>
    /// Verifies that a species that can't be shiny counts once the player has a shiny one.
    /// </summary>
    [Fact]
    public void Species_that_cannot_be_shiny_count_when_the_player_has_a_shiny_one()
    {
        // Arrange
        var collection = new CollectionViewModel();
        collection.Show(
            CreateSpecies(Victini),
            CreateProgress([Victini], [new(Victini, 0, StoragePlace.Party, IsShiny: true)], totalSpecies: 721),
            GameFamily.XY,
            (_, _) => null);

        // Act
        collection.ShowsShinyOnly = true;

        // Assert
        Assert.Equal(string.Format(CultureInfo.CurrentCulture, UiText.CollectionShinySummaryFormat, 1, 1), collection.Summary);
        Assert.False(collection.Rows[0].HasShinyNote);
    }

    /// <summary>
    /// Verifies that All my games says a species can't be shiny only when none of its games could give a shiny one.
    /// </summary>
    [Fact]
    public void All_my_games_says_a_species_cannot_be_shiny_only_when_no_game_gives_one()
    {
        // Arrange
        var collection = new CollectionViewModel();
        var progress = CreateProgress([Arceus, Victini], [], totalSpecies: 721);
        var white = new CollectionSave("White", progress with { TotalSpecies = 649 }, GameFamily.BlackWhite, (_, _) => null);
        var x = new CollectionSave("X", progress, GameFamily.XY, (_, _) => null);
        var red = new CollectionSave("Red", progress with { TotalSpecies = 151 }, GameFamily.RedBlue, (_, _) => null);
        collection.ShowCombined(CreateSpecies(Arceus, Victini), [white, x, red]);

        // Act
        collection.ShowsShinyOnly = true;

        // Assert
        Assert.Equal([string.Empty, UiText.ShinyUnobtainable], collection.Rows.Select(row => row.PlacesText));
    }

    /// <summary>
    /// Verifies that a missing evolution says a spare shiny of the previous stage can evolve, that the only one would be
    /// used up, and that the header counts the spares instead of every branch.
    /// </summary>
    [Theory]
    [InlineData(1, 0)]
    [InlineData(2, 1)]
    public void Missing_evolutions_say_whether_a_shiny_pokemon_is_spare(int shinyEevees, int expectedReady)
    {
        // Arrange
        var collection = new CollectionViewModel();
        StoredPokemon[] stored =
        [
            .. Enumerable.Range(0, shinyEevees).Select(slot => new StoredPokemon(Eevee, 0, StoragePlace.Box, 0, slot, IsShiny: true)),
            new(Eevee, 0, StoragePlace.Party)
        ];
        collection.Show(CreateSpecies(Eevee, Vaporeon, Jolteon), CreateProgress([Eevee, Vaporeon, Jolteon], stored), GameFamily.XY, (_, _) => null);
        collection.ShowsShinyOnly = true;
        var before = collection.Rows[1].PlacesText;

        // Act
        collection.UseGameIndex(CreateIndex(GameFamily.XY, [Eevee, Vaporeon, Jolteon]), GetName);

        // Assert
        var isSpare = expectedReady > 0;
        var hint = string.Format(CultureInfo.CurrentCulture, isSpare ? UiText.ShinyEvolveSpareFormat : UiText.ShinyEvolveOnlyFormat, GetName(Eevee));
        var counts = string.Format(CultureInfo.CurrentCulture, UiText.CollectionShinySummaryFormat, 1, 3);
        Assert.Empty(before);
        Assert.Equal([hint, hint], collection.Rows.Skip(1).Select(row => row.PlacesText));
        Assert.Equal([false, isSpare, isSpare], collection.Rows.Select(row => row.IsReadyToEvolve));
        Assert.Equal(
            isSpare ? $"{counts} · {string.Format(CultureInfo.CurrentCulture, UiText.CollectionShinyReadyFormat, expectedReady)}" : counts,
            collection.Summary);
    }

    /// <summary>
    /// Verifies that a species whose name is hidden shows no hint, because the hint would name its family.
    /// </summary>
    [Fact]
    public void Hidden_species_show_no_shiny_hint()
    {
        // Arrange
        var collection = new CollectionViewModel();
        var vaporeon = new SpeciesStateViewModel(Vaporeon, GetName(Vaporeon), SpeciesProgressState.NotSeen);
        StoredPokemon[] stored = [new(Eevee, 0, StoragePlace.Party, IsShiny: true), new(Eevee, 0, StoragePlace.Box, IsShiny: true)];
        collection.Show([.. CreateSpecies(Eevee), vaporeon], CreateProgress([Eevee], stored), GameFamily.XY, (_, _) => null);
        collection.UseGameIndex(CreateIndex(GameFamily.XY, [Eevee, Vaporeon]), GetName);

        // Act
        collection.ShowsShinyOnly = true;

        // Assert
        var row = collection.Rows.Single(row => row.SpeciesId == Vaporeon);
        Assert.Empty(row.PlacesText);
        Assert.False(row.HasShinyNote);
        Assert.Equal(string.Format(CultureInfo.CurrentCulture, UiText.CollectionShinySummaryFormat, 1, 2), collection.Summary);
    }

    /// <summary>
    /// Verifies that the normal list marks the species the player has a shiny Pokémon of, and that the mark is read.
    /// </summary>
    [Fact]
    public void Normal_list_marks_species_with_a_shiny_pokemon()
    {
        // Arrange
        var collection = new CollectionViewModel();
        StoredPokemon[] stored =
        [
            new(Eevee, 0, StoragePlace.Party),
            new(Eevee, 0, StoragePlace.Party, IsShiny: true),
            new(Mewtwo, 0, StoragePlace.Party)
        ];

        // Act
        collection.Show(CreateSpecies(Eevee, Mewtwo), CreateProgress([Eevee, Mewtwo], stored), GameFamily.XY, (_, _) => null);
        var marks = collection.Rows.Select(row => row.ShowsShinyMark).ToArray();
        var spoken = collection.Rows[0].AccessibleName;
        collection.ShowsShinyOnly = true;

        // Assert
        Assert.Equal([true, false], marks);
        Assert.Equal(
            string.Format(
                CultureInfo.CurrentCulture,
                UiText.CollectionRowOwnedWithShinyAccessibleFormat,
                collection.Rows[0].Species.AccessibleIdentity,
                2,
                1,
                UiText.CollectionPlaceParty),
            spoken);
        Assert.All(collection.Rows, row => Assert.False(row.ShowsShinyMark));
    }

    private static string GetName(int speciesId) => $"Species {speciesId}";

    private static SpeciesStateViewModel[] CreateSpecies(params int[] speciesIds) =>
        [.. speciesIds.Select(speciesId => new SpeciesStateViewModel(speciesId, GetName(speciesId), SpeciesProgressState.Caught))];

    private static SpeciesGameIndex CreateIndex(GameFamily game, int[] speciesIds, int? locked = null)
    {
        var provider = Substitute.For<ISpeciesGameDataProvider>();
        provider.IsShinyLocked(Arg.Any<int>(), game, Arg.Any<SaveGame?>()).Returns(call => call.ArgAt<int>(0) == locked);
        provider.GetEvolutionChain(Eevee, game, "en", Arg.Any<SaveGame?>()).Returns(new EvolutionChain(
        [
            new EvolutionStage(Eevee, 0, []),
            new EvolutionStage(Vaporeon, 1, []),
            new EvolutionStage(Jolteon, 1, [])
        ]));
        return SpeciesGameIndex.Build(provider, speciesIds, game, "en", cancellationToken: TestContext.Current.CancellationToken);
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

    private static PokedexProgress CreateProgress(int[] caught, StoredPokemon[] stored, int[]? seen = null, int totalSpecies = TotalSpecies)
    {
        var caughtSpecies = caught.ToHashSet();
        var seenSpecies = caughtSpecies.Union(seen ?? []).ToHashSet();
        return new PokedexProgress(seenSpecies.Count, caughtSpecies.Count, totalSpecies, seenSpecies, caughtSpecies)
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
