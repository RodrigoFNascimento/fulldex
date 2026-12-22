# Reference data

This page defines the JSON reference-data document accepted by `JsonReferenceDataImporter` and the boundary for mapping external wiki-style data. It is for contributors who prepare a dataset or provider adapter for review.

## Schema

The importer accepts schema version `1.0`:

```json
{
  "schemaVersion": "1.0",
  "provenance": {
	"sourceUrl": "https://example.test/reference-data",
	"retrievedOn": "2026-01-15",
	"license": "CC BY 4.0",
	"transformation": "Normalized names and retained stable identifiers.",
	"requiredAtRuntime": true
  },
  "entries": [
	{ "speciesId": 1, "name": "Example One" }
  ]
}
```

The document contains these fields:

| Field | Requirements |
| --- | --- |
| `schemaVersion` | Required string. The importer supports `1.0`. |
| `provenance.sourceUrl` | Required absolute URL or publication address. |
| `provenance.retrievedOn` | Required date in `yyyy-MM-dd` format. |
| `provenance.license` | Required license or permission basis for redistribution. |
| `provenance.transformation` | Required description of every transformation applied to the source. |
| `provenance.requiredAtRuntime` | Required Boolean indicating whether the application needs this dataset to run. |
| `entries` | Required, non-empty array of reference entries. |
| `entries[].speciesId` | Required positive 32-bit integer. Values must be unique. |
| `entries[].name` | Required non-empty display name. |

Additional JSON properties are ignored so that compatible metadata can be added without changing the importer. Add a schema version when a change affects interpretation or validation.

## Validation

`JsonReferenceDataImporter` rejects a document when it has any of the following problems:

- Invalid JSON or a root value other than an object
- An unsupported schema version
- Missing or incorrectly typed required properties
- An empty provenance value, invalid source address, or invalid retrieval date
- An empty `entries` array
- A non-object entry, non-positive identifier, duplicate identifier, or empty name

The importer throws the application-level `ReferenceDataValidationException`. It does not return partial data. Cancellation remains observable as `OperationCanceledException`, and stream I/O failures remain I/O failures so callers can distinguish access errors from invalid content.

## External wiki-style mapping boundary

The application exposes `IExternalReferenceDataMapper` for external sources. The contract accepts `ExternalReferenceDataEntry` values containing a source key, a stable application species identifier, and a display name. It returns application-owned `ReferenceDataEntry` values; the Domain layer and save parsers do not depend on the source key, provider API, URL, or transport format.

`ExternalReferenceDataMapper` implements the boundary in Infrastructure. It validates the complete input before returning data and rejects empty source keys or names, non-positive identifiers, duplicate source keys, duplicate species identifiers, and empty collections. A future adapter can retrieve data from a specific wiki or import a provider-specific document, then convert it to the provider-neutral contract without changing the application records.

This milestone does not select a wiki provider or add network retrieval. Do not commit copied wiki content or a real dataset unless the source, version, license, transformation, update process, and redistribution rights meet the [legal and data policy](legal-and-data.md).

## Provenance and review

Before adding a dataset, document the following items in its review description and keep the same information in the JSON file:

1. The source URL or publication.
2. The retrieval or release date.
3. The license or permission basis that allows redistribution.
4. The transformation steps from source to the committed representation.
5. Whether the application requires the data at runtime.

Do not commit ROMs, save files, sprites, extracted game text, proprietary binaries, or reference data without documented provenance and redistribution rights. The repository currently includes no real dataset because a source and permission basis must be established before one can be distributed.

## Testing a dataset

Use synthetic JSON in Infrastructure tests to verify a new schema or validation rule. Keep tests independent of game assets and user save files. Run the `FullDex.Infrastructure.Tests.*` and `FullDex.Tests.Architecture` projects before submitting a dataset or importer change.

## What's next

The next reference-data milestone can add a concrete provider adapter or scheduled import without changing the application mapping boundary.
