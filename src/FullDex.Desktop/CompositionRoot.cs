using System.Reflection;
using FullDex.Application;
using FullDex.Infrastructure;

namespace FullDex.Desktop;

/// <summary>
/// Creates the application's runtime object graph.
/// </summary>
internal static class CompositionRoot
{
    private static readonly Lazy<HttpClient> ApiClient = new(() =>
    {
        var httpClient = new HttpClient
        {
            Timeout = TimeSpan.FromSeconds(10)
        };
        httpClient.DefaultRequestHeaders.UserAgent.ParseAdd("FullDex");
        return httpClient;
    });

    /// <summary>
    /// Gets the log of unexpected errors.
    /// </summary>
    public static ErrorLog ErrorLog { get; } = new(
        Path.Combine(ApplicationDataDirectory, "error-log.txt"),
        Version,
        Environment.GetFolderPath(Environment.SpecialFolder.UserProfile));

    /// <summary>
    /// Gets the version of FullDex, without the commit it was built from.
    /// </summary>
    public static string Version => InformationalVersion.Split('+')[0];

    private static string InformationalVersion =>
        typeof(CompositionRoot).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()!.InformationalVersion;

    private static string ApplicationDataDirectory => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "FullDex");

    private static string PokeApiCacheDirectory => Path.Combine(ApplicationDataDirectory, "pokeapi");

    private static string SpriteCacheDirectory => Path.Combine(ApplicationDataDirectory, "pokesprite");

    private static string PreferencesFilePath => Path.Combine(ApplicationDataDirectory, "preferences.json");

    private static string SaveHistoryFilePath => Path.Combine(ApplicationDataDirectory, "save-history.json");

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
    public static IRegionalPokedexProvider CreateRegionalPokedexProvider() =>
        new PokeApiRegionalPokedexProvider(ApiClient.Value, PokeApiCacheDirectory);

    /// <summary>
    /// Creates the provider that retrieves species Pokédex entries from PokéAPI.
    /// </summary>
    /// <returns>The configured species details provider.</returns>
    public static ISpeciesDetailsProvider CreateSpeciesDetailsProvider() =>
        new PokeApiSpeciesDetailsProvider(ApiClient.Value, PokeApiCacheDirectory);

    /// <summary>
    /// Creates the provider that retrieves localized game object names from PokéAPI.
    /// </summary>
    /// <returns>The configured game text provider.</returns>
    public static IGameTextProvider CreateGameTextProvider() =>
        new PokeApiGameTextProvider(ApiClient.Value, PokeApiCacheDirectory);

    /// <summary>
    /// Creates the provider that retrieves move power and categories from PokéAPI.
    /// </summary>
    /// <returns>The configured move data provider.</returns>
    public static IMoveDataProvider CreateMoveDataProvider() =>
        new PokeApiMoveDataProvider(ApiClient.Value, PokeApiCacheDirectory);

    /// <summary>
    /// Creates the provider that retrieves encounter chances and conditions from PokéAPI.
    /// </summary>
    /// <returns>The configured encounter chance provider.</returns>
    public static IEncounterChanceProvider CreateEncounterChanceProvider() =>
        new PokeApiEncounterChanceProvider(ApiClient.Value, PokeApiCacheDirectory);

    /// <summary>
    /// Creates the provider that retrieves sprites from PokéSprite.
    /// </summary>
    /// <returns>The configured sprite provider.</returns>
    public static ISpriteProvider CreateSpriteProvider() =>
        new PokespriteProvider(ApiClient.Value, SpriteCacheDirectory);

    /// <summary>
    /// Creates the store that remembers display options between launches.
    /// </summary>
    /// <returns>The configured preferences store.</returns>
    public static IUserPreferencesStore CreateUserPreferencesStore() =>
        new JsonUserPreferencesStore(PreferencesFilePath);

    /// <summary>
    /// Creates the store that remembers each save's progress between launches.
    /// </summary>
    /// <returns>The configured save history store.</returns>
    public static ISaveHistoryStore CreateSaveHistoryStore() =>
        new JsonSaveHistoryStore(SaveHistoryFilePath);

    /// <summary>
    /// Creates the service that finds and installs newer versions of FullDex.
    /// </summary>
    /// <returns>The configured updater.</returns>
    public static IAppUpdater CreateAppUpdater() =>
        new GitHubAppUpdater(
            ApiClient.Value,
            new Uri("https://" + MainWindow.SourceCodeDisplayAddress),
            InformationalVersion);

    /// <summary>
    /// Creates the main application window.
    /// </summary>
    /// <returns>The configured main window.</returns>
    public static MainWindow CreateMainWindow() =>
        new(
            CreateSaveFileReader(),
            new PkhexSpeciesNameProvider(),
            CreateRegionalPokedexProvider(),
            CreateSpeciesDetailsProvider(),
            CreateUserPreferencesStore(),
            new PkhexSpeciesGameDataProvider(),
            CreateGameTextProvider(),
            CreateMoveDataProvider(),
            CreateEncounterChanceProvider(),
            CreateSaveHistoryStore(),
            EmulatorSaveLocator.ForCurrentSystem(),
            CreateAppUpdater(),
            CreateSpriteProvider());
}
