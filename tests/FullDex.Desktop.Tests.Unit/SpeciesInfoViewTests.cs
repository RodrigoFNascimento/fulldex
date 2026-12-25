using System.Globalization;
using FullDex.Application;
using FullDex.Desktop.Resources;
using FullDex.Domain;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using Xunit;

namespace FullDex.Desktop.Tests.Unit;

/// <summary>
/// Verifies the Pokédex entry shown in the info card of the selected species.
/// </summary>
public sealed class SpeciesInfoViewTests
{
    private const int CaughtSpeciesId = 4;
    private const int SeenSpeciesId = 2;
    private const int NotSeenSpeciesId = 3;

    /// <summary>
    /// Verifies that selecting a caught species shows its entry for the save's game.
    /// </summary>
    [Fact]
    public async Task Caught_species_shows_its_entry()
    {
        // Arrange
        var provider = Substitute.For<ISpeciesDetailsProvider>();
        provider.GetDetailsAsync(CaughtSpeciesId, GameFamily.Black2White2, Arg.Any<string>(), Arg.Any<RegionalForm?>(), Arg.Any<CancellationToken>())
            .Returns(new ValueTask<SpeciesDetails>(CreateDetails()));
        var viewModel = CreateViewModel(provider);
        viewModel.ShowProgress(CreateResult());
        await viewModel.GameIndexApplied;

        // Act
        viewModel.SelectedSpecies = viewModel.Species.Single(row => row.SpeciesId == CaughtSpeciesId);
        await viewModel.SpeciesInfoChange;

        // Assert
        var info = viewModel.SelectedSpeciesInfo;
        Assert.Equal("Cruel Pokémon", info.Category);
        Assert.Equal([PokemonType.Dark], info.Types.Select(badge => badge.Type));
        Assert.Equal("Their beautiful form comes from the muscles they have developed.", info.Description);
        Assert.False(info.IsLoading);
    }

    /// <summary>
    /// Verifies that a species whose regional form the save's game uses gets that form's entry and sprite.
    /// </summary>
    [Fact]
    public async Task Regional_form_gets_its_entry_and_sprite()
    {
        // Arrange
        var provider = Substitute.For<ISpeciesDetailsProvider>();
        provider.GetDetailsAsync(CaughtSpeciesId, GameFamily.SunMoon, Arg.Any<string>(), RegionalForm.Alolan, Arg.Any<CancellationToken>())
            .Returns(new ValueTask<SpeciesDetails>(CreateDetails()));
        var gameData = Substitute.For<ISpeciesGameDataProvider>();
        gameData.GetRegionalForm(CaughtSpeciesId, GameFamily.SunMoon).Returns(RegionalForm.Alolan);
        var nameProvider = Substitute.For<ISpeciesNameProvider>();
        nameProvider.GetName(Arg.Any<int>()).Returns(callInfo => $"Species {callInfo.Arg<int>()}");
        var viewModel = new MainWindowViewModel(nameProvider, speciesDetailsProvider: provider, gameDataProvider: gameData)
        {
            SpeciesInfoDownloadDelay = TimeSpan.Zero
        };
        viewModel.ShowProgress(CreateResult() with { Kind = SaveFileKind.Nintendo3ds, Family = GameFamily.SunMoon });
        await viewModel.GameIndexApplied;

        // Act
        viewModel.SelectedSpecies = viewModel.Species.Single(row => row.SpeciesId == CaughtSpeciesId);
        await viewModel.SpeciesInfoChange;

        // Assert
        Assert.Equal("Cruel Pokémon", viewModel.SelectedSpeciesInfo.Category);
        Assert.EndsWith("-alola.png", viewModel.SelectedSpecies.SpriteUrl, StringComparison.Ordinal);
        Assert.DoesNotContain("-alola", viewModel.Species.Single(row => row.SpeciesId == 1).SpriteUrl, StringComparison.Ordinal);
    }

