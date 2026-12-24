using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using FullDex.Desktop.Resources;

namespace FullDex.Desktop;

/// <summary>
/// Exposes one species of the Collection screen: how many of it the player owns, where they are, and the forms owned.
/// </summary>
internal sealed class CollectionRowViewModel : ObservableObject
{
    // The where column names at most this many places, then says how many more there are.
    private const int ShownPlaces = 3;

    /// <summary>
    /// Initializes a new instance of the <see cref="CollectionRowViewModel"/> class.
    /// </summary>
    /// <param name="species">The species' row on the Pokédex screen, which supplies its sprite, marker, number, and name.</param>
    /// <param name="places">Where each Pokémon of the species is, in the game's order.</param>
    /// <param name="placeNames">The short name of each place that holds the species, once each, in the game's order.</param>
    /// <param name="formsOwned">The number of the species' recorded forms the player owns.</param>
    /// <param name="formsRecorded">The number of forms the save's game records for the species, or 0 when it records none.</param>
    /// <param name="isCombined">Whether the row combines the player's games, All my games, rather than one save.</param>
    public CollectionRowViewModel(
        SpeciesStateViewModel species,
        IReadOnlyList<CollectionPlace> places,
        IReadOnlyList<string> placeNames,
        int formsOwned,
        int formsRecorded,
        bool isCombined = false)
    {
        ArgumentNullException.ThrowIfNull(species);
        ArgumentNullException.ThrowIfNull(places);
        ArgumentNullException.ThrowIfNull(placeNames);

        Species = species;
        Places = places;
        FormsOwned = formsOwned;
        FormsRecorded = formsRecorded;
        IsCombined = isCombined;
        PlacesText = placeNames.Count > ShownPlaces
            ? string.Join(" · ", placeNames.Take(ShownPlaces))
                + " "
                + string.Format(CultureInfo.CurrentCulture, UiText.CollectionMoreFormat, placeNames.Count - ShownPlaces)
            : string.Join(" · ", placeNames);
    }

    /// <summary>
    /// Gets the species' row on the Pokédex screen.
    /// </summary>
    public SpeciesStateViewModel Species { get; }

    /// <summary>
    /// Gets the species identifier.
    /// </summary>
    public int SpeciesId => Species.SpeciesId;

    /// <summary>
    /// Gets where each Pokémon of the species is, in the game's order.
    /// </summary>
    public IReadOnlyList<CollectionPlace> Places { get; }

    /// <summary>
    /// Gets the number of Pokémon of the species the player owns.
    /// </summary>
    public int OwnedCount => Places.Count;

    /// <summary>
    /// Gets a value indicating whether the player owns at least one Pokémon of the species.
    /// </summary>
    public bool IsOwned => OwnedCount > 0;

    /// <summary>
    /// Gets a value indicating whether the row is dimmed, because the player owns none of the species.
    /// </summary>
    public bool IsNotOwned => !IsOwned;

    /// <summary>
    /// Gets the number of the species' recorded forms the player owns.
    /// </summary>
    public int FormsOwned { get; }

    /// <summary>
    /// Gets the number of forms the save's game records for the species, or 0 when it records none.
    /// </summary>
    public int FormsRecorded { get; }

    /// <summary>
    /// Gets a value indicating whether the row combines the player's games, All my games, rather than one save.
    /// </summary>
    public bool IsCombined { get; }

    /// <summary>
    /// Gets the have column: the number owned, or an empty string when the player owns none.
    /// </summary>
    public string CountText => IsOwned ? OwnedCount.ToString(CultureInfo.CurrentCulture) : string.Empty;

    /// <summary>
    /// Gets the where column, for example "Party · Box 3 · Day Care", with "+2 more" when more than three places hold
    /// the species.
    /// </summary>
    public string PlacesText { get; }

    /// <summary>
    /// Gets the forms column, for example "2/3 forms", or an empty string when the player owns none of the species or
    /// the game records no forms for it.
    /// </summary>
    public string FormsText => IsOwned && FormsRecorded > 0 ? FormatForms() : string.Empty;

    /// <summary>
    /// Gets the line below the name in the panel, for example "You have 3 · 2/3 forms" or "You have none".
    /// </summary>
    public string HaveText
    {
        get
        {
            var have = IsOwned
                ? string.Format(CultureInfo.CurrentCulture, UiText.CollectionYouHaveFormat, OwnedCount)
                : UiText.CollectionYouHaveNone;
            return FormsRecorded > 0 && Species.ShowsIdentity ? $"{have} · {FormatForms()}" : have;
        }
    }

    /// <summary>
    /// Gets the note the panel shows in place of the Where it is list when the player owns none of the species.
    /// </summary>
    public string NotOwnedNote => Species switch
    {
        { IsCaught: true } => string.Format(
            CultureInfo.CurrentCulture,
            IsCombined ? UiText.CollectionCaughtNotHeldInMyGamesFormat : UiText.CollectionCaughtNotHeldFormat,
            Species.DisplayName),
        { IsNotSeen: true } => UiText.CollectionNotSeen,
        _ => string.Format(CultureInfo.CurrentCulture, UiText.CollectionNotCaughtFormat, Species.DisplayName)
    };

    /// <summary>
    /// Gets the row as a screen reader announces it: the name, then how many the player has and where.
    /// </summary>
    public string AccessibleName => IsOwned
        ? string.Format(CultureInfo.CurrentCulture, UiText.CollectionRowOwnedAccessibleFormat, Species.AccessibleIdentity, OwnedCount, PlacesText)
        : string.Format(CultureInfo.CurrentCulture, UiText.CollectionRowNotOwnedAccessibleFormat, Species.AccessibleIdentity);

    /// <summary>
    /// Returns the accessible name, which assistive technologies announce for the row.
    /// </summary>
    /// <returns>The localized name.</returns>
    public override string ToString() => AccessibleName;

    /// <summary>
    /// Announces again the text that includes the species' name, after an option hid or revealed it.
    /// </summary>
    public void RefreshName()
    {
        OnPropertyChanged(nameof(HaveText));
        OnPropertyChanged(nameof(NotOwnedNote));
        OnPropertyChanged(nameof(AccessibleName));
    }

    private string FormatForms() =>
        string.Format(CultureInfo.CurrentCulture, UiText.CollectionFormsFormat, FormsOwned, FormsRecorded);
}
