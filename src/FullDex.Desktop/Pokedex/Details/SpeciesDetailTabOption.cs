using FullDex.Desktop.Resources;

namespace FullDex.Desktop;

/// <summary>
/// Pairs a species detail tab with its localized label for the tab bar.
/// </summary>
/// <param name="Tab">The tab shown when the option is selected.</param>
/// <param name="Label">The localized label shown for the option.</param>
internal sealed record SpeciesDetailTabOption(SpeciesDetailTab Tab, string Label)
{
    /// <summary>
    /// Creates the option for a tab with its localized label.
    /// </summary>
    /// <param name="tab">The tab.</param>
    /// <returns>The tab option.</returns>
    public static SpeciesDetailTabOption For(SpeciesDetailTab tab) => new(tab, tab switch
    {
        SpeciesDetailTab.Info => UiText.InfoTab,
        SpeciesDetailTab.Stats => UiText.StatsTab,
        SpeciesDetailTab.Moves => UiText.MovesTab,
        SpeciesDetailTab.Evolution => UiText.EvolutionTab,
        SpeciesDetailTab.Area => UiText.AreaTab,
        SpeciesDetailTab.Forms => UiText.FormsTab,
        _ => throw new ArgumentOutOfRangeException(nameof(tab), tab, null)
    });

    /// <summary>
    /// Returns the option after or before the current one, wrapping around at either end, as Ctrl+Tab and Ctrl+Shift+Tab do.
    /// </summary>
    /// <param name="options">The options shown in the tab bar.</param>
    /// <param name="current">The selected option, or <see langword="null"/> when none is selected.</param>
    /// <param name="forward"><see langword="true"/> to move to the next option; <see langword="false"/> to move to the previous one.</param>
    /// <returns>The adjacent option, or <see langword="null"/> when there are no options.</returns>
    public static SpeciesDetailTabOption? Adjacent(
        IReadOnlyList<SpeciesDetailTabOption> options,
        SpeciesDetailTabOption? current,
        bool forward)
    {
        ArgumentNullException.ThrowIfNull(options);

        if (options.Count == 0)
        {
            return null;
        }

        var index = current is null ? -1 : IndexOf(options, current.Tab);
        if (index < 0)
        {
            return options[0];
        }

        var step = forward ? 1 : -1;
        return options[(index + step + options.Count) % options.Count];
    }

    /// <summary>
    /// Returns the label, which assistive technologies announce for the option.
    /// </summary>
    /// <returns>The localized label.</returns>
    public override string ToString() => Label;

    private static int IndexOf(IReadOnlyList<SpeciesDetailTabOption> options, SpeciesDetailTab tab)
    {
        for (var index = 0; index < options.Count; index++)
        {
            if (options[index].Tab == tab)
            {
                return index;
            }
        }

        return -1;
    }
}
