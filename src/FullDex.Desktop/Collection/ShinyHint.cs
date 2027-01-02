using System.Globalization;
using FullDex.Desktop.Resources;

namespace FullDex.Desktop;

/// <summary>
/// Tells the player what to know about getting a shiny Pokémon of a species they have none of, on the Collection screen.
/// </summary>
/// <param name="Kind">What the hint says.</param>
/// <param name="ShortText">The text of the list's where column, for example "Evolve a spare Charmander".</param>
/// <param name="Note">The panel's sentence, which explains the short text.</param>
/// <param name="PreviousStageId">The species that can evolve into it, or <see langword="null"/> when the hint is about something else.</param>
/// <param name="SpareCount">How many shiny ones of the previous stage can evolve while the player keeps one.</param>
internal sealed record ShinyHint(ShinyHintKind Kind, string ShortText, string Note, int? PreviousStageId = null, int SpareCount = 0)
{
    /// <summary>
    /// Creates the hint for a species no game or event of the save's generation ever gave as a shiny Pokémon.
    /// </summary>
    /// <param name="name">The species' name.</param>
    /// <returns>The hint.</returns>
    public static ShinyHint CreateUnobtainable(string name) =>
        new(ShinyHintKind.Unobtainable, UiText.ShinyUnobtainable, Format(UiText.ShinyUnobtainableNoteFormat, name));

    /// <summary>
    /// Creates the hint for a species that can't be shiny in the save's game, but can come from another game or an event.
    /// </summary>
    /// <param name="name">The species' name.</param>
    /// <returns>The hint.</returns>
    public static ShinyHint CreateLocked(string name) =>
        new(ShinyHintKind.Locked, UiText.ShinyLocked, Format(UiText.ShinyLockedNoteFormat, name));

    /// <summary>
    /// Creates the hint for a species whose previous stage the player has as a shiny Pokémon.
    /// </summary>
    /// <param name="previousStageId">The species of the previous stage.</param>
    /// <param name="previousStage">The name of the previous stage.</param>
    /// <param name="shinyCount">
    /// How many shiny ones of the previous stage the player has. With a single one, the hint warns that evolving it leaves
    /// the previous stage without a shiny.
    /// </param>
    /// <returns>The hint.</returns>
    public static ShinyHint CreateEvolution(int previousStageId, string previousStage, int shinyCount) => shinyCount > 1
        ? new(
            ShinyHintKind.EvolveSpare,
            Format(UiText.ShinyEvolveSpareFormat, previousStage),
            Format(UiText.ShinyEvolveSpareNoteFormat, previousStage, shinyCount),
            previousStageId,
            shinyCount - 1)
        : new(
            ShinyHintKind.EvolveOnly,
            Format(UiText.ShinyEvolveOnlyFormat, previousStage),
            Format(UiText.ShinyEvolveOnlyNoteFormat, previousStage),
            previousStageId);

    private static string Format(string format, params object[] values) => string.Format(CultureInfo.CurrentCulture, format, values);
}

/// <summary>
/// Identifies what a <see cref="ShinyHint"/> says.
/// </summary>
internal enum ShinyHintKind
{
    /// <summary>
    /// No game or event of the generation gave a shiny one, so the species doesn't count toward the total.
    /// </summary>
    Unobtainable,

    /// <summary>
    /// The save's game can't give a shiny one, but another game or an event can.
    /// </summary>
    Locked,

    /// <summary>
    /// The player has at least two shiny ones of the previous stage, so one can evolve.
    /// </summary>
    EvolveSpare,

    /// <summary>
    /// The player has a single shiny one of the previous stage.
    /// </summary>
    EvolveOnly
}
