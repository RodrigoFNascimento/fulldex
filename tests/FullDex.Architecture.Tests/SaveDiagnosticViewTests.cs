using System.Globalization;
using FullDex.Application;
using FullDex.Desktop;
using NSubstitute;
using Xunit;

namespace FullDex.Architecture.Tests;

/// <summary>
/// Verifies the messages about a save that can't be opened.
/// </summary>
public sealed class SaveDiagnosticViewTests
{
    /// <summary>Verifies that the banner and the status line word each failure in the app's language.</summary>
    [Theory]
    [InlineData("en", SaveFileDiagnosticKind.UnsupportedFormat, "Unsupported format", "This save file format is not supported yet.")]
    [InlineData("es", SaveFileDiagnosticKind.UnsupportedFormat, "Formato no compatible", "Este formato de archivo de guardado aún no es compatible.")]
    [InlineData("es", SaveFileDiagnosticKind.MalformedFile, "Archivo no válido", "El archivo de guardado seleccionado no es válido o está dañado.")]
    [InlineData("es", SaveFileDiagnosticKind.AccessDenied, "Error de acceso al archivo", "No se pudo acceder al archivo de guardado seleccionado.")]
    [InlineData("es", SaveFileDiagnosticKind.ReadFailure, "Error al leer el archivo", "No se pudo leer el archivo de guardado seleccionado.")]
    public void Words_the_failure_in_the_language_of_the_app(string culture, SaveFileDiagnosticKind kind, string title, string message)
    {
        // Arrange
        var originalCulture = CultureInfo.CurrentUICulture;
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(culture);
        try
        {
            var viewModel = new MainWindowViewModel(Substitute.For<ISpeciesNameProvider>(), Substitute.For<IRegionalPokedexProvider>());

            // Act
            viewModel.ShowDiagnostic(SaveFileReadOutcome.Failure(kind));

            // Assert
            Assert.Equal($"{title}: {message}", viewModel.DiagnosticSummary);
            Assert.Equal(message, viewModel.StatusMessage);
        }
        finally
        {
            CultureInfo.CurrentUICulture = originalCulture;
        }
    }
}