    /// <summary>
    /// Verifies that a species that is seen but not caught shows placeholders without a request.
    /// </summary>
    [Fact]
    public async Task Seen_species_shows_placeholders_without_request()
    {
        // Arrange
        var provider = Substitute.For<ISpeciesDetailsProvider>();
        var viewModel = CreateViewModel(provider);
        viewModel.ShowProgress(CreateResult());
        await viewModel.GameIndexApplied;

        // Act
        viewModel.SelectedSpecies = viewModel.Species.Single(row => row.SpeciesId == SeenSpeciesId);
        await viewModel.SpeciesInfoChange;

        // Assert
        Assert.Equal(UiText.UnknownSpeciesCategory, viewModel.SelectedSpeciesInfo.Category);
        Assert.Empty(viewModel.SelectedSpeciesInfo.Types);
        Assert.Empty(viewModel.SelectedSpeciesInfo.Description);
        Assert.Empty(provider.ReceivedCalls());
    }

    /// <summary>
    /// Verifies that a failed request shows placeholders and explains the failure.
    /// </summary>
    [Fact]
    public async Task Unavailable_entry_shows_failure_message()
    {
        // Arrange
        var provider = Substitute.For<ISpeciesDetailsProvider>();
        provider.GetDetailsAsync(Arg.Any<int>(), Arg.Any<GameFamily?>(), Arg.Any<string>(), Arg.Any<RegionalForm?>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new SpeciesDetailsUnavailableException("offline"));
        var viewModel = CreateViewModel(provider);
        viewModel.ShowProgress(CreateResult());
        await viewModel.GameIndexApplied;

        // Act
        viewModel.SelectedSpecies = viewModel.Species.Single(row => row.SpeciesId == CaughtSpeciesId);
        await viewModel.SpeciesInfoChange;

        // Assert
        Assert.Equal(UiText.UnknownSpeciesCategory, viewModel.SelectedSpeciesInfo.Category);
        Assert.Equal(UiText.SpeciesDetailsUnavailable, viewModel.SelectedSpeciesInfo.Description);
    }

    /// <summary>
    /// Verifies that an entry loaded once is shown again without another request.
    /// </summary>
    [Fact]
    public async Task Loaded_entry_is_reused()
    {
        // Arrange
        var provider = Substitute.For<ISpeciesDetailsProvider>();
        provider.GetDetailsAsync(Arg.Any<int>(), Arg.Any<GameFamily?>(), Arg.Any<string>(), Arg.Any<RegionalForm?>(), Arg.Any<CancellationToken>())
            .Returns(new ValueTask<SpeciesDetails>(CreateDetails()));
        var viewModel = CreateViewModel(provider);
        viewModel.ShowProgress(CreateResult());
        await viewModel.GameIndexApplied;
        var caught = viewModel.Species.Single(row => row.SpeciesId == CaughtSpeciesId);
        viewModel.SelectedSpecies = caught;
        await viewModel.SpeciesInfoChange;
        viewModel.SelectedSpecies = viewModel.Species.Single(row => row.SpeciesId == SeenSpeciesId);
        await viewModel.SpeciesInfoChange;

        // Act
        viewModel.SelectedSpecies = caught;
        await viewModel.SpeciesInfoChange;

        // Assert
        Assert.Equal("Cruel Pokémon", viewModel.SelectedSpeciesInfo.Category);
        await provider.Received(1).GetDetailsAsync(
            CaughtSpeciesId,
            Arg.Any<GameFamily?>(),
            Arg.Any<string>(),
            Arg.Any<RegionalForm?>(),
            Arg.Any<CancellationToken>());
    }

    /// <summary>
    /// Verifies that a species that is seen but not caught shows its entry when all species data is shown.
    /// </summary>
    [Fact]
    public async Task Seen_species_shows_entry_when_all_data_is_shown()
    {
        // Arrange
        var provider = Substitute.For<ISpeciesDetailsProvider>();
        provider.GetDetailsAsync(SeenSpeciesId, GameFamily.Black2White2, Arg.Any<string>(), Arg.Any<RegionalForm?>(), Arg.Any<CancellationToken>())
            .Returns(new ValueTask<SpeciesDetails>(CreateDetails()));
        var viewModel = CreateViewModel(provider);
        viewModel.ShowAllSpeciesData = true;
        viewModel.ShowProgress(CreateResult());
        await viewModel.GameIndexApplied;

        // Act
        viewModel.SelectedSpecies = viewModel.Species.Single(row => row.SpeciesId == SeenSpeciesId);
        await viewModel.SpeciesInfoChange;

        // Assert
        Assert.Equal("Cruel Pokémon", viewModel.SelectedSpeciesInfo.Category);
    }

