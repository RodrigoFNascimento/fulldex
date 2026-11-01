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

        if (parsedSave is not SAV5 generationFiveSave)
        {
            throw new NotSupportedException("The identified save format is not supported.");
        }

        if (!generationFiveSave.IsVersionValid() || !generationFiveSave.ChecksumsValid)
        {
            throw new InvalidDataException("The identified save file failed structural validation.");
        }

        var seenFlags = new bool[generationFiveSave.MaxSpeciesID];
        var caughtFlags = new bool[generationFiveSave.MaxSpeciesID];
        for (ushort speciesId = 1; speciesId <= generationFiveSave.MaxSpeciesID; speciesId++)
        {
            var index = speciesId - 1;
            seenFlags[index] = generationFiveSave.Zukan.GetSeen(speciesId);
            caughtFlags[index] = generationFiveSave.Zukan.GetCaught(speciesId);
        }

        return new SaveFileReadResult(
            SaveFileKind.NintendoDs,
            PokedexProgressMapper.Map(seenFlags, caughtFlags));
    }
}
