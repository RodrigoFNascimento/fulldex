using FullDex.Application;
using FullDex.Infrastructure;

namespace FullDex.Desktop;

/// <summary>
/// Creates the application's runtime object graph.
/// </summary>
internal static class CompositionRoot
{
    /// <summary>
    /// Creates the save-file parser used by the application.
    /// </summary>
    /// <returns>The configured save-file parser.</returns>
    public static ISaveFileParser CreateSaveFileParser() =>
        new PkhexSaveFileParser();

    /// <summary>
    /// Creates the application service used to read save files.
    /// </summary>
    /// <returns>The configured save-file reader.</returns>
    public static SaveFileReader CreateSaveFileReader() =>
        new(CreateSaveFileParser());

    /// <summary>
    /// Creates the provider that retrieves regional Pokédex numbering from PokéAPI.
    /// </summary>
    /// <returns>The configured regional Pokédex provider.</returns>
    public static IRegionalPokedexProvider CreateRegionalPokedexProvider()
    {
        var httpClient = new HttpClient
        {
            Timeout = TimeSpan.FromSeconds(10)
        };
        httpClient.DefaultRequestHeaders.UserAgent.ParseAdd("FullDex");
        var cacheDirectory = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "FullDex",
            "pokeapi");
        return new PokeApiRegionalPokedexProvider(httpClient, cacheDirectory);
    }

    /// <summary>
    /// Creates the main application window.
    /// </summary>
    /// <returns>The configured main window.</returns>
    public static MainWindow CreateMainWindow() =>
        new(CreateSaveFileReader(), new PkhexSpeciesNameProvider(), CreateRegionalPokedexProvider());
}
