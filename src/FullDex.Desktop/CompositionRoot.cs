using FullDex.Application;
using FullDex.Infrastructure;

namespace FullDex.Desktop;

internal static class CompositionRoot
{
    public static ISaveFileParser CreateSaveFileParser() =>
        new PkhexSaveFileParser();

    public static SaveFileReader CreateSaveFileReader() =>
        new(CreateSaveFileParser());

    public static MainWindow CreateMainWindow() =>
        new(CreateSaveFileReader());
}
