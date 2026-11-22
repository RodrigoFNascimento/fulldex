using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using FullDex.Application;
using FullDex.Domain;

namespace FullDex.Desktop;

/// <summary>
/// Exposes the moves of the Moves tab, and loads their power and categories while the tab is open.
/// </summary>
internal sealed class MovesTabViewModel : ObservableObject
{
    // A few requests at a time keep the first visit quick without flooding PokéAPI.
    private const int MoveDataRequestLimit = 4;

    private readonly IMoveDataProvider? moveDataProvider;
    private readonly Dictionary<(int MoveId, RegionalPokedex Game), MoveBattleData> loadedMoveData = [];
    private CancellationTokenSource? moveDataCancellation;
    private SpeciesMovesViewModel? moves;

    /// <summary>
    /// Initializes a new instance of the <see cref="MovesTabViewModel"/> class.
    /// </summary>
    /// <param name="moveDataProvider">The provider of move power and categories, or <see langword="null"/> to show them as unknown.</param>
    public MovesTabViewModel(IMoveDataProvider? moveDataProvider)
    {
        this.moveDataProvider = moveDataProvider;
    }

    /// <summary>
    /// Gets the moves shown in the tab, or <see langword="null"/> when the tab is closed or the species doesn't show them.
    /// </summary>
    public SpeciesMovesViewModel? Moves
    {
        get => moves;
        private set => SetProperty(ref moves, value);
    }

    /// <summary>
    /// Gets or sets how long the tab must stay open on a species before its move data is downloaded.
    /// </summary>
    internal TimeSpan DownloadDelay { get; set; }

    /// <summary>
    /// Shows a learnset and loads the power and categories of its moves that haven't been downloaded yet.
    /// </summary>
    /// <param name="learnset">The learnset to show, or <see langword="null"/> to clear the tab.</param>
    /// <param name="game">The save's game, whose move power and categories are shown.</param>
    /// <returns>
    /// A task whose result is <see langword="false"/> when some moves couldn't be loaded, and <see langword="true"/>
    /// otherwise, including when the load is replaced by a newer one.
    /// </returns>
    public async Task<bool> ShowAsync(SpeciesLearnset? learnset, RegionalPokedex? game)
    {
        moveDataCancellation?.Cancel();
        moveDataCancellation?.Dispose();
        moveDataCancellation = null;

        if (learnset is null || game is not { } saveGame)
        {
            Moves = null;
            return true;
        }

        var culture = CultureInfo.CurrentCulture;
        var moveIds = SpeciesMovesViewModel.GetMoveIds(learnset);
        var known = new Dictionary<int, MoveBattleData>();
        foreach (var id in moveIds)
        {
            if (loadedMoveData.TryGetValue((id, saveGame), out var data))
            {
                known[id] = data;
            }
        }

        var missing = moveIds.Where(id => !known.ContainsKey(id)).ToArray();
        if (missing.Length == 0 || moveDataProvider is null)
        {
            Moves = SpeciesMovesViewModel.Create(learnset, saveGame, known, isLoading: false, culture);
            return true;
        }

        var cancellation = new CancellationTokenSource();
        moveDataCancellation = cancellation;
        Moves = SpeciesMovesViewModel.Create(learnset, saveGame, known, isLoading: true, culture);
        try
        {
            if (DownloadDelay > TimeSpan.Zero)
            {
                await Task.Delay(DownloadDelay, cancellation.Token);
            }

            using var throttle = new SemaphoreSlim(MoveDataRequestLimit);
            var failed = false;
            await Task.WhenAll(missing.Select(async id =>
            {
                await throttle.WaitAsync(cancellation.Token);
                try
                {
                    var data = await moveDataProvider.GetMoveAsync(id, saveGame, cancellation.Token);
                    lock (known)
                    {
                        known[id] = data;
                    }
                }
                catch (MoveDataUnavailableException)
                {
                    failed = true;
                }
                finally
                {
                    throttle.Release();
                }
            }));

            if (cancellation.IsCancellationRequested)
            {
                return true;
            }

            foreach (var (id, data) in known)
            {
                loadedMoveData[(id, saveGame)] = data;
            }

            Moves = SpeciesMovesViewModel.Create(learnset, saveGame, known, isLoading: false, culture);
            return !failed;
        }
        catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
        {
            return true;
        }
    }
}
