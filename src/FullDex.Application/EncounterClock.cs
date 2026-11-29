using FullDex.Domain;

namespace FullDex.Application;

/// <summary>
/// Describes the time of day, season, and weekday that decide which encounters of a game happen at a moment.
/// </summary>
/// <param name="TimeOfDay">
/// The game's time of day, <see cref="EncounterCondition.Morning"/>, <see cref="EncounterCondition.Day"/>, or
/// <see cref="EncounterCondition.Night"/>, or <see langword="null"/> when the game's encounters don't depend on it.
/// </param>
/// <param name="Season">
/// The game's season, <see cref="EncounterCondition.Spring"/> to <see cref="EncounterCondition.Winter"/>, or
/// <see langword="null"/> when the game has no seasons.
/// </param>
/// <param name="Weekday">The day of the week.</param>
public sealed record EncounterMoment(EncounterCondition? TimeOfDay, EncounterCondition? Season, DayOfWeek Weekday);

/// <summary>
/// Describes an encounter of a species that happens at a moment, with the chances that apply then.
/// </summary>
/// <param name="Location">The area and encounter method.</param>
/// <param name="Chances">The chances that apply at the moment, in display order.</param>
public sealed record AvailableEncounter(SpeciesLocation Location, IReadOnlyList<EncounterChance> Chances)
{
    /// <summary>
    /// Gets the highest chance, in percent, among the chances that apply.
    /// </summary>
    public int BestPercent => Chances.Max(chance => chance.MaxPercent);
}

/// <summary>
/// Applies the clock rules of each game to encounter chances, to tell which encounters happen at a moment.
/// </summary>
/// <remarks>
/// Gold, Silver, and Crystal have morning from 4:00, day from 10:00, and night from 18:00. Diamond, Pearl, Platinum,
/// HeartGold, and SoulSilver have the same morning and day, and night from 20:00. Sun, Moon, Ultra Sun, and Ultra Moon
/// have day from 6:00 and night from 18:00, and Moon and Ultra Moon run 12 hours apart from the clock. Black, White,
/// Black 2, and White 2 change season each month: spring in January, summer in February, autumn in March, winter in
/// April, and again from May and September. The other games' encounters don't depend on the clock.
/// </remarks>
public static class EncounterClock
{
    private static readonly EncounterCondition[] Times = [EncounterCondition.Morning, EncounterCondition.Day, EncounterCondition.Night];

    private static readonly EncounterCondition[] Seasons =
        [EncounterCondition.Spring, EncounterCondition.Summer, EncounterCondition.Autumn, EncounterCondition.Winter];

    private static readonly DayOfWeek[] BugContestDays = [DayOfWeek.Tuesday, DayOfWeek.Thursday, DayOfWeek.Saturday];

    /// <summary>
    /// Gets the moment of a game at a local time.
    /// </summary>
    /// <param name="localTime">The local time, usually the computer's clock.</param>
    /// <param name="game">The family of the save's game.</param>
    /// <param name="saveGame">The single game that created the save, or <see langword="null"/> when the save doesn't record it.</param>
    /// <returns>The game's time of day, season, and weekday.</returns>
    public static EncounterMoment At(DateTime localTime, GameFamily game, SaveGame? saveGame)
    {
        var shifted = saveGame is SaveGame.Moon or SaveGame.UltraMoon ? localTime.AddHours(12) : localTime;
        var hour = shifted.Hour;
        EncounterCondition? time = game switch
        {
            GameFamily.GoldSilver or GameFamily.Crystal => GetTime(hour, nightFrom: 18),
            GameFamily.DiamondPearl or GameFamily.Platinum or GameFamily.HeartGoldSoulSilver => GetTime(hour, nightFrom: 20),
            GameFamily.SunMoon or GameFamily.UltraSunUltraMoon => hour is >= 6 and < 18 ? EncounterCondition.Day : EncounterCondition.Night,
            _ => null
        };
        EncounterCondition? season = game is GameFamily.BlackWhite or GameFamily.Black2White2
            ? Seasons[(localTime.Month - 1) % Seasons.Length]
            : null;
        return new EncounterMoment(time, season, shifted.DayOfWeek);
    }

    /// <summary>
    /// Returns a value indicating whether the game keeps a clock of its own, which may differ from the computer's.
    /// </summary>
    /// <param name="game">The family of the save's game.</param>
    /// <returns><see langword="true"/> for Gold, Silver, and Crystal, whose cartridge has its own clock.</returns>
    public static bool HasOwnClock(GameFamily game) => game is GameFamily.GoldSilver or GameFamily.Crystal;

