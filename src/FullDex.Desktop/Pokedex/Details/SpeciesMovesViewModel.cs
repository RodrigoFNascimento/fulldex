using System.Globalization;
using FullDex.Application;
using FullDex.Desktop.Resources;
using FullDex.Domain;

namespace FullDex.Desktop;

/// <summary>
/// Describes one move row of the Moves tab.
/// </summary>
/// <param name="MoveId">The move identifier in the games' internal numbering.</param>
/// <param name="LearnText">The level or machine, for example <c>16</c> or <c>TM24</c>, or an empty string for egg and tutor moves.</param>
/// <param name="Name">The localized move name.</param>
/// <param name="Type">The type badge, or <see langword="null"/> for a move without a type.</param>
/// <param name="Category">The localized category, or a loading or unknown placeholder.</param>
/// <param name="Power">The power, <c>—</c> for a move without fixed power, or a loading or unknown placeholder.</param>
internal sealed record MoveRowViewModel(int MoveId, string LearnText, string Name, PokemonTypeBadge? Type, string Category, string Power)
{
    /// <summary>
    /// Gets the values that assistive technologies announce for the row.
    /// </summary>
    public string AccessibleName => string.Join(
        ", ",
        new[] { LearnText, Name, Type?.Label ?? string.Empty, Category, $"{UiText.SpokenPower} {Power}" }.Where(value => value.Length > 0));
}

/// <summary>
/// Describes the moves of one learn method in the Moves tab.
/// </summary>
/// <param name="Title">The localized learn method, for example "Level-up".</param>
/// <param name="LearnHeader">The header of the level or machine column, or an empty string when the method has neither.</param>
/// <param name="Rows">The moves in display order.</param>
internal sealed record MoveSectionViewModel(string Title, string LearnHeader, IReadOnlyList<MoveRowViewModel> Rows)
{
    /// <summary>
    /// Gets the header of the level or machine column that assistive technologies announce.
    /// </summary>
    public string LearnHeaderAccessibleName => SpokenText.Expand(LearnHeader);
}

/// <summary>
/// Describes the moves the selected species learns, shown in the Moves tab.
/// </summary>
internal sealed class SpeciesMovesViewModel
{
    private SpeciesMovesViewModel(IReadOnlyList<MoveSectionViewModel> sections, bool isLoading)
    {
        Sections = sections;
        IsLoading = isLoading;
    }

    /// <summary>
    /// Gets the level-up, TM and HM, egg, and tutor sections that have moves, in that order.
    /// </summary>
    public IReadOnlyList<MoveSectionViewModel> Sections { get; }

    /// <summary>
    /// Gets a value indicating whether move power and categories are loading.
    /// </summary>
    public bool IsLoading { get; }

    /// <summary>
    /// Gets the distinct moves of a learnset, in display order.
    /// </summary>
    /// <param name="learnset">The species' learnset in the save's game.</param>
    /// <returns>The move identifiers.</returns>
    public static IReadOnlyList<int> GetMoveIds(SpeciesLearnset learnset)
    {
        ArgumentNullException.ThrowIfNull(learnset);
        return GetLists(learnset).SelectMany(list => list.Moves ?? []).Select(move => move.MoveId).Distinct().ToArray();
    }

    /// <summary>
    /// Gets a value indicating whether a learnset has any moves to show.
    /// </summary>
    /// <param name="learnset">The species' learnset in the save's game.</param>
    /// <returns><see langword="true"/> when at least one learn method has moves.</returns>
    public static bool HasMoves(SpeciesLearnset learnset) => GetMoveIds(learnset).Count > 0;

    /// <summary>
    /// Creates the Moves tab content.
    /// </summary>
    /// <param name="learnset">The species' learnset in the save's game.</param>
    /// <param name="game">The family of the save's game, which selects the category rules.</param>
    /// <param name="moveData">The power and category of each move that has loaded.</param>
    /// <param name="isLoading"><see langword="true"/> while the remaining moves load; <see langword="false"/> when they can't be loaded.</param>
    /// <param name="culture">The culture whose number format applies.</param>
    /// <returns>The Moves tab content.</returns>
    public static SpeciesMovesViewModel Create(
        SpeciesLearnset learnset,
        GameFamily game,
        IReadOnlyDictionary<int, MoveBattleData> moveData,
        bool isLoading,
        CultureInfo culture)
    {
        ArgumentNullException.ThrowIfNull(learnset);
        ArgumentNullException.ThrowIfNull(moveData);
        ArgumentNullException.ThrowIfNull(culture);

        var placeholder = isLoading ? UiText.LoadingShort : UiText.UnknownValue;
        MoveRowViewModel Row(LearnableMove move)
        {
            var learnText = move.Level?.ToString(culture) ?? move.Machine ?? string.Empty;
            var type = move.Type is { } moveType ? new PokemonTypeBadge(moveType) : null;
            if (!moveData.TryGetValue(move.MoveId, out var data))
            {
                return new(move.MoveId, learnText, move.Name, type, placeholder, placeholder);
            }

            var category = MoveCategoryRules.ForGame(game, data.DamageClass, move.Type);
            return new(
                move.MoveId,
                learnText,
                move.Name,
                type,
                UiText.Get($"MoveCategory{category}"),
                data.Power?.ToString(culture) ?? "—");
        }

        var sections = GetLists(learnset)
            .Where(list => list.Moves is { Count: > 0 })
            .Select(list => new MoveSectionViewModel(list.Title, list.LearnHeader, list.Moves!.Select(Row).ToArray()))
            .ToArray();
        return new(sections, isLoading);
    }

    private static (string Title, string LearnHeader, IReadOnlyList<LearnableMove>? Moves)[] GetLists(SpeciesLearnset learnset) =>
    [
        (UiText.LevelUpMoves, UiText.LevelColumn, learnset.LevelUp),
        (UiText.MachineMoves, UiText.MachineColumn, learnset.Machines),
        (UiText.EggMoves, string.Empty, learnset.Egg),
        (UiText.TutorMoves, string.Empty, learnset.Tutor)
    ];
}
