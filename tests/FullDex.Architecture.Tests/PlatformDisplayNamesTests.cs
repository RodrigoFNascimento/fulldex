using System.Globalization;
using FullDex.Application;
using FullDex.Desktop;
using FullDex.Domain;
using NSubstitute;
using Xunit;

namespace FullDex.Architecture.Tests;

/// <summary>
/// Verifies the readable platform names shown in the desktop interface.
/// </summary>
public sealed class PlatformDisplayNamesTests
{
    /// <summary>Verifies that each platform has a readable English name.</summary>
    [Theory]
    [InlineData(nameof(SaveFileKind.GameBoyAdvance), "Game Boy Advance")]
    [InlineData(nameof(SaveFileKind.NintendoDs), "Nintendo DS")]
    [InlineData(nameof(SaveFileKind.GameBoy), "Game Boy")]
    [InlineData(nameof(SaveFileKind.GameBoyColor), "Game Boy Color")]
    [InlineData(nameof(SaveFileKind.Nintendo3ds), "Nintendo 3DS")]
    [InlineData(nameof(SaveFileKind.Unknown), "Unknown platform")]
    public void Platform_has_readable_name(string kindName, string expectedName)
    {
        // Arrange
        var kind = Enum.Parse<SaveFileKind>(kindName);
        var originalCulture = CultureInfo.CurrentUICulture;
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("en-US");

        // Act
        var displayName = PlatformDisplayNames.Get(kind);
        CultureInfo.CurrentUICulture = originalCulture;

        // Assert
        Assert.Equal(expectedName, displayName);
    }

    /// <summary>Verifies that the top bar shows the readable platform name.</summary>
    [Fact]
    public void Top_bar_shows_readable_platform_name()
    {
        // Arrange
        var originalCulture = CultureInfo.CurrentUICulture;
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("en-US");
        var viewModel = new MainWindowViewModel(Substitute.For<ISpeciesNameProvider>());
        var progress = new PokedexProgress(0, 0, 1, new HashSet<int>(), new HashSet<int>());

        // Act
        viewModel.ShowProgress(new SaveFileReadResult(SaveFileKind.NintendoDs, progress));
        CultureInfo.CurrentUICulture = originalCulture;

        // Assert
        Assert.Equal("Nintendo DS Pokédex", viewModel.PlatformText);
    }

    /// <summary>Verifies that the Spanish top bar puts the platform name after "Pokédex de".</summary>
    [Fact]
    public void Spanish_top_bar_uses_spanish_word_order()
    {
        // Arrange
        var originalCulture = CultureInfo.CurrentUICulture;
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("es");
        var viewModel = new MainWindowViewModel(Substitute.For<ISpeciesNameProvider>());
        var progress = new PokedexProgress(0, 0, 1, new HashSet<int>(), new HashSet<int>());

        // Act
        viewModel.ShowProgress(new SaveFileReadResult(SaveFileKind.GameBoyAdvance, progress));
        CultureInfo.CurrentUICulture = originalCulture;

        // Assert
        Assert.Equal("Pokédex de Game Boy Advance", viewModel.PlatformText);
    }
}
