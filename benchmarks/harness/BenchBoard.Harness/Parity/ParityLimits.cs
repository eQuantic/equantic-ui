namespace BenchBoard.Harness.Parity;

/// <summary>How long the parity check waits before it says that a step could not be read.</summary>
public sealed record ParityLimits
{
    /// <summary>How long a page has, from its navigation, for its first click to work.</summary>
    public TimeSpan FirstClick { get; init; } = TimeSpan.FromSeconds(60);

    /// <summary>
    /// How long a call of the page may go without an answer. It is shorter than the 30 seconds after which eQuantic.UI's
    /// client gives a Server Action up, which ends the call and leaves a page that only looks different.
    /// </summary>
    public TimeSpan Answer { get; init; } = TimeSpan.FromSeconds(20);
}
