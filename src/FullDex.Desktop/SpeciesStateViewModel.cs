using System.Globalization;
using Avalonia.Media.Imaging;
using CommunityToolkit.Mvvm.ComponentModel;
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
        ProgressState = progressState;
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
    public SpeciesProgressState ProgressState { get; }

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
    /// Gets the name announced by assistive technologies for the species.
    /// </summary>
    public string AccessibleName => string.Format(
        CultureInfo.CurrentCulture,
        UiText.SpeciesAccessibleNameFormat,
        NumberText,
        ShowsIdentity ? Name : UiText.UnknownSpeciesAccessibleName,
        State);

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
    /// Sets the species number shown in the Pokédex.
    /// </summary>
    /// <param name="number">The national or regional number to show.</param>
    public void SetDisplayNumber(int number)
    {
        if (SetProperty(ref displayNumber, number, nameof(DisplayNumber)))
        {
            OnPropertyChanged(nameof(NumberText));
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
        }
    }
}
