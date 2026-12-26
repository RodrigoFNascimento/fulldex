namespace FullDex.Desktop;

/// <summary>
/// A file the player picked or dropped on the window.
/// </summary>
/// <param name="Name">The file name to show.</param>
/// <param name="Path">The file's local path, or <see langword="null"/> when the platform gave none.</param>
/// <param name="OpenRead">Opens the file for reading.</param>
internal sealed record ChosenFile(string Name, string? Path, Func<Task<Stream>> OpenRead);
