namespace FullDex.Desktop.Resources;

/// <summary>
/// Writes out the short forms of the interface for assistive technologies, which read abbreviations badly.
/// </summary>
internal static class SpokenText
{
    /// <summary>
    /// Separates sentences. A space isn't enough, because Windows voices take a word such as "Ice." for an abbreviation and
    /// read on without a pause.
    /// </summary>
    public const char SentenceSeparator = '\n';

    /// <summary>
    /// Replaces each short form in a label or value, such as "Sp. Atk" or "Lv.", with its long form.
    /// </summary>
    /// <param name="text">The localized text shown on the screen.</param>
    /// <returns>The localized text to read.</returns>
    public static string Expand(string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        (string Short, string Long)[] forms =
        [
            (UiText.SpecialAttackStat, UiText.SpokenSpecialAttack),
            (UiText.SpecialDefenseStat, UiText.SpokenSpecialDefense),
            (UiText.EffortValueYieldLabel, UiText.SpokenEffortValueYield),
            (UiText.BaseExperienceLabel, UiText.SpokenBaseExperience),
            (UiText.LevelColumn, UiText.SpokenLevel),
            (UiText.MachineColumn, UiText.SpokenMachineNumber)
        ];
        return forms.Aggregate(text, (result, form) => result.Replace(form.Short, form.Long, StringComparison.Ordinal));
    }
}
