using System.Globalization;
using Avalonia.Media.Imaging;
using CommunityToolkit.Mvvm.ComponentModel;
using FullDex.Application;
using FullDex.Desktop.Resources;
using FullDex.Domain;

namespace FullDex.Desktop;

/// <summary>
/// Represents the display state of one species in the Pokédex.
/// </summary>
internal sealed class SpeciesStateViewModel : ObservableObject, ISpeciesProgressMarker
{
    private Bitmap? sprite;
    private bool isRevealed;
    private int displayNumber;
    private SpeciesProgressState progressState;
    private bool isNewlyCaught;
    private bool showAllSpeciesData;
    private string planNote = string.Empty;
    private SpeciesForms? forms;

    /// <summary>
    /// Initializes a new instance of the <see cref="SpeciesStateViewModel"/> class.
    /// </summary>
    /// <param name="speciesId">The stable species identifier.</param>
    /// <param name="name">The display name for the species.</param>
    /// <param name="progressState">The progress state for the species.</param>
    /// <param name="form">The regional form the save's game uses for the species, whose sprite is shown, or <see langword="null"/> for the regular form.</param>
    public SpeciesStateViewModel(int speciesId, string name, SpeciesProgressState progressState, RegionalForm? form = null)
    {
        SpeciesId = speciesId;
        displayNumber = speciesId;
        Name = name;
        this.progressState = progressState;
        SpriteUrl = PokespriteAssetCatalog.GetRegularSpriteUrl(name, form);
    }

    /// <summary>
    /// Gets the stable species identifier.
    /// </summary>
    public int SpeciesId { get; }

    /// <summary>
    /// Gets the species number in the Pokédex being shown: the national number, or the regional number in a regional view.
    /// </summary>
    public int DisplayNumber => displayNumber;

    /// <summary>
    /// Gets the zero-padded species number shown in the Pokédex.
    /// </summary>
    public string NumberText => DisplayNumber.ToString("D3", CultureInfo.InvariantCulture);

    /// <summary>
    /// Gets the number as the detail card shows it, for example "No. 025".
    /// </summary>
    public string DetailNumberText => string.Format(CultureInfo.CurrentCulture, UiText.DetailNumberFormat, NumberText);

    /// <summary>
    /// Gets the display name for the species.
    /// </summary>
    public string Name { get; }

    /// <summary>
    /// Gets the name shown in the Pokédex, which stays hidden until the species is seen or revealed.
    /// </summary>
    public string DisplayName => ShowsIdentity ? Name : UiText.UnknownSpeciesName;

    /// <summary>
    /// Gets a value indicating whether the species name and sprite are shown.
    /// </summary>
    public bool ShowsIdentity => !IsNotSeen || isRevealed;

    /// <summary>
    /// Gets a value indicating whether the identity of a species that has not been seen is revealed.
    /// </summary>
    public bool IsRevealedUnseen => IsNotSeen && isRevealed;

    /// <summary>
    /// Gets the progress state for the species.
    /// </summary>
    public SpeciesProgressState ProgressState => progressState;

    /// <summary>
    /// Gets a value indicating whether the species was caught after the save was opened, which the list highlights.
    /// </summary>
    public bool IsNewlyCaught => isNewlyCaught;

    /// <summary>
    /// Gets the types of the species in the save's game, or <see langword="null"/> when they aren't known.
    /// </summary>
    /// <remarks>
    /// The list uses them to filter and sort by type. The row shows them only as <see cref="TypeBadges"/>, when
    /// <see cref="ShowsData"/> is <see langword="true"/>, so they don't reveal anything.
    /// </remarks>
    public SpeciesTypes? Types { get; private set; }

    /// <summary>
    /// Gets a value indicating whether the detail panel shows the species' Pokédex entry and reference data: when it's caught,
    /// or when its name is shown while "Show all species data" is on.
    /// </summary>
    public bool ShowsData => IsCaught || (showAllSpeciesData && ShowsIdentity);

    /// <summary>
    /// Gets the type badges shown at the end of the row, which are empty unless <see cref="ShowsData"/> is <see langword="true"/>.
    /// </summary>
    public IReadOnlyList<PokemonTypeBadge> TypeBadges =>
        ShowsData && Types is { } types ? [.. types.All.Select(type => new PokemonTypeBadge(type))] : [];

