namespace BenchBoard.Harness.Measurement;

/// <summary>A page talked to its server over a WebSocket whose messages the harness knows none of, so it can't tell when a call on it is answered.</summary>
public sealed class UnreadableCircuitException(string address)
    : Exception($"The page talks over {address} and none of its messages is a call the harness can read, so it can't tell when one is answered.");
