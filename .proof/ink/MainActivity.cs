using Android.App;
using Android.OS;
using Android.Util;
using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;

namespace Ink;

/// <summary>The ink of a text's last letter, with the raster as it was and as it is, on the device's own text engine.</summary>
[Activity(Label = "Ink", MainLauncher = true, Exported = true)]
public class MainActivity : Activity
{
    protected override void OnCreate(Bundle? state)
    {
        base.OnCreate(state);
        try
        {
            Say($"API {(int)Build.VERSION.SdkInt}");
            foreach (var (side, text) in new (string, object)[]
                     { ("cut", new Cut.AndroidTextService()), ("whole", new eQuantic.UI.Native.Shell.Android.AndroidTextService()) })
            {
                var measurer = (ITextMeasurer)text;
                var rasterizer = (ITextRasterizer)text;
                foreach (var (content, size, tracking, italic) in new[]
                         { ("k", 17f, -2f, false), ("Desk", 20f, -0.2f, false), ("Desk", 34f, -0.4f, false), ("Handgloves", 15f, -2f, false), ("Stuff", 17f, 0f, true), ("Desk", 17f, 0f, false) })
                foreach (var room in new[] { 300f, float.MaxValue })
                foreach (var align in new[] { TextAlignment.Start, TextAlignment.End })
                {
                    var style = new TypeStyle(size, size * 1.4f, FontWeight.Regular, tracking, 1.3f) { Italic = italic };
                    var width = measurer.Measure(content, style, 1f, room, 1).Width;
                    var raster = rasterizer.Rasterize(content, style, 1f, room, 1, 2.625f, align)!;
                    // The columns of ink at the raster's right edge: a letter cut there ends in one that is not empty.
                    int Column(int x) { var sum = 0; for (var y = 0; y < raster.Height; y++) sum += raster.Alpha[y * raster.Width + x]; return sum; }
                    var pad = raster.GetType().GetProperty("PadRight")!.GetValue(raster);
                    Say(FormattableString.Invariant($"{side} | {content} {size} at {tracking}{(italic ? " italic" : "")} {align} in {(room > 300f ? "all the room" : "300")}: text {width * 2.625f:F1}, raster {raster.Width}, past it {pad}, ink {raster.Alpha.Sum(a => a)}, last column {Column(raster.Width - 1)}"));
                }
            }
            Say("DONE");
        }
        catch (Exception failure) { Say("FAILED " + failure); }
    }

    private static void Say(string line) => Log.Info("INKAPP", line);
}
