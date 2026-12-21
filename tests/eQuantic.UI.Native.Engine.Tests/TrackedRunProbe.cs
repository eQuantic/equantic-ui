using eQuantic.UI.Native.Framework;
using eQuantic.UI.Native.Shell.Windows.Graphics;
using eQuantic.UI.Primitives;
using Xunit;
using Xunit.Abstractions;

namespace eQuantic.UI.Native.Engine.Tests;

public class TrackedRunProbe(ITestOutputHelper output)
{
    [WindowsFact]
    [System.Runtime.Versioning.SupportedOSPlatform("windows")]
    public void Widths()
    {
        using var service = new DirectWriteTextService();
        foreach (var family in new[] { "Segoe UI", "Calibri", "Constantia", "Cambria", "Gabriola", "Times New Roman", "Arial" })
        {
            FaceResolution.Clear();
            var plain = new TypeStyle(100, 130, FontWeight.Regular, 0f, 1.3f) { Family = new FontFamily(family) };
            foreach (var text in new[] { "office", "AVAVAV", "To. Wa," })
                foreach (var tracking in new[] { 1f, 10f, -1f })
                {
                    float Width(TypeStyle style) => service.Measure(text, style, 1f, float.PositiveInfinity, 1).Width;
                    output.WriteLine($"PROBE {family} '{text}' plain {Width(plain):F2} tracking {tracking}: "
                        + $"+{Width(plain with { Tracking = tracking }) - Width(plain):F2}, {text.Length} trackings are {text.Length * tracking}"
                        + $"{(FaceResolution.Unresolved.Any() ? " UNRESOLVED" : "")}");
                }
        }
    }
}
