using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Threading;
using FullDex.Desktop.Resources;

namespace FullDex.Desktop;

/// <summary>
/// Configures the Avalonia application and its desktop lifetime.
/// </summary>
public partial class App : global::Avalonia.Application
{
    private readonly UnexpectedErrorPolicy errorPolicy = new();

    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            var window = CompositionRoot.CreateMainWindow();
            desktop.MainWindow = window;
            if (CompositionRoot.ErrorLog.TakeCrash())
            {
                window.ShowUnexpectedError(UiText.ClosedUnexpectedly);
            }

            Dispatcher.UIThread.UnhandledException += (_, e) =>
            {
                // An error that isn't handled here closes FullDex, and Program logs it.
                if (window.IsVisible && errorPolicy.CanContinue(DateTimeOffset.UtcNow))
                {
                    e.Handled = true;
                    CompositionRoot.ErrorLog.Write(e.Exception, closesApp: false);
                    window.ShowUnexpectedError(UiText.UnexpectedError);
                }
            };
        }

        base.OnFrameworkInitializationCompleted();
    }
}
