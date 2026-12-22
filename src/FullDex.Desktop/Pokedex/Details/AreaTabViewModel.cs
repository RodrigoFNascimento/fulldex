using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using FullDex.Application;
using FullDex.Domain;

namespace FullDex.Desktop;

/// <summary>
/// Describes the areas of the selected species that the Area tab shows.
/// </summary>
/// <param name="SpeciesId">The stable national species identifier.</param>
/// <param name="Game">The family of the save's game.</param>
/// <param name="SaveGame">The single game that created the save, or <see langword="null"/> when the save doesn't record it.</param>
/// <param name="Locations">The species' locations in the save's game.</param>
/// <param name="RegionMap">The schematic map of the save's region, or <see langword="null"/> when it has none.</param>
/// <param name="Form">The regional form the save's game uses for the species, or <see langword="null"/> for the regular form.</param>
internal sealed record SpeciesAreaSource(
    int SpeciesId,
    GameFamily Game,
    SaveGame? SaveGame,
    IReadOnlyList<SpeciesLocation> Locations,
    RegionMap? RegionMap,
    RegionalForm? Form = null);

/// <summary>
/// Exposes the areas of the Area tab, and loads their encounter chances while the tab is open.
/// </summary>
internal sealed class AreaTabViewModel : ObservableObject
{
    private readonly IEncounterChanceProvider? encounterChanceProvider;
    private readonly TimeProvider timeProvider;
    private readonly Dictionary<(int SpeciesId, GameFamily Game, SaveGame? SaveGame), IReadOnlyDictionary<(int LocationId, EncounterMethod Method), IReadOnlyList<EncounterChance>>> loadedChances = [];
    private CancellationTokenSource? chanceCancellation;
    private SpeciesLocationsViewModel? locations;

    /// <summary>
    /// Initializes a new instance of the <see cref="AreaTabViewModel"/> class.
    /// </summary>
    /// <param name="encounterChanceProvider">The provider of encounter chances, or <see langword="null"/> to show the areas without them.</param>
    /// <param name="timeProvider">The clock that marks the chances that apply now, or <see langword="null"/> for the computer's clock.</param>
    public AreaTabViewModel(IEncounterChanceProvider? encounterChanceProvider, TimeProvider? timeProvider = null)
    {
        this.encounterChanceProvider = encounterChanceProvider;
        this.timeProvider = timeProvider ?? TimeProvider.System;
    }

    /// <summary>
    /// Gets the areas shown in the tab, or <see langword="null"/> when the tab is closed or the species doesn't show them.
    /// </summary>
    public SpeciesLocationsViewModel? Locations
    {
        get => locations;
        private set => SetProperty(ref locations, value);
    }

    /// <summary>
    /// Gets or sets how long the tab must stay open on a species before its encounter chances are downloaded.
    /// </summary>
    internal TimeSpan DownloadDelay { get; set; }

    /// <summary>
    /// Shows the areas of a species and loads their encounter chances when they haven't been downloaded yet.
    /// </summary>
    /// <param name="source">The areas to show, or <see langword="null"/> to clear the tab.</param>
    /// <returns>
    /// A task whose result is <see langword="false"/> when the chances couldn't be loaded, and <see langword="true"/>
    /// otherwise, including when the load is replaced by a newer one.
    /// </returns>
    public async Task<bool> ShowAsync(SpeciesAreaSource? source)
    {
        chanceCancellation?.Cancel();
        chanceCancellation?.Dispose();
        chanceCancellation = null;

        if (source is null)
        {
            Locations = null;
            return true;
        }

        var culture = CultureInfo.CurrentCulture;
        var moment = EncounterClock.At(timeProvider.GetLocalNow().DateTime, source.Game, source.SaveGame);
        var key = (source.SpeciesId, source.Game, source.SaveGame);
        if (loadedChances.TryGetValue(key, out var known) || encounterChanceProvider is null || source.Locations.Count == 0)
        {
            Locations = SpeciesLocationsViewModel.FromLocations(source.Locations, culture, source.RegionMap, known, moment);
            return true;
        }

        var cancellation = new CancellationTokenSource();
        chanceCancellation = cancellation;
        Locations = SpeciesLocationsViewModel.FromLocations(source.Locations, culture, source.RegionMap);
        try
        {
            if (DownloadDelay > TimeSpan.Zero)
            {
                await Task.Delay(DownloadDelay, cancellation.Token);
            }

            var chances = await encounterChanceProvider.GetChancesAsync(
                source.SpeciesId,
                source.Game,
                source.SaveGame,
                source.Form,
                cancellation.Token);
            if (cancellation.IsCancellationRequested)
            {
                return true;
            }

            loadedChances[key] = chances;
            Locations = SpeciesLocationsViewModel.FromLocations(source.Locations, culture, source.RegionMap, chances, moment);
            return true;
        }
        catch (EncounterChanceUnavailableException)
        {
            return cancellation.IsCancellationRequested;
        }
        catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
        {
            return true;
        }
    }
}
