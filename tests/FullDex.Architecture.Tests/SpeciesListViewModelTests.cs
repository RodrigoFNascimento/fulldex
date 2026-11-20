using FullDex.Application;
using FullDex.Desktop;
using FullDex.Desktop.Resources;
using FullDex.Domain;
using NSubstitute;
using Xunit;

namespace FullDex.Architecture.Tests;

/// <summary>
/// Verifies the species list and detail presentation state.
/// </summary>
public sealed class SpeciesListViewModelTests
{
    /// <summary>Verifies that a species that has not been seen keeps its name and sprite hidden.</summary>
    [Fact]
    public void Not_seen_species_hides_name_and_sprite()
    {
        // Arrange
        var row = new SpeciesStateViewModel(610, "Axew", SpeciesProgressState.NotSeen);

        // Act
        var displayName = row.DisplayName;

        // Assert
        Assert.Equal(UiText.UnknownSpeciesName, displayName);
        Assert.False(row.ShowsIdentity);
        Assert.True(row.IsNotSeen);
        Assert.DoesNotContain("Axew", row.AccessibleName, StringComparison.Ordinal);
    }

    /// <summary>Verifies that revealing a species that has not been seen shows its name and keeps its state.</summary>
    [Fact]
    public void Revealed_not_seen_species_shows_name()
    {
        // Arrange
        var row = new SpeciesStateViewModel(610, "Axew", SpeciesProgressState.NotSeen);

        // Act
        row.SetRevealed(true);

        // Assert
        Assert.Equal("Axew", row.DisplayName);
        Assert.True(row.ShowsIdentity);
        Assert.True(row.IsRevealedUnseen);
        Assert.Equal(UiText.NotSeen, row.State);
    }

    /// <summary>Verifies that unseen species stay hidden until the window option shows them.</summary>
    [Fact]
    public void Unseen_species_are_hidden_by_default()
    {
        // Arrange
        var nameProvider = Substitute.For<ISpeciesNameProvider>();
        nameProvider.GetName(Arg.Any<int>()).Returns(callInfo => $"Species {callInfo.Arg<int>()}");
        var viewModel = new MainWindowViewModel(nameProvider);
        var progress = new PokedexProgress(0, 0, 2, new HashSet<int>(), new HashSet<int>());

        // Act
        viewModel.ShowProgress(new SaveFileReadResult(SaveFileKind.NintendoDs, progress));

        // Assert
        Assert.False(viewModel.ShowUnseenSpecies);
        Assert.All(viewModel.Species, row => Assert.False(row.ShowsIdentity));
    }

    /// <summary>Verifies that unseen species are shown when the saved preferences say so.</summary>
    [Fact]
    public void Saved_preference_shows_unseen_species()
    {
        // Arrange
        var nameProvider = Substitute.For<ISpeciesNameProvider>();
        nameProvider.GetName(Arg.Any<int>()).Returns(callInfo => $"Species {callInfo.Arg<int>()}");
        var preferencesStore = Substitute.For<IUserPreferencesStore>();
        preferencesStore.Load().Returns(new UserPreferences(ShowUnseenSpecies: true));
        var viewModel = new MainWindowViewModel(nameProvider, preferencesStore: preferencesStore);
        var progress = new PokedexProgress(0, 0, 2, new HashSet<int>(), new HashSet<int>());

        // Act
        viewModel.ShowProgress(new SaveFileReadResult(SaveFileKind.NintendoDs, progress));

        // Assert
        Assert.True(viewModel.ShowUnseenSpecies);
        Assert.All(viewModel.Species, row => Assert.True(row.ShowsIdentity));
        preferencesStore.DidNotReceive().Save(Arg.Any<UserPreferences>());
    }

    /// <summary>Verifies that changing the unseen species option saves it for the next launch.</summary>
    [Fact]
    public void Changing_unseen_option_saves_preference()
    {
        // Arrange
        var nameProvider = Substitute.For<ISpeciesNameProvider>();
        var preferencesStore = Substitute.For<IUserPreferencesStore>();
        preferencesStore.Load().Returns(UserPreferences.Default);
        var viewModel = new MainWindowViewModel(nameProvider, preferencesStore: preferencesStore);

        // Act
        viewModel.ShowUnseenSpecies = true;
        viewModel.ShowUnseenSpecies = true;

        // Assert
        preferencesStore.Received(1).Save(new UserPreferences(ShowUnseenSpecies: true));
    }

    /// <summary>Verifies that changing the all species data option saves it with the unseen species option.</summary>
    [Fact]
    public void Changing_all_data_option_saves_preference()
    {
        // Arrange
        var nameProvider = Substitute.For<ISpeciesNameProvider>();
        var preferencesStore = Substitute.For<IUserPreferencesStore>();
        preferencesStore.Load().Returns(new UserPreferences(ShowUnseenSpecies: true));
        var viewModel = new MainWindowViewModel(nameProvider, preferencesStore: preferencesStore);

        // Act
        viewModel.ShowAllSpeciesData = true;

        // Assert
        preferencesStore.Received(1).Save(new UserPreferences(ShowUnseenSpecies: true, ShowAllSpeciesData: true));
    }

