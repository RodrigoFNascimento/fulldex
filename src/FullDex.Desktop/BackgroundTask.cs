using System.Runtime.ExceptionServices;
using Avalonia.Threading;

namespace FullDex.Desktop;

/// <summary>
/// Watches tasks that nothing awaits.
/// </summary>
internal static class BackgroundTask
{
    /// <summary>
    /// Raises a task's unexpected error on the UI thread, where <see cref="App"/> logs it and tells the player. Without
    /// this, the error of a task that nothing awaits is lost.
    /// </summary>
    /// <param name="task">The task to watch.</param>
    public static void Observe(Task task) =>
        task.ContinueWith(
            failed =>
            {
                var error = ExceptionDispatchInfo.Capture(failed.Exception!.InnerException!);
                Dispatcher.UIThread.Post(error.Throw);
            },
            CancellationToken.None,
            TaskContinuationOptions.OnlyOnFaulted | TaskContinuationOptions.ExecuteSynchronously,
            TaskScheduler.Default);
}
