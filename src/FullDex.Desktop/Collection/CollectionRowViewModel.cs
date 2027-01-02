using System.Globalization;
using Avalonia.Media.Imaging;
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
    private readonly int? notShinyCount;
    private readonly string placesText;
    private Bitmap? shinySprite;

    /// <summary>
    /// Initializes a new instance of the <see cref="CollectionRowViewModel"/> class.
    /// </summary>
    /// <param name="species">The species' row on the Pokédex screen, which supplies its sprite, marker, number, and name.</param>
    /// <param name="places">Where each Pokémon of the species is, in the game's order.</param>
    /// <param name="placeNames">The short name of each place that holds the species, once each, in the game's order.</param>
    /// <param name="formsOwned">The number of the species' recorded forms the player owns.</param>
    /// <param name="formsRecorded">The number of forms the save's game records for the species, or 0 when it records none.</param>
    /// <param name="isCombined">Whether the row combines the player's games, All my games, rather than one save.</param>
    /// <param name="notShinyCount">
    /// While the screen counts only shiny Pokémon, the number of the species the player owns that aren't shiny, which the
    /// other counts leave out; otherwise <see langword="null"/>.
    /// </param>
    /// <param name="shinyCount">The number of shiny Pokémon among the ones the row counts.</param>
    /// <param name="shinyHint">
    /// What to know about getting a shiny one, while only shiny Pokémon count and the player has none, or
    /// <see langword="null"/>.
    /// </param>
    public CollectionRowViewModel(
        SpeciesStateViewModel species,
        IReadOnlyList<CollectionPlace> places,
        IReadOnlyList<string> placeNames,
        int formsOwned,
        int formsRecorded,
        bool isCombined = false,
        int? notShinyCount = null,
        int shinyCount = 0,
        ShinyHint? shinyHint = null)
    {
        ArgumentNullException.ThrowIfNull(species);
        ArgumentNullException.ThrowIfNull(places);
        ArgumentNullException.ThrowIfNull(placeNames);

        Species = species;
        Places = places;
        FormsOwned = formsOwned;
        FormsRecorded = formsRecorded;
        IsCombined = isCombined;
        this.notShinyCount = notShinyCount;
        ShinyCount = shinyCount;
        Hint = shinyHint;
        placesText = placeNames.Count > ShownPlaces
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
    /// Gets the number of Pokémon of the species the player owns, or of shiny ones while only those count.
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
    /// Gets a value indicating whether the row counts only shiny Pokémon.
    /// </summary>
    public bool CountsShinyOnly => notShinyCount is not null;

    /// <summary>
    /// Gets the have column: the number owned, or an empty string when the player owns none.
    /// </summary>
    public string CountText => IsOwned ? OwnedCount.ToString(CultureInfo.CurrentCulture) : string.Empty;

    /// <summary>
    /// Gets the where column, for example "Party · Box 3 · Day Care", with "+2 more" when more than three places hold
    /// the species, or what to know about getting a shiny one, for example "Evolve a spare Charmander".
    /// </summary>
    public string PlacesText => ShownHint?.ShortText ?? placesText;

    /// <summary>
    /// Gets the number of shiny Pokémon among the ones the row counts.
    /// </summary>
    public int ShinyCount { get; }

    /// <summary>
    /// Gets a value indicating whether the row shows the shiny mark: the player has a shiny one, and the list counts every
    /// Pokémon, so nothing else says so.
    /// </summary>
    public bool ShowsShinyMark => ShinyCount > 0 && !CountsShinyOnly;

    /// <summary>
    /// Gets what to know about getting a shiny one, even while the species' name is hidden, or <see langword="null"/>.
    /// </summary>
    public ShinyHint? Hint { get; }

    /// <summary>
    /// Gets the panel's note about getting a shiny one, or an empty string when there's none.
    /// </summary>
    public string ShinyNote => ShownHint?.Note ?? string.Empty;

    /// <summary>
    /// Gets a value indicating whether the panel shows <see cref="ShinyNote"/>.
    /// </summary>
    public bool HasShinyNote => ShownHint is not null;

    /// <summary>
    /// Gets a value indicating whether the row says that a spare shiny Pokémon can evolve into the species.
    /// </summary>
    public bool IsReadyToEvolve => ShownHint?.Kind == ShinyHintKind.EvolveSpare;

    /// <summary>
    /// Gets the downloaded shiny sprite, which replaces the regular one while only shiny Pokémon count, or
    /// <see langword="null"/> until it's downloaded.
    /// </summary>
    public Bitmap? ShinySprite
    {
        get => shinySprite;
        private set
        {
            if (SetProperty(ref shinySprite, value))
            {
                OnPropertyChanged(nameof(HasShinySprite));
            }
        }
    }

    /// <summary>
    /// Gets a value indicating whether the shiny sprite is shown instead of the regular one.
    /// </summary>
    public bool HasShinySprite => ShinySprite is not null;

    // A hint names a stage of the family, so it stays hidden with the species' own name.
    private ShinyHint? ShownHint => Species.ShowsIdentity ? Hint : null;

    /// <summary>
    /// Sets the downloaded shiny sprite.
    /// </summary>
    /// <param name="image">The downloaded image.</param>
    public void SetShinySprite(Bitmap image) => ShinySprite = image;

    /// <summary>
    /// Gets the forms column, for example "2/3 forms", or an empty string when the player owns none of the species or
    /// the game records no forms for it.
    /// </summary>
    public string FormsText => IsOwned && FormsRecorded > 0 ? FormatForms() : string.Empty;

    /// <summary>
    /// Gets the line below the name in the panel, for example "You have 3 · 2/3 forms" or "You have none", or "You have 1
    /// shiny" while only shiny Pokémon count.
    /// </summary>
    public string HaveText
    {
        get
        {
            var have = IsOwned
                ? string.Format(
                    CultureInfo.CurrentCulture,
                    CountsShinyOnly ? UiText.CollectionYouHaveShinyFormat : UiText.CollectionYouHaveFormat,
                    OwnedCount)
                : CountsShinyOnly ? UiText.CollectionYouHaveNoShiny : UiText.CollectionYouHaveNone;
            return FormsRecorded > 0 && Species.ShowsIdentity ? $"{have} · {FormatForms()}" : have;
        }
    }

    /// <summary>
    /// Gets the note the panel shows in place of the Where it is list when the player owns none of the species.
    /// </summary>
    public string NotOwnedNote => Species switch
    {
        _ when notShinyCount == 1 => string.Format(CultureInfo.CurrentCulture, UiText.CollectionOneNotShinyFormat, Species.DisplayName),
        _ when notShinyCount > 1 => string.Format(CultureInfo.CurrentCulture, UiText.CollectionNoneShinyFormat, notShinyCount, Species.DisplayName),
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
    public string AccessibleName => this switch
    {
        { ShownHint: { } hint } => string.Format(
            CultureInfo.CurrentCulture,
            UiText.CollectionRowNoShinyHintAccessibleFormat,
            Species.AccessibleIdentity,
            hint.ShortText),
        { ShowsShinyMark: true } => string.Format(
            CultureInfo.CurrentCulture,
            UiText.CollectionRowOwnedWithShinyAccessibleFormat,
            Species.AccessibleIdentity,
            OwnedCount,
            ShinyCount,
            PlacesText),
        { IsOwned: true } => string.Format(
            CultureInfo.CurrentCulture,
            CountsShinyOnly ? UiText.CollectionRowShinyAccessibleFormat : UiText.CollectionRowOwnedAccessibleFormat,
            Species.AccessibleIdentity,
            OwnedCount,
            PlacesText),
        _ => string.Format(
            CultureInfo.CurrentCulture,
            CountsShinyOnly ? UiText.CollectionRowNoShinyAccessibleFormat : UiText.CollectionRowNotOwnedAccessibleFormat,
            Species.AccessibleIdentity)
    };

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
        OnPropertyChanged(nameof(PlacesText));
        OnPropertyChanged(nameof(ShinyNote));
        OnPropertyChanged(nameof(HasShinyNote));
        OnPropertyChanged(nameof(IsReadyToEvolve));
    }

    private string FormatForms() =>
        string.Format(CultureInfo.CurrentCulture, UiText.CollectionFormsFormat, FormsOwned, FormsRecorded);
}
