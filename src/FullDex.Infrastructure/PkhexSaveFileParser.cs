using FullDex.Application;
using FullDex.Domain;
using PKHeX.Core;

namespace FullDex.Infrastructure;

public sealed class PkhexSaveFileParser : ISaveFileParser
{
    private const int NintendoDsSaveLength = 0x80000;

    public async ValueTask<SaveFileReadResult> ParseAsync(
        Stream saveFile,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(saveFile);

        using var buffer = new MemoryStream();
        await saveFile.CopyToAsync(buffer, cancellationToken);
        if (buffer.Length != NintendoDsSaveLength)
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

        if (parsedSave is SAV4 generationFourSave)
        {
            ValidateSave(generationFourSave);
            return CreateReadResult(generationFourSave);
        }

        if (parsedSave is SAV5 generationFiveSave)
        {
            ValidateSave(generationFiveSave);
            return CreateReadResult(generationFiveSave);
        }

        throw new NotSupportedException("The identified save format is not supported.");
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

    private static SaveFileReadResult CreateReadResult(SAV4 save)
    {
        return CreateReadResult(save.MaxSpeciesID, save.Dex.GetSeen, save.Dex.GetCaught);
    }

    private static SaveFileReadResult CreateReadResult(SAV5 save)
    {
        return CreateReadResult(save.MaxSpeciesID, save.Zukan.GetSeen, save.Zukan.GetCaught);
    }

    private static SaveFileReadResult CreateReadResult(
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
            SaveFileKind.NintendoDs,
            PokedexProgressMapper.Map(seenFlags, caughtFlags));
    }
}
