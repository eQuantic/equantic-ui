using System.Globalization;

namespace BenchBoard.Harness.Measurement;

/// <summary>A page waited for its server longer than a page may: there is no DOM to compare, and the call is what went wrong.</summary>
public sealed class UnansweredCallException(PendingCall call, TimeSpan waited)
    : Exception(string.Create(CultureInfo.InvariantCulture, $"{call.Call} had no answer after {waited.TotalSeconds:0.0} seconds"))
{
    public PendingCall Call { get; } = call;
}
