using eQuantic.UI.Native.Engine;
using eQuantic.UI.Primitives;
using static eQuantic.UI.Native.Shell.Windows.Win32;

namespace eQuantic.UI.Native.Shell.Windows;

/// <summary>
/// The three buttons a window under <see cref="WindowChrome.Unified"/> draws itself: Windows draws nothing once the
/// caption is gone, and a window nobody can close from the frame is not a window. Minimise, maximise or restore, and
/// close, at the end of the strip the app left empty, in the theme's ink. Hover lights a button, and lights close the
/// colour every Windows user already knows.
/// <para>
/// Where each one is drawn and where it answers are both asked here (#3262). Apart, the drawing forgot the screen's scale
/// that the hit test counted, and at 150% the buttons stood in the middle of the window, answering to nothing.
/// </para>
/// </summary>
internal static class CaptionButtons
{
    /// <summary>In the order they stand, the last one at the window's edge, by the hit code Windows gives each.</summary>
    private static readonly nint[] Codes = [HTMINBUTTON, HTMAXBUTTON, HTCLOSE];

    /// <summary>Where the button <paramref name="index"/> stands, in dp of a window <paramref name="width"/> dp wide.</summary>
    private static Rect Bounds(int index, float width) => new(
        width - (Codes.Length - index) * WindowInsets.CaptionButtonWidth, 0,
        WindowInsets.CaptionButtonWidth, WindowInsets.TitleBarHeight);

    /// <summary>The hit code of the button at (<paramref name="x"/>, <paramref name="y"/>), or 0, in device pixels of a
    /// window <paramref name="width"/> pixels wide.</summary>
    public static nint At(int x, int y, int width, float scale)
    {
        var point = new Point(x / scale, y / scale);
        for (var index = 0; index < Codes.Length; index++)
            if (Bounds(index, width / scale).Contains(point)) return Codes[index];
        return 0;
    }

    /// <summary>Draws the buttons over a frame of <paramref name="width"/> device pixels, at the screen's
    /// <paramref name="scale"/>.</summary>
    public static void Draw(DisplayListBuilder builder, int width, float scale, Color ink, nint hovered, bool zoomed)
    {
        builder.PushTransform(Matrix2D.Scale(scale, scale));
        for (var index = 0; index < Codes.Length; index++)
        {
            var code = Codes[index];
            var bounds = Bounds(index, width / scale);
            var glyph = ink;
            if (hovered == code)
            {
                var wash = code == HTCLOSE
                    ? new Color(0xC4, 0x2B, 0x1C, 0xFF)
                    : new Color(ink.R, ink.G, ink.B, 0x1A);
                builder.FillRect(bounds, Paint.Solid(wash));
                if (code == HTCLOSE) glyph = new Color(0xFF, 0xFF, 0xFF, 0xFF);
            }
            DrawGlyph(builder, code, bounds.Center, Paint.Solid(glyph), zoomed);
        }
        builder.Pop();
    }

    private static void DrawGlyph(DisplayListBuilder builder, nint code, Point center, Paint paint, bool zoomed)
    {
        switch (code)
        {
            case HTMINBUTTON:
                builder.FillRect(new Rect(center.X - 5, center.Y - 0.5f, 10, 1), paint);
                break;
            case HTMAXBUTTON when zoomed:
                builder.StrokeRRect(new RRect(new Rect(center.X - 5, center.Y - 3, 8, 8), new CornerRadii(1)), 1, paint);
                builder.StrokeRRect(new RRect(new Rect(center.X - 3, center.Y - 5, 8, 8), new CornerRadii(1)), 1, paint);
                break;
            case HTMAXBUTTON:
                builder.StrokeRRect(new RRect(new Rect(center.X - 5, center.Y - 5, 10, 10), new CornerRadii(1.5f)), 1, paint);
                break;
            default:
                var toOrigin = Matrix2D.Translation(-center.X, -center.Y);
                var back = Matrix2D.Translation(center.X, center.Y);
                builder.PushTransform(toOrigin * Matrix2D.Rotation(MathF.PI / 4) * back);
                builder.FillRect(new Rect(center.X - 6.5f, center.Y - 0.5f, 13, 1), paint);
                builder.FillRect(new Rect(center.X - 0.5f, center.Y - 6.5f, 1, 13), paint);
                builder.Pop();
                break;
        }
    }
}