    /// <summary>
    /// Gets the line shown below the name while a completion goal is selected, for example
    /// "You have Kadabra · Trade", or an empty string.
    /// </summary>
    public string PlanNote
    {
        get => planNote;
        private set
        {
            if (SetProperty(ref planNote, value))
            {
                OnPropertyChanged(nameof(HasPlanNote));
                OnPropertyChanged(nameof(AccessibleName));
            }
        }
    }

    /// <summary>
    /// Gets a value indicating whether the row shows a line below the name.
    /// </summary>
    public bool HasPlanNote => PlanNote.Length > 0;

    /// <summary>
    /// Gets the forms the save records for the species, or <see langword="null"/> when the game doesn't record its forms.
    /// </summary>
    public SpeciesForms? Forms => forms;

    /// <summary>
    /// Gets the count of forms seen that heads the Forms tab, for example "14/28 forms seen", or an empty string when
    /// the species has no recorded forms or its name is hidden.
    /// </summary>
    public string FormCountText => forms is { } recorded && ShowsIdentity
        ? string.Format(CultureInfo.CurrentCulture, UiText.FormCountFormat, recorded.SeenCount, recorded.Forms.Count)
        : string.Empty;

    /// <summary>
    /// Gets a value indicating whether the species has a count of forms seen.
    /// </summary>
    public bool HasFormCount => FormCountText.Length > 0;

    /// <summary>
    /// Gets the localized progress state for the species.
    /// </summary>
    public string State => ProgressState switch
    {
        SpeciesProgressState.Caught => UiText.Caught,
        SpeciesProgressState.Seen => UiText.Seen,
        _ => UiText.NotSeen
    };

    /// <summary>
    /// Gets a value indicating whether the species has been caught.
    /// </summary>
    public bool IsCaught => ProgressState == SpeciesProgressState.Caught;

    /// <summary>
    /// Gets a value indicating whether the species has been seen but not caught.
    /// </summary>
    public bool IsSeenOnly => ProgressState == SpeciesProgressState.Seen;

    /// <summary>
    /// Gets a value indicating whether the species has not been seen.
    /// </summary>
    public bool IsNotSeen => ProgressState == SpeciesProgressState.NotSeen;

    /// <summary>
    /// Gets the name announced by assistive technologies for the species: <see cref="AccessibleIdentity"/>, then the types
    /// and the line below the name, when they're shown.
    /// </summary>
    public string AccessibleName
    {
        get
        {
            var name = string.Join(UiText.ListSeparator, TypeBadges.Select(type => type.Label).Prepend(AccessibleIdentity));
            return HasPlanNote ? $"{name}.{SpokenText.SentenceSeparator}{PlanNote}" : name;
        }
    }

    /// <summary>
    /// Gets the number, the name, the state, and the count of forms as assistive technologies announce them.
    /// </summary>
    public string AccessibleIdentity
    {
        get
        {
            var name = string.Format(
                CultureInfo.CurrentCulture,
                UiText.SpeciesAccessibleNameFormat,
                NumberText,
                ShowsIdentity ? Name : UiText.UnknownSpeciesAccessibleName,
                IsNewlyCaught ? UiText.NewlyCaught : State);
            return HasFormCount ? $"{name}, {FormCountText}" : name;
        }
    }

    /// <summary>
    /// Returns the accessible name, which assistive technologies announce for the species' row or tile.
    /// </summary>
    /// <returns>The localized name.</returns>
    public override string ToString() => AccessibleName;

    /// <summary>
    /// Gets the URL of the regular PokéSprite asset, or <see langword="null"/> when the name has no asset.
    /// </summary>
    public string? SpriteUrl { get; }

    /// <summary>
    /// Gets the downloaded regular PokéSprite image.
    /// </summary>
    public Bitmap? Sprite
    {
        get => sprite;
        private set => SetProperty(ref sprite, value);
    }

    /// <summary>
    /// Sets the downloaded regular PokéSprite image.
    /// </summary>
    /// <param name="sprite">The downloaded image, or <see langword="null"/> when unavailable.</param>
    public void SetSprite(Bitmap? sprite)
    {
        Sprite = sprite;
    }

