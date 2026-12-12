namespace BenchBoard.Harness.Parity;

/// <summary>One step of the parity check: a name and the gesture, driven through the page.</summary>
public sealed record ParityStep(string Name, Func<BenchBoardPage, Task> Gesture);
