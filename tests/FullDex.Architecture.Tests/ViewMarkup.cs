using System.Xml.Linq;

namespace FullDex.Architecture.Tests;

/// <summary>
/// Reads the markup of the window and its screens, which the project copies to the test output.
/// </summary>
internal static class ViewMarkup
{
    private static string Folder => Path.Combine(AppContext.BaseDirectory, "TestAssets", "Views");

    /// <summary>
    /// Gets the names of the desktop project's markup files, without the theme's.
    /// </summary>
    /// <returns>The file names.</returns>
    internal static IEnumerable<string> GetFileNames() =>
        Directory.EnumerateFiles(Folder, "*.axaml").Select(path => Path.GetFileName(path)).Order(StringComparer.Ordinal);

    /// <summary>
    /// Gets the path of a markup file.
    /// </summary>
    /// <param name="fileName">The file's name.</param>
    /// <returns>The path in the test output.</returns>
    internal static string GetPath(string fileName) => Path.Combine(Folder, fileName);

    /// <summary>
    /// Loads one markup file.
    /// </summary>
    /// <param name="fileName">The file's name.</param>
    /// <returns>The file's markup.</returns>
    internal static XDocument Load(string fileName) => XDocument.Load(GetPath(fileName));

    /// <summary>
    /// Loads every markup file under one root element, so a check covers the window and all its screens.
    /// </summary>
    /// <returns>The combined markup.</returns>
    internal static XDocument LoadAll() => new(new XElement("Views", GetFileNames().Select(name => Load(name).Root)));
}
