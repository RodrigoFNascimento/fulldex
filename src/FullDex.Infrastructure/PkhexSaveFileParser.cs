using FullDex.Application;
using FullDex.Domain;
using PKHeX.Core;

namespace FullDex.Infrastructure;

public sealed class PkhexSaveFileParser : ISaveFileParser
{
    private const int GameBoyAdvanceSaveLength = 0x20000;
    private const int NintendoDsSaveLength = 0x80000;

    public async ValueTask<SaveFileReadResult> ParseAsync(
        Stream saveFile,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(saveFile);

        using var buffer = new MemoryStream();
        await saveFile.CopyToAsync(buffer, cancellationToken);
        if (buffer.Length is not GameBoyAdvanceSaveLength and not NintendoDsSaveLength)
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

        throw new NotSupportedException("The identified save format is not supported.");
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

    private static SaveFileReadResult CreateReadResult(SaveFileKind kind, SAV3 save)
    {
        return CreateReadResult(kind, GetRegionalPokedex(save), GetGame(save), save.MaxSpeciesID, save.GetSeen, save.GetCaught);
    }

    private static SaveFileReadResult CreateReadResult(SaveFileKind kind, SAV4 save)
    {
        return CreateReadResult(kind, GetRegionalPokedex(save), GetGame(save), save.MaxSpeciesID, save.Dex.GetSeen, save.Dex.GetCaught);
    }

    private static SaveFileReadResult CreateReadResult(SaveFileKind kind, SAV5 save)
    {
        return CreateReadResult(kind, GetRegionalPokedex(save), GetGame(save), save.MaxSpeciesID, save.Zukan.GetSeen, save.Zukan.GetCaught);
    }

    /// <summary>
    /// Gets the regional Pokédex used by the game that created a save.
    /// </summary>
    /// <param name="save">The parsed save file.</param>
    /// <returns>The regional Pokédex, or <see langword="null"/> when the game has none that FullDex supports.</returns>
    internal static RegionalPokedex? GetRegionalPokedex(SaveFile save) => save switch
    {
        SAV3FRLG => RegionalPokedex.Kanto,
        SAV3RS or SAV3E => RegionalPokedex.Hoenn,
        SAV4DP => RegionalPokedex.OriginalSinnoh,
        SAV4Pt => RegionalPokedex.ExtendedSinnoh,
        SAV4HGSS => RegionalPokedex.UpdatedJohto,
        SAV5BW => RegionalPokedex.OriginalUnova,
        SAV5B2W2 => RegionalPokedex.UpdatedUnova,
        _ => null
    };

    /// <summary>
    /// Gets the single game that created a save, for the saves that tell it apart from the other games of its regional
    /// Pokédex.
    /// </summary>
    /// <param name="save">The parsed save file.</param>
    /// <returns>
    /// The game, or <see langword="null"/> when the save doesn't record it. Emerald has a save layout of its own, and
    /// Generation V saves record their game in the trainer data. Saves of the other paired games record neither.
    /// </returns>
    internal static SaveGame? GetGame(SaveFile save) => save switch
    {
        SAV3E => SaveGame.Emerald,
        SAV5 => save.Version switch
        {
            GameVersion.B => SaveGame.Black,
            GameVersion.W => SaveGame.White,
            GameVersion.B2 => SaveGame.Black2,
            GameVersion.W2 => SaveGame.White2,
            _ => null
        },
        _ => null
    };

    private static SaveFileReadResult CreateReadResult(
        SaveFileKind kind,
        RegionalPokedex? regionalPokedex,
        SaveGame? game,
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

        return new SaveFileReadResult(
            kind,
            PokedexProgressMapper.Map(seenFlags, caughtFlags),
            regionalPokedex,
            game);
    }
}
