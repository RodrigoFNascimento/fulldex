using FullDex.Application;
using FullDex.Domain;
using PKHeX.Core;

namespace FullDex.Infrastructure;

public sealed class PkhexSaveFileParser : ISaveFileParser
{
    private const int GameBoySaveLength = 0x8000;
    private const int JapaneseGameBoyColorSaveLength = 0x10000;
    private const int GameBoyAdvanceSaveLength = 0x20000;
    private const int NintendoDsSaveLength = 0x80000;
    private const int XYSaveLength = 0x65600;
    private const int OmegaRubyAlphaSapphireSaveLength = 0x76000;
    private const int SunMoonSaveLength = 0x6BE00;
    private const int UltraSunUltraMoonSaveLength = 0x6CC00;

    // mGBA adds its real-time clock state after the save data of games with a clock, such as Ruby, Sapphire, and Emerald.
    private const int MgbaClockFooterLength = 0x10;

    // DeSmuME ends its .dsv files with a footer, which PKHeX.Core removes only when it ends with DeSmuME's signature.
    private const int DeSmuMEFooterLength = 0x7A;

    // The largest supported size, a Nintendo DS save with DeSmuME's footer.
    private const int LargestSaveLength = NintendoDsSaveLength + DeSmuMEFooterLength;

    // Emulators can add a footer of 0x10, 0x2C, or 0x30 bytes after Game Boy save data, which PKHeX.Core reads past.
    private static readonly int[] GameBoyFooterLengths = [0, 0x10, 0x2C, 0x30];

    public async ValueTask<SaveFileReadResult> ParseAsync(
        Stream saveFile,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(saveFile);

        // A game chosen by mistake can be larger than memory holds, so don't read a file that can't be a save.
        if (saveFile.CanSeek && saveFile.Length > LargestSaveLength)
        {
            throw new NotSupportedException("The save file size is not supported.");
        }

        using var buffer = new MemoryStream();
        await saveFile.CopyToAsync(buffer, cancellationToken);
        if (!IsGameBoySaveLength(buffer.Length)
            && buffer.Length is not GameBoyAdvanceSaveLength
            and not (GameBoyAdvanceSaveLength + MgbaClockFooterLength)
            and not NintendoDsSaveLength
            and not (NintendoDsSaveLength + DeSmuMEFooterLength)
            and not XYSaveLength
            and not OmegaRubyAlphaSapphireSaveLength
            and not SunMoonSaveLength
            and not UltraSunUltraMoonSaveLength)
        {
            throw new NotSupportedException("The save file size is not supported.");
        }

        SaveFile? parsedSave;
        try
        {
            parsedSave = SaveUtil.GetSaveFile(buffer.ToArray(), string.Empty);
        }
        catch (ArgumentException exception)
        {
            throw new NotSupportedException("PKHeX.Core could not identify the save format.", exception);
        }

        // Pokémon Stadium saves have a type of their own, so only Red, Blue, and Yellow saves are SAV1.
        if (parsedSave is SAV1 generationOneSave)
        {
            ValidateSave(generationOneSave);
            return CreateReadResult(SaveFileKind.GameBoy, generationOneSave);
        }

        if (parsedSave is SAV2 generationTwoSave)
        {
            ValidateSave(generationTwoSave);
            return CreateReadResult(SaveFileKind.GameBoyColor, generationTwoSave);
        }

        if (parsedSave is SAV3 generationThreeSave
            && generationThreeSave is SAV3RS or SAV3E or SAV3FRLG)
        {
            ValidateSave(generationThreeSave);
            return CreateReadResult(SaveFileKind.GameBoyAdvance, generationThreeSave);
        }

        if (parsedSave is SAV4 generationFourSave)
        {
            ValidateSave(generationFourSave);
            return CreateReadResult(SaveFileKind.NintendoDs, generationFourSave);
        }

        if (parsedSave is SAV5 generationFiveSave)
        {
            ValidateSave(generationFiveSave);
            return CreateReadResult(SaveFileKind.NintendoDs, generationFiveSave);
        }

        if (parsedSave is SAV6XY xySave && buffer.Length == XYSaveLength)
        {
            ValidateSave(xySave);
            return CreateReadResult(SaveFileKind.Nintendo3ds, xySave);
        }

        // The Special Demo has a save format and size of its own, so it never gets here.
        if (parsedSave is SAV6AO omegaRubyAlphaSapphireSave && buffer.Length == OmegaRubyAlphaSapphireSaveLength)
        {
            ValidateSave(omegaRubyAlphaSapphireSave);
            return CreateReadResult(SaveFileKind.Nintendo3ds, omegaRubyAlphaSapphireSave);
        }

        if (parsedSave is SAV7SM sunMoonSave && buffer.Length == SunMoonSaveLength)
        {
            ValidateSave(sunMoonSave);
            return CreateReadResult(SaveFileKind.Nintendo3ds, sunMoonSave);
        }

        if (parsedSave is SAV7USUM ultraSunUltraMoonSave && buffer.Length == UltraSunUltraMoonSaveLength)
        {
            ValidateSave(ultraSunUltraMoonSave);
            return CreateReadResult(SaveFileKind.Nintendo3ds, ultraSunUltraMoonSave);
        }

        throw new NotSupportedException("The identified save format is not supported.");
    }

