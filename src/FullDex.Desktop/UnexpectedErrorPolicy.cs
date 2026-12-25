namespace FullDex.Desktop;

/// <summary>
/// Decides whether FullDex keeps running after an unexpected error.
/// </summary>
/// <remarks>
/// FullDex never writes to a save, so carrying on after one error is safe. Errors that keep coming, such as one raised each
/// time the window is drawn, would leave it unusable, so those close it.
/// </remarks>
internal sealed class UnexpectedErrorPolicy
{
    /// <summary>
    /// The number of errors within <see cref="Period"/> from which FullDex closes.
    /// </summary>
    public const int MaximumErrors = 5;

    /// <summary>
    /// The period in which errors are counted together.
    /// </summary>
    public static readonly TimeSpan Period = TimeSpan.FromSeconds(10);

    private readonly Queue<DateTimeOffset> recent = new();

    /// <summary>
    /// Counts an error and says whether FullDex can keep running.
    /// </summary>
    /// <param name="now">The time of the error.</param>
    /// <returns><see langword="true"/> when FullDex can keep running.</returns>
    public bool CanContinue(DateTimeOffset now)
    {
        while (recent.TryPeek(out var oldest) && now - oldest > Period)
        {
            recent.Dequeue();
        }

        recent.Enqueue(now);
        return recent.Count < MaximumErrors;
    }
}
