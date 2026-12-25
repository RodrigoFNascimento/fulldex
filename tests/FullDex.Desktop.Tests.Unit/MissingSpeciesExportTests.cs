using System.Globalization;
using FullDex.Application;
using FullDex.Desktop.Resources;
using FullDex.Domain;
using NSubstitute;
using Xunit;

namespace FullDex.Desktop.Tests.Unit;

/// <summary>
/// Verifies the export of the species that aren't caught yet.
/// </summary>
public sealed class MissingSpeciesExportTests
{
    /// <summary>
    /// Verifies that the missing species are those not caught, whatever the search and state filter show.
    /// </summary>
    [Fact]
    public void Missing_species_ignore_search_and_filter()
    {
        // Arrange
        var viewModel = CreateViewModel(showUnseen: false);
        viewModel.ShowProgress(CreateResult(caught: [1], seen: [1, 2]));
        viewModel.Filters.SearchText = "Bulbasaur";

        // Act
        var missing = viewModel.MissingSpecies;

        // Assert
        Assert.Equal([2, 3], missing.Select(row => row.SpeciesId));
    }

    /// <summary>
    /// Verifies that the CSV has a header, the list's numbers, names, and states, and keeps hidden names hidden.
    /// </summary>
    [Fact]
    public void Csv_lists_number_name_and_state_without_revealing_hidden_names()
    {
        // Arrange
        var viewModel = CreateViewModel(showUnseen: false);
        viewModel.ShowProgress(CreateResult(caught: [1], seen: [1, 2]));

        // Act
        var csv = MissingSpeciesExport.ToCsv(viewModel.MissingSpecies);

        // Assert
        var lines = csv.Split("\r\n", StringSplitOptions.RemoveEmptyEntries);
        Assert.Equal(
            [
                $"{UiText.ExportNumberColumn},{UiText.ExportNameColumn},{UiText.ExportStateColumn}",
                $"002,Ivysaur,{UiText.Seen}",
                $"003,{UiText.UnknownSpeciesName},{UiText.NotSeen}"
            ],
            lines);
    }

    /// <summary>
    /// Verifies that a name with a comma or a quote is quoted in the CSV.
    /// </summary>
    [Fact]
    public void Csv_quotes_names_with_commas_and_quotes()
    {
        // Arrange
        var row = new SpeciesStateViewModel(1, "Mr. \"Mime\", Jr.", SpeciesProgressState.Seen);

        // Act
        var csv = MissingSpeciesExport.ToCsv([row]);

        // Assert
        Assert.Contains("001,\"Mr. \"\"Mime\"\", Jr.\",", csv, StringComparison.Ordinal);
    }

    /// <summary>
    /// Verifies that plain text lists one species per line.
    /// </summary>
    [Fact]
    public void Plain_text_lists_one_species_per_line()
    {
        // Arrange
        var viewModel = CreateViewModel(showUnseen: true);
        viewModel.ShowProgress(CreateResult(caught: [1], seen: [1, 2]));

        // Act
        var text = MissingSpeciesExport.ToPlainText(viewModel.MissingSpecies);

        // Assert
        Assert.Equal(
            [
                string.Format(CultureInfo.CurrentCulture, UiText.ExportLineFormat, "002", "Ivysaur", UiText.Seen),
                string.Format(CultureInfo.CurrentCulture, UiText.ExportLineFormat, "003", "Venusaur", UiText.NotSeen)
            ],
            text.Split('\n', StringSplitOptions.RemoveEmptyEntries));
    }

    /// <summary>
    /// Verifies that a .txt file name chooses plain text and any other chooses CSV.
    /// </summary>
    [Theory]
    [InlineData("missing.txt", true)]
    [InlineData("MISSING.TXT", true)]
    [InlineData("missing.csv", false)]
    [InlineData("missing", false)]
    public void File_extension_chooses_the_format(string fileName, bool expected)
    {
        // Arrange
        // Act
        var plainText = MissingSpeciesExport.IsPlainText(fileName);

        // Assert
        Assert.Equal(expected, plainText);
    }

    private static MainWindowViewModel CreateViewModel(bool showUnseen)
    {
        var names = Substitute.For<ISpeciesNameProvider>();
        names.GetName(1).Returns("Bulbasaur");
        names.GetName(2).Returns("Ivysaur");
        names.GetName(3).Returns("Venusaur");
        var preferences = Substitute.For<IUserPreferencesStore>();
        preferences.Load().Returns(new UserPreferences(showUnseen));
        return new MainWindowViewModel(names, preferencesStore: preferences);
    }

    private static SaveFileReadResult CreateResult(int[] caught, int[] seen) => new(
        SaveFileKind.NintendoDs,
        new PokedexProgress(seen.Length, caught.Length, 3, seen.ToHashSet(), caught.ToHashSet()),
        GameFamily.BlackWhite);
}