    // Japanese and Korean Gold, Silver, and Crystal saves are twice as long as the other Game Boy saves.
    private static bool IsGameBoySaveLength(long length) =>
        GameBoyFooterLengths.Any(footer => length == GameBoySaveLength + footer || length == JapaneseGameBoyColorSaveLength + footer);

    private static void ValidateSave(SAV1 save)
    {
        if (!save.IsVersionValid() || !save.ChecksumsValid)
        {
            throw new InvalidDataException("The identified save file failed structural validation.");
        }
    }

    private static void ValidateSave(SAV2 save)
    {
        if (!save.IsVersionValid() || !save.ChecksumsValid)
        {
            throw new InvalidDataException("The identified save file failed structural validation.");
        }
    }

    private static void ValidateSave(SAV3 save)
    {
        if (!save.IsVersionValid() || !save.ChecksumsValid)
        {
            throw new InvalidDataException("The identified save file failed structural validation.");
        }
    }

    private static void ValidateSave(SAV4 save)
    {
        if (!save.IsVersionValid() || !save.ChecksumsValid)
        {
            throw new InvalidDataException("The identified save file failed structural validation.");
        }
    }

    private static void ValidateSave(SAV5 save)
    {
        if (!save.IsVersionValid() || !save.ChecksumsValid)
        {
            throw new InvalidDataException("The identified save file failed structural validation.");
        }
    }

    private static void ValidateSave(SAV6 save)
    {
        if (!save.IsVersionValid() || !save.ChecksumsValid)
        {
            throw new InvalidDataException("The identified save file failed structural validation.");
        }
    }

    private static void ValidateSave(SAV7 save)
    {
        if (!save.IsVersionValid() || !save.ChecksumsValid)
        {
            throw new InvalidDataException("The identified save file failed structural validation.");
        }
    }

    private static SaveFileReadResult CreateReadResult(SaveFileKind kind, SAV1 save)
    {
        return CreateReadResult(kind, save, save.MaxSpeciesID, save.GetSeen, save.GetCaught);
    }

    private static SaveFileReadResult CreateReadResult(SaveFileKind kind, SAV2 save)
    {
        return CreateReadResult(kind, save, save.MaxSpeciesID, save.GetSeen, save.GetCaught);
    }

    private static SaveFileReadResult CreateReadResult(SaveFileKind kind, SAV3 save)
    {
        return CreateReadResult(kind, save, save.MaxSpeciesID, save.GetSeen, save.GetCaught);
    }

    private static SaveFileReadResult CreateReadResult(SaveFileKind kind, SAV4 save)
    {
        return CreateReadResult(kind, save, save.MaxSpeciesID, save.Dex.GetSeen, save.Dex.GetCaught);
    }

    private static SaveFileReadResult CreateReadResult(SaveFileKind kind, SAV5 save)
    {
        return CreateReadResult(kind, save, save.MaxSpeciesID, save.Zukan.GetSeen, save.Zukan.GetCaught);
    }

    private static SaveFileReadResult CreateReadResult(SaveFileKind kind, SAV6 save)
    {
        return CreateReadResult(kind, save, save.MaxSpeciesID, save.GetSeen, save.GetCaught);
    }

    private static SaveFileReadResult CreateReadResult(SaveFileKind kind, SAV7 save)
    {
        return CreateReadResult(kind, save, save.MaxSpeciesID, save.GetSeen, save.GetCaught);
    }

