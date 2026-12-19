using Avalonia;
using Velopack;

namespace FullDex.Desktop;

/// <summary>
/// Provides the desktop application's startup configuration.
/// </summary>
internal static class Program
{
    [STAThread]
    public static void Main(string[] args)
    {
        // Velopack runs FullDex with its own arguments while it installs, updates, or removes it, so it goes before any UI.
        VelopackApp.Build().Run();
        BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
    }

    /// <summary>
    /// Creates the configured Avalonia application builder.
    /// </summary>
    /// <returns>The configured application builder.</returns>
    public static AppBuilder BuildAvaloniaApp() =>
        AppBuilder.Configure<App>()
            .UsePlatformDetect()
            .LogToTrace();
}
