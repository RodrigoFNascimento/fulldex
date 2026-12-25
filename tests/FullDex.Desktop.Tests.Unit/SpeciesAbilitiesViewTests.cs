using FullDex.Application;
using FullDex.Desktop.Resources;
using FullDex.Domain;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using Xunit;

namespace FullDex.Desktop.Tests.Unit;

/// <summary>
/// Verifies the abilities shown in the Info tab of the selected species.
/// </summary>
public sealed class SpeciesAbilitiesViewTests
{
    private const int SpeciesId = 1;

    /// <summary>
    /// Verifies that a caught species shows its regular and hidden abilities by name.
    /// </summary>
    [Fact]
    public async Task Caught_species_shows_ability_names()
    {
        // Arrange
        var textProvider = Substitute.For<IGameTextProvider>();
        textProvider.GetAbilityNameAsync(65, Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(new ValueTask<string>("Overgrow"));
        textProvider.GetAbilityNameAsync(34, Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(new ValueTask<string>("Chlorophyll"));
        var viewModel = CreateViewModel(new SpeciesAbilities([65], 34), textProvider);

        // Act
        viewModel.ShowProgress(CreateResult(caught: true));
        await viewModel.GameIndexApplied;
        await viewModel.SpeciesInfoChange;

        // Assert
        Assert.Equal(
            [new SpeciesDataRow(UiText.AbilityLabel, "Overgrow"), new SpeciesDataRow(UiText.HiddenAbilityLabel, "Chlorophyll")],
            viewModel.InfoTab.DataRows);
        Assert.True(viewModel.InfoTab.HasDataRows);
    }

    /// <summary>
    /// Verifies that two regular abilities share one row, and a game without hidden abilities has no hidden ability
    /// row.
    /// </summary>
    [Fact]
    public async Task Two_regular_abilities_share_one_row()
    {
        // Arrange
        var textProvider = Substitute.For<IGameTextProvider>();
        textProvider.GetAbilityNameAsync(9, Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(new ValueTask<string>("Static"));
        textProvider.GetAbilityNameAsync(31, Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(new ValueTask<string>("Lightningrod"));
        var viewModel = CreateViewModel(new SpeciesAbilities([9, 31], null), textProvider);

        // Act
        viewModel.ShowProgress(CreateResult(caught: true));
        await viewModel.GameIndexApplied;
        await viewModel.SpeciesInfoChange;

        // Assert
        Assert.Equal([new SpeciesDataRow(UiText.AbilitiesLabel, "Static / Lightningrod")], viewModel.InfoTab.DataRows);
    }

    /// <summary>
    /// Verifies that a seen species hides its abilities without requesting names.
    /// </summary>
    [Fact]
    public async Task Seen_species_hides_abilities_without_request()
    {
        // Arrange
        var textProvider = Substitute.For<IGameTextProvider>();
        var viewModel = CreateViewModel(new SpeciesAbilities([65], null), textProvider);

        // Act
        viewModel.ShowProgress(CreateResult(caught: false));
        await viewModel.GameIndexApplied;
        await viewModel.SpeciesInfoChange;

        // Assert
        Assert.Null(viewModel.InfoTab.Abilities);
        Assert.Empty(viewModel.InfoTab.DataRows);
        _ = textProvider.DidNotReceive().GetAbilityNameAsync(Arg.Any<int>(), Arg.Any<string>(), Arg.Any<CancellationToken>());
    }

    /// <summary>
    /// Verifies that names that can't be loaded show a placeholder instead of an error.
    /// </summary>
    [Fact]
    public async Task Unavailable_names_show_placeholder()
    {
        // Arrange
        var textProvider = Substitute.For<IGameTextProvider>();
        textProvider.GetAbilityNameAsync(Arg.Any<int>(), Arg.Any<string>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new GameTextUnavailableException("offline"));
        var viewModel = CreateViewModel(new SpeciesAbilities([9, 31], 31), textProvider);

        // Act
        viewModel.ShowProgress(CreateResult(caught: true));
        await viewModel.GameIndexApplied;
        await viewModel.SpeciesInfoChange;

        // Assert
        Assert.Equal(
            [new SpeciesDataRow(UiText.AbilitiesLabel, UiText.NameUnavailable), new SpeciesDataRow(UiText.HiddenAbilityLabel, UiText.NameUnavailable)],
            viewModel.InfoTab.DataRows);
        Assert.False(viewModel.InfoTab.Abilities?.IsLoading);
    }

    private static MainWindowViewModel CreateViewModel(SpeciesAbilities abilities, IGameTextProvider textProvider)
    {
        var gameDataProvider = Substitute.For<ISpeciesGameDataProvider>();
        gameDataProvider.GetAbilities(SpeciesId, GameFamily.BlackWhite).Returns(abilities);
        return new MainWindowViewModel(
            Substitute.For<ISpeciesNameProvider>(),
            gameDataProvider: gameDataProvider,
            gameTextProvider: textProvider)
        {
            SpeciesInfoDownloadDelay = TimeSpan.Zero
        };
    }

    private static SaveFileReadResult CreateResult(bool caught) => new(
        SaveFileKind.NintendoDs,
        new PokedexProgress(1, caught ? 1 : 0, 3, new HashSet<int> { SpeciesId }, caught ? new HashSet<int> { SpeciesId } : new HashSet<int>()),
        GameFamily.BlackWhite);
}
