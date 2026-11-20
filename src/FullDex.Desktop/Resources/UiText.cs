using System.Globalization;
using System.Resources;

namespace FullDex.Desktop.Resources;

/// <summary>
/// Provides localized text used by the desktop presentation layer.
/// </summary>
public static class UiText
{
    private static readonly ResourceManager ResourceManager =
        new("FullDex.Desktop.Resources.UiText", typeof(UiText).Assembly);

    /// <summary>Gets the application title.</summary>
    public static string AppTitle => Get(nameof(AppTitle));

    /// <summary>Gets the application heading.</summary>
    public static string AppHeading => Get(nameof(AppHeading));

    /// <summary>Gets the introductory description.</summary>
    public static string IntroductoryDescription => Get(nameof(IntroductoryDescription));

    /// <summary>Gets the save-file selection action.</summary>
    public static string SelectSaveFile => Get(nameof(SelectSaveFile));

    /// <summary>Gets the drag-and-drop instruction.</summary>
    public static string DragAndDropInstruction => Get(nameof(DragAndDropInstruction));

    /// <summary>Gets the initial status message.</summary>
    public static string InitialStatus => Get(nameof(InitialStatus));

    /// <summary>Gets the progress summary heading.</summary>
    public static string ProgressSummary => Get(nameof(ProgressSummary));

    /// <summary>Gets the seen label.</summary>
    public static string Seen => Get(nameof(Seen));

    /// <summary>Gets the caught label.</summary>
    public static string Caught => Get(nameof(Caught));

    /// <summary>Gets the not-seen label.</summary>
    public static string NotSeen => Get(nameof(NotSeen));

    /// <summary>Gets the placeholder name shown for species that have not been seen.</summary>
    public static string UnknownSpeciesName => Get(nameof(UnknownSpeciesName));

    /// <summary>Gets the name announced by assistive technologies for species that have not been seen.</summary>
    public static string UnknownSpeciesAccessibleName => Get(nameof(UnknownSpeciesAccessibleName));

    /// <summary>Gets the accessible species-row format, with number, name, and state placeholders.</summary>
    public static string SpeciesAccessibleNameFormat => Get(nameof(SpeciesAccessibleNameFormat));

    /// <summary>Gets the label of the option that shows unseen species.</summary>
    public static string ShowUnseenSpecies => Get(nameof(ShowUnseenSpecies));

    /// <summary>Gets the label of the filter that shows every species.</summary>
    public static string AllSpecies => Get(nameof(AllSpecies));

    /// <summary>Gets the placeholder and accessible name of the species search box.</summary>
    public static string SearchSpecies => Get(nameof(SearchSpecies));

    /// <summary>Gets the accessible name of the species state filter.</summary>
    public static string StateFilter => Get(nameof(StateFilter));

    /// <summary>Gets the message shown when no species matches the search and filter.</summary>
    public static string NoMatchingSpecies => Get(nameof(NoMatchingSpecies));

    /// <summary>Gets the Game Boy Advance platform name.</summary>
    public static string PlatformGameBoyAdvance => Get(nameof(PlatformGameBoyAdvance));

    /// <summary>Gets the Nintendo DS platform name.</summary>
    public static string PlatformNintendoDs => Get(nameof(PlatformNintendoDs));

    /// <summary>Gets the name shown when the save-file platform is unknown.</summary>
    public static string PlatformUnknown => Get(nameof(PlatformUnknown));

    /// <summary>Gets the top-bar Pokédex title format, with a platform name placeholder.</summary>
    public static string PlatformPokedexFormat => Get(nameof(PlatformPokedexFormat));

    /// <summary>Gets the accessible name of the national and regional Pokédex selector.</summary>
    public static string PokedexView => Get(nameof(PokedexView));

    /// <summary>Gets the label of the national Pokédex option.</summary>
    public static string PokedexNational => Get(nameof(PokedexNational));

    /// <summary>Gets the Kanto region name.</summary>
    public static string RegionKanto => Get(nameof(RegionKanto));

    /// <summary>Gets the Hoenn region name.</summary>
    public static string RegionHoenn => Get(nameof(RegionHoenn));

    /// <summary>Gets the Sinnoh region name.</summary>
    public static string RegionSinnoh => Get(nameof(RegionSinnoh));

    /// <summary>Gets the Johto region name.</summary>
    public static string RegionJohto => Get(nameof(RegionJohto));

    /// <summary>Gets the Unova region name.</summary>
    public static string RegionUnova => Get(nameof(RegionUnova));

    /// <summary>Gets the status shown while a regional Pokédex loads, with a region name placeholder.</summary>
    public static string LoadingRegionalPokedexFormat => Get(nameof(LoadingRegionalPokedexFormat));

    /// <summary>Gets the status shown when regional Pokédex numbering can't be loaded.</summary>
    public static string RegionalPokedexUnavailable => Get(nameof(RegionalPokedexUnavailable));

    /// <summary>Gets the completion label.</summary>
    public static string Completion => Get(nameof(Completion));

    /// <summary>Gets the species states heading.</summary>
    public static string SpeciesStates => Get(nameof(SpeciesStates));

    /// <summary>Gets the save-file picker title.</summary>
    public static string SaveFilePickerTitle => Get(nameof(SaveFilePickerTitle));

    /// <summary>Gets the loaded-save status format.</summary>
    public static string LoadedSaveFormat => Get(nameof(LoadedSaveFormat));

    /// <summary>Gets the reading-file status format.</summary>
    public static string ReadingFileFormat => Get(nameof(ReadingFileFormat));

    /// <summary>Gets the caught progress format.</summary>
    public static string CaughtProgressFormat => Get(nameof(CaughtProgressFormat));

    /// <summary>Gets the species name format.</summary>
    public static string SpeciesNameFormat => Get(nameof(SpeciesNameFormat));

    /// <summary>Gets the unsupported-format diagnostic title.</summary>
    public static string UnsupportedFormat => Get(nameof(UnsupportedFormat));

    /// <summary>Gets the malformed-file diagnostic title.</summary>
    public static string MalformedFile => Get(nameof(MalformedFile));

    /// <summary>Gets the file-access diagnostic title.</summary>
    public static string FileAccessError => Get(nameof(FileAccessError));

    /// <summary>Gets the generic file-read diagnostic title.</summary>
    public static string FileReadError => Get(nameof(FileReadError));

    /// <summary>Gets a localized resource value for the current UI culture.</summary>
    /// <param name="key">The resource key.</param>
    /// <returns>The localized resource value, or the key when no value exists.</returns>
    public static string Get(string key) =>
        ResourceManager.GetString(key, CultureInfo.CurrentUICulture) ?? key;
}
