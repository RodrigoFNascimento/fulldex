using System.Globalization;
using FullDex.Application;
using FullDex.Desktop.Resources;
using FullDex.Domain;
using NSubstitute;
using Xunit;

namespace FullDex.Desktop.Tests.Unit;

/// <summary>
/// Verifies the gender ratio row of the Info tab.
/// </summary>
public sealed class SpeciesGenderRowTests
{
    /// <summary>
    /// Verifies that a mixed ratio gives the male percentage first.
    /// </summary>
    [Fact]
    public void Mixed_ratio_shows_both_percentages()
    {
        // Arrange
        var ratio = GenderRatio.FromGameValue(31);

        // Act
        var row = SpeciesGenderRow.Create(ratio, CultureInfo.InvariantCulture);

        // Assert
        Assert.Equal(UiText.GenderRatioLabel, row.Label);
        Assert.Equal(string.Format(CultureInfo.InvariantCulture, UiText.GenderRatioFormat, "87.5%", "12.5%"), row.Value);
    }

    /// <summary>
    /// Verifies that single-gender and genderless species are described in words.
    /// </summary>
    [Fact]
    public void Single_gender_and_genderless_species_use_words()
    {
        // Arrange
        byte[] values = [0, 254, 255];

        // Act
        var rows = values.Select(value => SpeciesGenderRow.Create(GenderRatio.FromGameValue(value), CultureInfo.InvariantCulture)).ToArray();

        // Assert
        Assert.Equal([UiText.MaleOnly, UiText.FemaleOnly, UiText.Genderless], rows.Select(row => row.Value));
    }

    /// <summary>
    /// Verifies that the gender ratio row comes before the training rows in the Info tab.
    /// </summary>
    [Fact]
    public async Task Gender_ratio_row_precedes_training_rows()
    {
        // Arrange
        var gameDataProvider = Substitute.For<ISpeciesGameDataProvider>();
        gameDataProvider.GetGenderRatio(1, GameFamily.BlackWhite).Returns(GenderRatio.FromGameValue(127));
        gameDataProvider.GetTrainingData(1, GameFamily.BlackWhite)
            .Returns(new SpeciesTrainingData(45, null, null, null, null));
        var viewModel = new MainWindowViewModel(Substitute.For<ISpeciesNameProvider>(), gameDataProvider: gameDataProvider);
        var progress = new PokedexProgress(1, 1, 3, new HashSet<int> { 1 }, new HashSet<int> { 1 });

        // Act
        viewModel.ShowProgress(new SaveFileReadResult(SaveFileKind.NintendoDs, progress, GameFamily.BlackWhite));
        await viewModel.GameIndexApplied;

        // Assert
        Assert.Equal([UiText.GenderRatioLabel, UiText.CatchRateLabel], viewModel.InfoTab.DataRows.Select(row => row.Label));
    }
}
