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
/// Provides display names for stable species identifiers.
/// </summary>
public interface ISpeciesNameProvider
{
    /// <summary>
    /// Gets the display name for a species identifier.
    /// </summary>
    /// <param name="speciesId">The stable species identifier.</param>
    /// <returns>The display name, or <see langword="null"/> when no name is available.</returns>
    string? GetName(int speciesId);
}

/// <summary>
/// Represents a reference entry supplied by an external wiki-style source.
/// </summary>
/// <param name="SourceKey">The stable key assigned by the external source.</param>
/// <param name="SpeciesId">The positive, stable application species identifier.</param>
/// <param name="Name">The display name supplied by the external source.</param>
public sealed record ExternalReferenceDataEntry(string SourceKey, int SpeciesId, string Name);

/// <summary>
/// Maps provider-neutral external reference entries to application reference entries.
/// </summary>
public interface IExternalReferenceDataMapper
{
    /// <summary>
    /// Maps external reference entries to application-facing entries.
    /// </summary>
    /// <param name="entries">The entries supplied by an external source.</param>
    /// <returns>Validated application reference entries.</returns>
    IReadOnlyList<ReferenceDataEntry> Map(IEnumerable<ExternalReferenceDataEntry> entries);
}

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
