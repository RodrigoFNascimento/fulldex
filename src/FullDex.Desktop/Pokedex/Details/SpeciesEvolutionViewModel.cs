using System.Globalization;
using FullDex.Application;
using FullDex.Desktop.Resources;

namespace FullDex.Desktop;

/// <summary>
/// Describes one stage of the evolution family shown in the Evolution tab.
/// </summary>
/// <param name="SpeciesId">The stable national species identifier.</param>
/// <param name="Name">The species name, or <c>?????</c> when the list hides it.</param>
/// <param name="Condition">How the previous stage evolves into this one, or an empty string for the first stage.</param>
/// <param name="IndentWidth">The indent in pixels, which grows with each evolution from the first stage.</param>
/// <param name="IsSelected">A value indicating whether the stage is the selected species.</param>
/// <param name="CanSelect">A value indicating whether selecting the stage selects its species in the list.</param>
/// <param name="ProgressState">How far the save has progressed with the stage's species, which its marker shows.</param>
internal sealed record EvolutionStageViewModel(
    int SpeciesId,
    string Name,
    string Condition,
    double IndentWidth,
    bool IsSelected,
    bool CanSelect,
    SpeciesProgressState ProgressState) : ISpeciesProgressMarker
{
    /// <inheritdoc />
    public bool IsCaught => ProgressState == SpeciesProgressState.Caught;

    /// <inheritdoc />
    public bool IsSeenOnly => ProgressState == SpeciesProgressState.Seen;

    /// <inheritdoc />
    public bool IsNotSeen => ProgressState == SpeciesProgressState.NotSeen;

    /// <summary>
    /// Gets a value indicating whether the stage has an evolution condition.
    /// </summary>
    public bool HasCondition => Condition.Length > 0;

    /// <summary>
    /// Gets the name, progress state, and condition that assistive technologies announce for the stage.
    /// </summary>
    public string AccessibleName
    {
        get
        {
            var nameAndState = string.Format(
                CultureInfo.CurrentCulture,
                UiText.EvolutionStageAccessibleNameFormat,
                Name,
                ProgressState switch
                {
                    SpeciesProgressState.Caught => UiText.Caught,
                    SpeciesProgressState.Seen => UiText.Seen,
                    _ => UiText.NotSeen
                });
            return HasCondition ? $"{nameAndState}: {Condition}" : nameAndState;
        }
    }
}

/// <summary>
/// Describes the evolution family shown in the Evolution tab of the selected species.
/// </summary>
internal sealed class SpeciesEvolutionViewModel
{
    private const double IndentPerStage = 20;

    private SpeciesEvolutionViewModel(IReadOnlyList<EvolutionStageViewModel> stages)
    {
        Stages = stages;
    }

    /// <summary>
    /// Gets the stages from the first to the last, each followed by the stages it evolves into.
    /// </summary>
    public IReadOnlyList<EvolutionStageViewModel> Stages { get; }

    /// <summary>
    /// Gets a value indicating whether the species doesn't evolve and has no pre-evolution.
    /// </summary>
    public bool DoesNotEvolve => Stages.Count == 1;

    /// <summary>
    /// Creates the Evolution tab content for a species' family.
    /// </summary>
    /// <param name="chain">The family in the save's game.</param>
    /// <param name="selectedSpeciesId">The selected species, which the tab highlights.</param>
    /// <param name="getName">Gets the name of a species as the list shows it.</param>
    /// <param name="canSelect">Gets a value indicating whether a species can be selected in the current list view.</param>
    /// <param name="getState">Gets how far the save has progressed with a species.</param>
    /// <param name="culture">The culture whose number format applies.</param>
    /// <returns>The Evolution tab content.</returns>
    public static SpeciesEvolutionViewModel FromChain(
        EvolutionChain chain,
        int selectedSpeciesId,
        Func<int, string> getName,
        Func<int, bool> canSelect,
        Func<int, SpeciesProgressState> getState,
        CultureInfo culture)
    {
        ArgumentNullException.ThrowIfNull(chain);
        ArgumentNullException.ThrowIfNull(getName);
        ArgumentNullException.ThrowIfNull(canSelect);
        ArgumentNullException.ThrowIfNull(getState);
        ArgumentNullException.ThrowIfNull(culture);

        return new(chain.Stages
            .Select(stage => new EvolutionStageViewModel(
                stage.SpeciesId,
                getName(stage.SpeciesId),
                string.Join(
                    UiText.EvolutionConditionSeparator,
                    stage.Conditions.Select(condition => FormatCondition(condition, getName, culture))),
                stage.Depth * IndentPerStage,
                stage.SpeciesId == selectedSpeciesId,
                stage.SpeciesId != selectedSpeciesId && canSelect(stage.SpeciesId),
                getState(stage.SpeciesId)))
            .ToArray());
    }

    /// <summary>
    /// Describes an evolution condition in words, for example "Level 16" or "Use Thunder Stone".
    /// </summary>
    /// <param name="condition">The condition.</param>
    /// <param name="getName">Gets the name of a species as the list shows it.</param>
    /// <param name="culture">The culture whose number format applies.</param>
    /// <returns>The condition in words.</returns>
    public static string FormatCondition(EvolutionCondition condition, Func<int, string> getName, CultureInfo culture)
    {
        ArgumentNullException.ThrowIfNull(condition);
        ArgumentNullException.ThrowIfNull(getName);

        var key = condition is { Trigger: EvolutionTrigger.Level, Level: null } ? "EvolutionLevelUp" : $"Evolution{condition.Trigger}";
        object? argument = condition.Level?.ToString(culture)
            ?? condition.ItemName
            ?? condition.MoveName
            ?? (condition.OtherSpeciesId is { } other ? getName(other) : null)
            ?? (condition.MoveType is { } type ? UiText.Get($"Type{type}") : null);
        return string.Format(culture, UiText.Get(key), argument);
    }
}
