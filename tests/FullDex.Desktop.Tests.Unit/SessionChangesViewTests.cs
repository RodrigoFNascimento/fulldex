using System.Globalization;
using FullDex.Application;
using FullDex.Desktop.Resources;
using FullDex.Domain;
using NSubstitute;
using Xunit;

namespace FullDex.Desktop.Tests.Unit;

/// <summary>
/// Verifies what the top bar and status bar show about the changes since the save was opened in an earlier session.
/// </summary>
public sealed class SessionChangesViewTests
{
    private static readonly SaveIdentity Rosa = new(SaveFileKind.NintendoDs, GameFamily.BlackWhite, "Rosa", 12345);

    /// <summary>
    /// Verifies that a save read in an earlier session shows how many more species are seen and caught.
    /// </summary>
    [Fact]
    public void Save_from_an_earlier_session_shows_the_gains()
    {
        // Arrange
        var store = Substitute.For<ISaveHistoryStore>();
        store.Load(Rosa).Returns(CreateProgress(caught: [1], seen: [1]));
        var viewModel = CreateViewModel(store);

        // Act
        viewModel.ShowProgress(CreateResult(caught: [1, 2], seen: [1, 2, 3], Rosa));

        // Assert
        Assert.Equal(string.Format(CultureInfo.CurrentCulture, UiText.ChangeCountFormat, 1), viewModel.CaughtChangeText);
        Assert.Equal(string.Format(CultureInfo.CurrentCulture, UiText.ChangeCountFormat, 2), viewModel.SeenChangeText);
        Assert.True(viewModel.HasCaughtChange);
        Assert.Equal(
            string.Format(
                CultureInfo.CurrentCulture,
                UiText.SinceLastSessionFormat,
                string.Format(CultureInfo.CurrentCulture, UiText.CaughtSinceLastSessionFormat, 1)
                    + UiText.ListSeparator
                    + string.Format(CultureInfo.CurrentCulture, UiText.SeenSinceLastSessionFormat, 2)),
            viewModel.ChangeSinceLastSession);
        store.Received(1).Save(Rosa, Arg.Is<PokedexProgress>(progress => progress.CaughtCount == 2));
    }

    /// <summary>
    /// Verifies that a save read for the first time shows no changes, and is recorded for the next session.
    /// </summary>
    [Fact]
    public void First_read_shows_no_changes()
    {
        // Arrange
        var store = Substitute.For<ISaveHistoryStore>();
        var viewModel = CreateViewModel(store);

        // Act
        viewModel.ShowProgress(CreateResult(caught: [1], seen: [1], Rosa));

        // Assert
        Assert.False(viewModel.HasCaughtChange);
        Assert.False(viewModel.HasSeenChange);
        Assert.Empty(viewModel.ChangeSinceLastSession);
        store.Received(1).Save(Rosa, Arg.Any<PokedexProgress>());
    }

    /// <summary>
    /// Verifies that reloads keep comparing with the earlier session, not with the previous read.
    /// </summary>
    [Fact]
    public void Reloads_compare_with_the_earlier_session()
    {
        // Arrange
        var store = Substitute.For<ISaveHistoryStore>();
        store.Load(Rosa).Returns(CreateProgress(caught: [], seen: []));
        var viewModel = CreateViewModel(store);
        viewModel.ShowProgress(CreateResult(caught: [1], seen: [1], Rosa));

        // Act
        viewModel.ReloadProgress(CreateResult(caught: [1, 2], seen: [1, 2], Rosa));

        // Assert
        Assert.Equal(string.Format(CultureInfo.CurrentCulture, UiText.ChangeCountFormat, 2), viewModel.CaughtChangeText);
        store.Received(1).Load(Rosa);
        store.Received(2).Save(Rosa, Arg.Any<PokedexProgress>());
    }

    /// <summary>
    /// Verifies that a save without a trainer shows no changes and isn't recorded.
    /// </summary>
    [Fact]
    public void Save_without_identity_shows_no_changes()
    {
        // Arrange
        var store = Substitute.For<ISaveHistoryStore>();
        var viewModel = CreateViewModel(store);

        // Act
        viewModel.ShowProgress(CreateResult(caught: [1], seen: [1], identity: null));

        // Assert
        Assert.Empty(viewModel.ChangeSinceLastSession);
        store.DidNotReceiveWithAnyArgs().Save(default!, default!);
    }

    private static MainWindowViewModel CreateViewModel(ISaveHistoryStore store)
    {
        var names = Substitute.For<ISpeciesNameProvider>();
        names.GetName(Arg.Any<int>()).Returns(callInfo => $"Species {callInfo.Arg<int>()}");
        return new MainWindowViewModel(names, saveHistoryStore: store);
    }

    private static PokedexProgress CreateProgress(int[] caught, int[] seen) =>
        new(seen.Length, caught.Length, 3, seen.ToHashSet(), caught.ToHashSet());

    private static SaveFileReadResult CreateResult(int[] caught, int[] seen, SaveIdentity? identity) => new(
        SaveFileKind.NintendoDs,
        CreateProgress(caught, seen),
        GameFamily.BlackWhite,
        Identity: identity);
}
