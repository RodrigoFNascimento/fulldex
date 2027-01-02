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

    /// <summary>
    /// Gets the application title.
    /// </summary>
    public static string AppTitle => Get(nameof(AppTitle));

    /// <summary>
    /// Gets the welcome screen's heading.
    /// </summary>
    public static string AppHeading => Get(nameof(AppHeading));

    /// <summary>
    /// Gets the welcome screen's action that opens the file picker.
    /// </summary>
    public static string SelectSaveFile => Get(nameof(SelectSaveFile));

    /// <summary>
    /// Gets the recent saves menu item format, with file name and folder placeholders.
    /// </summary>
    public static string RecentSaveFormat => Get(nameof(RecentSaveFormat));

    /// <summary>
    /// Gets the status shown when a remembered save is missing, with a file name placeholder.
    /// </summary>
    public static string SaveFileNotFoundFormat => Get(nameof(SaveFileNotFoundFormat));

    /// <summary>
    /// Gets the status shown when a missing save is removed from the recent saves, with a file name placeholder.
    /// </summary>
    public static string RecentSaveRemovedFormat => Get(nameof(RecentSaveRemovedFormat));

    /// <summary>
    /// Gets the state announced for a species caught since the save was opened.
    /// </summary>
    public static string NewlyCaught => Get(nameof(NewlyCaught));

    /// <summary>
    /// Gets the badge text of a species caught since the save was opened.
    /// </summary>
    public static string NewBadge => Get(nameof(NewBadge));

    /// <summary>
    /// Gets the status shown after a changed save is reloaded, with a file name placeholder.
    /// </summary>
    public static string SaveReloadedFormat => Get(nameof(SaveReloadedFormat));

    /// <summary>
    /// Gets the status shown after a changed save is reloaded with new catches, with file name and count placeholders.
    /// </summary>
    public static string SaveReloadedWithCatchesFormat => Get(nameof(SaveReloadedWithCatchesFormat));

    /// <summary>
    /// Gets the status shown when a changed save can't be read, with a file name placeholder.
    /// </summary>
    public static string SaveReloadFailedFormat => Get(nameof(SaveReloadFailedFormat));

    /// <summary>
    /// Gets the label of the button that exports the species not caught yet.
    /// </summary>
    public static string ExportMissing => Get(nameof(ExportMissing));

    /// <summary>
    /// Gets the title of the export file dialog.
    /// </summary>
    public static string ExportMissingTitle => Get(nameof(ExportMissingTitle));

    /// <summary>
    /// Gets the suggested file name of an export, without extension.
    /// </summary>
    public static string ExportMissingFileName => Get(nameof(ExportMissingFileName));

    /// <summary>
    /// Gets the name of the CSV file type in the export file dialog.
    /// </summary>
    public static string CsvFileType => Get(nameof(CsvFileType));

    /// <summary>
    /// Gets the name of the plain text file type in the export file dialog.
    /// </summary>
    public static string PlainTextFileType => Get(nameof(PlainTextFileType));

    /// <summary>
    /// Gets the number column header of a CSV export.
    /// </summary>
    public static string ExportNumberColumn => Get(nameof(ExportNumberColumn));

    /// <summary>
    /// Gets the name column header of a CSV export.
    /// </summary>
    public static string ExportNameColumn => Get(nameof(ExportNameColumn));

    /// <summary>
    /// Gets the state column header of a CSV export.
    /// </summary>
    public static string ExportStateColumn => Get(nameof(ExportStateColumn));

    /// <summary>
    /// Gets the plain text export line format, with number, name, and state placeholders.
    /// </summary>
    public static string ExportLineFormat => Get(nameof(ExportLineFormat));

    /// <summary>
    /// Gets the status shown when an export has no species to list.
    /// </summary>
    public static string NothingMissing => Get(nameof(NothingMissing));

    /// <summary>
    /// Gets the status shown after an export, with count and file name placeholders.
    /// </summary>
    public static string ExportedMissingFormat => Get(nameof(ExportedMissingFormat));

    /// <summary>
    /// Gets the status shown when an export can't be written, with a file name placeholder.
    /// </summary>
    public static string ExportFailedFormat => Get(nameof(ExportFailedFormat));

    /// <summary>
    /// Gets the format of a count gained since the last session, with a count placeholder.
    /// </summary>
    public static string ChangeCountFormat => Get(nameof(ChangeCountFormat));

    /// <summary>
    /// Gets the sentence that introduces the changes since the last session, with a placeholder for the changes.
    /// </summary>
    public static string SinceLastSessionFormat => Get(nameof(SinceLastSessionFormat));

    /// <summary>
    /// Gets the caught part of the changes since the last session, with a count placeholder.
    /// </summary>
    public static string CaughtSinceLastSessionFormat => Get(nameof(CaughtSinceLastSessionFormat));

    /// <summary>
    /// Gets the seen part of the changes since the last session, with a count placeholder.
    /// </summary>
    public static string SeenSinceLastSessionFormat => Get(nameof(SeenSinceLastSessionFormat));

    /// <summary>
    /// Gets the text that joins the items of a short list.
    /// </summary>
    public static string ListSeparator => Get(nameof(ListSeparator));

    /// <summary>
    /// Gets the welcome screen's hint to drop a save anywhere in the window.
    /// </summary>
    public static string DragAndDropInstruction => Get(nameof(DragAndDropInstruction));

    /// <summary>
    /// Gets the seen label.
    /// </summary>
    public static string Seen => Get(nameof(Seen));

    /// <summary>
    /// Gets the caught label.
    /// </summary>
    public static string Caught => Get(nameof(Caught));

    /// <summary>
    /// Gets the not-seen label.
    /// </summary>
    public static string NotSeen => Get(nameof(NotSeen));

    /// <summary>
    /// Gets the placeholder name shown for species that have not been seen.
    /// </summary>
    public static string UnknownSpeciesName => Get(nameof(UnknownSpeciesName));

    /// <summary>
    /// Gets the name announced by assistive technologies for species that have not been seen.
    /// </summary>
    public static string UnknownSpeciesAccessibleName => Get(nameof(UnknownSpeciesAccessibleName));

    /// <summary>
    /// Gets the accessible species-row format, with number, name, and state placeholders.
    /// </summary>
    public static string SpeciesAccessibleNameFormat => Get(nameof(SpeciesAccessibleNameFormat));

    /// <summary>
    /// Gets the label of the option that shows unseen species.
    /// </summary>
    public static string ShowUnseenSpecies => Get(nameof(ShowUnseenSpecies));

    /// <summary>
    /// Gets the label of the option that shows the Pokédex entry and reference data of species that aren't caught.
    /// </summary>
    public static string ShowAllSpeciesData => Get(nameof(ShowAllSpeciesData));

    /// <summary>
    /// Gets the accessible name of the species detail tab bar.
    /// </summary>
    public static string SpeciesDetailTabs => Get(nameof(SpeciesDetailTabs));

    /// <summary>
    /// Gets the label of the Info tab.
    /// </summary>
    public static string InfoTab => Get(nameof(InfoTab));

    /// <summary>
    /// Gets the label of the Stats tab.
    /// </summary>
    public static string StatsTab => Get(nameof(StatsTab));

    /// <summary>
    /// Gets the label of the Moves tab.
    /// </summary>
    public static string MovesTab => Get(nameof(MovesTab));

    /// <summary>
    /// Gets the label of the Evolution tab.
    /// </summary>
    public static string EvolutionTab => Get(nameof(EvolutionTab));

    /// <summary>
    /// Gets the label of the Area tab.
    /// </summary>
    public static string AreaTab => Get(nameof(AreaTab));

    /// <summary>
    /// Gets the label of the Forms tab.
    /// </summary>
    public static string FormsTab => Get(nameof(FormsTab));

    /// <summary>
    /// Gets the accessible name of the list of a species' forms.
    /// </summary>
    public static string SpeciesFormsList => Get(nameof(SpeciesFormsList));

    /// <summary>
    /// Gets the format of the count of forms seen that heads the Forms tab, for example "14/28 forms seen".
    /// </summary>
    public static string FormCountFormat => Get(nameof(FormCountFormat));

    /// <summary>
    /// Gets the accessible name of the base stats list.
    /// </summary>
    public static string BaseStats => Get(nameof(BaseStats));

    /// <summary>
    /// Gets the label of the HP base stat.
    /// </summary>
    public static string HitPointsStat => Get(nameof(HitPointsStat));

    /// <summary>
    /// Gets the label of the Attack base stat.
    /// </summary>
    public static string AttackStat => Get(nameof(AttackStat));

    /// <summary>
    /// Gets the label of the Defense base stat.
    /// </summary>
    public static string DefenseStat => Get(nameof(DefenseStat));

    /// <summary>
    /// Gets the label of the Special Attack base stat.
    /// </summary>
    public static string SpecialAttackStat => Get(nameof(SpecialAttackStat));

    /// <summary>
    /// Gets the label of the Special Defense base stat.
    /// </summary>
    public static string SpecialDefenseStat => Get(nameof(SpecialDefenseStat));

    /// <summary>
    /// Gets the label of the single Special base stat of Generation I games.
    /// </summary>
    public static string SpecialStat => Get(nameof(SpecialStat));

    /// <summary>
    /// Gets the label of the Speed base stat.
    /// </summary>
    public static string SpeedStat => Get(nameof(SpeedStat));

    /// <summary>
    /// Gets the label of the base stat total.
    /// </summary>
    public static string BaseStatTotal => Get(nameof(BaseStatTotal));

    /// <summary>
    /// Gets the label of a species' only ability.
    /// </summary>
    public static string AbilityLabel => Get(nameof(AbilityLabel));

    /// <summary>
    /// Gets the label of a species' two regular abilities.
    /// </summary>
    public static string AbilitiesLabel => Get(nameof(AbilitiesLabel));

    /// <summary>
    /// Gets the label of a species' hidden ability.
    /// </summary>
    public static string HiddenAbilityLabel => Get(nameof(HiddenAbilityLabel));

    /// <summary>
    /// Gets the label of a species' gender ratio.
    /// </summary>
    public static string GenderRatioLabel => Get(nameof(GenderRatioLabel));

    /// <summary>
    /// Gets the gender ratio format, with male and female percentage placeholders.
    /// </summary>
    public static string GenderRatioFormat => Get(nameof(GenderRatioFormat));

    /// <summary>
    /// Gets the gender ratio of a species that is always male.
    /// </summary>
    public static string MaleOnly => Get(nameof(MaleOnly));

    /// <summary>
    /// Gets the gender ratio of a species that is always female.
    /// </summary>
    public static string FemaleOnly => Get(nameof(FemaleOnly));

    /// <summary>
    /// Gets the gender ratio of a species without gender.
    /// </summary>
    public static string Genderless => Get(nameof(Genderless));

    /// <summary>
    /// Gets the label of a species' catch rate.
    /// </summary>
    public static string CatchRateLabel => Get(nameof(CatchRateLabel));

    /// <summary>
    /// Gets the label of a species' effort value yield.
    /// </summary>
    public static string EffortValueYieldLabel => Get(nameof(EffortValueYieldLabel));

    /// <summary>
    /// Gets the label of a species' base experience yield.
    /// </summary>
    public static string BaseExperienceLabel => Get(nameof(BaseExperienceLabel));

    /// <summary>
    /// Gets the label of a species' leveling rate.
    /// </summary>
    public static string LevelingRateLabel => Get(nameof(LevelingRateLabel));

    /// <summary>
    /// Gets the label of a species' base friendship.
    /// </summary>
    public static string BaseFriendshipLabel => Get(nameof(BaseFriendshipLabel));

    /// <summary>
    /// Gets the label of a species' only egg group.
    /// </summary>
    public static string EggGroupLabel => Get(nameof(EggGroupLabel));

    /// <summary>
    /// Gets the label of a species' two egg groups.
    /// </summary>
    public static string EggGroupsLabel => Get(nameof(EggGroupsLabel));

    /// <summary>
    /// Gets the label of the steps needed to hatch a species' egg.
    /// </summary>
    public static string HatchTimeLabel => Get(nameof(HatchTimeLabel));

    /// <summary>
    /// Gets the hatch time format, with a step count placeholder.
    /// </summary>
    public static string HatchStepsFormat => Get(nameof(HatchStepsFormat));

    /// <summary>
    /// Gets the text that joins two ways a species evolves.
    /// </summary>
    public static string EvolutionConditionSeparator => Get(nameof(EvolutionConditionSeparator));

    /// <summary>
    /// Gets the accessible name of the evolution chain.
    /// </summary>
    public static string EvolutionChain => Get(nameof(EvolutionChain));

    /// <summary>
    /// Gets the accessible evolution stage format, with name and state placeholders.
    /// </summary>
    public static string EvolutionStageAccessibleNameFormat => Get(nameof(EvolutionStageAccessibleNameFormat));

    /// <summary>
    /// Gets the note shown for a species without evolutions.
    /// </summary>
    public static string DoesNotEvolve => Get(nameof(DoesNotEvolve));

    /// <summary>
    /// Gets the title of the level-up moves section.
    /// </summary>
    public static string LevelUpMoves => Get(nameof(LevelUpMoves));

    /// <summary>
    /// Gets the title of the TM and HM moves section.
    /// </summary>
    public static string MachineMoves => Get(nameof(MachineMoves));

    /// <summary>
    /// Gets the title of the egg moves section.
    /// </summary>
    public static string EggMoves => Get(nameof(EggMoves));

    /// <summary>
    /// Gets the title of the move tutor section.
    /// </summary>
    public static string TutorMoves => Get(nameof(TutorMoves));

    /// <summary>
    /// Gets the header of the level column.
    /// </summary>
    public static string LevelColumn => Get(nameof(LevelColumn));

    /// <summary>
    /// Gets the header of the machine column.
    /// </summary>
    public static string MachineColumn => Get(nameof(MachineColumn));

    /// <summary>
    /// Gets the header of the move name column.
    /// </summary>
    public static string MoveColumn => Get(nameof(MoveColumn));

    /// <summary>
    /// Gets the header of the move type column.
    /// </summary>
    public static string TypeColumn => Get(nameof(TypeColumn));

    /// <summary>
    /// Gets the header of the move category column.
    /// </summary>
    public static string CategoryColumn => Get(nameof(CategoryColumn));

    /// <summary>
    /// Gets the header of the move power column.
    /// </summary>
    public static string PowerColumn => Get(nameof(PowerColumn));

    /// <summary>
    /// Gets the short placeholder shown while a value loads.
    /// </summary>
    public static string LoadingShort => Get(nameof(LoadingShort));

    /// <summary>
    /// Gets the placeholder shown when a value can't be loaded.
    /// </summary>
    public static string UnknownValue => Get(nameof(UnknownValue));

    /// <summary>
    /// Gets the accessible name of the Moves tab content.
    /// </summary>
    public static string SpeciesMoves => Get(nameof(SpeciesMoves));

    /// <summary>
    /// Gets the note shown when move power and categories can't be loaded.
    /// </summary>
    public static string MoveDataUnavailable => Get(nameof(MoveDataUnavailable));

    /// <summary>
    /// Gets the level format of an encounter, with a level placeholder.
    /// </summary>
    public static string LevelFormat => Get(nameof(LevelFormat));

    /// <summary>
    /// Gets the level range format of an encounter, with lowest and highest level placeholders.
    /// </summary>
    public static string LevelRangeFormat => Get(nameof(LevelRangeFormat));

    /// <summary>
    /// Gets the format of an encounter chance, with a percent placeholder.
    /// </summary>
    public static string PercentFormat => Get(nameof(PercentFormat));

    /// <summary>
    /// Gets the format of an encounter chance range, with lowest and highest percent placeholders.
    /// </summary>
    public static string PercentRangeFormat => Get(nameof(PercentRangeFormat));

    /// <summary>
    /// Gets the format of an encounter chance that has conditions, with condition and chance placeholders.
    /// </summary>
    public static string ConditionChanceFormat => Get(nameof(ConditionChanceFormat));

    /// <summary>
    /// Gets the status shown when encounter chances can't be loaded.
    /// </summary>
    public static string EncounterChancesUnavailable => Get(nameof(EncounterChancesUnavailable));

    /// <summary>
    /// Gets the accessible name of the Area tab content.
    /// </summary>
    public static string SpeciesLocations => Get(nameof(SpeciesLocations));

    /// <summary>
    /// Gets the accessible name of the region map in the Area tab.
    /// </summary>
    public static string SpeciesAreaMap => Get(nameof(SpeciesAreaMap));

    /// <summary>
    /// Gets the note shown for a species that can't be found in the save's game.
    /// </summary>
    public static string NotFoundInGame => Get(nameof(NotFoundInGame));

    /// <summary>
    /// Gets the value shown while a name loads.
    /// </summary>
    public static string LoadingValue => Get(nameof(LoadingValue));

    /// <summary>
    /// Gets the value shown when a name can't be loaded.
    /// </summary>
    public static string NameUnavailable => Get(nameof(NameUnavailable));

    /// <summary>
    /// Gets the accessible name of the species reference data list.
    /// </summary>
    public static string SpeciesData => Get(nameof(SpeciesData));

    /// <summary>
    /// Gets the heading of the type effectiveness against the species.
    /// </summary>
    public static string TypeEffectiveness => Get(nameof(TypeEffectiveness));

    /// <summary>
    /// Gets the name of the ×4 damage multiplier.
    /// </summary>
    public static string QuadrupleDamage => Get(nameof(QuadrupleDamage));

    /// <summary>
    /// Gets the name of the ×2 damage multiplier.
    /// </summary>
    public static string DoubleDamage => Get(nameof(DoubleDamage));

    /// <summary>
    /// Gets the name of the ×½ damage multiplier.
    /// </summary>
    public static string HalfDamage => Get(nameof(HalfDamage));

    /// <summary>
    /// Gets the name of the ×¼ damage multiplier.
    /// </summary>
    public static string QuarterDamage => Get(nameof(QuarterDamage));

    /// <summary>
    /// Gets the name of the ×0 damage multiplier.
    /// </summary>
    public static string NoDamage => Get(nameof(NoDamage));

    /// <summary>
    /// Gets the label of the filter that shows every species.
    /// </summary>
    public static string AllSpecies => Get(nameof(AllSpecies));

    /// <summary>
    /// Gets the accessible name of the species search box.
    /// </summary>
    public static string SearchSpecies => Get(nameof(SearchSpecies));

    /// <summary>
    /// Gets the placeholder of the species search box, short enough to fit beside the shortcut hint.
    /// </summary>
    public static string SearchSpeciesPlaceholder => Get(nameof(SearchSpeciesPlaceholder));

    /// <summary>
    /// Gets the accessible name of the species state filter.
    /// </summary>
    public static string StateFilter => Get(nameof(StateFilter));

    /// <summary>
    /// Gets the message shown when no species matches the search and filter.
    /// </summary>
    public static string NoMatchingSpecies => Get(nameof(NoMatchingSpecies));

    /// <summary>
    /// Gets the Game Boy Advance platform name.
    /// </summary>
    public static string PlatformGameBoyAdvance => Get(nameof(PlatformGameBoyAdvance));

    /// <summary>
    /// Gets the Game Boy platform name.
    /// </summary>
    public static string PlatformGameBoy => Get(nameof(PlatformGameBoy));

    /// <summary>
    /// Gets the Game Boy Color platform name.
    /// </summary>
    public static string PlatformGameBoyColor => Get(nameof(PlatformGameBoyColor));

    /// <summary>
    /// Gets the Nintendo DS platform name.
    /// </summary>
    public static string PlatformNintendoDs => Get(nameof(PlatformNintendoDs));

    /// <summary>
    /// Gets the Nintendo 3DS platform name.
    /// </summary>
    public static string PlatformNintendo3ds => Get(nameof(PlatformNintendo3ds));

    /// <summary>
    /// Gets the name shown when the save-file platform is unknown.
    /// </summary>
    public static string PlatformUnknown => Get(nameof(PlatformUnknown));

    /// <summary>
    /// Gets the accessible name of the national and regional Pokédex selector.
    /// </summary>
    public static string PokedexView => Get(nameof(PokedexView));

    /// <summary>
    /// Gets the label of the national Pokédex option.
    /// </summary>
    public static string PokedexNational => Get(nameof(PokedexNational));

    /// <summary>
    /// Gets the Kanto region name.
    /// </summary>
    public static string RegionKanto => Get(nameof(RegionKanto));

    /// <summary>
    /// Gets the Hoenn region name.
    /// </summary>
    public static string RegionHoenn => Get(nameof(RegionHoenn));

    /// <summary>
    /// Gets the Sinnoh region name.
    /// </summary>
    public static string RegionSinnoh => Get(nameof(RegionSinnoh));

    /// <summary>
    /// Gets the Johto region name.
    /// </summary>
    public static string RegionJohto => Get(nameof(RegionJohto));

    /// <summary>
    /// Gets the Unova region name.
    /// </summary>
    public static string RegionUnova => Get(nameof(RegionUnova));

    /// <summary>
    /// Gets the name of the Central Kalos Pokédex.
    /// </summary>
    public static string RegionCentralKalos => Get(nameof(RegionCentralKalos));

    /// <summary>
    /// Gets the name of the Coastal Kalos Pokédex.
    /// </summary>
    public static string RegionCoastalKalos => Get(nameof(RegionCoastalKalos));

    /// <summary>
    /// Gets the name of the Mountain Kalos Pokédex.
    /// </summary>
    public static string RegionMountainKalos => Get(nameof(RegionMountainKalos));

    /// <summary>
    /// Gets the name of the Alola Pokédex.
    /// </summary>
    public static string RegionAlola => Get(nameof(RegionAlola));

    /// <summary>
    /// Gets the name of the Melemele Pokédex.
    /// </summary>
    public static string RegionMelemele => Get(nameof(RegionMelemele));

    /// <summary>
    /// Gets the name of the Akala Pokédex.
    /// </summary>
    public static string RegionAkala => Get(nameof(RegionAkala));

    /// <summary>
    /// Gets the name of the Ula'ula Pokédex.
    /// </summary>
    public static string RegionUlaula => Get(nameof(RegionUlaula));

    /// <summary>
    /// Gets the name of the Poni Pokédex.
    /// </summary>
    public static string RegionPoni => Get(nameof(RegionPoni));

    /// <summary>
    /// Gets the status shown while a regional Pokédex loads, with a region name placeholder.
    /// </summary>
    public static string LoadingRegionalPokedexFormat => Get(nameof(LoadingRegionalPokedexFormat));

    /// <summary>
    /// Gets the status shown when regional Pokédex numbering can't be loaded.
    /// </summary>
    public static string RegionalPokedexUnavailable => Get(nameof(RegionalPokedexUnavailable));

    /// <summary>
    /// Gets the category placeholder shown for species that aren't caught.
    /// </summary>
    public static string UnknownSpeciesCategory => Get(nameof(UnknownSpeciesCategory));

    /// <summary>
    /// Gets the height label in the species info card.
    /// </summary>
    public static string HeightLabel => Get(nameof(HeightLabel));

    /// <summary>
    /// Gets the weight label in the species info card.
    /// </summary>
    public static string WeightLabel => Get(nameof(WeightLabel));

    /// <summary>
    /// Gets the progress state label in the species info card.
    /// </summary>
    public static string StateLabel => Get(nameof(StateLabel));

    /// <summary>
    /// Gets the format of the number in the species info card, with a zero-padded number placeholder.
    /// </summary>
    public static string DetailNumberFormat => Get(nameof(DetailNumberFormat));

    /// <summary>
    /// Gets the height name announced by assistive technologies.
    /// </summary>
    public static string HeightAccessibleName => Get(nameof(HeightAccessibleName));

    /// <summary>
    /// Gets the weight name announced by assistive technologies.
    /// </summary>
    public static string WeightAccessibleName => Get(nameof(WeightAccessibleName));

    /// <summary>
    /// Gets the height in meters as assistive technologies read it, with a number placeholder.
    /// </summary>
    public static string SpokenMetersFormat => Get(nameof(SpokenMetersFormat));

    /// <summary>
    /// Gets the weight in kilograms as assistive technologies read it, with a number placeholder.
    /// </summary>
    public static string SpokenKilogramsFormat => Get(nameof(SpokenKilogramsFormat));

    /// <summary>
    /// Gets the weight in pounds as assistive technologies read it, with a number placeholder.
    /// </summary>
    public static string SpokenPoundsFormat => Get(nameof(SpokenPoundsFormat));

    /// <summary>
    /// Gets the height of one foot as assistive technologies read it.
    /// </summary>
    public static string SpokenOneFoot => Get(nameof(SpokenOneFoot));

    /// <summary>
    /// Gets the feet of a height as assistive technologies read it, with a number placeholder.
    /// </summary>
    public static string SpokenFeetFormat => Get(nameof(SpokenFeetFormat));

    /// <summary>
    /// Gets the height of one inch as assistive technologies read it.
    /// </summary>
    public static string SpokenOneInch => Get(nameof(SpokenOneInch));

    /// <summary>
    /// Gets the inches of a height as assistive technologies read it, with a number placeholder.
    /// </summary>
    public static string SpokenInchesFormat => Get(nameof(SpokenInchesFormat));

    /// <summary>
    /// Gets the Special Attack stat, written out for assistive technologies.
    /// </summary>
    public static string SpokenSpecialAttack => Get(nameof(SpokenSpecialAttack));

    /// <summary>
    /// Gets the Special Defense stat, written out for assistive technologies.
    /// </summary>
    public static string SpokenSpecialDefense => Get(nameof(SpokenSpecialDefense));

    /// <summary>
    /// Gets the EV yield label, written out for assistive technologies.
    /// </summary>
    public static string SpokenEffortValueYield => Get(nameof(SpokenEffortValueYield));

    /// <summary>
    /// Gets the base experience label, written out for assistive technologies.
    /// </summary>
    public static string SpokenBaseExperience => Get(nameof(SpokenBaseExperience));

    /// <summary>
    /// Gets the short form of level, written out for assistive technologies.
    /// </summary>
    public static string SpokenLevel => Get(nameof(SpokenLevel));

    /// <summary>
    /// Gets the header of the machine column, written out for assistive technologies.
    /// </summary>
    public static string SpokenMachineNumber => Get(nameof(SpokenMachineNumber));

    /// <summary>
    /// Gets the header of the move category column, written out for assistive technologies.
    /// </summary>
    public static string SpokenCategory => Get(nameof(SpokenCategory));

    /// <summary>
    /// Gets the header of the move power column, written out for assistive technologies.
    /// </summary>
    public static string SpokenPower => Get(nameof(SpokenPower));

    /// <summary>
    /// Gets the accessible name of the species type list.
    /// </summary>
    public static string SpeciesTypes => Get(nameof(SpeciesTypes));

    /// <summary>
    /// Gets the message shown while the Pokédex entry of a caught species loads.
    /// </summary>
    public static string LoadingSpeciesDetails => Get(nameof(LoadingSpeciesDetails));

    /// <summary>
    /// Gets the message shown when the Pokédex entry of a caught species can't be loaded.
    /// </summary>
    public static string SpeciesDetailsUnavailable => Get(nameof(SpeciesDetailsUnavailable));

    /// <summary>
    /// Gets the Normal type name.
    /// </summary>
    public static string TypeNormal => Get(nameof(TypeNormal));

    /// <summary>
    /// Gets the Fighting type name.
    /// </summary>
    public static string TypeFighting => Get(nameof(TypeFighting));

    /// <summary>
    /// Gets the Flying type name.
    /// </summary>
    public static string TypeFlying => Get(nameof(TypeFlying));

    /// <summary>
    /// Gets the Poison type name.
    /// </summary>
    public static string TypePoison => Get(nameof(TypePoison));

    /// <summary>
    /// Gets the Ground type name.
    /// </summary>
    public static string TypeGround => Get(nameof(TypeGround));

    /// <summary>
    /// Gets the Rock type name.
    /// </summary>
    public static string TypeRock => Get(nameof(TypeRock));

    /// <summary>
    /// Gets the Bug type name.
    /// </summary>
    public static string TypeBug => Get(nameof(TypeBug));

    /// <summary>
    /// Gets the Ghost type name.
    /// </summary>
    public static string TypeGhost => Get(nameof(TypeGhost));

    /// <summary>
    /// Gets the Steel type name.
    /// </summary>
    public static string TypeSteel => Get(nameof(TypeSteel));

    /// <summary>
    /// Gets the Fire type name.
    /// </summary>
    public static string TypeFire => Get(nameof(TypeFire));

    /// <summary>
    /// Gets the Water type name.
    /// </summary>
    public static string TypeWater => Get(nameof(TypeWater));

    /// <summary>
    /// Gets the Grass type name.
    /// </summary>
    public static string TypeGrass => Get(nameof(TypeGrass));

    /// <summary>
    /// Gets the Electric type name.
    /// </summary>
    public static string TypeElectric => Get(nameof(TypeElectric));

    /// <summary>
    /// Gets the Psychic type name.
    /// </summary>
    public static string TypePsychic => Get(nameof(TypePsychic));

    /// <summary>
    /// Gets the Ice type name.
    /// </summary>
    public static string TypeIce => Get(nameof(TypeIce));

    /// <summary>
    /// Gets the Dragon type name.
    /// </summary>
    public static string TypeDragon => Get(nameof(TypeDragon));

    /// <summary>
    /// Gets the Dark type name.
    /// </summary>
    public static string TypeDark => Get(nameof(TypeDark));

    /// <summary>
    /// Gets the Fairy type name.
    /// </summary>
    public static string TypeFairy => Get(nameof(TypeFairy));

    /// <summary>
    /// Gets the species states heading.
    /// </summary>
    public static string SpeciesStates => Get(nameof(SpeciesStates));

    /// <summary>
    /// Gets the save-file picker title.
    /// </summary>
    public static string SaveFilePickerTitle => Get(nameof(SaveFilePickerTitle));

    /// <summary>
    /// Gets the loaded-save status format.
    /// </summary>
    public static string LoadedSaveFormat => Get(nameof(LoadedSaveFormat));

    /// <summary>
    /// Gets the reading-file status format.
    /// </summary>
    public static string ReadingFileFormat => Get(nameof(ReadingFileFormat));

    /// <summary>
    /// Gets the species name format.
    /// </summary>
    public static string SpeciesNameFormat => Get(nameof(SpeciesNameFormat));

    /// <summary>
    /// Gets the type filter option that lists every type.
    /// </summary>
    public static string AllTypes => Get(nameof(AllTypes));

    /// <summary>
    /// Gets the generation filter option that lists every generation.
    /// </summary>
    public static string AllGenerations => Get(nameof(AllGenerations));

    /// <summary>
    /// Gets the generation filter option format, with a Roman numeral placeholder.
    /// </summary>
    public static string GenerationFormat => Get(nameof(GenerationFormat));

    /// <summary>
    /// Gets the move filter option that lists species with any move.
    /// </summary>
    public static string AllMoves => Get(nameof(AllMoves));

    /// <summary>
    /// Gets the ability filter option that lists species with any ability.
    /// </summary>
    public static string AllAbilities => Get(nameof(AllAbilities));

    /// <summary>
    /// Gets the sort option that keeps the Pokédex order.
    /// </summary>
    public static string SortByNumber => Get(nameof(SortByNumber));

    /// <summary>
    /// Gets the sort option that groups species by type.
    /// </summary>
    public static string SortByType => Get(nameof(SortByType));

    /// <summary>
    /// Gets the sort option that groups species by generation.
    /// </summary>
    public static string SortByGeneration => Get(nameof(SortByGeneration));

    /// <summary>
    /// Gets the completion goal option of the evolutions the player can do now, with a count placeholder.
    /// </summary>
    public static string GoalReadyToEvolveFormat => Get(nameof(GoalReadyToEvolveFormat));

    /// <summary>
    /// Gets the name of the Pokédex diploma.
    /// </summary>
    public static string RewardDiploma => Get(nameof(RewardDiploma));

    /// <summary>
    /// Gets the name of the Shiny Charm.
    /// </summary>
    public static string RewardShinyCharm => Get(nameof(RewardShinyCharm));

    /// <summary>
    /// Gets the completion goal option of a reward, with name, done, required, and count placeholders.
    /// </summary>
    public static string GoalRewardProgressFormat => Get(nameof(GoalRewardProgressFormat));

    /// <summary>
    /// Gets the completion goal option of a reward the save has completed, with a name placeholder.
    /// </summary>
    public static string GoalRewardCompleteFormat => Get(nameof(GoalRewardCompleteFormat));

    /// <summary>
    /// Gets the word that says a reward counts caught species.
    /// </summary>
    public static string RewardCountCaught => Get(nameof(RewardCountCaught));

    /// <summary>
    /// Gets the word that says a reward counts seen species.
    /// </summary>
    public static string RewardCountSeen => Get(nameof(RewardCountSeen));

    /// <summary>
    /// Gets the line that names the owned previous stage of a ready evolution, with a species name placeholder.
    /// </summary>
    public static string ReadyToEvolveFromFormat => Get(nameof(ReadyToEvolveFromFormat));

    /// <summary>
    /// Gets the line below a ready evolution's name, with owned stage and method placeholders.
    /// </summary>
    public static string ReadyToEvolveNoteFormat => Get(nameof(ReadyToEvolveNoteFormat));

    /// <summary>
    /// Gets the evolution method of a ready evolution whose item the player has, with a method placeholder.
    /// </summary>
    public static string ReadyToEvolveHasItemFormat => Get(nameof(ReadyToEvolveHasItemFormat));

    /// <summary>
    /// Gets the evolution method of a ready evolution whose item the player doesn't have, with a method placeholder.
    /// </summary>
    public static string ReadyToEvolveNeedsItemFormat => Get(nameof(ReadyToEvolveNeedsItemFormat));

    /// <summary>
    /// Gets the completion goal option of the species the player can hatch now, with a count placeholder.
    /// </summary>
    public static string GoalReadyToBreedFormat => Get(nameof(GoalReadyToBreedFormat));

    /// <summary>
    /// Gets the line below a species ready to breed, with parent and Ditto name placeholders.
    /// </summary>
    public static string ReadyToBreedFormat => Get(nameof(ReadyToBreedFormat));

    /// <summary>
    /// Gets the line below a species ready to breed from a parent that needs the player's Ditto, with parent and Ditto
    /// name placeholders.
    /// </summary>
    public static string ReadyToBreedWithDittoFormat => Get(nameof(ReadyToBreedWithDittoFormat));

    /// <summary>
    /// Gets the line below a species ready to breed from a parent that needs a Ditto the player doesn't own, with
    /// parent and Ditto name placeholders.
    /// </summary>
    public static string ReadyToBreedNeedsDittoFormat => Get(nameof(ReadyToBreedNeedsDittoFormat));

    /// <summary>
    /// Gets the accessible name of the type filter.
    /// </summary>
    public static string TypeFilter => Get(nameof(TypeFilter));

    /// <summary>
    /// Gets the accessible name of the generation filter.
    /// </summary>
    public static string GenerationFilter => Get(nameof(GenerationFilter));

    /// <summary>
    /// Gets the accessible name of the move filter.
    /// </summary>
    public static string MoveFilter => Get(nameof(MoveFilter));

    /// <summary>
    /// Gets the accessible name of the ability filter.
    /// </summary>
    public static string AbilityFilter => Get(nameof(AbilityFilter));

    /// <summary>
    /// Gets the accessible name of the sort order.
    /// </summary>
    public static string SortOrder => Get(nameof(SortOrder));

    /// <summary>
    /// Gets the heading of the welcome screen's save cards.
    /// </summary>
    public static string FoundSavesHeading => Get(nameof(FoundSavesHeading));

    /// <summary>
    /// Gets the accessible name of a save card, with file name, game, source, date, and folder placeholders.
    /// </summary>
    public static string FoundSaveAccessibleNameFormat => Get(nameof(FoundSaveAccessibleNameFormat));

    /// <summary>
    /// Gets the accessible name of the list of save cards.
    /// </summary>
    public static string FoundSavesList => Get(nameof(FoundSavesList));

    /// <summary>
    /// Gets when a save card's save was last written, with a date and time placeholder.
    /// </summary>
    public static string FoundSaveWrittenFormat => Get(nameof(FoundSaveWrittenFormat));

    /// <summary>
    /// Gets the source of a save card for a recent save, in place of an emulator's name.
    /// </summary>
    public static string RecentSaveSource => Get(nameof(RecentSaveSource));

    /// <summary>
    /// Gets the text of the overlay shown while a file is dragged over the window.
    /// </summary>
    public static string DropOverlayText => Get(nameof(DropOverlayText));

    /// <summary>
    /// Gets the text of the overlay shown while several files are dragged over the window.
    /// </summary>
    public static string DropOverlaySeveralText => Get(nameof(DropOverlaySeveralText));

    /// <summary>
    /// Gets the accessible name of the choice of the game that created a save.
    /// </summary>
    public static string GameChoice => Get(nameof(GameChoice));

    /// <summary>
    /// Gets the choice of either game of a pair, with two game name placeholders.
    /// </summary>
    public static string GameEitherFormat => Get(nameof(GameEitherFormat));

    /// <summary>
    /// Gets the completion goal option of the missing species the save's game has, with a count placeholder.
    /// </summary>
    public static string GoalObtainableFormat => Get(nameof(GoalObtainableFormat));

    /// <summary>
    /// Gets the completion goal option of the missing species the save's game doesn't have, with a count placeholder.
    /// </summary>
    public static string GoalElsewhereFormat => Get(nameof(GoalElsewhereFormat));

    /// <summary>
    /// Gets the completion goal option of the missing species listed by place, with a count placeholder.
    /// </summary>
    public static string GoalPlaceFormat => Get(nameof(GoalPlaceFormat));

    /// <summary>
    /// Gets the format of an encounter chance that applies at the computer's current time, with a chance placeholder.
    /// </summary>
    public static string ChanceNowFormat => Get(nameof(ChanceNowFormat));

    /// <summary>
    /// Gets the plan note part saying that an encounter doesn't happen at the computer's current time.
    /// </summary>
    public static string EncounterNotNow => Get(nameof(EncounterNotNow));

    /// <summary>
    /// Gets the place drop-down option of the Catchable now goal that lists every place.
    /// </summary>
    public static string AllPlaces => Get(nameof(AllPlaces));

    /// <summary>
    /// Gets the legend of the catch planner's region map in the Catchable now goal.
    /// </summary>
    public static string CatchableNowMapLegend => Get(nameof(CatchableNowMapLegend));

    /// <summary>
    /// Gets the completion goal option of the missing species catchable now, while their encounter rates load.
    /// </summary>
    public static string GoalCatchableNow => Get(nameof(GoalCatchableNow));

    /// <summary>
    /// Gets the completion goal option of the missing species catchable now, with a count placeholder.
    /// </summary>
    public static string GoalCatchableNowFormat => Get(nameof(GoalCatchableNowFormat));

    /// <summary>
    /// Gets the note shown while the Catchable now goal loads encounter rates, with done and total placeholders.
    /// </summary>
    public static string CatchableNowLoadingFormat => Get(nameof(CatchableNowLoadingFormat));

    /// <summary>
    /// Gets the note naming the game's time of day or season by the computer's clock, with a conditions placeholder.
    /// </summary>
    public static string CatchableNowClockFormat => Get(nameof(CatchableNowClockFormat));

    /// <summary>
    /// Gets the note that the game keeps a clock of its own.
    /// </summary>
    public static string CatchableNowOwnClock => Get(nameof(CatchableNowOwnClock));

    /// <summary>
    /// Gets the note shown when the encounter rates of some species couldn't be loaded, with a count placeholder.
    /// </summary>
    public static string CatchableNowFailedFormat => Get(nameof(CatchableNowFailedFormat));

    /// <summary>
    /// Gets the plan note part saying that one more place has the species now.
    /// </summary>
    public static string CatchableNowOneMorePlace => Get(nameof(CatchableNowOneMorePlace));

    /// <summary>
    /// Gets the plan note part saying how many more places have the species now, with a count placeholder.
    /// </summary>
    public static string CatchableNowMorePlacesFormat => Get(nameof(CatchableNowMorePlacesFormat));

    /// <summary>
    /// Gets the place drop-down option format, with area name and missing species count placeholders.
    /// </summary>
    public static string PlaceOptionFormat => Get(nameof(PlaceOptionFormat));

    /// <summary>
    /// Gets the format of an encounter method that only some games have, with method and game name placeholders.
    /// </summary>
    public static string PlaceEncounterVersionsFormat => Get(nameof(PlaceEncounterVersionsFormat));

    /// <summary>
    /// Gets the accessible name of the catch planner's region map.
    /// </summary>
    public static string PlannerMap => Get(nameof(PlannerMap));

    /// <summary>
    /// Gets the legend of the catch planner's region map.
    /// </summary>
    public static string PlannerMapLegend => Get(nameof(PlannerMapLegend));

    /// <summary>
    /// Gets the way to get a species that is caught in the wild.
    /// </summary>
    public static string SourceWild => Get(nameof(SourceWild));

    /// <summary>
    /// Gets the way to get a species that is received as a gift or met once.
    /// </summary>
    public static string SourceGift => Get(nameof(SourceGift));

    /// <summary>
    /// Gets the way to get a species that is received in an in-game trade.
    /// </summary>
    public static string SourceInGameTrade => Get(nameof(SourceInGameTrade));

    /// <summary>
    /// Gets the way to get a species by evolving it, with a species name placeholder.
    /// </summary>
    public static string SourceEvolutionFormat => Get(nameof(SourceEvolutionFormat));

    /// <summary>
    /// Gets an evolution source with its method, with source and method placeholders.
    /// </summary>
    public static string SourceEvolutionMethodFormat => Get(nameof(SourceEvolutionMethodFormat));

    /// <summary>
    /// Gets the way to get a species by breeding, with a species name placeholder.
    /// </summary>
    public static string SourceBreedingFormat => Get(nameof(SourceBreedingFormat));

    /// <summary>
    /// Gets the note on a species that only some games of the family have, with a game names placeholder.
    /// </summary>
    public static string SourceOnlyInFormat => Get(nameof(SourceOnlyInFormat));

    /// <summary>
    /// Gets the note on a species distributed only through events.
    /// </summary>
    public static string SourceEvent => Get(nameof(SourceEvent));

    /// <summary>
    /// Gets the note on a species distributed only through events of an online service that has ended.
    /// </summary>
    public static string SourceEventOnlineEnded => Get(nameof(SourceEventOnlineEnded));

    /// <summary>
    /// Gets the note on a species that comes from a trade or a transfer from another game.
    /// </summary>
    public static string SourceAnotherGame => Get(nameof(SourceAnotherGame));

    /// <summary>
    /// Gets the separator between the parts of a line below a species name.
    /// </summary>
    public static string PlanNoteSeparator => Get(nameof(PlanNoteSeparator));

    /// <summary>
    /// Gets the accessible name of the settings button, which opens the display, spoiler, and update options.
    /// </summary>
    public static string SettingsMenu => Get(nameof(SettingsMenu));

    /// <summary>
    /// Gets the heading of the theme choice in the settings menu.
    /// </summary>
    public static string Theme => Get(nameof(Theme));

    /// <summary>
    /// Gets the theme option that follows the operating system.
    /// </summary>
    public static string ThemeSystem => Get(nameof(ThemeSystem));

    /// <summary>
    /// Gets the light theme option.
    /// </summary>
    public static string ThemeLight => Get(nameof(ThemeLight));

    /// <summary>
    /// Gets the dark theme option.
    /// </summary>
    public static string ThemeDark => Get(nameof(ThemeDark));

    /// <summary>
    /// Gets the heading of the interface size choice in the settings menu.
    /// </summary>
    public static string InterfaceSize => Get(nameof(InterfaceSize));

    /// <summary>
    /// Gets the normal interface size option.
    /// </summary>
    public static string InterfaceSizeNormal => Get(nameof(InterfaceSizeNormal));

    /// <summary>
    /// Gets the large interface size option.
    /// </summary>
    public static string InterfaceSizeLarge => Get(nameof(InterfaceSizeLarge));

    /// <summary>
    /// Gets the extra large interface size option.
    /// </summary>
    public static string InterfaceSizeExtraLarge => Get(nameof(InterfaceSizeExtraLarge));

    /// <summary>
    /// Gets the note on a window too small for the chosen interface size, with placeholders for the size shown and the
    /// size chosen.
    /// </summary>
    public static string InterfaceSizeLimitedFormat => Get(nameof(InterfaceSizeLimitedFormat));

    /// <summary>
    /// Gets the heading of the spoiler options in the settings menu.
    /// </summary>
    public static string SpoilerOptions => Get(nameof(SpoilerOptions));

    /// <summary>
    /// Gets the one-line explanation of the option that shows unseen species.
    /// </summary>
    public static string ShowUnseenSpeciesHint => Get(nameof(ShowUnseenSpeciesHint));

    /// <summary>
    /// Gets the one-line explanation of the option that shows the data of species that aren't caught.
    /// </summary>
    public static string ShowAllSpeciesDataHint => Get(nameof(ShowAllSpeciesDataHint));

    /// <summary>
    /// Gets the heading of the settings menu's update options.
    /// </summary>
    public static string UpdatesHeading => Get(nameof(UpdatesHeading));

    /// <summary>
    /// Gets the option that checks for updates each time FullDex starts.
    /// </summary>
    public static string CheckForUpdatesOnStartup => Get(nameof(CheckForUpdatesOnStartup));

    /// <summary>
    /// Gets the one-line explanation of the option that checks for updates on startup.
    /// </summary>
    public static string CheckForUpdatesOnStartupHint => Get(nameof(CheckForUpdatesOnStartupHint));

    /// <summary>
    /// Gets the action that checks for updates.
    /// </summary>
    public static string CheckForUpdates => Get(nameof(CheckForUpdates));

    /// <summary>
    /// Gets the action that installs a newer version and restarts FullDex.
    /// </summary>
    public static string UpdateAndRestart => Get(nameof(UpdateAndRestart));

    /// <summary>
    /// Gets the action that opens the download page of a newer version in the browser.
    /// </summary>
    public static string OpenDownloadPage => Get(nameof(OpenDownloadPage));

    /// <summary>
    /// Gets the action that opens the release notes of a version in the browser.
    /// </summary>
    public static string WhatsNew => Get(nameof(WhatsNew));

    /// <summary>
    /// Gets the accessible name of the action that opens the release notes.
    /// </summary>
    public static string WhatsNewAccessible => Get(nameof(WhatsNewAccessible));

    /// <summary>
    /// Gets the text below the action that opens the release notes, with a version placeholder.
    /// </summary>
    public static string WhatsNewHintFormat => Get(nameof(WhatsNewHintFormat));

    /// <summary>
    /// Gets the message shown when the release notes can't be opened, with an address placeholder.
    /// </summary>
    public static string WhatsNewOpenFailedFormat => Get(nameof(WhatsNewOpenFailedFormat));

    /// <summary>
    /// Gets the action that hides the note about a newer version.
    /// </summary>
    public static string SkipThisVersion => Get(nameof(SkipThisVersion));

    /// <summary>
    /// Gets the running version, with a version placeholder.
    /// </summary>
    public static string CurrentVersionFormat => Get(nameof(CurrentVersionFormat));

    /// <summary>
    /// Gets the text shown while FullDex checks for updates.
    /// </summary>
    public static string CheckingForUpdates => Get(nameof(CheckingForUpdates));

    /// <summary>
    /// Gets the text shown when there is no newer version, with a version placeholder.
    /// </summary>
    public static string UpToDateFormat => Get(nameof(UpToDateFormat));

    /// <summary>
    /// Gets the text that offers a newer version, with a version placeholder.
    /// </summary>
    public static string UpdateAvailableFormat => Get(nameof(UpdateAvailableFormat));

    /// <summary>
    /// Gets the text shown while an update downloads, with version and percentage placeholders.
    /// </summary>
    public static string DownloadingUpdateFormat => Get(nameof(DownloadingUpdateFormat));

    /// <summary>
    /// Gets the text shown when a check for updates fails.
    /// </summary>
    public static string UpdateCheckFailed => Get(nameof(UpdateCheckFailed));

    /// <summary>
    /// Gets the text shown when an update can't be installed, with a version placeholder.
    /// </summary>
    public static string UpdateFailedFormat => Get(nameof(UpdateFailedFormat));

    /// <summary>
    /// Gets the status message shown when the download page can't be opened, with its address.
    /// </summary>
    public static string DownloadPageOpenFailedFormat => Get(nameof(DownloadPageOpenFailedFormat));

    /// <summary>
    /// Gets the heading of the settings menu's section about FullDex.
    /// </summary>
    public static string AboutHeading => Get(nameof(AboutHeading));

    /// <summary>
    /// Gets the settings menu item that opens FullDex's source code repository.
    /// </summary>
    public static string SourceCodeOnGitHub => Get(nameof(SourceCodeOnGitHub));

    /// <summary>
    /// Gets the accessible name of the item that opens the source code repository in the browser.
    /// </summary>
    public static string SourceCodeOnGitHubAccessible => Get(nameof(SourceCodeOnGitHubAccessible));

    /// <summary>
    /// Gets the status message shown when the source code repository can't be opened, with its address.
    /// </summary>
    public static string SourceCodeOpenFailedFormat => Get(nameof(SourceCodeOpenFailedFormat));

    /// <summary>
    /// Gets the text of the actions that open the bug report form.
    /// </summary>
    public static string ReportProblem => Get(nameof(ReportProblem));

    /// <summary>
    /// Gets the accessible name of the actions that open the bug report form in the browser.
    /// </summary>
    public static string ReportProblemAccessible => Get(nameof(ReportProblemAccessible));

    /// <summary>
    /// Gets the line below the settings menu's report item, which says what the form receives.
    /// </summary>
    public static string ReportProblemHint => Get(nameof(ReportProblemHint));

    /// <summary>
    /// Gets the status message shown when the bug report form can't be opened, with its address.
    /// </summary>
    public static string ReportProblemOpenFailedFormat => Get(nameof(ReportProblemOpenFailedFormat));

    /// <summary>
    /// Gets the message shown after an unexpected error that FullDex survived.
    /// </summary>
    public static string UnexpectedError => Get(nameof(UnexpectedError));

    /// <summary>
    /// Gets the message shown on the launch after an error closed FullDex.
    /// </summary>
    public static string ClosedUnexpectedly => Get(nameof(ClosedUnexpectedly));

    /// <summary>
    /// Gets the text of the button that opens the error log.
    /// </summary>
    public static string OpenErrorLog => Get(nameof(OpenErrorLog));

    /// <summary>
    /// Gets the status message shown when the error log can't be opened, with its path.
    /// </summary>
    public static string ErrorLogOpenFailedFormat => Get(nameof(ErrorLogOpenFailedFormat));

    /// <summary>
    /// Gets the text of the button that hides a message.
    /// </summary>
    public static string Dismiss => Get(nameof(Dismiss));

    /// <summary>
    /// Gets the save button's first line for a save that records no trainer name.
    /// </summary>
    public static string UnnamedSave => Get(nameof(UnnamedSave));

    /// <summary>
    /// Gets the save button's second line, with game and trainer ID placeholders.
    /// </summary>
    public static string SaveDetailFormat => Get(nameof(SaveDetailFormat));

    /// <summary>
    /// Gets the accessible name of the save button, with the trainer and the game and ID placeholders.
    /// </summary>
    public static string SaveButtonAccessibleFormat => Get(nameof(SaveButtonAccessibleFormat));

    /// <summary>
    /// Gets the heading of the recent saves in the save menu.
    /// </summary>
    public static string RecentSavesHeading => Get(nameof(RecentSavesHeading));

    /// <summary>
    /// Gets the explanation of the game choice in the save menu.
    /// </summary>
    public static string GameChoiceHint => Get(nameof(GameChoiceHint));

    /// <summary>
    /// Gets the save menu item that opens the file picker.
    /// </summary>
    public static string OpenAnotherSave => Get(nameof(OpenAnotherSave));

    /// <summary>
    /// Gets the shortcut shown next to Open another save, outside macOS.
    /// </summary>
    public static string OpenSaveShortcut => Get(nameof(OpenSaveShortcut));

    /// <summary>
    /// Gets the shortcut shown next to Open another save on macOS.
    /// </summary>
    public static string OpenSaveShortcutMac => Get(nameof(OpenSaveShortcutMac));

    /// <summary>
    /// Gets the shortcut shown in the search box, outside macOS.
    /// </summary>
    public static string SearchShortcut => Get(nameof(SearchShortcut));

    /// <summary>
    /// Gets the shortcut shown in the search box on macOS.
    /// </summary>
    public static string SearchShortcutMac => Get(nameof(SearchShortcutMac));

    /// <summary>
    /// Gets the label after the caught count in the progress readout.
    /// </summary>
    public static string CaughtCountLabel => Get(nameof(CaughtCountLabel));

    /// <summary>
    /// Gets the label after the seen count in the progress readout.
    /// </summary>
    public static string SeenCountLabel => Get(nameof(SeenCountLabel));

    /// <summary>
    /// Gets the text after the completion percentage, with a placeholder for the size of the view.
    /// </summary>
    public static string CompletionTotalFormat => Get(nameof(CompletionTotalFormat));

    /// <summary>
    /// Gets the progress readout's accessible name, with caught, seen, completion, and total placeholders.
    /// </summary>
    public static string ProgressAccessibleFormat => Get(nameof(ProgressAccessibleFormat));

    /// <summary>
    /// Gets the text of the button that adds a filter chip.
    /// </summary>
    public static string AddFilter => Get(nameof(AddFilter));

    /// <summary>
    /// Gets the accessible name of the button that adds a filter chip.
    /// </summary>
    public static string AddFilterAccessible => Get(nameof(AddFilterAccessible));

    /// <summary>
    /// Gets the Filter menu item that adds the type filter.
    /// </summary>
    public static string FilterTypeOption => Get(nameof(FilterTypeOption));

    /// <summary>
    /// Gets the Filter menu item that adds the generation filter.
    /// </summary>
    public static string FilterGenerationOption => Get(nameof(FilterGenerationOption));

    /// <summary>
    /// Gets the Filter menu item that adds the move filter.
    /// </summary>
    public static string FilterMoveOption => Get(nameof(FilterMoveOption));

    /// <summary>
    /// Gets the Filter menu item that adds the ability filter.
    /// </summary>
    public static string FilterAbilityOption => Get(nameof(FilterAbilityOption));

    /// <summary>
    /// Gets the accessible name of the type chip's remove button.
    /// </summary>
    public static string RemoveTypeFilter => Get(nameof(RemoveTypeFilter));

    /// <summary>
    /// Gets the accessible name of the generation chip's remove button.
    /// </summary>
    public static string RemoveGenerationFilter => Get(nameof(RemoveGenerationFilter));

    /// <summary>
    /// Gets the accessible name of the move chip's remove button.
    /// </summary>
    public static string RemoveMoveFilter => Get(nameof(RemoveMoveFilter));

    /// <summary>
    /// Gets the accessible name of the ability chip's remove button.
    /// </summary>
    public static string RemoveAbilityFilter => Get(nameof(RemoveAbilityFilter));

    /// <summary>
    /// Gets the accessible name of the list toolbar's more actions button.
    /// </summary>
    public static string MoreActions => Get(nameof(MoreActions));

    /// <summary>
    /// Gets the accessible name of the view switch's list button.
    /// </summary>
    public static string ListView => Get(nameof(ListView));

    /// <summary>
    /// Gets the accessible name of the view switch's grid button.
    /// </summary>
    public static string GridView => Get(nameof(GridView));

    /// <summary>
    /// Gets the explanation below the Export missing species menu item.
    /// </summary>
    public static string ExportMissingHint => Get(nameof(ExportMissingHint));

    /// <summary>
    /// Gets the status line's note while the open save is watched for changes.
    /// </summary>
    public static string WatchingSave => Get(nameof(WatchingSave));

    /// <summary>
    /// Gets the accessible name of the navigation between the screens.
    /// </summary>
    public static string NavigationScreens => Get(nameof(NavigationScreens));

    /// <summary>
    /// Gets the navigation button of the Pokédex screen.
    /// </summary>
    public static string NavigationPokedex => Get(nameof(NavigationPokedex));

    /// <summary>
    /// Gets the navigation button of the Planner screen.
    /// </summary>
    public static string NavigationPlanner => Get(nameof(NavigationPlanner));

    /// <summary>
    /// Gets the heading of the Planner goals about where to catch species.
    /// </summary>
    public static string GoalGroupWhereToCatch => Get(nameof(GoalGroupWhereToCatch));

    /// <summary>
    /// Gets the heading of the Planner goals about how to get species.
    /// </summary>
    public static string GoalGroupHowToGet => Get(nameof(GoalGroupHowToGet));

    /// <summary>
    /// Gets the heading of the Planner reward goals.
    /// </summary>
    public static string GoalGroupRewards => Get(nameof(GoalGroupRewards));

    /// <summary>
    /// Gets the name of the Ready to evolve goal.
    /// </summary>
    public static string GoalReadyToEvolve => Get(nameof(GoalReadyToEvolve));

    /// <summary>
    /// Gets the name of the Ready to breed goal.
    /// </summary>
    public static string GoalReadyToBreed => Get(nameof(GoalReadyToBreed));

    /// <summary>
    /// Gets the name of the Obtainable in this save goal.
    /// </summary>
    public static string GoalObtainable => Get(nameof(GoalObtainable));

    /// <summary>
    /// Gets the name of the From other games or events goal.
    /// </summary>
    public static string GoalElsewhere => Get(nameof(GoalElsewhere));

    /// <summary>
    /// Gets the name of the In my games goal of All my games.
    /// </summary>
    public static string GoalInMyGames => Get(nameof(GoalInMyGames));

    /// <summary>
    /// Gets the completion goal option of the missing species one of the player's games can get, with a count
    /// placeholder.
    /// </summary>
    public static string GoalInMyGamesFormat => Get(nameof(GoalInMyGamesFormat));

    /// <summary>
    /// Gets the name of the In my other games goal, which replaces From other games or events while other saves are
    /// added.
    /// </summary>
    public static string GoalInMyOtherGames => Get(nameof(GoalInMyOtherGames));

    /// <summary>
    /// Gets the completion goal option of the missing species only the player's other games can get, with a count
    /// placeholder.
    /// </summary>
    public static string GoalInMyOtherGamesFormat => Get(nameof(GoalInMyOtherGamesFormat));

    /// <summary>
    /// Gets the line part saying that a game has a species in the wild, with a game name placeholder, for example
    /// "Catch in Platinum".
    /// </summary>
    public static string MyGameCatchFormat => Get(nameof(MyGameCatchFormat));

    /// <summary>
    /// Gets the line part saying that a game gives a species as a gift, a one-time encounter, or an in-game trade, with
    /// a game name placeholder.
    /// </summary>
    public static string MyGameGetFormat => Get(nameof(MyGameGetFormat));

    /// <summary>
    /// Gets the line part saying that a species can be evolved in a game, with a game name placeholder.
    /// </summary>
    public static string MyGameEvolveFormat => Get(nameof(MyGameEvolveFormat));

    /// <summary>
    /// Gets the line part saying that a species can be bred in a game, with a game name placeholder.
    /// </summary>
    public static string MyGameBreedFormat => Get(nameof(MyGameBreedFormat));

    /// <summary>
    /// Gets the name of the Missing by place goal.
    /// </summary>
    public static string GoalPlace => Get(nameof(GoalPlace));

    /// <summary>
    /// Gets the count of a goal whose count is still loading.
    /// </summary>
    public static string GoalCountLoading => Get(nameof(GoalCountLoading));

    /// <summary>
    /// Gets the progress of a reward goal, with done, required, and counted state placeholders.
    /// </summary>
    public static string GoalRewardCountFormat => Get(nameof(GoalRewardCountFormat));

    /// <summary>
    /// Gets the progress of a complete reward goal.
    /// </summary>
    public static string RewardComplete => Get(nameof(RewardComplete));

    /// <summary>
    /// Gets the accessible name of the Planner list of places.
    /// </summary>
    public static string PlannerPlaces => Get(nameof(PlannerPlaces));

    /// <summary>
    /// Gets the accessible name of the Planner species list.
    /// </summary>
    public static string PlannerSpeciesList => Get(nameof(PlannerSpeciesList));

    /// <summary>
    /// Gets the note on a goal's species that the spoiler settings hide, with a count placeholder.
    /// </summary>
    public static string PlannerHiddenFormat => Get(nameof(PlannerHiddenFormat));

    /// <summary>
    /// Gets the note on hidden species that might be catchable now, with a count placeholder.
    /// </summary>
    public static string PlannerHiddenCatchableFormat => Get(nameof(PlannerHiddenCatchableFormat));

    /// <summary>
    /// Gets the message shown when the spoiler settings hide every species of a goal.
    /// </summary>
    public static string PlannerAllHidden => Get(nameof(PlannerAllHidden));

    /// <summary>
    /// Gets the button that shows every hidden species of a goal.
    /// </summary>
    public static string ShowHiddenSpecies => Get(nameof(ShowHiddenSpecies));

    /// <summary>
    /// Gets the button that shows the hidden species the player has seen.
    /// </summary>
    public static string ShowHiddenSeenSpecies => Get(nameof(ShowHiddenSeenSpecies));

    /// <summary>
    /// Gets the button that shows the hidden species the player hasn't seen.
    /// </summary>
    public static string ShowHiddenUnseenSpecies => Get(nameof(ShowHiddenUnseenSpecies));

    /// <summary>
    /// Gets the count of a goal that may have more species, with a count placeholder.
    /// </summary>
    public static string GoalCountAtLeastFormat => Get(nameof(GoalCountAtLeastFormat));

    /// <summary>
    /// Gets the message shown when the Planner goal lists no species.
    /// </summary>
    public static string NoPlannerSpecies => Get(nameof(NoPlannerSpecies));

    /// <summary>
    /// Gets the accessible name of the Collection screen's All, Owned, and Not owned buttons.
    /// </summary>
    public static string OwnedFilter => Get(nameof(OwnedFilter));

    /// <summary>
    /// Gets the Collection screen button that lists the owned species.
    /// </summary>
    public static string OwnedOnly => Get(nameof(OwnedOnly));

    /// <summary>
    /// Gets the Collection screen button that lists the species the player doesn't own.
    /// </summary>
    public static string NotOwned => Get(nameof(NotOwned));

    /// <summary>
    /// Gets the navigation button of the Collection screen.
    /// </summary>
    public static string NavigationCollection => Get(nameof(NavigationCollection));

    /// <summary>
    /// Gets the Collection screen's count, with owned species, view species, and owned Pokémon placeholders.
    /// </summary>
    public static string CollectionSummaryFormat => Get(nameof(CollectionSummaryFormat));

    /// <summary>
    /// Gets the accessible name of the Collection screen's list.
    /// </summary>
    public static string CollectionList => Get(nameof(CollectionList));

    /// <summary>
    /// Gets the heading of the Collection list's number column.
    /// </summary>
    public static string CollectionColumnNumber => Get(nameof(CollectionColumnNumber));

    /// <summary>
    /// Gets the heading of the Collection list's name column.
    /// </summary>
    public static string CollectionColumnName => Get(nameof(CollectionColumnName));

    /// <summary>
    /// Gets the heading of the Collection list's count column.
    /// </summary>
    public static string CollectionColumnHave => Get(nameof(CollectionColumnHave));

    /// <summary>
    /// Gets the heading of the Collection list's places column.
    /// </summary>
    public static string CollectionColumnWhere => Get(nameof(CollectionColumnWhere));

    /// <summary>
    /// Gets the heading of the Collection list's forms column.
    /// </summary>
    public static string CollectionColumnForms => Get(nameof(CollectionColumnForms));

    /// <summary>
    /// Gets the end of the where column when more places hold the species, with a count placeholder.
    /// </summary>
    public static string CollectionMoreFormat => Get(nameof(CollectionMoreFormat));

    /// <summary>
    /// Gets the forms owned out of those recorded, with owned and recorded placeholders.
    /// </summary>
    public static string CollectionFormsFormat => Get(nameof(CollectionFormsFormat));

    /// <summary>
    /// Gets the Collection panel's count, with a count placeholder.
    /// </summary>
    public static string CollectionYouHaveFormat => Get(nameof(CollectionYouHaveFormat));

    /// <summary>
    /// Gets the Collection panel's count when the player owns none of the species.
    /// </summary>
    public static string CollectionYouHaveNone => Get(nameof(CollectionYouHaveNone));

    /// <summary>
    /// Gets the heading of the Collection panel's list of forms, with how many of each the player has.
    /// </summary>
    public static string CollectionFormsHeading => Get(nameof(CollectionFormsHeading));

    /// <summary>
    /// Gets the heading of the Collection panel's list of places.
    /// </summary>
    public static string CollectionWhereItIs => Get(nameof(CollectionWhereItIs));

    /// <summary>
    /// Gets the Collection panel's note for a caught species the save doesn't hold, with a name placeholder.
    /// </summary>
    public static string CollectionCaughtNotHeldFormat => Get(nameof(CollectionCaughtNotHeldFormat));

    /// <summary>
    /// Gets the Collection panel's note in All my games for a caught species no save holds, with a name placeholder.
    /// </summary>
    public static string CollectionCaughtNotHeldInMyGamesFormat => Get(nameof(CollectionCaughtNotHeldInMyGamesFormat));

    /// <summary>
    /// Gets the format that starts a place in the Collection panel with its save's name, for example "LeafGreen · Box
    /// 3".
    /// </summary>
    public static string CollectionSavePlaceFormat => Get(nameof(CollectionSavePlaceFormat));

    /// <summary>
    /// Gets the format that starts a place in the Collection list's where column with its save's name, for example
    /// "LeafGreen: Box 3".
    /// </summary>
    public static string CollectionSavePlaceShortFormat => Get(nameof(CollectionSavePlaceShortFormat));

    /// <summary>
    /// Gets the Collection panel's note for a species seen but not caught, with a name placeholder.
    /// </summary>
    public static string CollectionNotCaughtFormat => Get(nameof(CollectionNotCaughtFormat));

    /// <summary>
    /// Gets the Collection panel's note for a species not seen.
    /// </summary>
    public static string CollectionNotSeen => Get(nameof(CollectionNotSeen));

    /// <summary>
    /// Gets the Collection panel's button that shows the species in the Pokédex screen.
    /// </summary>
    public static string OpenInPokedex => Get(nameof(OpenInPokedex));

    /// <summary>
    /// Gets the accessible name of an owned Collection row, with name, count, and places placeholders.
    /// </summary>
    public static string CollectionRowOwnedAccessibleFormat => Get(nameof(CollectionRowOwnedAccessibleFormat));

    /// <summary>
    /// Gets the accessible name of a Collection row the player owns none of, with a name placeholder.
    /// </summary>
    public static string CollectionRowNotOwnedAccessibleFormat => Get(nameof(CollectionRowNotOwnedAccessibleFormat));

    /// <summary>
    /// Gets the short name of the party in the Collection list.
    /// </summary>
    public static string CollectionPlaceParty => Get(nameof(CollectionPlaceParty));

    /// <summary>
    /// Gets the short name of a Day Care in the Collection list.
    /// </summary>
    public static string CollectionPlaceDayCare => Get(nameof(CollectionPlaceDayCare));

    /// <summary>
    /// Gets the short name of the Battle Box in the Collection list.
    /// </summary>
    public static string CollectionPlaceBattleBox => Get(nameof(CollectionPlaceBattleBox));

    /// <summary>
    /// Gets the short name of Poké Pelago in the Collection list.
    /// </summary>
    public static string CollectionPlacePokePelago => Get(nameof(CollectionPlacePokePelago));

    /// <summary>
    /// Gets the short name of a Pokémon fused with Kyurem or Necrozma in the Collection list.
    /// </summary>
    public static string CollectionPlaceFused => Get(nameof(CollectionPlaceFused));

    /// <summary>
    /// Gets the name of a box the player didn't rename, with a box number placeholder.
    /// </summary>
    public static string BoxDefaultNameFormat => Get(nameof(BoxDefaultNameFormat));

    /// <summary>
    /// Gets a slot of a 6-by-5 box, with row and column placeholders.
    /// </summary>
    public static string BoxSlotGridFormat => Get(nameof(BoxSlotGridFormat));

    /// <summary>
    /// Gets an ordinal ending in 1, except 11, with a number placeholder.
    /// </summary>
    public static string OrdinalOneFormat => Get(nameof(OrdinalOneFormat));

    /// <summary>
    /// Gets an ordinal ending in 2, except 12, with a number placeholder.
    /// </summary>
    public static string OrdinalTwoFormat => Get(nameof(OrdinalTwoFormat));

    /// <summary>
    /// Gets an ordinal ending in 3, except 13, with a number placeholder.
    /// </summary>
    public static string OrdinalFewFormat => Get(nameof(OrdinalFewFormat));

    /// <summary>
    /// Gets any other ordinal, with a number placeholder.
    /// </summary>
    public static string OrdinalOtherFormat => Get(nameof(OrdinalOtherFormat));

    /// <summary>
    /// Gets the Collection screen's toggle that counts only shiny Pokémon, and the detail of a shiny Pokémon in its
    /// panel.
    /// </summary>
    public static string CollectionShiny => Get(nameof(CollectionShiny));

    /// <summary>
    /// Gets the Collection screen's count while only shiny Pokémon count, with species owned as shiny and species that can
    /// be shiny placeholders.
    /// </summary>
    public static string CollectionShinySummaryFormat => Get(nameof(CollectionShinySummaryFormat));

    /// <summary>
    /// Gets the Collection panel's count of shiny Pokémon, with a count placeholder.
    /// </summary>
    public static string CollectionYouHaveShinyFormat => Get(nameof(CollectionYouHaveShinyFormat));

    /// <summary>
    /// Gets the Collection panel's count when the player owns no shiny Pokémon of the species.
    /// </summary>
    public static string CollectionYouHaveNoShiny => Get(nameof(CollectionYouHaveNoShiny));

    /// <summary>
    /// Gets the Collection panel's note for a species the player owns one of, which isn't shiny, with a name placeholder.
    /// </summary>
    public static string CollectionOneNotShinyFormat => Get(nameof(CollectionOneNotShinyFormat));

    /// <summary>
    /// Gets the Collection panel's note for a species the player owns several of, none of them shiny, with count and name
    /// placeholders.
    /// </summary>
    public static string CollectionNoneShinyFormat => Get(nameof(CollectionNoneShinyFormat));

    /// <summary>
    /// Gets how many shiny Pokémon of a form the player owns, in the Collection panel, with a count placeholder.
    /// </summary>
    public static string CollectionFormShinyFormat => Get(nameof(CollectionFormShinyFormat));

    /// <summary>
    /// Gets the text of a form the player owns no shiny Pokémon of, in the Collection panel.
    /// </summary>
    public static string CollectionFormNoShiny => Get(nameof(CollectionFormNoShiny));

    /// <summary>
    /// Gets the accessible name of a Collection row with shiny Pokémon while only those count, with name, count, and
    /// places placeholders.
    /// </summary>
    public static string CollectionRowShinyAccessibleFormat => Get(nameof(CollectionRowShinyAccessibleFormat));

    /// <summary>
    /// Gets the accessible name of a Collection row without shiny Pokémon while only those count, with a name placeholder.
    /// </summary>
    public static string CollectionRowNoShinyAccessibleFormat => Get(nameof(CollectionRowNoShinyAccessibleFormat));

    /// <summary>
    /// Gets the part of the shiny count that says how many spare shiny Pokémon can evolve into a missing one, with a count
    /// placeholder.
    /// </summary>
    public static string CollectionShinyReadyFormat => Get(nameof(CollectionShinyReadyFormat));

    /// <summary>
    /// Gets the part of the shiny count that says how many species can't be shiny, with a count placeholder.
    /// </summary>
    public static string CollectionShinyUnobtainableFormat => Get(nameof(CollectionShinyUnobtainableFormat));

    /// <summary>
    /// Gets the Collection screen button that lists the species the player has a shiny Pokémon of.
    /// </summary>
    public static string CollectionHaveShiny => Get(nameof(CollectionHaveShiny));

    /// <summary>
    /// Gets the Collection screen button that lists the species the player still needs a shiny Pokémon of.
    /// </summary>
    public static string CollectionNeedShiny => Get(nameof(CollectionNeedShiny));

    /// <summary>
    /// Gets the accessible name of a Collection row with at least one shiny Pokémon, with name, count, shiny count, and
    /// places placeholders.
    /// </summary>
    public static string CollectionRowOwnedWithShinyAccessibleFormat => Get(nameof(CollectionRowOwnedWithShinyAccessibleFormat));

    /// <summary>
    /// Gets the accessible name of a Collection row without shiny Pokémon while only those count, with name and hint
    /// placeholders.
    /// </summary>
    public static string CollectionRowNoShinyHintAccessibleFormat => Get(nameof(CollectionRowNoShinyHintAccessibleFormat));

    /// <summary>
    /// Gets the Collection list's hint for a species never available as a shiny Pokémon.
    /// </summary>
    public static string ShinyUnobtainable => Get(nameof(ShinyUnobtainable));

    /// <summary>
    /// Gets the Collection panel's note for a species never available as a shiny Pokémon, with a name placeholder.
    /// </summary>
    public static string ShinyUnobtainableNoteFormat => Get(nameof(ShinyUnobtainableNoteFormat));

    /// <summary>
    /// Gets the Collection list's hint for a species that can't be shiny in the save's game.
    /// </summary>
    public static string ShinyLocked => Get(nameof(ShinyLocked));

    /// <summary>
    /// Gets the Collection panel's note for a species that can't be shiny in the save's game, with a name placeholder.
    /// </summary>
    public static string ShinyLockedNoteFormat => Get(nameof(ShinyLockedNoteFormat));

    /// <summary>
    /// Gets the Collection list's hint for a species a spare shiny Pokémon can evolve into, with the previous stage's name
    /// placeholder.
    /// </summary>
    public static string ShinyEvolveSpareFormat => Get(nameof(ShinyEvolveSpareFormat));

    /// <summary>
    /// Gets the Collection panel's note for a species a spare shiny Pokémon can evolve into, with the previous stage's name
    /// and count placeholders.
    /// </summary>
    public static string ShinyEvolveSpareNoteFormat => Get(nameof(ShinyEvolveSpareNoteFormat));

    /// <summary>
    /// Gets the Collection list's hint for a species the player's only shiny Pokémon of the previous stage evolves into, with
    /// a name placeholder.
    /// </summary>
    public static string ShinyEvolveOnlyFormat => Get(nameof(ShinyEvolveOnlyFormat));

    /// <summary>
    /// Gets the Collection panel's note for a species the player's only shiny Pokémon of the previous stage evolves into,
    /// with a name placeholder.
    /// </summary>
    public static string ShinyEvolveOnlyNoteFormat => Get(nameof(ShinyEvolveOnlyNoteFormat));

    /// <summary>
    /// Gets the Collection panel's line for a Pokémon in the party.
    /// </summary>
    public static string WhereParty => Get(nameof(WhereParty));

    /// <summary>
    /// Gets the Collection panel's line for a Pokémon at the Day Care.
    /// </summary>
    public static string WhereDayCare => Get(nameof(WhereDayCare));

    /// <summary>
    /// Gets the Collection panel's line for a Pokémon at the Route 5 Day Care of FireRed and LeafGreen.
    /// </summary>
    public static string WhereRoute5DayCare => Get(nameof(WhereRoute5DayCare));

    /// <summary>
    /// Gets the Collection panel's line for a Pokémon at the Battle Resort Day Care of Omega Ruby and Alpha Sapphire.
    /// </summary>
    public static string WhereBattleResortDayCare => Get(nameof(WhereBattleResortDayCare));

    /// <summary>
    /// Gets the Collection panel's line for a Pokémon in the Battle Box.
    /// </summary>
    public static string WhereBattleBox => Get(nameof(WhereBattleBox));

    /// <summary>
    /// Gets the Collection panel's line for a Pokémon at Poké Pelago.
    /// </summary>
    public static string WherePokePelago => Get(nameof(WherePokePelago));

    /// <summary>
    /// Gets the Collection panel's line for a Pokémon fused with Kyurem.
    /// </summary>
    public static string WhereFusedWithKyurem => Get(nameof(WhereFusedWithKyurem));

    /// <summary>
    /// Gets the Collection panel's line for a Pokémon fused with Necrozma.
    /// </summary>
    public static string WhereFusedWithNecrozma => Get(nameof(WhereFusedWithNecrozma));

    /// <summary>
    /// Gets the heading of the save menu's section that lists the saves added to the player's games.
    /// </summary>
    public static string MyGamesHeading => Get(nameof(MyGamesHeading));

    /// <summary>
    /// Gets the save menu item, and the save button's title, of the combined collection of the player's games.
    /// </summary>
    public static string AllMyGames => Get(nameof(AllMyGames));

    /// <summary>
    /// Gets the number of saves combined in All my games, with a count placeholder.
    /// </summary>
    public static string SaveCountFormat => Get(nameof(SaveCountFormat));

    /// <summary>
    /// Gets the save menu item that adds the open save to the player's games.
    /// </summary>
    public static string AddToMyGames => Get(nameof(AddToMyGames));

    /// <summary>
    /// Gets the hint in the My games section while fewer than two games are added.
    /// </summary>
    public static string MyGamesHint => Get(nameof(MyGamesHint));

    /// <summary>
    /// Gets the save menu item that adds save files to the player's games.
    /// </summary>
    public static string AddOtherGames => Get(nameof(AddOtherGames));

    /// <summary>
    /// Gets the status shown after several saves are added to the player's games, with a count placeholder.
    /// </summary>
    public static string AddedSeveralToMyGamesFormat => Get(nameof(AddedSeveralToMyGamesFormat));

    /// <summary>
    /// Gets the status shown when every chosen save was added before.
    /// </summary>
    public static string AlreadyInMyGames => Get(nameof(AlreadyInMyGames));

    /// <summary>
    /// Gets the button that removes a save from the player's games.
    /// </summary>
    public static string RemoveGame => Get(nameof(RemoveGame));

    /// <summary>
    /// Gets the accessible name of the button that removes a save, with a placeholder for the save's name.
    /// </summary>
    public static string RemoveGameAccessibleFormat => Get(nameof(RemoveGameAccessibleFormat));

    /// <summary>
    /// Gets the button that undoes a removal from the player's games.
    /// </summary>
    public static string Undo => Get(nameof(Undo));

    /// <summary>
    /// Gets the accessible name of the button that undoes a removal.
    /// </summary>
    public static string UndoRemoveAccessible => Get(nameof(UndoRemoveAccessible));

    /// <summary>
    /// Gets the status shown when opening a species clears the search and filters that hide it.
    /// </summary>
    public static string ClearedFilters => Get(nameof(ClearedFilters));

    /// <summary>
    /// Gets the status shown after the cleared search and filters are restored.
    /// </summary>
    public static string RestoredFilters => Get(nameof(RestoredFilters));

    /// <summary>
    /// Gets the accessible name of the button that restores the cleared search and filters.
    /// </summary>
    public static string UndoClearFiltersAccessible => Get(nameof(UndoClearFiltersAccessible));

    /// <summary>
    /// Gets the status shown after a removal is undone, with a placeholder for the save's name.
    /// </summary>
    public static string RestoredToMyGamesFormat => Get(nameof(RestoredToMyGamesFormat));

    /// <summary>
    /// Gets the name of a save in the save menu, with placeholders for the game and the trainer.
    /// </summary>
    public static string SaveDescriptionFormat => Get(nameof(SaveDescriptionFormat));

    /// <summary>
    /// Gets the note below the open save in the save menu.
    /// </summary>
    public static string SaveOpenNow => Get(nameof(SaveOpenNow));

    /// <summary>
    /// Gets the note below a save whose file is missing in the save menu.
    /// </summary>
    public static string SaveNotFoundNote => Get(nameof(SaveNotFoundNote));

    /// <summary>
    /// Gets the note below a save that can't be read in the save menu.
    /// </summary>
    public static string SaveUnreadableNote => Get(nameof(SaveUnreadableNote));

    /// <summary>
    /// Gets the status shown after a save is added to the player's games, with a placeholder for its name.
    /// </summary>
    public static string AddedToMyGamesFormat => Get(nameof(AddedToMyGamesFormat));

    /// <summary>
    /// Gets the status shown after a save is removed from the player's games, with a placeholder for its name.
    /// </summary>
    public static string RemovedFromMyGamesFormat => Get(nameof(RemovedFromMyGamesFormat));

    /// <summary>
    /// Gets the status shown when All my games opens, with a count placeholder.
    /// </summary>
    public static string ShowingAllMyGamesFormat => Get(nameof(ShowingAllMyGamesFormat));

    /// <summary>
    /// Gets the status that names the added saves left out of All my games, with a list placeholder.
    /// </summary>
    public static string MyGamesLeftOutFormat => Get(nameof(MyGamesLeftOutFormat));

    /// <summary>
    /// Gets the status shown when no added save can be read for All my games.
    /// </summary>
    public static string MyGamesUnreadable => Get(nameof(MyGamesUnreadable));

    /// <summary>
    /// Gets the status shown on launch when All my games was shown last and none of the added saves can be read.
    /// </summary>
    public static string MyGamesUnreadableOnLaunch => Get(nameof(MyGamesUnreadableOnLaunch));

    /// <summary>
    /// Gets the title of the help on finding a save file, and the welcome screen's button that shows it.
    /// </summary>
    public static string SaveHelpHeading => Get(nameof(SaveHelpHeading));

    /// <summary>
    /// Gets the title of the help on what a save file is.
    /// </summary>
    public static string SaveHelpWhatTitle => Get(nameof(SaveHelpWhatTitle));

    /// <summary>
    /// Gets the help on what a save file is.
    /// </summary>
    public static string SaveHelpWhat => Get(nameof(SaveHelpWhat));

    /// <summary>
    /// Gets the title of the help on where emulators keep saves.
    /// </summary>
    public static string SaveHelpWhereTitle => Get(nameof(SaveHelpWhereTitle));

    /// <summary>
    /// Gets the help on where emulators keep saves.
    /// </summary>
    public static string SaveHelpWhere => Get(nameof(SaveHelpWhere));

    /// <summary>
    /// Gets the title of the help on finding Nintendo 3DS saves.
    /// </summary>
    public static string SaveHelpNintendo3dsTitle => Get(nameof(SaveHelpNintendo3dsTitle));

    /// <summary>
    /// Gets the help on finding Nintendo 3DS saves.
    /// </summary>
    public static string SaveHelpNintendo3ds => Get(nameof(SaveHelpNintendo3ds));

    /// <summary>
    /// Gets the title of the help on saves from a cartridge or a console.
    /// </summary>
    public static string SaveHelpConsoleTitle => Get(nameof(SaveHelpConsoleTitle));

    /// <summary>
    /// Gets the help on saves from a cartridge or a console.
    /// </summary>
    public static string SaveHelpConsole => Get(nameof(SaveHelpConsole));

    /// <summary>
    /// Gets the title of the help that says FullDex doesn't change saves.
    /// </summary>
    public static string SaveHelpSafeTitle => Get(nameof(SaveHelpSafeTitle));

    /// <summary>
    /// Gets the help that says FullDex doesn't change saves.
    /// </summary>
    public static string SaveHelpSafe => Get(nameof(SaveHelpSafe));

    /// <summary>
    /// Gets the title of the message about a file that isn't a supported save, with a file name placeholder.
    /// </summary>
    public static string DiagnosticUnsupportedTitleFormat => Get(nameof(DiagnosticUnsupportedTitleFormat));

    /// <summary>
    /// Gets the message about a file that isn't a supported save.
    /// </summary>
    public static string DiagnosticUnsupportedText => Get(nameof(DiagnosticUnsupportedText));

    /// <summary>
    /// Gets the title of the message about a game file, with a file name placeholder.
    /// </summary>
    public static string DiagnosticGameTitleFormat => Get(nameof(DiagnosticGameTitleFormat));

    /// <summary>
    /// Gets the message about a game file.
    /// </summary>
    public static string DiagnosticGameText => Get(nameof(DiagnosticGameText));

    /// <summary>
    /// Gets the title of the message about an emulator's save state, with a file name placeholder.
    /// </summary>
    public static string DiagnosticSaveStateTitleFormat => Get(nameof(DiagnosticSaveStateTitleFormat));

    /// <summary>
    /// Gets the message about an emulator's save state.
    /// </summary>
    public static string DiagnosticSaveStateText => Get(nameof(DiagnosticSaveStateText));

    /// <summary>
    /// Gets the title of the message about a compressed file, with a file name placeholder.
    /// </summary>
    public static string DiagnosticArchiveTitleFormat => Get(nameof(DiagnosticArchiveTitleFormat));

    /// <summary>
    /// Gets the message about a compressed file.
    /// </summary>
    public static string DiagnosticArchiveText => Get(nameof(DiagnosticArchiveText));

    /// <summary>
    /// Gets the title of the message about a damaged save, with a file name placeholder.
    /// </summary>
    public static string DiagnosticMalformedTitleFormat => Get(nameof(DiagnosticMalformedTitleFormat));

    /// <summary>
    /// Gets the message about a damaged save.
    /// </summary>
    public static string DiagnosticMalformedText => Get(nameof(DiagnosticMalformedText));

    /// <summary>
    /// Gets the title of the message about a file that couldn't be opened, with a file name placeholder.
    /// </summary>
    public static string DiagnosticOpenFailedTitleFormat => Get(nameof(DiagnosticOpenFailedTitleFormat));

    /// <summary>
    /// Gets the message about a file that FullDex may not read.
    /// </summary>
    public static string DiagnosticAccessText => Get(nameof(DiagnosticAccessText));

    /// <summary>
    /// Gets the message about a file that couldn't be read.
    /// </summary>
    public static string DiagnosticReadText => Get(nameof(DiagnosticReadText));

    /// <summary>
    /// Gets the sentence that says the save already open stays open after another file couldn't be opened.
    /// </summary>
    public static string DiagnosticKeepsSave => Get(nameof(DiagnosticKeepsSave));

    /// <summary>
    /// Gets the button that opens the file picker after a file couldn't be opened.
    /// </summary>
    public static string ChooseAnotherFile => Get(nameof(ChooseAnotherFile));

    /// <summary>
    /// Gets the heading of the help screen, and the accessible name of the top bar's button that shows it.
    /// </summary>
    public static string Help => Get(nameof(Help));

    /// <summary>
    /// Gets the accessible name of the help screen's list of topics.
    /// </summary>
    public static string HelpTopics => Get(nameof(HelpTopics));

    /// <summary>
    /// Gets the button that closes the help screen.
    /// </summary>
    public static string CloseHelp => Get(nameof(CloseHelp));

    /// <summary>
    /// Gets the button that opens the full documentation in the browser.
    /// </summary>
    public static string HelpOnGitHub => Get(nameof(HelpOnGitHub));

    /// <summary>
    /// Gets the accessible name of the button that opens the full documentation in the browser.
    /// </summary>
    public static string HelpOnGitHubAccessible => Get(nameof(HelpOnGitHubAccessible));

    /// <summary>
    /// Gets the status shown when the browser can't open the full documentation, with an address placeholder.
    /// </summary>
    public static string HelpOnGitHubFailedFormat => Get(nameof(HelpOnGitHubFailedFormat));

    /// <summary>
    /// Gets the title of the help topic on files that can't be opened.
    /// </summary>
    public static string HelpTopicFiles => Get(nameof(HelpTopicFiles));

    /// <summary>
    /// Gets the title of the help on opening a game instead of a save.
    /// </summary>
    public static string HelpFileGameTitle => Get(nameof(HelpFileGameTitle));

    /// <summary>
    /// Gets the title of the help on opening a save state.
    /// </summary>
    public static string HelpFileStateTitle => Get(nameof(HelpFileStateTitle));

    /// <summary>
    /// Gets the title of the help on opening a compressed file.
    /// </summary>
    public static string HelpFileArchiveTitle => Get(nameof(HelpFileArchiveTitle));

    /// <summary>
    /// Gets the title of the help on opening a damaged save.
    /// </summary>
    public static string HelpFileDamagedTitle => Get(nameof(HelpFileDamagedTitle));

    /// <summary>
    /// Gets the title of the help on opening a file that another program uses.
    /// </summary>
    public static string HelpFileLockedTitle => Get(nameof(HelpFileLockedTitle));

    /// <summary>
    /// Gets the title of the help topic on the Planner's goals.
    /// </summary>
    public static string HelpTopicPlanner => Get(nameof(HelpTopicPlanner));

    /// <summary>
    /// Gets the help on the Planner's Catchable now goal.
    /// </summary>
    public static string HelpGoalCatchableNow => Get(nameof(HelpGoalCatchableNow));

    /// <summary>
    /// Gets the help on the Planner's Missing by place goal.
    /// </summary>
    public static string HelpGoalPlace => Get(nameof(HelpGoalPlace));

    /// <summary>
    /// Gets the help on the Planner's Ready to evolve goal.
    /// </summary>
    public static string HelpGoalReadyToEvolve => Get(nameof(HelpGoalReadyToEvolve));

    /// <summary>
    /// Gets the help on the Planner's Ready to breed goal.
    /// </summary>
    public static string HelpGoalReadyToBreed => Get(nameof(HelpGoalReadyToBreed));

    /// <summary>
    /// Gets the help on the Planner's Obtainable in this save goal.
    /// </summary>
    public static string HelpGoalObtainable => Get(nameof(HelpGoalObtainable));

    /// <summary>
    /// Gets the help on the Planner's From other games or events goal.
    /// </summary>
    public static string HelpGoalElsewhere => Get(nameof(HelpGoalElsewhere));

    /// <summary>
    /// Gets the help on the Planner's In my games and In my other games goals.
    /// </summary>
    public static string HelpGoalInMyGames => Get(nameof(HelpGoalInMyGames));

    /// <summary>
    /// Gets the help on the Planner's rewards.
    /// </summary>
    public static string HelpGoalRewards => Get(nameof(HelpGoalRewards));

    /// <summary>
    /// Gets the title of the help topic on the spoiler settings.
    /// </summary>
    public static string HelpTopicSpoilers => Get(nameof(HelpTopicSpoilers));

    /// <summary>
    /// Gets the title of the help on hidden names.
    /// </summary>
    public static string HelpHiddenNamesTitle => Get(nameof(HelpHiddenNamesTitle));

    /// <summary>
    /// Gets the help on hidden names.
    /// </summary>
    public static string HelpHiddenNames => Get(nameof(HelpHiddenNames));

    /// <summary>
    /// Gets the help on the option that shows unseen species.
    /// </summary>
    public static string HelpShowUnseen => Get(nameof(HelpShowUnseen));

    /// <summary>
    /// Gets the help on the option that shows all species data.
    /// </summary>
    public static string HelpShowAllData => Get(nameof(HelpShowAllData));

    /// <summary>
    /// Gets the title of the help on hidden species in the Planner.
    /// </summary>
    public static string HelpHiddenPlannerTitle => Get(nameof(HelpHiddenPlannerTitle));

    /// <summary>
    /// Gets the help on hidden species in the Planner.
    /// </summary>
    public static string HelpHiddenPlanner => Get(nameof(HelpHiddenPlanner));

    /// <summary>
    /// Gets the title of the help topic on the Pokédex symbols.
    /// </summary>
    public static string HelpTopicSymbols => Get(nameof(HelpTopicSymbols));

    /// <summary>
    /// Gets the help on the symbol of a caught species.
    /// </summary>
    public static string HelpSymbolCaught => Get(nameof(HelpSymbolCaught));

    /// <summary>
    /// Gets the help on the symbol of a species seen but not caught.
    /// </summary>
    public static string HelpSymbolSeen => Get(nameof(HelpSymbolSeen));

    /// <summary>
    /// Gets the help on the symbol of a species not seen.
    /// </summary>
    public static string HelpSymbolNotSeen => Get(nameof(HelpSymbolNotSeen));

    /// <summary>
    /// Gets the help on the "NEW" tag.
    /// </summary>
    public static string HelpSymbolNew => Get(nameof(HelpSymbolNew));

    /// <summary>
    /// Gets the title of the help on the difference between caught and owned.
    /// </summary>
    public static string HelpSymbolOwnedTitle => Get(nameof(HelpSymbolOwnedTitle));

    /// <summary>
    /// Gets the help on the difference between caught and owned.
    /// </summary>
    public static string HelpSymbolOwned => Get(nameof(HelpSymbolOwned));

    /// <summary>
    /// Gets the title of the help on the Collection's star.
    /// </summary>
    public static string HelpSymbolShinyTitle => Get(nameof(HelpSymbolShinyTitle));

    /// <summary>
    /// Gets the help on the Collection's star.
    /// </summary>
    public static string HelpSymbolShiny => Get(nameof(HelpSymbolShiny));

    /// <summary>
    /// Gets the title of the help topic on the Collection screen.
    /// </summary>
    public static string HelpTopicCollection => Get(nameof(HelpTopicCollection));

    /// <summary>
    /// Gets the title of the help on what the Collection counts.
    /// </summary>
    public static string HelpCollectionTitle => Get(nameof(HelpCollectionTitle));

    /// <summary>
    /// Gets the help on what the Collection counts.
    /// </summary>
    public static string HelpCollection => Get(nameof(HelpCollection));

    /// <summary>
    /// Gets the help on the Shiny toggle.
    /// </summary>
    public static string HelpShiny => Get(nameof(HelpShiny));

    /// <summary>
    /// Gets the help on the Need shiny button.
    /// </summary>
    public static string HelpNeedShiny => Get(nameof(HelpNeedShiny));

    /// <summary>
    /// Gets the title of the help on the evolution hints.
    /// </summary>
    public static string HelpShinyEvolveTitle => Get(nameof(HelpShinyEvolveTitle));

    /// <summary>
    /// Gets the help on the evolution hints.
    /// </summary>
    public static string HelpShinyEvolve => Get(nameof(HelpShinyEvolve));

    /// <summary>
    /// Gets the help on species never available as shiny Pokémon.
    /// </summary>
    public static string HelpShinyUnobtainable => Get(nameof(HelpShinyUnobtainable));

    /// <summary>
    /// Gets the help on species that can't be shiny in the save's game.
    /// </summary>
    public static string HelpShinyLocked => Get(nameof(HelpShinyLocked));

    /// <summary>
    /// Gets the help on the Collection of All my games.
    /// </summary>
    public static string HelpCollectionAllMyGames => Get(nameof(HelpCollectionAllMyGames));

    /// <summary>
    /// Gets a localized resource value for the current UI culture.
    /// </summary>
    /// <param name="key">The resource key.</param>
    /// <returns>The localized resource value, or the key when no value exists.</returns>
    public static string Get(string key) =>
        ResourceManager.GetString(key, CultureInfo.CurrentUICulture) ?? key;
}
