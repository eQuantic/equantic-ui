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
    public void Features()
    {
        (string Family, string Text)[] cases =
        [
            ("Segoe UI", "AVAVAV To. Wa,"), ("Arial", "AVAVAV To. Wa,"), ("Calibri", "AVAVAV To. Wa,"),
            ("Segoe UI", "e\u0301 o\u0308 x\u0323\u0301 q\u0307"), ("Arial", "e\u0301 x\u0323\u0301"),
            ("Segoe UI", "\u0633\u0644\u0627\u0645 \u0644\u0627"), ("Arial", "\u0627\u0644\u0644\u0647 \u0644\u0627"),
            ("Nirmala UI", "\u0915\u094D\u0937\u0924\u094D\u0930\u093F\u092F"), ("Leelawadee UI", "\u0E17\u0E35\u0E48\u0E19\u0E49\u0E33"),
            ("Cascadia Code", "a != b => c"), ("Gabriola", "The quick brown"), ("Segoe Script", "hello well"),
            ("Ink Free", "hello well"), ("Sitka Text", "1st 2nd AVA"), ("Constantia", "0123 AVA"),
            ("Calibri", "office"), ("Constantia", "office"), ("Gabriola", "office"), ("Cascadia Code", "office"),
        ];
        foreach (var set in new[]
                 {
                     "none", "liga0,clig0", "liga0,clig0,kern1", "liga0,clig0,kern1,calt1",
                     "liga0,clig0,kern1,calt1,ccmp1,locl1,rlig1,mark1,mkmk1",
                 })
        {
            Environment.SetEnvironmentVariable("EQ_FEATURES", set);
            using var service = new DirectWriteTextService();
            foreach (var (family, text) in cases)
            {
                FaceResolution.Clear();
                var plain = new TypeStyle(100, 160, FontWeight.Regular, 0f, 1.3f) { Family = new FontFamily(family) };
                var tracked = plain with { Tracking = 0.00001f };
                float Width(TypeStyle style) => service.Measure(text, style, 1f, float.PositiveInfinity, 1).Width;
                var a = service.Rasterize(text, plain, 1f, float.PositiveInfinity, 1, 1f, TextAlignment.Start)!;
                var b = service.Rasterize(text, tracked, 1f, float.PositiveInfinity, 1, 1f, TextAlignment.Start)!;
                var same = a.Width == b.Width && a.Height == b.Height && a.Alpha.AsSpan().SequenceEqual(b.Alpha);
                var spelled = string.Concat(text.Select(c => c < 128 ? c.ToString() : $"<{(int)c:X4}>"));
                output.WriteLine($"PROBE [{set}] {family} '{spelled}': {(same ? "SAME" : "differs")}, width {Width(plain):F2} -> {Width(tracked):F2}, "
                    + $"tracked by 10 +{Width(plain with { Tracking = 10 }) - Width(plain):F2} for {text.Length}{(FaceResolution.Unresolved.Any() ? " UNRESOLVED" : "")}");
            }
        }
    }
}
