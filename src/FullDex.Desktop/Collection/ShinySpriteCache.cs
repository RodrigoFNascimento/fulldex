using Avalonia.Media.Imaging;
using Avalonia.Threading;

namespace FullDex.Desktop;

/// <summary>
/// Loads the shiny sprites of the Collection screen's rows, and keeps them in memory for the session.
/// </summary>
/// <param name="loader">The loader of the sprites.</param>
internal sealed class ShinySpriteCache(PokespriteImageLoader loader)
{
    private const int MostDownloads = 8;
    private readonly Dictionary<string, Bitmap> sprites = [];
    private CancellationTokenSource? cancellation;

    /// <summary>
    /// Gets the task that completes when the sprites of the last rows shown have downloaded.
    /// </summary>
    public Task SpritesChange { get; private set; } = Task.CompletedTask;

    /// <summary>
    /// Shows the shiny sprites of rows whose species' name is shown, and downloads the ones not kept yet. The downloads for
    /// the rows shown before stop.
    /// </summary>
    /// <param name="rows">The rows, which keep their regular sprite until the shiny one is downloaded.</param>
    public void Show(IReadOnlyList<CollectionRowViewModel> rows)
    {
        Stop();
        var missing = new List<(CollectionRowViewModel Row, string Url)>();
        foreach (var row in rows.Where(row => row.Species.ShowsIdentity && !row.HasShinySprite))
        {
            if (PokespriteAssetCatalog.GetShinySpriteUrl(row.Species.SpriteUrl) is not { } url)
            {
                continue;
            }

            if (sprites.TryGetValue(url, out var sprite))
            {
                row.SetShinySprite(sprite);
            }
            else
            {
                missing.Add((row, url));
            }
        }

        if (missing.Count > 0)
        {
            cancellation = new CancellationTokenSource();
            // The species the player has come first, because their colors matter most.
            SpritesChange = LoadAsync([.. missing.OrderByDescending(item => item.Row.IsOwned)], cancellation.Token);
            BackgroundTask.Observe(SpritesChange);
        }
    }

    /// <summary>
    /// Stops the downloads, as when the list shows the regular sprites again.
    /// </summary>
    public void Stop()
    {
        cancellation?.Cancel();
        cancellation?.Dispose();
        cancellation = null;
        SpritesChange = Task.CompletedTask;
    }

    private async Task LoadAsync(IReadOnlyList<(CollectionRowViewModel Row, string Url)> missing, CancellationToken cancellationToken)
    {
        using var limiter = new SemaphoreSlim(MostDownloads);
        try
        {
            await Task.WhenAll(missing.Select(item => LoadAsync(item.Row, item.Url, limiter, cancellationToken)));
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
        }
    }

    private async Task LoadAsync(CollectionRowViewModel row, string url, SemaphoreSlim limiter, CancellationToken cancellationToken)
    {
        await limiter.WaitAsync(cancellationToken);
        try
        {
            if (await loader.LoadAsync(url, cancellationToken) is { } image)
            {
                Dispatcher.UIThread.Post(() =>
                {
                    sprites[url] = image;
                    row.SetShinySprite(image);
                });
            }
        }
        finally
        {
            limiter.Release();
        }
    }
}
