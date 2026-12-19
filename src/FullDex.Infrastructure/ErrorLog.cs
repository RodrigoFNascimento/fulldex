using System.Globalization;
using System.Runtime.InteropServices;

namespace FullDex.Infrastructure;

/// <summary>
/// Records unexpected errors in a text file on this computer, so the player can add them to a bug report.
/// </summary>
/// <remarks>
/// The log never leaves the computer on its own. The player's home folder is written as "~", because its path usually
/// contains their name.
/// </remarks>
/// <param name="path">The path of the log file.</param>
/// <param name="version">The version of FullDex to record with each error.</param>
/// <param name="homeDirectory">The player's home folder.</param>
public sealed class ErrorLog(string path, string version, string homeDirectory)
{
    /// <summary>
    /// The size in bytes from which the log starts over, so it never grows without limit.
    /// </summary>
    public const long MaximumLength = 256 * 1024;

    private readonly string crashMarkerPath = path + ".crashed";
    private readonly Lock writing = new();

    /// <summary>
    /// Gets the path of the log file.
    /// </summary>
    public string Path => path;

    /// <summary>
    /// Adds an error to the log. A log that can't be written is skipped, because it must not cause another error.
    /// </summary>
    /// <param name="exception">The error.</param>
    /// <param name="closesApp">Whether the error closes FullDex, which <see cref="TakeCrash"/> reports on the next launch.</param>
    public void Write(Exception exception, bool closesApp)
    {
        ArgumentNullException.ThrowIfNull(exception);

        var time = DateTimeOffset.Now.ToString("yyyy-MM-dd HH:mm:ss zzz", CultureInfo.InvariantCulture);
        var kind = closesApp ? "Crash" : "Error";
        var entry = $"{time} {kind} in FullDex {version} on {RuntimeInformation.OSDescription}\n{HideHomeDirectory(exception.ToString())}\n\n";
        lock (writing)
        {
            try
            {
                Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path)!);
                if (File.Exists(path) && new FileInfo(path).Length >= MaximumLength)
                {
                    File.Delete(path);
                }

                File.AppendAllText(path, entry);
                if (closesApp)
                {
                    File.WriteAllText(crashMarkerPath, string.Empty);
                }
            }
            catch (Exception failure) when (failure is IOException or UnauthorizedAccessException)
            {
            }
        }
    }

    /// <summary>
    /// Says whether an error closed FullDex since the last call, and forgets it.
    /// </summary>
    /// <returns><see langword="true"/> when an error closed FullDex.</returns>
    public bool TakeCrash()
    {
        try
        {
            if (!File.Exists(crashMarkerPath))
            {
                return false;
            }

            File.Delete(crashMarkerPath);
            return true;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    private string HideHomeDirectory(string text)
    {
        var home = System.IO.Path.TrimEndingDirectorySeparator(homeDirectory);
        return home.Length <= 1
            ? text
            : text.Replace(home, "~", OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal);
    }
}
