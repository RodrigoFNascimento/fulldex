using System.Globalization;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using FullDex.Application;
using FullDex.Desktop.Resources;
using FullDex.Domain;

namespace FullDex.Desktop;

/// <summary>
/// Describes one form in the Forms tab or the Collection panel: its name, sprite, whether the save records it as seen,
/// and, in the Collection panel, how many Pokémon of it the player owns.
/// </summary>
/// <remarks>
/// A form is seen or not seen, never caught, because the saves record caught only for the whole species. A form that
/// isn't seen shows as <c>?????</c> with no sprite until "Show unseen Pokémon" is on, unless the player owns one.
/// </remarks>
internal sealed class SpeciesFormViewModel : ObservableObject, ISpeciesProgressMarker
{
    private readonly string name;
    private readonly int? shinyCount;
    private Bitmap? sprite;

    /// <summary>
    /// Initializes a new instance of the <see cref="SpeciesFormViewModel"/> class.
    /// </summary>
    /// <param name="form">The form number.</param>
    /// <param name="name">The form's localized name.</param>
    /// <param name="isSeen">A value indicating whether the save records the form as seen.</param>
    /// <param name="isRevealed">A value indicating whether "Show unseen Pokémon" reveals the form when it isn't seen.</param>
    /// <param name="spriteUrl">The URL of the form's PokéSprite sprite, or <see langword="null"/> when it has none.</param>
    /// <param name="ownedCount">
    /// The number of Pokémon of the form the player owns, or <see langword="null"/> where owned isn't shown, as in the
    /// Forms tab.
    /// </param>
    /// <param name="shinyCount">
    /// The number of those Pokémon that are shiny, while the Collection screen counts only shiny Pokémon; otherwise
    /// <see langword="null"/>. A form the player owns shows its name even when none of them is shiny.
    /// </param>
    public SpeciesFormViewModel(
        int form,
        string name,
        bool isSeen,
        bool isRevealed,
        string? spriteUrl,
        int? ownedCount = null,
        int? shinyCount = null)
    {
        this.shinyCount = shinyCount;
        Form = form;
        this.name = name;
        IsSeen = isSeen;
        OwnedCount = shinyCount ?? ownedCount;
        ShowsIdentity = isSeen || isRevealed || ownedCount > 0;
        SpriteUrl = spriteUrl;
    }

    /// <summary>
    /// Gets the form number.
    /// </summary>
    public int Form { get; }

    /// <summary>
    /// Gets a value indicating whether the save records the form as seen.
    /// </summary>
    public bool IsSeen { get; }

    /// <summary>
    /// Gets the number of Pokémon of the form the player owns, or of shiny ones while only those count, or
    /// <see langword="null"/> where owned isn't shown.
    /// </summary>
    public int? OwnedCount { get; }

    /// <summary>
    /// Gets a value indicating whether the tile says how many of the form the player owns.
    /// </summary>
    public bool ShowsOwned => OwnedCount is not null;

    /// <summary>
    /// Gets a value indicating whether the tile is dimmed, because the player owns none of the form.
    /// </summary>
    public bool IsNotOwned => OwnedCount == 0;

    /// <summary>
    /// Gets how many of the form the player owns, for example "You have 2", or "2 shiny" while only shiny Pokémon count,
    /// or an empty string where owned isn't shown.
    /// </summary>
    public string OwnedText => OwnedCount switch
    {
        null => string.Empty,
        0 when shinyCount is not null => UiText.CollectionFormNoShiny,
        { } count when shinyCount is not null => string.Format(CultureInfo.CurrentCulture, UiText.CollectionFormShinyFormat, count),
        0 => UiText.CollectionYouHaveNone,
        { } count => string.Format(CultureInfo.CurrentCulture, UiText.CollectionYouHaveFormat, count)
    };

    /// <summary>
    /// Gets a value indicating whether the form's name and sprite are shown.
    /// </summary>
    public bool ShowsIdentity { get; }

