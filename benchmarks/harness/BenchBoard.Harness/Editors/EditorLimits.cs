namespace BenchBoard.Harness.Editors;

/// <summary>How long the harness waits for an editor before it says that it did not answer.</summary>
public sealed record EditorLimits
{
    /// <summary>For the first key that writes, on the slow network.</summary>
    public TimeSpan Opening { get; init; } = TimeSpan.FromSeconds(180);

    /// <summary>For a key to be shown.</summary>
    public TimeSpan Key { get; init; } = TimeSpan.FromSeconds(10);

    /// <summary>For the editor to have nothing left to do after a gesture: a long file is read on for a while after it is shown.</summary>
    public TimeSpan Rest { get; init; } = TimeSpan.FromSeconds(30);

    /// <summary>For what a button does to be shown.</summary>
    public TimeSpan Gesture { get; init; } = TimeSpan.FromSeconds(60);
}
