using FullDex.Domain;
using PKHeX.Core;

namespace FullDex.Infrastructure;

/// <summary>
/// Reads the forms a save's Pokédex records as seen.
/// </summary>
/// <remarks>
/// <para>
/// Red, Blue, Yellow, Gold, Silver, Crystal, and the Generation III games record no forms that FullDex shows: the
/// Generation III games keep only the first Unown and Spinda seen. Diamond and Pearl keep the forms of Unown, Deoxys,
/// Burmy, Wormadam, Shellos, and Gastrodon as a list in the order they were seen; Platinum adds Rotom, Giratina, and
/// Shaymin, and HeartGold and SoulSilver also add Pichu, whose list holds male, female, and Spiky-eared. Generation V
/// and VI saves keep a seen flag for each form, one set for regular and one for shiny Pokémon. Generation VII saves
/// keep the seen flags of each form in the species flags, after the last species, where the regular form's flags are
/// the species' own.
/// </para>
/// <para>
/// Forms that last only for a battle, such as Mega Evolutions and Primal Reversion, and Totem Pokémon aren't counted.
/// Neither are forms that look the same as another form, such as Zygarde with Power Construct, Rockruff with Own Tempo, and
/// Mothim's cloaks, nor Meowstic's female form, which is a difference between male and female Pokémon.
/// </para>
/// </remarks>
internal static class PkhexFormProgress
{
    private const byte NoForm = Zukan4.FORM_NONE;

    private static readonly ushort[] DiamondPearlSpecies =
    [
        (ushort)Species.Unown, (ushort)Species.Deoxys, (ushort)Species.Burmy, (ushort)Species.Wormadam,
        (ushort)Species.Shellos, (ushort)Species.Gastrodon
    ];

    private static readonly ushort[] PlatinumSpecies =
        [.. DiamondPearlSpecies, (ushort)Species.Rotom, (ushort)Species.Giratina, (ushort)Species.Shaymin];

    private static readonly ushort[] HeartGoldSoulSilverSpecies = [.. PlatinumSpecies, (ushort)Species.Pichu];

    private static readonly HashSet<(ushort Species, byte Form)> UncountedForms =
    [
        ((ushort)Species.Meowstic, 1),
        ((ushort)Species.Greninja, 2),
        ((ushort)Species.Zygarde, 2),
        ((ushort)Species.Zygarde, 3),
        ((ushort)Species.Rockruff, 1)
    ];

    // Ultra Sun and Ultra Moon record the cloak of the Burmy that Mothim evolved from, and the pattern Scatterbug and
    // Spewpa will have as Vivillon, but these species look the same in every form.
    private static readonly HashSet<ushort> SameLookingSpecies =
        [(ushort)Species.Mothim, (ushort)Species.Scatterbug, (ushort)Species.Spewpa];

    /// <summary>
    /// Reads the forms a save records for each species that has more than one counted form.
    /// </summary>
    /// <param name="save">The parsed save file.</param>
    /// <param name="seenSpecies">The species the save records as seen. A form counts as seen only when its species is.</param>
    /// <returns>The forms of each species, keyed by species identifier, or an empty dictionary when the game records none.</returns>
    public static IReadOnlyDictionary<int, SpeciesForms> Read(SaveFile save, IReadOnlySet<int> seenSpecies)
    {
        ArgumentNullException.ThrowIfNull(save);
        ArgumentNullException.ThrowIfNull(seenSpecies);

        var forms = new Dictionary<int, SpeciesForms>();
        foreach (var (species, seen) in ReadSeenForms(save))
        {
            var counted = seen.Where(form => IsCounted(species, form.Form, save.Generation)).ToArray();
            if (counted.Length < 2)
            {
                continue;
            }

            var isSpeciesSeen = seenSpecies.Contains(species);
            forms[species] = new SpeciesForms(
                [.. counted.Select(form => (int)form.Form)],
                counted.Where(form => isSpeciesSeen && form.IsSeen).Select(form => (int)form.Form).ToHashSet());
        }

        return forms;
    }

