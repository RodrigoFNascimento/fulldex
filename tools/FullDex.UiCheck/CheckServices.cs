using System.Net;
using System.Net.Sockets;
using FullDex.Application;
using FullDex.Domain;

namespace FullDex.UiCheck;

/// <summary>
/// Keeps the preferences in memory, so a check never changes the user's own.
/// </summary>
/// <param name="preferences">The preferences the window starts with.</param>
internal sealed class MemoryPreferencesStore(UserPreferences preferences) : IUserPreferencesStore
{
    private UserPreferences current = preferences;

    public UserPreferences Load() => current;

    public void Save(UserPreferences preferences) => current = preferences;
}

/// <summary>
/// Keeps the save history in memory, so a check never changes the user's own.
/// </summary>
internal sealed class MemorySaveHistoryStore : ISaveHistoryStore
{
    private readonly Dictionary<string, PokedexProgress> history = [];

    public PokedexProgress? Load(SaveIdentity identity) => history.GetValueOrDefault(identity.Key);

    public void Save(SaveIdentity identity, PokedexProgress progress) => history[identity.Key] = progress;
}

/// <summary>
/// Finds only the given saves, so the user's own never appear in a check.
/// </summary>
/// <param name="paths">The paths of the saves to find.</param>
internal sealed class FixedSaveLocator(IReadOnlyList<string> paths) : ISaveFileLocator
{
    public IReadOnlyList<SaveFileCandidate> FindCandidates(CancellationToken cancellationToken = default) =>
        [.. paths.Select(path => new SaveFileCandidate(path, "mGBA", File.GetLastWriteTimeUtc(path)))];
}

/// <summary>
/// Finds the given update, which it can't install.
/// </summary>
/// <param name="version">The version to find, or <see langword="null"/> to find no update.</param>
internal sealed class FixedUpdate(string? version) : IAppUpdater
{
    public string CurrentVersion => "1.0.0";

    public bool IsDevelopmentBuild => false;

    public Uri? CurrentReleasePage => new("https://example.test/v1.0.0");

    public Task<AppUpdate?> FindUpdateAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult(version is null ? null : new AppUpdate(version, new Uri($"https://example.test/v{version}"), CanInstall: true));

    public Task InstallAndRestartAsync(AppUpdate update, IProgress<int> progress, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException();
}

/// <summary>
/// Makes every download of the process fail at once, so a check gives the same result on every run.
/// </summary>
internal static class NetworkBlock
{
    /// <summary>
    /// Sends the requests of every <see cref="HttpClient"/> to a local proxy that closes each connection. Call it before
    /// the first request.
    /// </summary>
    public static void Start()
    {
        // An address where nothing listens would work too, but Windows retries a refused connection for two seconds.
        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        HttpClient.DefaultProxy = new WebProxy(new Uri($"http://{listener.LocalEndpoint}"));
        _ = Task.Run(async () =>
        {
            while (true)
            {
                using var connection = await listener.AcceptTcpClientAsync();
            }
        });
    }
}