    /// <summary>
    /// Returns a value indicating whether a chance applies at a moment.
    /// </summary>
    /// <param name="chance">The chance.</param>
    /// <param name="moment">The game's moment.</param>
    /// <returns>
    /// <see langword="true"/> when the chance names the moment's time of day and season, or none, and doesn't need a
    /// swarm. A chance that names several times applies at any of them. Conditions the player controls, such as the
    /// Poké Radar, a GBA cartridge, the radio, or a Generation V spot, don't prevent it.
    /// </returns>
    public static bool AppliesAt(EncounterChance chance, EncounterMoment moment)
    {
        ArgumentNullException.ThrowIfNull(chance);
        ArgumentNullException.ThrowIfNull(moment);

        // The save doesn't record today's swarm species, so a swarm never counts as happening now.
        if (chance.Conditions.Contains(EncounterCondition.Swarm))
        {
            return false;
        }

        return Matches(chance.Conditions, Times, moment.TimeOfDay) && Matches(chance.Conditions, Seasons, moment.Season);
    }

    /// <summary>
    /// Returns a value indicating whether a chance depends on the clock: it names a time of day or a season that the
    /// moment's game tracks.
    /// </summary>
    /// <param name="chance">The chance.</param>
    /// <param name="moment">The game's moment.</param>
    /// <returns><see langword="true"/> when the chance applies only at some times of day or in some seasons.</returns>
    public static bool DependsOnClock(EncounterChance chance, EncounterMoment moment)
    {
        ArgumentNullException.ThrowIfNull(chance);
        ArgumentNullException.ThrowIfNull(moment);

        return (moment.TimeOfDay is not null && chance.Conditions.Any(Times.Contains))
            || (moment.Season is not null && chance.Conditions.Any(Seasons.Contains));
    }

    /// <summary>
    /// Finds the encounters of a species that happen at a moment.
    /// </summary>
    /// <param name="locations">The species' locations in the save's game.</param>
    /// <param name="chances">The species' chances, keyed by location number and encounter method.</param>
    /// <param name="saveGame">The single game the save is limited to, or <see langword="null"/> for every game of the family.</param>
    /// <param name="moment">The game's moment.</param>
    /// <returns>
    /// The encounters with a chance that applies at the moment, in the order of <paramref name="locations"/>. Encounters
    /// without known chances, swarms, and the Island Scan, whose species change by weekday, are left out, and the
    /// Bug-Catching Contest counts only on Tuesdays, Thursdays, and Saturdays.
    /// </returns>
    public static IReadOnlyList<AvailableEncounter> FindAvailable(
        IReadOnlyList<SpeciesLocation> locations,
        IReadOnlyDictionary<(int LocationId, EncounterMethod Method), IReadOnlyList<EncounterChance>> chances,
        SaveGame? saveGame,
        EncounterMoment moment)
    {
        ArgumentNullException.ThrowIfNull(locations);
        ArgumentNullException.ThrowIfNull(chances);
        ArgumentNullException.ThrowIfNull(moment);

        var available = new List<AvailableEncounter>();
        foreach (var location in locations)
        {
            if (!location.IsIn(saveGame)
                || !HappensOn(location.Method, moment.Weekday)
                || !chances.TryGetValue((location.LocationId, location.Method), out var locationChances))
            {
                continue;
            }

            var applying = locationChances.Where(chance => AppliesAt(chance, moment)).ToArray();
            if (applying.Length > 0)
            {
                available.Add(new AvailableEncounter(location, applying));
            }
        }

        return available;
    }

    /// <summary>
    /// Returns a value indicating whether an encounter method can have a known chance, so that its chances are worth loading.
    /// </summary>
    /// <param name="method">The encounter method.</param>
    /// <returns><see langword="true"/> for the wild methods that <see cref="FindAvailable"/> can list.</returns>
    public static bool CanHaveChances(EncounterMethod method) =>
        method is not (EncounterMethod.Swarm or EncounterMethod.IslandScan or EncounterMethod.HiddenGrotto or EncounterMethod.DexNav
            or EncounterMethod.UltraWormhole or EncounterMethod.Special or EncounterMethod.EventItem or EncounterMethod.Trade);

    private static bool HappensOn(EncounterMethod method, DayOfWeek weekday) =>
        CanHaveChances(method) && (method != EncounterMethod.BugContest || BugContestDays.Contains(weekday));

    private static EncounterCondition GetTime(int hour, int nightFrom) => hour switch
    {
        >= 4 and < 10 => EncounterCondition.Morning,
        >= 10 when hour < nightFrom => EncounterCondition.Day,
        _ => EncounterCondition.Night
    };

    // A chance without any condition of the group applies whatever the moment, and so does any chance when the game
    // doesn't track the group.
    private static bool Matches(IReadOnlyList<EncounterCondition> conditions, EncounterCondition[] group, EncounterCondition? current)
    {
        if (current is not { } now)
        {
            return true;
        }

        var named = conditions.Where(group.Contains).ToArray();
        return named.Length == 0 || named.Contains(now);
    }
}
