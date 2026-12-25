using System.Globalization;
using FullDex.Application;
using FullDex.Desktop.Resources;
using FullDex.Domain;
using NSubstitute;
using Xunit;

namespace FullDex.Desktop.Tests.Unit;

/// <summary>
/// Verifies the form count in the species list and the Forms tab of the selected species.
/// </summary>
public sealed class SpeciesFormsViewTests
{
    private const int Burmy = 412;
    private const int Wormadam = 413;
    private const int Bidoof = 399;
    private const string BaseUrl = "https://raw.githubusercontent.com/msikma/pokesprite/master/pokemon-gen8/regular/";

    /// <summary>
    /// Verifies that a species whose forms the save records counts the forms seen, which head its Forms tab.
    /// </summary>
    [Fact]
    public void Species_counts_the_forms_seen()
    {
        // Arrange
        var viewModel = CreateViewModel();

        // Act
        viewModel.ShowProgress(CreateResult(seen: [Burmy]));

        // Assert
        var row = viewModel.Species.Single(species => species.SpeciesId == Burmy);
        Assert.Equal(string.Format(CultureInfo.CurrentCulture, UiText.FormCountFormat, 1, 3), row.FormCountText);
        Assert.True(row.HasFormCount);
        Assert.Contains(row.FormCountText, row.AccessibleName, StringComparison.Ordinal);
    }

    /// <summary>
    /// Verifies that a species hidden as ????? shows no form count, so forms never reveal more than the list.
    /// </summary>
    [Fact]
    public void Hidden_species_shows_no_form_count()
    {
        // Arrange
        var viewModel = CreateViewModel();

        // Act
        viewModel.ShowProgress(CreateResult(seen: [Burmy]));

        // Assert
        var row = viewModel.Species.Single(species => species.SpeciesId == Wormadam);
        Assert.False(row.HasFormCount);
        Assert.Empty(row.FormCountText);
    }

    /// <summary>
    /// Verifies that a seen species shows the Forms tab, with unseen forms hidden as ?????.
    /// </summary>
    [Fact]
    public void Seen_species_shows_forms_tab_with_unseen_forms_hidden()
    {
        // Arrange
        var viewModel = CreateViewModel();
        viewModel.ShowProgress(CreateResult(seen: [Burmy]));

        // Act
        viewModel.SelectedSpecies = viewModel.Species.Single(species => species.SpeciesId == Burmy);

        // Assert
        Assert.Contains(viewModel.DetailTabs, option => option.Tab == SpeciesDetailTab.Forms);
        var forms = viewModel.FormsTab.Forms;
        Assert.Equal([UiText.UnknownSpeciesName, "Sandy", UiText.UnknownSpeciesName], forms.Select(form => form.DisplayName));
        Assert.Equal([false, true, false], forms.Select(form => form.IsSeenOnly));
        Assert.All(forms, form => Assert.False(form.IsCaught));
        Assert.Equal([false, true, false], forms.Select(form => form.ShowsIdentity));
    }

    /// <summary>
    /// Verifies that "Show unseen Pokémon" reveals the names and faded sprites of the unseen forms.
    /// </summary>
    [Fact]
    public void Showing_unseen_species_reveals_unseen_forms()
    {
        // Arrange
        var viewModel = CreateViewModel();
        viewModel.ShowProgress(CreateResult(seen: [Burmy]));
        viewModel.SelectedSpecies = viewModel.Species.Single(species => species.SpeciesId == Burmy);

        // Act
        viewModel.ShowUnseenSpecies = true;

        // Assert
        var forms = viewModel.FormsTab.Forms;
        Assert.Equal(["Plant", "Sandy", "Trash"], forms.Select(form => form.DisplayName));
        Assert.Equal([true, false, true], forms.Select(form => form.IsRevealedUnseen));
        Assert.Equal(
            [$"{BaseUrl}burmy.png", $"{BaseUrl}burmy-sandy.png", $"{BaseUrl}burmy-trash.png"],
            forms.Select(form => form.SpriteUrl));
    }

    /// <summary>
    /// Verifies that a species whose forms the game doesn't record has no Forms tab.
    /// </summary>
    [Fact]
    public void Species_without_recorded_forms_has_no_forms_tab()
    {
        // Arrange
        var viewModel = CreateViewModel();
        viewModel.ShowProgress(CreateResult(seen: [Bidoof, Burmy]));

        // Act
        viewModel.SelectedSpecies = viewModel.Species.Single(species => species.SpeciesId == Bidoof);

        // Assert
        Assert.DoesNotContain(viewModel.DetailTabs, option => option.Tab == SpeciesDetailTab.Forms);
        Assert.Empty(viewModel.FormsTab.Forms);
        Assert.False(viewModel.Species.Single(species => species.SpeciesId == Bidoof).HasFormCount);
    }

    private static MainWindowViewModel CreateViewModel()
    {
        var names = Substitute.For<ISpeciesNameProvider>();
        names.GetName(Bidoof).Returns("Bidoof");
        names.GetName(Burmy).Returns("Burmy");
        names.GetName(Wormadam).Returns("Wormadam");
        var gameDataProvider = Substitute.For<ISpeciesGameDataProvider>();
        string[] cloaks = ["Plant", "Sandy", "Trash"];
        for (var form = 0; form < cloaks.Length; form++)
        {
            gameDataProvider.GetFormName(Burmy, form, GameFamily.DiamondPearl, Arg.Any<string>()).Returns(cloaks[form]);
        }

        return new MainWindowViewModel(names, gameDataProvider: gameDataProvider);
    }

    private static SaveFileReadResult CreateResult(int[] seen)
    {
        var seenSpecies = seen.ToHashSet();
        var forms = new Dictionary<int, SpeciesForms>
        {
            [Burmy] = new([0, 1, 2], new HashSet<int> { 1 }),
            [Wormadam] = new([0, 1, 2], new HashSet<int>())
        };
        return new(
            SaveFileKind.NintendoDs,
            new PokedexProgress(seenSpecies.Count, 0, Wormadam, seenSpecies, new HashSet<int>()) { Forms = forms },
            GameFamily.DiamondPearl);
    }
}
