using FullDex.Domain;
using Xunit;

namespace FullDex.Application.Tests.Unit;

/// <summary>
/// Tests the clock rules that tell which encounters of a game happen at a moment.
/// </summary>
public sealed class EncounterClockTests
{
    private const int Route29 = 29;
    private const int Route30 = 30;
    private const int NationalPark = 18;

    /// <summary>
    /// Verifies the times of day of the games whose encounters depend on them.
    /// </summary>
    /// <param name="game">The game family.</param>
    /// <param name="saveGame">The game that created the save.</param>
    /// <param name="hour">The computer's hour.</param>
    /// <param name="expected">The expected time of day.</param>
    [Theory]
    [InlineData(GameFamily.GoldSilver, null, 3, EncounterCondition.Night)]
    [InlineData(GameFamily.GoldSilver, null, 4, EncounterCondition.Morning)]
    [InlineData(GameFamily.Crystal, null, 10, EncounterCondition.Day)]
    [InlineData(GameFamily.Crystal, null, 18, EncounterCondition.Night)]
    [InlineData(GameFamily.HeartGoldSoulSilver, null, 18, EncounterCondition.Day)]
    [InlineData(GameFamily.DiamondPearl, null, 20, EncounterCondition.Night)]
    [InlineData(GameFamily.SunMoon, SaveGame.Sun, 6, EncounterCondition.Day)]
    [InlineData(GameFamily.SunMoon, SaveGame.Moon, 6, EncounterCondition.Night)]
    [InlineData(GameFamily.UltraSunUltraMoon, SaveGame.UltraMoon, 20, EncounterCondition.Day)]
    public void At_uses_each_games_times_of_day(GameFamily game, SaveGame? saveGame, int hour, EncounterCondition expected)
    {
        // Arrange
        var time = new DateTime(2026, 11, 29, hour, 30, 0, DateTimeKind.Local);

        // Act
        var moment = EncounterClock.At(time, game, saveGame);

        // Assert
        Assert.Equal(expected, moment.TimeOfDay);
        Assert.Null(moment.Season);
    }

    /// <summary>
    /// Verifies that the Generation V season changes every month and repeats every four months.
    /// </summary>
    /// <param name="month">The computer's month.</param>
    /// <param name="expected">The expected season.</param>
    [Theory]
    [InlineData(1, EncounterCondition.Spring)]
    [InlineData(2, EncounterCondition.Summer)]
    [InlineData(7, EncounterCondition.Autumn)]
    [InlineData(12, EncounterCondition.Winter)]
    public void At_gives_Generation_V_a_season_each_month(int month, EncounterCondition expected)
    {
        // Arrange
        var time = new DateTime(2026, month, 1, 12, 0, 0, DateTimeKind.Local);

        // Act
        var moment = EncounterClock.At(time, GameFamily.BlackWhite, SaveGame.Black);

        // Assert
        Assert.Equal(expected, moment.Season);
        Assert.Null(moment.TimeOfDay);
    }

    /// <summary>
    /// Verifies which conditions keep a chance from applying.
    /// </summary>
    [Fact]
    public void AppliesAt_follows_the_time_and_season_and_never_counts_swarms()
    {
        // Arrange
        var night = new EncounterMoment(EncounterCondition.Night, null, DayOfWeek.Monday);

        // Act
        var always = EncounterClock.AppliesAt(new EncounterChance(20, 20, []), night);
        var atNight = EncounterClock.AppliesAt(new EncounterChance(30, 30, [EncounterCondition.Night]), night);
        var morningOrDay = EncounterClock.AppliesAt(new EncounterChance(10, 10, [EncounterCondition.Morning, EncounterCondition.Day]), night);
        var radar = EncounterClock.AppliesAt(new EncounterChance(5, 5, [EncounterCondition.PokeRadar]), night);
        var swarm = EncounterClock.AppliesAt(new EncounterChance(40, 40, [EncounterCondition.Swarm]), night);
        var spring = EncounterClock.AppliesAt(new EncounterChance(5, 5, [EncounterCondition.Spring]), night);

        // Assert
        Assert.True(always);
        Assert.True(atNight);
        Assert.False(morningOrDay);
        Assert.True(radar);
        Assert.False(swarm);
        Assert.True(spring);
    }

    /// <summary>
    /// Verifies that only the encounters with a chance now are found, and the contest only on its days.
    /// </summary>
    [Fact]
    public void FindAvailable_keeps_the_encounters_that_happen_now()
    {
        // Arrange
        var locations = new SpeciesLocation[]
        {
            new("Route 29", EncounterMethod.Walking, 2, 4, [], Route29),
            new("Route 30", EncounterMethod.Walking, 3, 5, [], Route30),
            new("National Park", EncounterMethod.BugContest, 7, 18, [], NationalPark),
            new("Route 30", EncounterMethod.Headbutt, 3, 5, [], Route30)
        };
        var chances = new Dictionary<(int LocationId, EncounterMethod Method), IReadOnlyList<EncounterChance>>
        {
            [(Route29, EncounterMethod.Walking)] = [new EncounterChance(10, 10, [EncounterCondition.Morning]), new EncounterChance(85, 85, [EncounterCondition.Night])],
            [(Route30, EncounterMethod.Walking)] = [new EncounterChance(20, 20, [EncounterCondition.Morning, EncounterCondition.Day])],
            [(NationalPark, EncounterMethod.BugContest)] = [new EncounterChance(5, 5, [])]
        };
        var mondayNight = new EncounterMoment(EncounterCondition.Night, null, DayOfWeek.Monday);
        var tuesdayNight = mondayNight with { Weekday = DayOfWeek.Tuesday };

        // Act
        var monday = EncounterClock.FindAvailable(locations, chances, null, mondayNight);
        var tuesday = EncounterClock.FindAvailable(locations, chances, null, tuesdayNight);

        // Assert
        var route29 = Assert.Single(monday);
        Assert.Equal("Route 29", route29.Location.AreaName);
        Assert.Equal([new EncounterChance(85, 85, [EncounterCondition.Night])], route29.Chances);
        Assert.Equal(85, route29.BestPercent);
        Assert.Equal(["Route 29", "National Park"], tuesday.Select(encounter => encounter.Location.AreaName));
    }

    /// <summary>
    /// Verifies that an encounter of the other game of the pair is left out once the save's game is chosen.
    /// </summary>
    [Fact]
    public void FindAvailable_leaves_out_the_other_games_encounters()
    {
        // Arrange
        var locations = new SpeciesLocation[] { new("Route 29", EncounterMethod.Walking, 2, 4, ["Gold"], Route29, [SaveGame.Gold]) };
        var chances = new Dictionary<(int LocationId, EncounterMethod Method), IReadOnlyList<EncounterChance>>
        {
            [(Route29, EncounterMethod.Walking)] = [new EncounterChance(10, 10, [])]
        };
        var moment = new EncounterMoment(EncounterCondition.Day, null, DayOfWeek.Monday);

        // Act
        var available = EncounterClock.FindAvailable(locations, chances, SaveGame.Silver, moment);

        // Assert
        Assert.Empty(available);
    }
}
