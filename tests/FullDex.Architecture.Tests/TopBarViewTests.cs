using System.Globalization;
using FullDex.Application;
using FullDex.Desktop;
using FullDex.Domain;
using NSubstitute;
using Xunit;

namespace FullDex.Architecture.Tests;

/// <summary>
/// Verifies the top bar's progress readout and save button, and the save menu's recent saves.
/// </summary>
public sealed class TopBarViewTests
{
    /// <summary>Verifies that the progress readout counts the current view and gives its completion.</summary>
    [Fact]
    public void Progress_readout_counts_the_view()
    {
        // Arrange
        var originalCulture = CultureInfo.CurrentCulture;
        var originalUiCulture = CultureInfo.CurrentUICulture;
        CultureInfo.CurrentCulture = CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("en-US");
        var viewModel = new MainWindowViewModel(Substitute.For<ISpeciesNameProvider>());
        var progress = new PokedexProgress(3, 2, 4, new HashSet<int> { 1, 2, 3 }, new HashSet<int> { 1, 2 });

        // Act
        viewModel.ShowProgress(new SaveFileReadResult(SaveFileKind.NintendoDs, progress));
        var accessibleName = viewModel.ProgressAccessibleName;
        CultureInfo.CurrentCulture = originalCulture;
        CultureInfo.CurrentUICulture = originalUiCulture;

        // Assert
        Assert.Equal(2, viewModel.CaughtCount);
        Assert.Equal(3, viewModel.SeenCount);
        Assert.Equal(1, viewModel.SeenOnlyCount);
        Assert.Equal(4, viewModel.ViewTotal);
        Assert.Equal("50%", viewModel.CompletionText);
        Assert.Equal("2 caught, 3 seen, 50% of 4", accessibleName);
    }

    /// <summary>Verifies that the save button names the trainer, both games of a save that doesn't record its game, and the ID.</summary>
    [Fact]
    public void Save_button_shows_trainer_game_and_id()
    {
        // Arrange
        var originalUiCulture = CultureInfo.CurrentUICulture;
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("en-US");
        var viewModel = new MainWindowViewModel(Substitute.For<ISpeciesNameProvider>());
        // The visible ID is the low 16 bits: 31415 is 0x7AB7, and the secret ID is in the high bits.
        var identity = new SaveIdentity(SaveFileKind.GameBoyAdvance, GameFamily.FireRedLeafGreen, "Red", 0x1234_7AB7);

        // Act
        viewModel.ShowProgress(CreateResult(SaveFileKind.GameBoyAdvance, GameFamily.FireRedLeafGreen, identity));
        var either = viewModel.SaveDetail;
        viewModel.SelectedGameChoice = viewModel.GameChoices[1];
        var chosen = viewModel.SaveDetail;
        CultureInfo.CurrentUICulture = originalUiCulture;

        // Assert
        Assert.Equal("Red", viewModel.SaveTitle);
        Assert.Equal("FireRed or LeafGreen · ID 31415", either);
        Assert.Equal("FireRed · ID 31415", chosen);
    }

    /// <summary>Verifies that a Generation VII save shows the six-digit ID those games show.</summary>
    [Fact]
    public void Generation_seven_save_shows_six_digit_id()
    {
        // Arrange
        var viewModel = new MainWindowViewModel(Substitute.For<ISpeciesNameProvider>());
        var identity = new SaveIdentity(SaveFileKind.Nintendo3ds, GameFamily.SunMoon, "Elio", 123_456_789);

        // Act
        viewModel.ShowProgress(CreateResult(SaveFileKind.Nintendo3ds, GameFamily.SunMoon, identity, SaveGame.Sun));

        // Assert
        Assert.EndsWith("ID 456789", viewModel.SaveDetail, StringComparison.Ordinal);
    }

    /// <summary>Verifies that the save menu lists every recent save except the open one.</summary>
    [Fact]
    public void Save_menu_leaves_out_the_open_save()
    {
        // Arrange
        var first = Path.GetFullPath("a.sav");
        var second = Path.GetFullPath("b.sav");
        var preferencesStore = Substitute.For<IUserPreferencesStore>();
        preferencesStore.Load().Returns(new UserPreferences(false, RecentSaves: [first, second]));
        var viewModel = new MainWindowViewModel(Substitute.For<ISpeciesNameProvider>(), preferencesStore: preferencesStore);
        var listedBefore = viewModel.OtherRecentSaves.Select(save => save.Path).ToArray();

        // Act
        viewModel.SetSavePath(first);

        // Assert
        Assert.True(viewModel.HasSaveButton);
        Assert.Equal([first, second], listedBefore);
        Assert.Equal([second], viewModel.OtherRecentSaves.Select(save => save.Path));
        Assert.True(viewModel.HasSavePath);
    }

    /// <summary>Verifies that the save button is hidden on first launch, with no save open or remembered.</summary>
    [Fact]
    public void Save_button_is_hidden_without_a_save()
    {
        // Arrange
        var nameProvider = Substitute.For<ISpeciesNameProvider>();

        // Act
        var viewModel = new MainWindowViewModel(nameProvider);

        // Assert
        Assert.False(viewModel.HasSaveButton);
        Assert.False(viewModel.HasOtherRecentSaves);
    }

    private static SaveFileReadResult CreateResult(SaveFileKind kind, GameFamily family, SaveIdentity identity, SaveGame? game = null) => new(
        kind,
        new PokedexProgress(0, 0, 3, new HashSet<int>(), new HashSet<int>()),
        family,
        game,
        identity);
}
