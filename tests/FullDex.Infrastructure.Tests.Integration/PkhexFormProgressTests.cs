using FullDex.Domain;
using PKHeX.Core;
using Xunit;

namespace FullDex.Infrastructure.Tests.Integration;

/// <summary>
/// Verifies the forms read from each generation's Pokédex.
/// </summary>
public sealed class PkhexFormProgressTests
{
    /// <summary>
    /// Verifies that a Diamond and Pearl save lists Burmy's three cloaks and the ones seen.
    /// </summary>
    [Fact]
    public void Reads_the_seen_forms_of_a_diamond_and_pearl_save()
    {
        // Arrange
        var save = new SAV4DP();
        save.Dex.SetForms((ushort)Species.Burmy, [2, 0]);

        // Act
        var forms = PkhexFormProgress.Read(save, new HashSet<int> { (int)Species.Burmy });

        // Assert
        Assert.Equal([0, 1, 2], forms[(int)Species.Burmy].Forms);
        Assert.Equal([0, 2], forms[(int)Species.Burmy].SeenForms.Order());
    }

    /// <summary>
    /// Verifies that Diamond and Pearl don't record the forms that Platinum added, such as Rotom's.
    /// </summary>
    [Fact]
    public void Leaves_out_the_forms_diamond_and_pearl_do_not_record()
    {
        // Arrange
        var save = new SAV4DP();

        // Act
        var forms = PkhexFormProgress.Read(save, new HashSet<int>());

        // Assert
        Assert.DoesNotContain((int)Species.Rotom, forms.Keys);
        Assert.Contains((int)Species.Unown, forms.Keys);
        Assert.Equal(28, forms[(int)Species.Unown].Forms.Count);
    }

    /// <summary>
    /// Verifies that HeartGold and SoulSilver count Pichu's male and female entries as its regular form.
    /// </summary>
    [Fact]
    public void Reads_pichu_genders_as_its_regular_form()
    {
        // Arrange
        var save = new SAV4HGSS();
        save.Dex.SetForms((ushort)Species.Pichu, [1, 2]);

        // Act
        var forms = PkhexFormProgress.Read(save, new HashSet<int> { (int)Species.Pichu });

        // Assert
        Assert.Equal([0, 1], forms[(int)Species.Pichu].Forms);
        Assert.Equal([0, 1], forms[(int)Species.Pichu].SeenForms.Order());
    }

    /// <summary>
    /// Verifies that a form counts as seen only when the save also records its species as seen.
    /// </summary>
    [Fact]
    public void Forms_of_an_unseen_species_are_not_seen()
    {
        // Arrange
        var save = new SAV4DP();
        save.Dex.SetForms((ushort)Species.Burmy, [1]);

        // Act
        var forms = PkhexFormProgress.Read(save, new HashSet<int>());

        // Assert
        Assert.Empty(forms[(int)Species.Burmy].SeenForms);
        Assert.Equal(0, forms[(int)Species.Burmy].SeenCount);
    }

    /// <summary>
    /// Verifies that a Black 2 and White 2 save reads each form's regular and shiny seen flags.
    /// </summary>
    [Fact]
    public void Reads_the_form_flags_of_a_black_2_and_white_2_save()
    {
        // Arrange
        var save = new SAV5B2W2();
        var (index, _) = save.Zukan.GetFormIndex((ushort)Species.Kyurem);
        save.Zukan.SetFormFlag(index + 2, 1, true);

        // Act
        var forms = PkhexFormProgress.Read(save, new HashSet<int> { (int)Species.Kyurem });

        // Assert
        Assert.Equal([0, 1, 2], forms[(int)Species.Kyurem].Forms);
        Assert.Equal([2], forms[(int)Species.Kyurem].SeenForms);
    }

    /// <summary>
    /// Verifies that Mega Evolutions and other forms that last only for a battle aren't counted.
    /// </summary>
    [Fact]
    public void Leaves_out_battle_only_forms()
    {
        // Arrange
        var save = new SAV6XY();

        // Act
        var forms = PkhexFormProgress.Read(save, new HashSet<int>());

        // Assert
        Assert.DoesNotContain((int)Species.Venusaur, forms.Keys);
        Assert.DoesNotContain((int)Species.Meowstic, forms.Keys);
        Assert.Equal(20, forms[(int)Species.Vivillon].Forms.Count);
    }

