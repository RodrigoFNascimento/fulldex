using FullDex.Application;
using FullDex.Desktop;
using FullDex.Domain;
using NSubstitute;
using Xunit;

namespace FullDex.Architecture.Tests;

/// <summary>
/// Verifies how the species the player owns now are counted for the Owned filter.
/// </summary>
public sealed class OwnedPokemonViewTests
{
    private const int TotalSpecies = 40;

    /// <summary>Verifies that each species counts the Pokémon of it the player owns, which the Owned filter uses.</summary>
    [Fact]
    public void Species_counts_how_many_the_player_owns()
    {
        // Arrange
        var viewModel = CreateViewModel();

        // Act
        viewModel.ShowProgress(CreateResult(caught: [1, 2, 3], stored: [1, 2, 2, 2]));

        // Assert
        var one = viewModel.Species.Single(row => row.SpeciesId == 1);
        var three = viewModel.Species.Single(row => row.SpeciesId == 2);
        var none = viewModel.Species.Single(row => row.SpeciesId == 3);
        Assert.True(one.IsOwned);
        Assert.Equal(1, one.OwnedCount);
        Assert.Equal(3, three.OwnedCount);
        Assert.False(none.IsOwned);
    }

    /// <summary>Verifies that the Owned filter lists the owned species, and Not owned the others, whatever their marker.</summary>
    [Fact]
    public void Owned_filter_lists_owned_or_not_owned_species()
    {
        // Arrange
        var viewModel = CreateViewModel();
        viewModel.ShowProgress(CreateResult(caught: [1, 2, 3], stored: [1, 3]));
        viewModel.AddFilter(SpeciesFilterChip.Owned);

        // Act
        viewModel.SelectedOwnedFilter = viewModel.OwnedFilters.Single(option => option.Value == true);
        var owned = viewModel.VisibleSpecies.Select(row => row.SpeciesId).ToArray();
        viewModel.SelectedOwnedFilter = viewModel.OwnedFilters.Single(option => option.Value == false);
        var notOwned = viewModel.VisibleSpecies.Select(row => row.SpeciesId).ToArray();

        // Assert
        Assert.Equal([1, 3], owned);
        Assert.Equal(TotalSpecies - 2, notOwned.Length);
        Assert.DoesNotContain(1, notOwned);
        Assert.Contains(2, notOwned);
    }

    /// <summary>Verifies that a reload updates which species the player owns.</summary>
    [Fact]
    public void Reloading_updates_the_owned_species()
    {
        // Arrange
        var viewModel = CreateViewModel();
        viewModel.ShowProgress(CreateResult(caught: [1, 2], stored: [1]));

        // Act
        viewModel.ReloadProgress(CreateResult(caught: [1, 2], stored: [2, 2]));

        // Assert
        Assert.False(viewModel.Species.Single(row => row.SpeciesId == 1).IsOwned);
        Assert.Equal(2, viewModel.Species.Single(row => row.SpeciesId == 2).OwnedCount);
    }

    /// <summary>Verifies that selecting an evolution stage clears the Owned filter when it hides the species.</summary>
    [Fact]
    public void Selecting_a_hidden_species_clears_the_owned_filter()
    {
        // Arrange
        var viewModel = CreateViewModel();
        viewModel.ShowProgress(CreateResult(caught: [1], stored: [1]));
        viewModel.AddFilter(SpeciesFilterChip.Owned);
        viewModel.SelectedOwnedFilter = viewModel.OwnedFilters.Single(option => option.Value == true);

        // Act
        var selected = viewModel.SelectEvolutionStage(2);

        // Assert
        Assert.True(selected);
        Assert.Equal(2, viewModel.SelectedSpecies?.SpeciesId);
        Assert.Null(viewModel.SelectedOwnedFilter?.Value);
    }

    private static MainWindowViewModel CreateViewModel()
    {
        var names = Substitute.For<ISpeciesNameProvider>();
        names.GetName(Arg.Any<int>()).Returns(call => $"Species {call.Arg<int>()}");
        return new MainWindowViewModel(names);
    }

    private static SaveFileReadResult CreateResult(int[] caught, int[] stored)
    {
        var caughtSpecies = caught.ToHashSet();
        var progress = new PokedexProgress(caughtSpecies.Count, caughtSpecies.Count, TotalSpecies, caughtSpecies, caughtSpecies)
        {
            StoredPokemon = [.. stored.Select(species => new StoredPokemon(species, 0, StoragePlace.Box))]
        };
        return new(SaveFileKind.NintendoDs, progress, GameFamily.DiamondPearl, null, new SaveIdentity(SaveFileKind.NintendoDs, GameFamily.DiamondPearl, "Lucas", 1));
    }
}
