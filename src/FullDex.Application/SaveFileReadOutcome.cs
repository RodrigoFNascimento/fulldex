namespace FullDex.Application;

/// <summary>
/// Represents either a successfully parsed save file or the kind of failure, which the interface words for the user.
/// </summary>
/// <param name="Result">The parsed save-file result, or <see langword="null"/> when reading failed.</param>
/// <param name="DiagnosticKind">The classification of the read failure, or <see langword="null"/> when reading succeeded.</param>
public sealed record SaveFileReadOutcome(
    SaveFileReadResult? Result,
    SaveFileDiagnosticKind? DiagnosticKind)
{
    /// <summary>
    /// Gets a value indicating whether the save file was read successfully.
    /// </summary>
    public bool Succeeded => Result is not null;

    /// <summary>
    /// Creates a successful read outcome.
    /// </summary>
    /// <param name="result">The parsed save-file result.</param>
    /// <returns>A successful outcome containing <paramref name="result"/>.</returns>
    public static SaveFileReadOutcome Success(SaveFileReadResult result)
    {
        ArgumentNullException.ThrowIfNull(result);
        return new SaveFileReadOutcome(result, null);
    }

    /// <summary>
    /// Creates a failed read outcome.
    /// </summary>
    /// <param name="diagnosticKind">The classification of the read failure.</param>
    /// <returns>A failed outcome of kind <paramref name="diagnosticKind"/>.</returns>
    public static SaveFileReadOutcome Failure(SaveFileDiagnosticKind diagnosticKind) => new(null, diagnosticKind);
}