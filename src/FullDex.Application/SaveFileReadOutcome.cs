namespace FullDex.Application;

public sealed record SaveFileReadOutcome(
    SaveFileReadResult? Result,
    string? ErrorMessage)
{
    public bool Succeeded => Result is not null;

    public static SaveFileReadOutcome Success(SaveFileReadResult result)
    {
        ArgumentNullException.ThrowIfNull(result);
        return new SaveFileReadOutcome(result, null);
    }

    public static SaveFileReadOutcome Failure(string errorMessage)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(errorMessage);
        return new SaveFileReadOutcome(null, errorMessage);
    }
}