    /// <summary>
    /// Gets the family of the game that created a save.
    /// </summary>
    /// <param name="save">The parsed save file.</param>
    /// <returns>The game family, or <see langword="null"/> when FullDex doesn't support the game.</returns>
    internal static GameFamily? GetFamily(SaveFile save) => save switch
    {
        SAV1 { Version: GameVersion.YW } => GameFamily.Yellow,
        SAV1 => GameFamily.RedBlue,
        SAV2 { Version: GameVersion.C } => GameFamily.Crystal,
        SAV2 => GameFamily.GoldSilver,
        SAV3FRLG => GameFamily.FireRedLeafGreen,
        SAV3RS or SAV3E => GameFamily.RubySapphireEmerald,
        SAV4DP => GameFamily.DiamondPearl,
        SAV4Pt => GameFamily.Platinum,
        SAV4HGSS => GameFamily.HeartGoldSoulSilver,
        SAV5BW => GameFamily.BlackWhite,
        SAV5B2W2 => GameFamily.Black2White2,
        SAV6XY => GameFamily.XY,
        SAV6AO => GameFamily.OmegaRubyAlphaSapphire,
        SAV7SM => GameFamily.SunMoon,
        SAV7USUM => GameFamily.UltraSunUltraMoon,
        _ => null
    };

    /// <summary>
    /// Gets the single game that created a save, for the saves that tell it apart from the other games of its family.
    /// </summary>
    /// <param name="save">The parsed save file.</param>
    /// <returns>
    /// The game, or <see langword="null"/> when the save doesn't record it. Emerald has a save layout of its own, and
    /// HeartGold, SoulSilver, Generation V, and later saves record their game in the trainer data. Saves of the other
    /// paired games record neither.
    /// </returns>
    internal static SaveGame? GetGame(SaveFile save) => save switch
    {
        SAV3E => SaveGame.Emerald,
        SAV4HGSS => save.Version switch
        {
            GameVersion.HG => SaveGame.HeartGold,
            GameVersion.SS => SaveGame.SoulSilver,
            _ => null
        },
        SAV5 => save.Version switch
        {
            GameVersion.B => SaveGame.Black,
            GameVersion.W => SaveGame.White,
            GameVersion.B2 => SaveGame.Black2,
            GameVersion.W2 => SaveGame.White2,
            _ => null
        },
        SAV6XY => save.Version switch
        {
            GameVersion.X => SaveGame.X,
            GameVersion.Y => SaveGame.Y,
            _ => null
        },
        SAV6AO => save.Version switch
        {
            GameVersion.OR => SaveGame.OmegaRuby,
            GameVersion.AS => SaveGame.AlphaSapphire,
            _ => null
        },
        SAV7SM => save.Version switch
        {
            GameVersion.SN => SaveGame.Sun,
            GameVersion.MN => SaveGame.Moon,
            _ => null
        },
        SAV7USUM => save.Version switch
        {
            GameVersion.US => SaveGame.UltraSun,
            GameVersion.UM => SaveGame.UltraMoon,
            _ => null
        },
        _ => null
    };

    private static SaveFileReadResult CreateReadResult(
        SaveFileKind kind,
        SaveFile save,
        ushort maxSpeciesId,
        Func<ushort, bool> getSeen,
        Func<ushort, bool> getCaught)
    {
        var seenFlags = new bool[maxSpeciesId];
        var caughtFlags = new bool[maxSpeciesId];
        for (ushort speciesId = 1; speciesId <= maxSpeciesId; speciesId++)
        {
            var index = speciesId - 1;
            seenFlags[index] = getSeen(speciesId);
            caughtFlags[index] = getCaught(speciesId);
        }

        var family = GetFamily(save);
        var progress = PokedexProgressMapper.Map(seenFlags, caughtFlags);
        return new SaveFileReadResult(
            kind,
            progress with
            {
                Forms = PkhexFormProgress.Read(save, progress.SeenSpecies),
                StoredPokemon = PkhexStoredPokemon.Read(save),
                BoxNames = PkhexStoredPokemon.ReadBoxNames(save),
                Items = PkhexStoredPokemon.ReadItems(save)
            },
            family,
            GetGame(save),
            GetIdentity(kind, family, save));
    }

    /// <summary>
    /// Gets the trainer that identifies a save between launches.
    /// </summary>
    /// <param name="kind">The platform of the save.</param>
    /// <param name="family">The family of the save's game.</param>
    /// <param name="save">The parsed save file.</param>
    /// <returns>The identity, or <see langword="null"/> for a blank save with no trainer name or ID.</returns>
    internal static SaveIdentity? GetIdentity(SaveFileKind kind, GameFamily? family, SaveFile save)
    {
        var name = save.OT.Trim();
        return name.Length == 0 && save.ID32 == 0 ? null : new SaveIdentity(kind, family, name, save.ID32);
    }
}