    /// <summary>
    /// Verifies that turning on the option shows the entry of the selected species without selecting it again.
    /// </summary>
    [Fact]
    public async Task Turning_on_all_data_shows_entry_of_selected_species()
    {
        // Arrange
        var provider = Substitute.For<ISpeciesDetailsProvider>();
        provider.GetDetailsAsync(SeenSpeciesId, GameFamily.Black2White2, Arg.Any<string>(), Arg.Any<RegionalForm?>(), Arg.Any<CancellationToken>())
            .Returns(new ValueTask<SpeciesDetails>(CreateDetails()));
        var viewModel = CreateViewModel(provider);
        viewModel.ShowProgress(CreateResult());
        await viewModel.GameIndexApplied;
        viewModel.SelectedSpecies = viewModel.Species.Single(row => row.SpeciesId == SeenSpeciesId);
        await viewModel.SpeciesInfoChange;

        // Act
        viewModel.ShowAllSpeciesData = true;
        await viewModel.SpeciesInfoChange;

        // Assert
        Assert.Equal("Cruel Pokémon", viewModel.SelectedSpeciesInfo.Category);
    }

    /// <summary>
    /// Verifies that showing all species data never reveals the entry of a species hidden as <c>?????</c>.
    /// </summary>
    [Fact]
    public async Task Hidden_unseen_species_shows_placeholders_when_all_data_is_shown()
    {
        // Arrange
        var provider = Substitute.For<ISpeciesDetailsProvider>();
        var viewModel = CreateViewModel(provider);
        viewModel.ShowAllSpeciesData = true;
        viewModel.ShowProgress(CreateResult());
        await viewModel.GameIndexApplied;

        // Act
        viewModel.SelectedSpecies = viewModel.Species.Single(row => row.SpeciesId == NotSeenSpeciesId);
        await viewModel.SpeciesInfoChange;

        // Assert
        Assert.Equal(UiText.UnknownSpeciesCategory, viewModel.SelectedSpeciesInfo.Category);
        await provider.DidNotReceive().GetDetailsAsync(
            NotSeenSpeciesId,
            Arg.Any<GameFamily?>(),
            Arg.Any<string>(),
            Arg.Any<RegionalForm?>(),
            Arg.Any<CancellationToken>());
    }

    /// <summary>
    /// Verifies that an unseen species shows its entry when both unseen species and all species data are shown.
    /// </summary>
    [Fact]
    public async Task Revealed_unseen_species_shows_entry_when_all_data_is_shown()
    {
        // Arrange
        var provider = Substitute.For<ISpeciesDetailsProvider>();
        provider.GetDetailsAsync(NotSeenSpeciesId, GameFamily.Black2White2, Arg.Any<string>(), Arg.Any<RegionalForm?>(), Arg.Any<CancellationToken>())
            .Returns(new ValueTask<SpeciesDetails>(CreateDetails()));
        var viewModel = CreateViewModel(provider);
        viewModel.ShowAllSpeciesData = true;
        viewModel.ShowProgress(CreateResult());
        await viewModel.GameIndexApplied;
        viewModel.SelectedSpecies = viewModel.Species.Single(row => row.SpeciesId == NotSeenSpeciesId);
        await viewModel.SpeciesInfoChange;

        // Act
        viewModel.ShowUnseenSpecies = true;
        await viewModel.SpeciesInfoChange;

        // Assert
        Assert.Equal("Cruel Pokémon", viewModel.SelectedSpeciesInfo.Category);
    }

    /// <summary>
    /// Verifies that sizes use feet, inches, and pounds in the United States, as the game does.
    /// </summary>
    [Fact]
    public void Imperial_regions_show_feet_and_pounds()
    {
        // Arrange
        var culture = CultureInfo.GetCultureInfo("en-US");

        // Act
        var height = SpeciesMeasurements.FormatHeight(1.1m, culture);
        var weight = SpeciesMeasurements.FormatWeight(37.5m, culture);

        // Assert
        Assert.Equal("3'07\"", height);
        Assert.Equal("82.7 lbs.", weight);
    }

    /// <summary>
    /// Verifies that sizes use meters and kilograms in metric regions, with the culture's decimal separator.
    /// </summary>
    [Fact]
    public void Metric_regions_show_meters_and_kilograms()
    {
        // Arrange
        var culture = CultureInfo.GetCultureInfo("es-ES");

        // Act
        var height = SpeciesMeasurements.FormatHeight(1.1m, culture);
        var weight = SpeciesMeasurements.FormatWeight(37.5m, culture);

        // Assert
        Assert.Equal("1,1 m", height);
        Assert.Equal("37,5 kg", weight);
    }

