using System.Globalization;
using FullDex.Application;
using FullDex.Desktop.Resources;
using FullDex.Domain;
using NSubstitute;
using Xunit;

namespace FullDex.Desktop.Tests.Unit;

/// <summary>
/// Verifies the messages about a save that can't be opened.
/// </summary>
public sealed class SaveDiagnosticViewTests
{
    /// <summary>Verifies that each failure names the file and says what to do, in the app's language.</summary>
    /// <param name="culture">The language.</param>
    /// <param name="kind">The failure.</param>
    /// <param name="title">The expected title.</param>
    /// <param name="advice">A part of the expected message that says what to do.</param>
    [Theory]
    [InlineData("en", SaveFileDiagnosticKind.UnsupportedFormat, "red.sav isn't a save that FullDex can read", "use the save file itself")]
    [InlineData("en", SaveFileDiagnosticKind.MalformedFile, "red.sav is damaged or incomplete", "Save again inside the game")]
    [InlineData("en", SaveFileDiagnosticKind.AccessDenied, "red.sav couldn't be opened", "open the copy")]
    [InlineData("en", SaveFileDiagnosticKind.ReadFailure, "red.sav couldn't be opened", "try again")]
    [InlineData("es", SaveFileDiagnosticKind.MalformedFile, "red.sav está dañado o incompleto", "Vuelve a guardar")]
    public void Failure_names_the_file_and_says_what_to_do(string culture, SaveFileDiagnosticKind kind, string title, string advice)
    {
        // Arrange
        var originalCulture = CultureInfo.CurrentUICulture;
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(culture);
        try
        {
            var viewModel = CreateViewModel();

            // Act
            viewModel.ShowDiagnostic(kind, "red.sav");

            // Assert
            Assert.True(viewModel.HasDiagnostic);
            Assert.Equal(title, viewModel.DiagnosticTitle);
            Assert.Contains(advice, viewModel.DiagnosticText, StringComparison.Ordinal);
            // The banner says it all, so the status no longer says that the file is being read.
            Assert.Empty(viewModel.StatusMessage);
        }
        finally
        {
            CultureInfo.CurrentUICulture = originalCulture;
        }
    }

    /// <summary>Verifies that a file known by its name gets advice of its own, without an offer to report a problem.</summary>
    /// <param name="fileName">The file's name.</param>
    /// <param name="titleKey">The key of the expected title.</param>
    [Theory]
    [InlineData("Emerald.gba", nameof(UiText.DiagnosticGameTitleFormat))]
    [InlineData("Emerald.state1", nameof(UiText.DiagnosticSaveStateTitleFormat))]
    [InlineData("Black.dsv", nameof(UiText.DiagnosticDeSmuMETitleFormat))]
    [InlineData("saves.zip", nameof(UiText.DiagnosticArchiveTitleFormat))]
    public void Wrong_file_is_named_for_what_it_is(string fileName, string titleKey)
    {
        // Arrange
        var viewModel = CreateViewModel();

        // Act
        viewModel.ShowDiagnostic(SaveFileDiagnosticKind.UnsupportedFormat, fileName);

        // Assert
        Assert.Equal(string.Format(CultureInfo.CurrentCulture, UiText.Get(titleKey), fileName), viewModel.DiagnosticTitle);
        Assert.False(viewModel.CanReportDiagnostic);
    }

    /// <summary>Verifies that a file that couldn't be opened isn't blamed on its name, because it was never read.</summary>
    [Fact]
    public void Locked_file_is_not_named_for_what_it_may_be()
    {
        // Arrange
        var viewModel = CreateViewModel();

        // Act
        viewModel.ShowDiagnostic(SaveFileDiagnosticKind.ReadFailure, "Emerald.gba");

        // Assert
        Assert.Equal(UiText.DiagnosticReadText, viewModel.DiagnosticText);
        Assert.True(viewModel.CanReportDiagnostic);
    }

    /// <summary>Verifies that the message says the open save stays, and that dismissing it or opening a save hides it.</summary>
    [Fact]
    public void Message_says_the_open_save_stays_until_it_is_dismissed()
    {
        // Arrange
        var viewModel = CreateViewModel();
        var save = new SaveFileReadResult(
            SaveFileKind.GameBoyAdvance,
            new PokedexProgress(0, 0, 3, new HashSet<int>(), new HashSet<int>()));
        viewModel.ShowDiagnostic(SaveFileDiagnosticKind.MalformedFile, "red.sav");
        var withoutSave = viewModel.DiagnosticText;
        viewModel.ShowProgress(save);
        var afterOpening = viewModel.HasDiagnostic;

        // Act
        viewModel.ShowDiagnostic(SaveFileDiagnosticKind.MalformedFile, "red.sav");
        var withSave = viewModel.DiagnosticText;
        viewModel.DismissDiagnostic();

        // Assert
        Assert.DoesNotContain(UiText.DiagnosticKeepsSave, withoutSave, StringComparison.Ordinal);
        Assert.False(afterOpening);
        Assert.EndsWith(UiText.DiagnosticKeepsSave, withSave, StringComparison.Ordinal);
        Assert.False(viewModel.HasDiagnostic);
    }

    private static MainWindowViewModel CreateViewModel() =>
        new(Substitute.For<ISpeciesNameProvider>(), Substitute.For<IRegionalPokedexProvider>());
}