    /// <summary>
    /// Gets a value indicating whether the form isn't seen but "Show unseen Pokémon" reveals it, which fades its sprite.
    /// </summary>
    public bool IsRevealedUnseen => !IsSeen && ShowsIdentity;

    /// <summary>
    /// Gets the name shown in the tab, which stays hidden until the form is seen or revealed.
    /// </summary>
    public string DisplayName => ShowsIdentity ? name : UiText.UnknownSpeciesName;

    /// <summary>
    /// Gets the name and state that assistive technologies announce for the form.
    /// </summary>
    public string AccessibleName
    {
        get
        {
            var seen = string.Format(
                CultureInfo.CurrentCulture,
                UiText.EvolutionStageAccessibleNameFormat,
                ShowsIdentity ? name : UiText.UnknownSpeciesAccessibleName,
                IsSeen ? UiText.Seen : UiText.NotSeen);
            return ShowsOwned
                ? string.Format(CultureInfo.CurrentCulture, UiText.EvolutionStageAccessibleNameFormat, seen, OwnedText)
                : seen;
        }
    }

    /// <summary>
    /// Gets the URL of the form's PokéSprite sprite, or <see langword="null"/> when it has none.
    /// </summary>
    public string? SpriteUrl { get; }

    /// <summary>
    /// Gets the downloaded sprite.
    /// </summary>
    public Bitmap? Sprite
    {
        get => sprite;
        private set => SetProperty(ref sprite, value);
    }

    /// <inheritdoc />
    public bool IsCaught => false;

    /// <inheritdoc />
    public bool IsSeenOnly => IsSeen;

    /// <inheritdoc />
    public bool IsNotSeen => !IsSeen;

    /// <summary>
    /// Sets the downloaded sprite.
    /// </summary>
    /// <param name="image">The downloaded image, or <see langword="null"/> when unavailable.</param>
    public void SetSprite(Bitmap? image) => Sprite = image;
}

/// <summary>
/// Exposes the forms of the selected species in the Forms tab or the Collection panel, and loads their sprites, which it
/// keeps for the session.
/// </summary>
internal sealed class FormsTabViewModel : ObservableObject
{
    private readonly PokespriteImageLoader spriteLoader;
    private readonly Dictionary<string, Bitmap> loadedSprites;
    private CancellationTokenSource? spriteCancellation;
    private IReadOnlyList<SpeciesFormViewModel> forms = [];

    /// <summary>
    /// Initializes a new instance of the <see cref="FormsTabViewModel"/> class.
    /// </summary>
    /// <param name="spriteLoader">The loader of the forms' sprites.</param>
    /// <param name="loadedSprites">
    /// The sprites already loaded, by URL, which another list of forms may share, or <see langword="null"/> to keep its own.
    /// </param>
    public FormsTabViewModel(PokespriteImageLoader spriteLoader, Dictionary<string, Bitmap>? loadedSprites = null)
    {
        this.spriteLoader = spriteLoader;
        this.loadedSprites = loadedSprites ?? [];
    }

    /// <summary>
    /// Gets the forms of the selected species, in the games' form order.
    /// </summary>
    public IReadOnlyList<SpeciesFormViewModel> Forms
    {
        get => forms;
        private set
        {
            if (SetProperty(ref forms, value))
            {
                OnPropertyChanged(nameof(HasForms));
            }
        }
    }

    /// <summary>
    /// Gets a value indicating whether a species with recorded forms is shown.
    /// </summary>
    public bool HasForms => Forms.Count > 0;

    /// <summary>
    /// Gets the task that completes when the sprites of the forms shown have loaded.
    /// </summary>
    internal Task SpritesChange { get; private set; } = Task.CompletedTask;

