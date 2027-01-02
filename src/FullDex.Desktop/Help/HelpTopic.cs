using FullDex.Desktop.Resources;

namespace FullDex.Desktop;

/// <summary>
/// Identifies a topic of the help screen.
/// </summary>
internal enum HelpTopicId
{
    /// <summary>
    /// What a save file is, and where to find it.
    /// </summary>
    SaveFile,

    /// <summary>
    /// What to do when a file won't open.
    /// </summary>
    Files,

    /// <summary>
    /// What the Pokédex markers, the "NEW" tag, and the star for shiny Pokémon mean.
    /// </summary>
    Symbols,

    /// <summary>
    /// What the Collection counts, and how its Shiny toggle works.
    /// </summary>
    Collection,

    /// <summary>
    /// What each of the Planner's goals lists.
    /// </summary>
    Planner,

    /// <summary>
    /// Why species are hidden, and the options that show them.
    /// </summary>
    Spoilers
}

/// <summary>
/// Holds one topic of the help screen.
/// </summary>
/// <param name="Id">The topic.</param>
/// <param name="Title">The localized title.</param>
/// <param name="Entries">The topic's pieces of help, in reading order.</param>
internal sealed record HelpTopic(HelpTopicId Id, string Title, IReadOnlyList<HelpEntry> Entries)
{
    /// <summary>
    /// Creates every topic, in the language of the app.
    /// </summary>
    /// <remarks>
    /// The names of goals, buttons, and options are the interface's own texts, so the help always names them as the screens do.
    /// </remarks>
    /// <returns>The topics, in the order the help screen lists them.</returns>
    public static IReadOnlyList<HelpTopic> CreateAll() =>
    [
        new(HelpTopicId.SaveFile, UiText.SaveHelpHeading, HelpEntry.CreateSaveHelp()),
        new(HelpTopicId.Files, UiText.HelpTopicFiles,
        [
            new(UiText.HelpFileGameTitle, UiText.DiagnosticGameText),
            new(UiText.HelpFileStateTitle, UiText.DiagnosticSaveStateText),
            new(UiText.HelpFileArchiveTitle, UiText.DiagnosticArchiveText),
            new(UiText.HelpFileDamagedTitle, UiText.DiagnosticMalformedText),
            new(UiText.HelpFileLockedTitle, UiText.DiagnosticReadText)
        ]),
        new(HelpTopicId.Symbols, UiText.HelpTopicSymbols,
        [
            new(UiText.Caught, UiText.HelpSymbolCaught, new SpeciesMarker(SpeciesProgressState.Caught)),
            new(UiText.Seen, UiText.HelpSymbolSeen, new SpeciesMarker(SpeciesProgressState.Seen)),
            new(UiText.NotSeen, UiText.HelpSymbolNotSeen, new SpeciesMarker(SpeciesProgressState.NotSeen)),
            new(UiText.NewBadge, UiText.HelpSymbolNew),
            new(UiText.HelpSymbolShinyTitle, UiText.HelpSymbolShiny, ShowsShinyMark: true),
            new(UiText.HelpSymbolOwnedTitle, UiText.HelpSymbolOwned)
        ]),
        new(HelpTopicId.Collection, UiText.HelpTopicCollection,
        [
            new(UiText.HelpCollectionTitle, UiText.HelpCollection),
            new(UiText.CollectionShiny, UiText.HelpShiny),
            new(UiText.CollectionNeedShiny, UiText.HelpNeedShiny),
            new(UiText.HelpShinyEvolveTitle, UiText.HelpShinyEvolve),
            new(UiText.ShinyUnobtainable, UiText.HelpShinyUnobtainable),
            new(UiText.ShinyLocked, UiText.HelpShinyLocked),
            new(UiText.AllMyGames, UiText.HelpCollectionAllMyGames)
        ]),
        new(HelpTopicId.Planner, UiText.HelpTopicPlanner,
        [
            new(UiText.GoalCatchableNow, UiText.HelpGoalCatchableNow),
            new(UiText.GoalPlace, UiText.HelpGoalPlace),
            new(UiText.GoalReadyToEvolve, UiText.HelpGoalReadyToEvolve),
            new(UiText.GoalReadyToBreed, UiText.HelpGoalReadyToBreed),
            new(UiText.GoalObtainable, UiText.HelpGoalObtainable),
            new(UiText.GoalElsewhere, UiText.HelpGoalElsewhere),
            new(UiText.GoalInMyOtherGames, UiText.HelpGoalInMyGames),
            new(UiText.GoalGroupRewards, UiText.HelpGoalRewards)
        ]),
        new(HelpTopicId.Spoilers, UiText.HelpTopicSpoilers,
        [
            new(UiText.HelpHiddenNamesTitle, UiText.HelpHiddenNames),
            new(UiText.ShowUnseenSpecies, UiText.HelpShowUnseen),
            new(UiText.ShowAllSpeciesData, UiText.HelpShowAllData),
            new(UiText.HelpHiddenPlannerTitle, UiText.HelpHiddenPlanner)
        ])
    ];

    /// <summary>
    /// Returns the title, which assistive technologies announce for the topic.
    /// </summary>
    /// <returns>The localized title.</returns>
    public override string ToString() => Title;
}
