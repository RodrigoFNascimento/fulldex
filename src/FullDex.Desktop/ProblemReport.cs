namespace FullDex.Desktop;

/// <summary>
/// Creates the address of the bug report form on GitHub.
/// </summary>
internal static class ProblemReport
{
    /// <summary>
    /// Creates the address of the bug report form with the version and operating system filled in. It carries nothing
    /// else, so no file name, path, or save data reaches GitHub unless the player types it.
    /// </summary>
    /// <param name="version">The version of FullDex.</param>
    /// <param name="operatingSystem">The description of the operating system.</param>
    /// <returns>The address of the form.</returns>
    public static Uri CreateAddress(string version, string operatingSystem) =>
        // The parameter names are the field identifiers in .github/ISSUE_TEMPLATE/bug_report.yml.
        new($"https://{MainWindow.SourceCodeDisplayAddress}/issues/new?template=bug_report.yml"
            + $"&version={Uri.EscapeDataString(version)}&os={Uri.EscapeDataString(operatingSystem)}");
}
