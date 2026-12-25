using FullDex.Application;
using FullDex.Domain;
using NSubstitute;
using Xunit;

namespace FullDex.Desktop.Tests.Unit;

/// <summary>
/// Verifies that the main window builds the catch planner's species index in the background after a save loads.
/// </summary>
public sealed class SpeciesGameIndexViewTests
{
    private const int CeruleanCave = 141;
    private const int Mewtwo = 150;

    /// <summary>
    /// Verifies that showing a save builds the index of its game's species.
    /// </summary>
    [Fact]
    public async Task Showing_a_save_builds_the_index_of_its_game()
    {
        // Arrange
        var provider = Substitute.For<ISpeciesGameDataProvider>();
        provider.GetLocations(Mewtwo, GameFamily.FireRedLeafGreen, Arg.Any<string>(), Arg.Any<SaveGame?>())
            .Returns([new SpeciesLocation("Cerulean Cave", EncounterMethod.Special, 70, 70, [], CeruleanCave)]);
        var viewModel = CreateViewModel(provider);

        // Act
        viewModel.ShowProgress(CreateResult(GameFamily.FireRedLeafGreen));
        var index = await viewModel.GameIndex;

        // Assert
        Assert.NotNull(index);
        Assert.Equal(GameFamily.FireRedLeafGreen, index.Game);
        Assert.Equal([Mewtwo], index.GetSpeciesAt(CeruleanCave));
        provider.Received(151).GetLocations(Arg.Any<int>(), GameFamily.FireRedLeafGreen, Arg.Any<string>(), Arg.Any<SaveGame?>());
    }

    /// <summary>
    /// Verifies that reading the same save again keeps its index instead of building it again.
    /// </summary>
    [Fact]
    public async Task Reloading_the_same_save_keeps_its_index()
    {
        // Arrange
        var provider = Substitute.For<ISpeciesGameDataProvider>();
        var viewModel = CreateViewModel(provider);
        viewModel.ShowProgress(CreateResult(GameFamily.FireRedLeafGreen));
        var build = viewModel.GameIndex;
        await build;

        // Act
        viewModel.ReloadProgress(CreateResult(GameFamily.FireRedLeafGreen, caught: [1]));

        // Assert
        Assert.Same(build, viewModel.GameIndex);
    }

    /// <summary>
    /// Verifies that opening another save cancels the build of the previous save's index.
    /// </summary>
    [Fact]
    public async Task Opening_another_save_cancels_the_previous_build()
    {
        // Arrange
        using var firstSpeciesRead = new ManualResetEventSlim();
        using var release = new ManualResetEventSlim();
        var provider = Substitute.For<ISpeciesGameDataProvider>();
        provider.GetLocations(Arg.Any<int>(), GameFamily.FireRedLeafGreen, Arg.Any<string>(), Arg.Any<SaveGame?>())
            .Returns(_ =>
            {
                firstSpeciesRead.Set();
                release.Wait(TestContext.Current.CancellationToken);
                return (IReadOnlyList<SpeciesLocation>?)[];
            });
        var viewModel = CreateViewModel(provider);
        viewModel.ShowProgress(CreateResult(GameFamily.FireRedLeafGreen));
        var firstBuild = viewModel.GameIndex;
        firstSpeciesRead.Wait(TestContext.Current.CancellationToken);

        // Act
        viewModel.ShowProgress(CreateResult(GameFamily.RubySapphireEmerald));
        release.Set();

        // Assert
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => firstBuild);
        var index = await viewModel.GameIndex;
        Assert.Equal(GameFamily.RubySapphireEmerald, index?.Game);
    }

    /// <summary>
    /// Verifies that a save without a game family has no index.
    /// </summary>
    [Fact]
    public async Task A_save_without_a_game_family_has_no_index()
    {
        // Arrange
        var viewModel = CreateViewModel(Substitute.For<ISpeciesGameDataProvider>());

        // Act
        viewModel.ShowProgress(CreateResult(family: null));

        // Assert
        Assert.Null(await viewModel.GameIndex);
    }

    private static MainWindowViewModel CreateViewModel(ISpeciesGameDataProvider provider)
    {
        var names = Substitute.For<ISpeciesNameProvider>();
        names.GetName(Arg.Any<int>()).Returns(callInfo => $"Species {callInfo.Arg<int>()}");
        return new MainWindowViewModel(names, gameDataProvider: provider);
    }

    private static SaveFileReadResult CreateResult(GameFamily? family, int[]? caught = null)
    {
        caught ??= [];
        return new SaveFileReadResult(
            SaveFileKind.GameBoyAdvance,
            new PokedexProgress(caught.Length, caught.Length, 151, caught.ToHashSet(), caught.ToHashSet()),
            family);
    }
}