    /// <summary>
    /// Verifies that every type has a localized name.
    /// </summary>
    [Fact]
    public void Every_type_has_a_localized_name()
    {
        // Arrange
        var types = Enum.GetValues<PokemonType>();

        // Act
        var labels = types.Select(type => new PokemonTypeBadge(type).Label).ToArray();

        // Assert
        Assert.All(labels, label => Assert.DoesNotContain("Type", label, StringComparison.Ordinal));
    }

    private static MainWindowViewModel CreateViewModel(ISpeciesDetailsProvider provider)
    {
        var nameProvider = Substitute.For<ISpeciesNameProvider>();
        nameProvider.GetName(Arg.Any<int>()).Returns(callInfo => $"Species {callInfo.Arg<int>()}");
        return new MainWindowViewModel(nameProvider, speciesDetailsProvider: provider)
        {
            SpeciesInfoDownloadDelay = TimeSpan.Zero
        };
    }

    /// <summary>
    /// Verifies that the card is read with the category, height, and weight, and leaves out their placeholders.
    /// </summary>
    [Fact]
    public void Card_text_has_the_measures_only_when_they_are_known()
    {
        // Arrange
        var details = CreateDetails();
        var culture = CultureInfo.InvariantCulture;

        // Act
        var known = SpeciesInfoViewModel.FromDetails(details, culture);
        var unknown = SpeciesInfoViewModel.Unknown(culture);

        // Assert
        Assert.Equal(
            $"{details.Category}.\n{UiText.HeightAccessibleName}: {SpeciesMeasurements.SpeakHeight(details.HeightMeters, culture)}.\n{UiText.WeightAccessibleName}: {SpeciesMeasurements.SpeakWeight(details.WeightKilograms, culture)}.",
            known.AccessibleText);
        Assert.Empty(unknown.AccessibleText);
    }

    /// <summary>
    /// Verifies that screen readers get units as words, with one foot and one inch in the singular.
    /// </summary>
    /// <param name="cultureName">The culture whose measurement system applies.</param>
    /// <param name="meters">The height in meters.</param>
    /// <param name="expectedHeight">The height that is read.</param>
    /// <param name="expectedWeight">The weight of 37.5 kilograms that is read.</param>
    [Theory]
    [InlineData("en-GB", 0.6, "0.6 meters", "37.5 kilograms")]
    [InlineData("en-US", 1.1, "3 feet 7 inches", "82.7 pounds")]
    [InlineData("en-US", 0.33, "1 foot 1 inch", "82.7 pounds")]
    [InlineData("en-US", 0.2, "8 inches", "82.7 pounds")]
    [InlineData("es-ES", 0.6, "0,6 metros", "37,5 kilogramos")]
    public void Spoken_measures_write_out_their_units(string cultureName, double meters, string expectedHeight, string expectedWeight)
    {
        // Arrange
        var culture = CultureInfo.GetCultureInfo(cultureName);
        var original = CultureInfo.CurrentUICulture;
        CultureInfo.CurrentUICulture = culture;

        try
        {
            // Act
            var height = SpeciesMeasurements.SpeakHeight((decimal)meters, culture);
            var weight = SpeciesMeasurements.SpeakWeight(37.5m, culture);

            // Assert
            Assert.Equal(expectedHeight, height);
            Assert.Equal(expectedWeight, weight);
        }
        finally
        {
            CultureInfo.CurrentUICulture = original;
        }
    }

    private static SpeciesDetails CreateDetails() => new(
        CaughtSpeciesId,
        "Cruel Pokémon",
        [PokemonType.Dark],
        1.1m,
        37.5m,
        "Their beautiful form comes from the muscles they have developed.");

    private static SaveFileReadResult CreateResult()
    {
        var seen = new HashSet<int> { 1, SeenSpeciesId, CaughtSpeciesId };
        var caught = new HashSet<int> { CaughtSpeciesId };
        var progress = new PokedexProgress(seen.Count, caught.Count, 4, seen, caught);
        return new SaveFileReadResult(SaveFileKind.NintendoDs, progress, GameFamily.Black2White2);
    }
}
