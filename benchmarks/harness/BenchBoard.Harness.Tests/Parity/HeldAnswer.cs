using BenchBoard.Data;

namespace BenchBoard.Harness.Tests.Parity;

/// <summary>
/// What the server of a test page answers a submit with, and when, by the name the page is reached by: at once, after a
/// wait several times longer than the stillness the parity check takes for the end of a gesture, or never.
/// </summary>
internal static class HeldAnswer
{
    public static string Text { get; } = "Thanks Ada Lovelace, your reference is " + Receipt.Of(new FormEntry("Ada Lovelace",
        "ada@example.com", "36", "London", "United Kingdom", "Analytical Engines", "A message that is long enough", true)).Reference;

    public static async Task<string> For(string host, CancellationToken cancellation = default)
    {
        if (host.StartsWith("late", StringComparison.Ordinal)) await Task.Delay(TimeSpan.FromSeconds(1.5), cancellation);
        if (host.StartsWith("silent", StringComparison.Ordinal)) await Task.Delay(Timeout.Infinite, cancellation);
        return Text;
    }
}
