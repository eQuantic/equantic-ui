namespace BenchBoard.Harness.Measurement;

/// <summary>
/// A gesture whose latency is measured: the in-page gestures to run before each repetition without timing
/// them (an editor opened, a message changed), the one that is timed, and the one that puts the page back.
/// </summary>
/// <param name="Name">The name the report uses.</param>
/// <param name="Timed">The in-page gesture that is timed.</param>
/// <param name="Prepare">Gestures run, untimed, before every repetition.</param>
/// <param name="Setup">A gesture run once, untimed, before the first repetition.</param>
/// <param name="Restore">A gesture run, untimed, after every repetition.</param>
public sealed record GestureSpec(string Name, string Timed, IReadOnlyList<string> Prepare, string? Setup = null, string? Restore = null);
