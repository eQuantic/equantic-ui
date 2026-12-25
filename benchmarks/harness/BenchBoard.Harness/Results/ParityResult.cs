namespace BenchBoard.Harness.Results;

/// <summary>The outcome of the parity check: the steps each framework showed, and every step where they differ.</summary>
public sealed record ParityResult(
    IReadOnlyDictionary<string, IReadOnlyList<ParityStepResult>> Frameworks,
    IReadOnlyList<string> Differences)
{
    /// <summary>
    /// The steps that could not be read, by name and with why: a call the server never answered, a control that is not
    /// there. They say nothing about how the frameworks behave, so none of them is a difference.
    /// </summary>
    public IReadOnlyList<string> Failures { get; init; } = [];

    /// <summary>
    /// What an app's page asked for and did not get, an answer that is an error or a WebSocket that never opened, once for
    /// each request. The frameworks may behave alike all the same, and one of them would be measured doing what it has no
    /// use for.
    /// </summary>
    public IReadOnlyList<string> Refusals { get; init; } = [];

    /// <summary>What the browser said while it drove each framework.</summary>
    public IReadOnlyDictionary<string, BrowserLog> Browser { get; init; } = new Dictionary<string, BrowserLog>();

    public bool Passed => Differences.Count == 0 && Failures.Count == 0 && Refusals.Count == 0;
}