    /// <summary>
    /// Verifies that a Sun and Moon save reads a form's seen flags from its entry after the last species.
    /// </summary>
    [Fact]
    public void Reads_the_form_entries_of_a_sun_and_moon_save()
    {
        // Arrange
        var save = new SAV7SM();
        var entry = save.Zukan.GetEntryIndex((ushort)Species.Oricorio, 2);
        save.Zukan.SetSeen((ushort)(entry + 1), 1, true);

        // Act
        var forms = PkhexFormProgress.Read(save, new HashSet<int> { (int)Species.Oricorio });

        // Assert
        Assert.Equal([0, 1, 2, 3], forms[(int)Species.Oricorio].Forms);
        Assert.Equal([2], forms[(int)Species.Oricorio].SeenForms);
    }

    /// <summary>
    /// Verifies that Minior counts only its core colors, because its Meteor Form lasts only for a battle, and that
    /// Totem Pokémon aren't counted.
    /// </summary>
    [Fact]
    public void Leaves_out_minior_meteor_forms_and_totem_pokemon()
    {
        // Arrange
        var save = new SAV7USUM();

        // Act
        var forms = PkhexFormProgress.Read(save, new HashSet<int>());

        // Assert
        Assert.Equal([7, 8, 9, 10, 11, 12, 13], forms[(int)Species.Minior].Forms);
        Assert.Equal([0, 1], forms[(int)Species.Raticate].Forms);
        Assert.DoesNotContain((int)Species.Mothim, forms.Keys);
    }

    /// <summary>
    /// Verifies that the Generation III games record no forms.
    /// </summary>
    [Fact]
    public void Generation_three_saves_record_no_forms()
    {
        // Arrange
        var save = new SAV3E();

        // Act
        var forms = PkhexFormProgress.Read(save, new HashSet<int> { (int)Species.Unown });

        // Assert
        Assert.Empty(forms);
    }

    /// <summary>
    /// Verifies that a parsed save carries its forms in the Pokédex progress.
    /// </summary>
    [Fact]
    public async Task Parser_returns_the_forms_of_the_save()
    {
        // Arrange
        var parser = new PkhexSaveFileParser();
        var save = new SAV5B2W2 { Version = GameVersion.B2 };
        save.Zukan.SetSeen((ushort)Species.Deerling, 0, true);
        var (index, _) = save.Zukan.GetFormIndex((ushort)Species.Deerling);
        save.Zukan.SetFormFlag(index + 1, 0, true);
        await using var saveFile = new MemoryStream(save.Write().ToArray());

        // Act
        var result = await parser.ParseAsync(saveFile, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal([1], result.Progress.Forms[(int)Species.Deerling].SeenForms);
        Assert.Equal(4, result.Progress.Forms[(int)Species.Deerling].Forms.Count);
    }

    /// <summary>
    /// Verifies that a form's name follows the save's generation and language.
    /// </summary>
    /// <param name="game">The family of the save's game.</param>
    /// <param name="form">The form number.</param>
    /// <param name="language">The two-letter language code.</param>
    /// <param name="expected">The expected name.</param>
    [Theory]
    [InlineData(GameFamily.OmegaRubyAlphaSapphire, 1, "en", "Rock Star")]
    [InlineData(GameFamily.SunMoon, 1, "en", "Original")]
    public void Names_a_form_in_the_save_generation(GameFamily game, int form, string language, string expected)
    {
        // Arrange
        var provider = new PkhexSpeciesGameDataProvider();

        // Act
        var name = provider.GetFormName((int)Species.Pikachu, form, game, language);

        // Assert
        Assert.Equal(expected, name);
    }

    /// <summary>
    /// Verifies that a form name is localized.
    /// </summary>
    [Fact]
    public void Names_a_form_in_the_preferred_language()
    {
        // Arrange
        var provider = new PkhexSpeciesGameDataProvider();

        // Act
        var english = provider.GetFormName((int)Species.Burmy, 1, GameFamily.DiamondPearl, "en");
        var spanish = provider.GetFormName((int)Species.Burmy, 1, GameFamily.DiamondPearl, "es");

        // Assert
        Assert.Equal("Sandy", english);
        Assert.NotNull(spanish);
        Assert.NotEqual(english, spanish);
    }
}
