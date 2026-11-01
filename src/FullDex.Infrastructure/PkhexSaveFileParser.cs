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
        return CreateReadResult(kind, save.MaxSpeciesID, save.GetSeen, save.GetCaught);
    }

    private static SaveFileReadResult CreateReadResult(SaveFileKind kind, SAV4 save)
    {
        return CreateReadResult(kind, save.MaxSpeciesID, save.Dex.GetSeen, save.Dex.GetCaught);
    }

    private static SaveFileReadResult CreateReadResult(SaveFileKind kind, SAV5 save)
    {
        return CreateReadResult(kind, save.MaxSpeciesID, save.Zukan.GetSeen, save.Zukan.GetCaught);
    }

    private static SaveFileReadResult CreateReadResult(
        SaveFileKind kind,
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
            PokedexProgressMapper.Map(seenFlags, caughtFlags));
    }
}