    /// <summary>
    /// Sets the types of the species in the save's game.
    /// </summary>
    /// <param name="types">The types, or <see langword="null"/> when they aren't known.</param>
    public void SetTypes(SpeciesTypes? types)
    {
        Types = types;
        OnPropertyChanged(nameof(TypeBadges));
        OnPropertyChanged(nameof(AccessibleName));
    }

    /// <summary>
    /// Sets the "Show all species data" option, which decides whether the row shows the types of a species that isn't caught.
    /// </summary>
    /// <param name="showAll"><see langword="true"/> when the option is on.</param>
    public void SetShowAllSpeciesData(bool showAll)
    {
        if (SetProperty(ref showAllSpeciesData, showAll, nameof(ShowsData)))
        {
            OnPropertyChanged(nameof(TypeBadges));
            OnPropertyChanged(nameof(AccessibleName));
        }
    }

    /// <summary>
    /// Sets the forms the save records for the species.
    /// </summary>
    /// <param name="recorded">The forms, or <see langword="null"/> when the game doesn't record the species' forms.</param>
    public void SetForms(SpeciesForms? recorded)
    {
        forms = recorded;
        OnFormsChanged();
    }

    /// <summary>
    /// Sets the line shown below the name.
    /// </summary>
    /// <param name="note">The line, or an empty string to show none.</param>
    public void SetPlanNote(string note) => PlanNote = note ?? string.Empty;

    /// <summary>
    /// Sets the species number shown in the Pokédex.
    /// </summary>
    /// <param name="number">The national or regional number to show.</param>
    public void SetDisplayNumber(int number)
    {
        if (SetProperty(ref displayNumber, number, nameof(DisplayNumber)))
        {
            OnPropertyChanged(nameof(NumberText));
            OnPropertyChanged(nameof(DetailNumberText));
            OnPropertyChanged(nameof(AccessibleName));
        }
    }

    /// <summary>
    /// Shows or hides the identity of the species when it has not been seen.
    /// </summary>
    /// <param name="revealed"><see langword="true"/> to show the name and sprite of an unseen species.</param>
    public void SetRevealed(bool revealed)
    {
        if (SetProperty(ref isRevealed, revealed, nameof(ShowsIdentity)))
        {
            OnPropertyChanged(nameof(IsRevealedUnseen));
            OnPropertyChanged(nameof(DisplayName));
            OnPropertyChanged(nameof(AccessibleName));
            OnPropertyChanged(nameof(ShowsData));
            OnPropertyChanged(nameof(TypeBadges));
            OnFormsChanged();
        }
    }

    /// <summary>
    /// Updates the progress state after the save is read again, and marks the species as newly caught when it wasn't caught before.
    /// </summary>
    /// <param name="state">The progress state in the save as it was read again.</param>
    /// <param name="marksNewlyCaught">Whether a species that became caught is marked as newly caught.</param>
    /// <returns><see langword="true"/> when the species became caught.</returns>
    public bool UpdateProgressState(SpeciesProgressState state, bool marksNewlyCaught = true)
    {
        var becameCaught = state == SpeciesProgressState.Caught && progressState != SpeciesProgressState.Caught;
        if (SetProperty(ref progressState, state, nameof(ProgressState)))
        {
            if (state != SpeciesProgressState.Caught)
            {
                isNewlyCaught = false;
            }

            OnPropertyChanged(nameof(State));
            OnPropertyChanged(nameof(IsCaught));
            OnPropertyChanged(nameof(IsSeenOnly));
            OnPropertyChanged(nameof(IsNotSeen));
            OnPropertyChanged(nameof(ShowsIdentity));
            OnPropertyChanged(nameof(IsRevealedUnseen));
            OnPropertyChanged(nameof(DisplayName));
            OnPropertyChanged(nameof(ShowsData));
            OnPropertyChanged(nameof(TypeBadges));
            OnFormsChanged();
        }

        if (becameCaught && marksNewlyCaught)
        {
            isNewlyCaught = true;
        }

        OnPropertyChanged(nameof(IsNewlyCaught));
        OnPropertyChanged(nameof(AccessibleName));
        return becameCaught;
    }

    private void OnFormsChanged()
    {
        OnPropertyChanged(nameof(Forms));
        OnPropertyChanged(nameof(FormCountText));
        OnPropertyChanged(nameof(HasFormCount));
        OnPropertyChanged(nameof(AccessibleName));
    }
}