    private static bool IsCounted(ushort species, byte form, byte generation) =>
        !FormInfo.IsBattleOnlyForm(species, form, generation)
        && !FormInfo.IsTotemForm(species, form)
        && !UncountedForms.Contains((species, form))
        && !(form > 0 && SameLookingSpecies.Contains(species));

    private static IEnumerable<(ushort Species, IReadOnlyList<(byte Form, bool IsSeen)> Forms)> ReadSeenForms(SaveFile save) => save switch
    {
        SAV4HGSS heartGold => ReadGenerationFour(heartGold, HeartGoldSoulSilverSpecies),
        SAV4Pt platinum => ReadGenerationFour(platinum, PlatinumSpecies),
        SAV4DP diamond => ReadGenerationFour(diamond, DiamondPearlSpecies),
        SAV5 generationFive => ReadFormFlags(
            generationFive.MaxSpeciesID,
            species => generationFive.Zukan.GetFormIndex(species),
            index => generationFive.Zukan.GetFormFlag(index, 0) || generationFive.Zukan.GetFormFlag(index, 1)),
        SAV6XY xy => ReadFormFlags(
            xy.MaxSpeciesID,
            species => xy.Zukan.GetFormIndex(species),
            index => xy.Zukan.GetFormFlag(index, 0) || xy.Zukan.GetFormFlag(index, 1)),
        SAV6AO omegaRuby => ReadFormFlags(
            omegaRuby.MaxSpeciesID,
            species => omegaRuby.Zukan.GetFormIndex(species),
            index => omegaRuby.Zukan.GetFormFlag(index, 0) || omegaRuby.Zukan.GetFormFlag(index, 1)),
        SAV7USUM ultraSun => ReadGenerationSeven(ultraSun, DexFormUtil.GetDexFormCountUSUM),
        SAV7SM sun => ReadGenerationSeven(sun, DexFormUtil.GetDexFormCountSM),
        _ => []
    };

    private static IEnumerable<(ushort, IReadOnlyList<(byte, bool)>)> ReadGenerationFour(SAV4 save, IEnumerable<ushort> recordedSpecies)
    {
        foreach (var species in recordedSpecies)
        {
            var isPichu = species == (ushort)Species.Pichu;

            // The list has a slot for each form, as the Generation IV personal tables don't for Unown. HeartGold and
            // SoulSilver list Pichu as male (0), female (1), or Spiky-eared (2), but Spiky-eared Pichu is form 1.
            var slots = save.Dex.GetForms(species);
            var formCount = isPichu ? 2 : slots.Length;
            var seen = slots
                .Where(value => value != NoForm)
                .Select(value => isPichu ? (byte)(value == 2 ? 1 : 0) : value)
                .ToHashSet();
            yield return (species, [.. Enumerable.Range(0, formCount).Select(form => ((byte)form, seen.Contains((byte)form)))]);
        }
    }

    private static IEnumerable<(ushort, IReadOnlyList<(byte, bool)>)> ReadFormFlags(
        ushort maxSpeciesId,
        Func<ushort, (int Index, int Count)> getFormIndex,
        Func<int, bool> isFlagSet)
    {
        for (ushort species = 1; species <= maxSpeciesId; species++)
        {
            var (index, count) = getFormIndex(species);
            if (count > 1)
            {
                yield return (species, [.. Enumerable.Range(0, count).Select(form => ((byte)form, isFlagSet(index + form)))]);
            }
        }
    }

    private static IEnumerable<(ushort, IReadOnlyList<(byte, bool)>)> ReadGenerationSeven(SAV7 save, Func<ushort, int> getDexFormCount)
    {
        for (ushort species = 1; species <= save.MaxSpeciesID; species++)
        {
            var count = getDexFormCount(species);
            if (count > 1)
            {
                yield return (species, [.. Enumerable.Range(0, count).Select(form => ((byte)form, IsSeen(save.Zukan, save.Zukan.GetEntryIndex(species, (byte)form))))]);
            }
        }
    }

    // Each entry has four seen flags: male, female, shiny male, and shiny female.
    private static bool IsSeen(Zukan7 zukan, int entryIndex) =>
        Enumerable.Range(0, 4).Any(region => zukan.GetSeen((ushort)(entryIndex + 1), region));
}
