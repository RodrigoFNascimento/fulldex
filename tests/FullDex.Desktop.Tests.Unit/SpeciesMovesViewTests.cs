using System.Globalization;
using FullDex.Application;
using FullDex.Desktop.Resources;
using FullDex.Domain;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using Xunit;

namespace FullDex.Desktop.Tests.Unit;

/// <summary>
/// Verifies the moves shown in the Moves tab of the selected species.
/// </summary>
public sealed class SpeciesMovesViewTests
{
    private static readonly SpeciesLearnset Learnset = new(
        [new LearnableMove(52, "Ember", PokemonType.Fire, Level: 7)],
        [new LearnableMove(24, "Double Kick", PokemonType.Fighting, Machine: "TM01")],
        [],
        null);

    /// <summary>
    /// Verifies that Generation III games set a damaging move's category by its type.
    /// </summary>
    [Fact]
    public void Generation_three_category_follows_type()
    {
        // Arrange
        var data = new Dictionary<int, MoveBattleData>
        {
            [52] = new(40, MoveCategory.Special),
            [24] = new(30, MoveCategory.Special)
        };

        // Act
        var hoenn = SpeciesMovesViewModel.Create(Learnset, GameFamily.RubySapphireEmerald, data, isLoading: false, CultureInfo.InvariantCulture);
        var unova = SpeciesMovesViewModel.Create(Learnset, GameFamily.BlackWhite, data, isLoading: false, CultureInfo.InvariantCulture);

        // Assert
        Assert.Equal(UiText.Get("MoveCategoryPhysical"), hoenn.Sections[1].Rows[0].Category);
        Assert.Equal(UiText.Get("MoveCategorySpecial"), unova.Sections[1].Rows[0].Category);
    }

    /// <summary>
    /// Verifies that sections without moves are left out and rows show their level or machine.
    /// </summary>
    [Fact]
    public void Empty_sections_are_left_out()
    {
        // Arrange
        var data = new Dictionary<int, MoveBattleData>();

        // Act
        var viewModel = SpeciesMovesViewModel.Create(Learnset, GameFamily.BlackWhite, data, isLoading: true, CultureInfo.InvariantCulture);

        // Assert
        Assert.Equal([UiText.LevelUpMoves, UiText.MachineMoves], viewModel.Sections.Select(section => section.Title));
        Assert.Equal("7", viewModel.Sections[0].Rows[0].LearnText);
        Assert.Equal("TM01", viewModel.Sections[1].Rows[0].LearnText);
        Assert.Equal(UiText.LoadingShort, viewModel.Sections[0].Rows[0].Power);
    }

    /// <summary>
    /// Verifies that move data loads only once the Moves tab is selected, and fills in power and category.
    /// </summary>
    [Fact]
    public async Task Move_data_loads_when_moves_tab_is_selected()
    {
        // Arrange
        var moveData = Substitute.For<IMoveDataProvider>();
        moveData.GetMoveAsync(Arg.Any<int>(), GameFamily.BlackWhite, Arg.Any<CancellationToken>())
            .Returns(new ValueTask<MoveBattleData>(new MoveBattleData(40, MoveCategory.Special)));
        var viewModel = CreateViewModel(moveData);
        viewModel.ShowProgress(CreateResult());
        await viewModel.GameIndexApplied;
        var requestsBeforeSelecting = moveData.ReceivedCalls().Count();

        // Act
        viewModel.SelectedDetailTab = viewModel.DetailTabs.Single(option => option.Tab == SpeciesDetailTab.Moves);
        await viewModel.MovesChange;

        // Assert
        Assert.Equal(0, requestsBeforeSelecting);
        Assert.True(viewModel.IsMovesTabSelected);
        Assert.False(viewModel.MovesTab.Moves!.IsLoading);
        Assert.Equal("40", viewModel.MovesTab.Moves.Sections[0].Rows[0].Power);
    }

    /// <summary>
    /// Verifies that move data that can't be loaded shows placeholders and a status message.
    /// </summary>
    [Fact]
    public async Task Unavailable_move_data_shows_placeholders()
    {
        // Arrange
        var moveData = Substitute.For<IMoveDataProvider>();
        moveData.GetMoveAsync(Arg.Any<int>(), Arg.Any<GameFamily>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new MoveDataUnavailableException("offline"));
        var viewModel = CreateViewModel(moveData);
        viewModel.ShowProgress(CreateResult());
        await viewModel.GameIndexApplied;

        // Act
        viewModel.SelectedDetailTab = viewModel.DetailTabs.Single(option => option.Tab == SpeciesDetailTab.Moves);
        await viewModel.MovesChange;

        // Assert
        Assert.Equal(UiText.UnknownValue, viewModel.MovesTab.Moves!.Sections[0].Rows[0].Power);
        Assert.Equal(UiText.MoveDataUnavailable, viewModel.StatusMessage);
    }

    private static MainWindowViewModel CreateViewModel(IMoveDataProvider moveData)
    {
        var gameDataProvider = Substitute.For<ISpeciesGameDataProvider>();
        gameDataProvider.GetLearnset(1, GameFamily.BlackWhite, Arg.Any<string>()).Returns(Learnset);
        return new MainWindowViewModel(
            Substitute.For<ISpeciesNameProvider>(),
            gameDataProvider: gameDataProvider,
            moveDataProvider: moveData)
        {
            SpeciesInfoDownloadDelay = TimeSpan.Zero
        };
    }

    private static SaveFileReadResult CreateResult() => new(
        SaveFileKind.NintendoDs,
        new PokedexProgress(1, 1, 3, new HashSet<int> { 1 }, new HashSet<int> { 1 }),
        GameFamily.BlackWhite);
}
