using System.Collections.Concurrent;
using Avalonia;
using Avalonia.Media;
using FullDex.UiCheck;

namespace FullDex.Desktop.Tests.Integration;

/// <summary>
/// Runs tests that show FullDex's window, one at a time, on the only thread that Avalonia lets use it.
/// </summary>
internal static class WindowThread
{
    private static readonly BlockingCollection<Action> Work = [];

    private static readonly Lazy<Thread> Running = new(() =>
    {
        var thread = new Thread(Run) { IsBackground = true, Name = "Avalonia window tests" };
        thread.Start();
        return thread;
    });

    /// <summary>
    /// Shows the window as the options of FullDex.UiCheck describe, and uses it.
    /// </summary>
    /// <typeparam name="T">The type of the result.</typeparam>
    /// <param name="options">The options, such as <c>--state planner</c>, separated by spaces.</param>
    /// <param name="use">Uses the window and returns what the test verifies. It must not return a control.</param>
    /// <returns>The result.</returns>
    public static Task<T> ShowAsync<T>(string options, Func<CheckSession, T> use)
    {
        _ = Running.Value;
        var result = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        Work.Add(() =>
        {
            var folder = Directory.CreateTempSubdirectory("FullDexWindow").FullName;
            try
            {
                using var session = new CheckSession(CheckOptions.Parse([.. options.Split(' '), "--out", folder]));
                result.SetResult(use(session));
            }
            catch (Exception exception)
            {
                result.SetException(exception);
            }
            finally
            {
                Directory.Delete(folder, recursive: true);
            }
        });
        return result.Task;
    }

    private static void Run()
    {
        NetworkBlock.Start();
        // The same font on every operating system gives every text the same size.
        UiCheck.Program.CreateAppBuilder()
            .WithInterFont()
            .With(new FontManagerOptions { DefaultFamilyName = "fonts:Inter#Inter" })
            .SetupWithoutStarting();
        foreach (var action in Work.GetConsumingEnumerable())
        {
            action();
        }
    }
}
