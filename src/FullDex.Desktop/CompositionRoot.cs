using FullDex.Application;
using FullDex.Infrastructure;

namespace FullDex.Desktop;

internal static class CompositionRoot
{
    public static ISaveFileParser CreateSaveFileParser() =>
        new PkhexSaveFileParser();
}