    /// <summary>Verifies that the all species data option is restored from the saved preferences.</summary>
    [Fact]
    public void Saved_preference_shows_all_species_data()
    {
        // Arrange
        var nameProvider = Substitute.For<ISpeciesNameProvider>();
        var preferencesStore = Substitute.For<IUserPreferencesStore>();
        preferencesStore.Load().Returns(new UserPreferences(ShowUnseenSpecies: false, ShowAllSpeciesData: true));

        // Act
        var viewModel = new MainWindowViewModel(nameProvider, preferencesStore: preferencesStore);

        // Assert
        Assert.True(viewModel.ShowAllSpeciesData);
        Assert.False(viewModel.ShowUnseenSpecies);
    }

    /// <summary>Verifies that selecting a species shows the Info tab.</summary>
    [Fact]
    public void Selected_species_shows_info_tab()
    {
        // Arrange
        var nameProvider = Substitute.For<ISpeciesNameProvider>();
        var viewModel = new MainWindowViewModel(nameProvider);
        var progress = new PokedexProgress(0, 0, 3, new HashSet<int>(), new HashSet<int>());

        // Act
        viewModel.ShowProgress(new SaveFileReadResult(SaveFileKind.NintendoDs, progress));

        // Assert
        Assert.Equal([SpeciesDetailTab.Info], viewModel.DetailTabs.Select(option => option.Tab));
        Assert.Equal(SpeciesDetailTab.Info, viewModel.SelectedDetailTab?.Tab);
        Assert.True(viewModel.IsInfoTabSelected);
    }

    /// <summary>Verifies that the tab shortcut does nothing before a save is loaded.</summary>
    [Fact]
    public void Tab_shortcut_without_species_selects_nothing()
    {
        // Arrange
        var viewModel = new MainWindowViewModel(Substitute.For<ISpeciesNameProvider>());

        // Act
        var selected = viewModel.SelectAdjacentDetailTab(forward: true);

        // Assert
        Assert.False(selected);
        Assert.Null(viewModel.SelectedDetailTab);
    }

    /// <summary>Verifies that moving between tabs wraps around at both ends, as Ctrl+Tab and Ctrl+Shift+Tab do.</summary>
    [Theory]
    [InlineData(nameof(SpeciesDetailTab.Info), true, nameof(SpeciesDetailTab.Stats))]
    [InlineData(nameof(SpeciesDetailTab.Area), true, nameof(SpeciesDetailTab.Info))]
    [InlineData(nameof(SpeciesDetailTab.Info), false, nameof(SpeciesDetailTab.Area))]
    [InlineData(nameof(SpeciesDetailTab.Stats), false, nameof(SpeciesDetailTab.Info))]
    public void Adjacent_tab_wraps_around(string currentTab, bool forward, string expectedTab)
    {
        // Arrange
        var current = Enum.Parse<SpeciesDetailTab>(currentTab);
        var expected = Enum.Parse<SpeciesDetailTab>(expectedTab);
        SpeciesDetailTabOption[] options =
        [
            SpeciesDetailTabOption.For(SpeciesDetailTab.Info),
            SpeciesDetailTabOption.For(SpeciesDetailTab.Stats),
            SpeciesDetailTabOption.For(SpeciesDetailTab.Area)
        ];

        // Act
        var adjacent = SpeciesDetailTabOption.Adjacent(options, SpeciesDetailTabOption.For(current), forward);

        // Assert
        Assert.Equal(expected, adjacent?.Tab);
    }

    /// <summary>Verifies that a caught species shows its padded number, name, and sprite.</summary>
    [Fact]
    public void Caught_species_shows_number_name_and_sprite()
    {
        // Arrange
        var row = new SpeciesStateViewModel(7, "Squirtle", SpeciesProgressState.Caught);

        // Act
        var numberText = row.NumberText;

        // Assert
        Assert.Equal("007", numberText);
        Assert.Equal("Squirtle", row.DisplayName);
        Assert.NotNull(row.SpriteUrl);
        Assert.True(row.IsCaught);
        Assert.False(row.IsSeenOnly);
    }

    /// <summary>Verifies that loading progress selects the first species for the detail panel.</summary>
    [Fact]
    public void Showing_progress_selects_first_species()
    {
        // Arrange
        var nameProvider = Substitute.For<ISpeciesNameProvider>();
        nameProvider.GetName(Arg.Any<int>()).Returns(callInfo => $"Species {callInfo.Arg<int>()}");
        var viewModel = new MainWindowViewModel(nameProvider);
        var progress = new PokedexProgress(0, 0, 3, new HashSet<int>(), new HashSet<int>());

        // Act
        viewModel.ShowProgress(new SaveFileReadResult(SaveFileKind.NintendoDs, progress));

        // Assert
        Assert.Equal(3, viewModel.Species.Count);
        Assert.Same(viewModel.Species[0], viewModel.SelectedSpecies);
    }
}
