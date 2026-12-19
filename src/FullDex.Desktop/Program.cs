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
        AppDomain.CurrentDomain.UnhandledException += (_, e) =>
        {
            if (e.ExceptionObject is Exception exception)
            {
                CompositionRoot.ErrorLog.Write(exception, closesApp: e.IsTerminating);
            }
        };
        // Network libraries leave some harmless errors unobserved, so these are only logged.
        TaskScheduler.UnobservedTaskException += (_, e) => CompositionRoot.ErrorLog.Write(e.Exception, closesApp: false);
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