    /// <summary>
    /// Shows the forms of a species and loads their sprites, or clears the tab.
    /// </summary>
    /// <param name="speciesId">The stable national species identifier.</param>
    /// <param name="speciesName">The species' name, which names the form sprites and a form the provider has no name for.</param>
    /// <param name="speciesForms">The forms the save records for the species, or <see langword="null"/> to clear the tab.</param>
    /// <param name="game">The family of the save's game, whose generation names the forms.</param>
    /// <param name="provider">The provider of the form names.</param>
    /// <param name="showUnseen">A value indicating whether "Show unseen Pokémon" is on, which reveals the forms that aren't seen.</param>
    /// <param name="owned">
    /// The Pokémon of the species the player owns, whose forms the Collection panel counts, or <see langword="null"/>
    /// where owned isn't shown, as in the Forms tab.
    /// </param>
    /// <param name="shinyOnly">A value indicating whether only the shiny ones among them count, which also shows the shiny sprites.</param>
    public void Show(
        int speciesId,
        string speciesName,
        SpeciesForms? speciesForms,
        GameFamily game,
        ISpeciesGameDataProvider provider,
        bool showUnseen,
        IReadOnlyCollection<StoredPokemon>? owned = null,
        bool shinyOnly = false)
    {
        ArgumentNullException.ThrowIfNull(speciesName);
        ArgumentNullException.ThrowIfNull(provider);

        spriteCancellation?.Cancel();
        spriteCancellation?.Dispose();
        spriteCancellation = null;
        if (speciesForms is null)
        {
            Forms = [];
            SpritesChange = Task.CompletedTask;
            return;
        }

        var language = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
        string? GetSpriteUrl(int form)
        {
            var url = PokespriteAssetCatalog.GetFormSpriteUrl(speciesName, form, provider.GetFormName(speciesId, form, game, "en"));
            return shinyOnly ? PokespriteAssetCatalog.GetShinySpriteUrl(url) : url;
        }

        Forms = [.. speciesForms.Forms.Select(form => new SpeciesFormViewModel(
            form,
            provider.GetFormName(speciesId, form, game, language) ?? speciesName,
            speciesForms.SeenForms.Contains(form),
            showUnseen,
            GetSpriteUrl(form),
            owned?.Count(pokemon => pokemon.Form == form),
            shinyOnly ? owned?.Count(pokemon => pokemon.Form == form && pokemon.IsShiny) : null))];
        spriteCancellation = new CancellationTokenSource();
        foreach (var form in Forms)
        {
            if (form.SpriteUrl is { } url && loadedSprites.TryGetValue(url, out var loaded))
            {
                form.SetSprite(loaded);
            }
        }

        SpritesChange = LoadSpritesAsync(
            Forms.Where(form => form.ShowsIdentity && form.Sprite is null && form.SpriteUrl is not null).ToArray(),
            spriteCancellation.Token);
    }

    /// <summary>
    /// Clears the tab.
    /// </summary>
    public void Clear()
    {
        spriteCancellation?.Cancel();
        spriteCancellation?.Dispose();
        spriteCancellation = null;
        Forms = [];
        SpritesChange = Task.CompletedTask;
    }

    private async Task LoadSpritesAsync(IReadOnlyList<SpeciesFormViewModel> shownForms, CancellationToken cancellationToken)
    {
        using var limiter = new SemaphoreSlim(8);
        try
        {
            await Task.WhenAll(shownForms.Select(form => LoadSpriteAsync(form, limiter, cancellationToken)));
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
        }
    }

    private async Task LoadSpriteAsync(SpeciesFormViewModel form, SemaphoreSlim limiter, CancellationToken cancellationToken)
    {
        await limiter.WaitAsync(cancellationToken);
        try
        {
            var image = await spriteLoader.LoadAsync(form.SpriteUrl, cancellationToken);
            if (image is not null && !cancellationToken.IsCancellationRequested)
            {
                Dispatcher.UIThread.Post(() =>
                {
                    loadedSprites[form.SpriteUrl!] = image;
                    form.SetSprite(image);
                });
            }
        }
        finally
        {
            limiter.Release();
        }
    }
}
