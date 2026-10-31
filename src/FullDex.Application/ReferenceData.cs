namespace FullDex.Application;

/// <summary>
/// Represents a validated reference-data document.
/// </summary>
/// <param name="SchemaVersion">The version of the JSON schema used by the document.</param>
/// <param name="Provenance">The source and licensing information for the document.</param>
/// <param name="Entries">The reference entries contained in the document.</param>
public sealed record ReferenceDataSet(
    string SchemaVersion,
    ReferenceDataProvenance Provenance,
    IReadOnlyList<ReferenceDataEntry> Entries);

/// <summary>
/// Describes the provenance of a reference-data document.
/// </summary>
/// <param name="SourceUrl">The URL or publication address where the source was obtained.</param>
/// <param name="RetrievedOn">The date the source was retrieved or released.</param>
/// <param name="License">The license or permission basis for redistribution.</param>
/// <param name="Transformation">The transformations applied to the source.</param>
/// <param name="RequiredAtRuntime">Whether the dataset is required for the application to run.</param>
public sealed record ReferenceDataProvenance(
    string SourceUrl,
    DateOnly RetrievedOn,
    string License,
    string Transformation,
    bool RequiredAtRuntime);

/// <summary>
/// Represents one species entry in the reference data.
/// </summary>
/// <param name="SpeciesId">The positive, stable species identifier.</param>
/// <param name="Name">The display name associated with the species identifier.</param>
public sealed record ReferenceDataEntry(int SpeciesId, string Name);

/// <summary>
/// Imports validated reference data from an external representation.
/// </summary>
public interface IReferenceDataImporter
{
    /// <summary>
    /// Imports a reference-data document from a stream.
    /// </summary>
    /// <param name="referenceData">The stream containing the reference-data document.</param>
    /// <param name="cancellationToken">The token used to cancel the import.</param>
    /// <returns>The validated reference-data document.</returns>
    ValueTask<ReferenceDataSet> ImportAsync(
        Stream referenceData,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Indicates that a reference-data document failed validation.
/// </summary>
public sealed class ReferenceDataValidationException : Exception
{
    /// <summary>
    /// Initializes a validation exception with a message.
    /// </summary>
    /// <param name="message">The validation failure message.</param>
    public ReferenceDataValidationException(string message)
        : base(message)
    {
    }

    /// <summary>
    /// Initializes a validation exception with a message and inner exception.
    /// </summary>
    /// <param name="message">The validation failure message.</param>
    /// <param name="innerException">The exception that caused the validation failure.</param>
    public ReferenceDataValidationException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
