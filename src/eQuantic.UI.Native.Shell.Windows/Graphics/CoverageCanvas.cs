using eQuantic.UI.Native.Framework;

namespace eQuantic.UI.Native.Shell.Windows.Graphics;

/// <summary>
/// A Direct2D render target over a WIC bitmap, read back as A8 COVERAGE — the one shape both the
/// text service and the icon rasterizer need: draw white onto transparent, take the alpha channel.
/// Premultiplied BGRA underneath, so a white brush leaves alpha equal to coverage exactly, with no
/// un-premultiply to round through. A text that holds glyphs with colours of their own is drawn a
/// second time in black, which tells them from the ink (<see cref="ColorGlyphs"/>, #1073).
/// </summary>
internal static unsafe class CoverageCanvas
{
    /// <summary>
    /// Draws through <paramref name="draw"/> — which receives the render target and a white brush —
    /// and returns the alpha plane as a <see cref="TextRaster"/>. Null when the system declined a
    /// bitmap or a target (out of memory, a zero device), which the caller answers with its own
    /// fallback rather than an exception mid-frame.
    /// </summary>
    public static TextRaster? Draw(void* d2d, void* wic, int width, int height, int padTop,
        Action<IntPtr, IntPtr> draw)
    {
        var alpha = new byte[width * height];
        return Paint(d2d, wic, width, height, D2D.ColorF.White, draw, (data, stride) => Alpha(data, stride, width, height, alpha))
            ? new TextRaster(width, height, alpha, padTop)
            : null;
    }

    /// <summary>
    /// <see cref="Draw"/> for the text <paramref name="content"/>, whose lines are <paramref name="lineHeight"/> pixels
    /// high from <paramref name="padTop"/> down: with the pages of its color glyphs, where it has any.
    /// </summary>
    public static TextRaster? DrawText(void* d2d, void* wic, int width, int height, int padTop, string content,
        float lineHeight, Action<IntPtr, IntPtr> draw)
    {
        var alpha = new byte[width * height];
        byte[]? inWhite = null;
        if (!Paint(d2d, wic, width, height, D2D.ColorF.White, draw, (data, stride) =>
            {
                if (Alpha(data, stride, width, height, alpha) || ColorGlyphs.HasSymbol(content))
                    inWhite = Rgba(data, stride, width, height);
            })) return null;
        if (inWhite is null) return new TextRaster(width, height, alpha, padTop);

        byte[]? inBlack = null;
        if (!Paint(d2d, wic, width, height, D2D.ColorF.Black, draw, (data, stride) => inBlack = Rgba(data, stride, width, height)))
            return null;
        var pages = ColorGlyphs.SeparateLines(inWhite, inBlack, width, height, padTop, lineHeight, alpha);
        return new TextRaster(width, height, alpha, padTop, ColorPages: pages);
    }

    /// <summary>What a drawing's bitmap is read by: its first row, and the bytes from one row to the next.</summary>
    private delegate void PixelReader(byte* data, uint stride);

    /// <summary>One drawing in <paramref name="ink"/> over nothing, read while its bitmap is locked. False when the
    /// system declined a bitmap or a target.</summary>
    private static bool Paint(void* d2d, void* wic, int width, int height, D2D.ColorF ink, Action<IntPtr, IntPtr> draw,
        PixelReader read)
    {
        void* bitmap = null;
        void* target = null;
        void* brush = null;
        void* bitmapLock = null;
        try
        {
            var format = Wic.PixelFormat32bppPBGRA;
            if (Wic.CreateBitmap(wic, (uint)width, (uint)height, &format, Wic.BitmapCacheOnLoad, &bitmap) < 0)
                return false;

            var properties = D2D.RenderTargetProperties.PremultipliedBgra;
            if (D2D.CreateWicBitmapRenderTarget(d2d, bitmap, &properties, &target) < 0) return false;

            Com.Check(D2D.CreateSolidColorBrush(target, &ink, null, &brush), "brush creation");

            D2D.BeginDraw(target);
            var transparent = D2D.ColorF.Transparent;
            D2D.Clear(target, &transparent);
            draw((IntPtr)target, (IntPtr)brush);
            Com.Check(D2D.EndDraw(target), "Direct2D EndDraw");

            Com.Check(Wic.Lock(bitmap, null, Wic.LockRead, &bitmapLock), "bitmap lock");
            uint stride;
            Com.Check(Wic.GetStride(bitmapLock, &stride), "bitmap stride");
            uint size;
            byte* data;
            Com.Check(Wic.GetDataPointer(bitmapLock, &size, &data), "bitmap data");
            read(data, stride);
            return true;
        }
        finally
        {
            Com.Release(ref bitmapLock);
            Com.Release(ref brush);
            Com.Release(ref target);
            Com.Release(ref bitmap);
        }
    }

    /// <summary>Copies the alpha plane, and answers whether a pixel is anything but the white it was drawn in.</summary>
    private static bool Alpha(byte* data, uint stride, int width, int height, byte[] alpha)
    {
        var colored = false;
        for (var y = 0; y < height; y++)
        {
            var row = data + y * stride;
            var destination = y * width;
            for (var x = 0; x < width; x++)
            {
                var value = row[x * 4 + 3];
                alpha[destination + x] = value;
                colored |= row[x * 4] != value || row[x * 4 + 1] != value || row[x * 4 + 2] != value;
            }
        }
        return colored;
    }

    private static byte[] Rgba(byte* data, uint stride, int width, int height)
    {
        var rgba = new byte[width * height * 4];
        for (var y = 0; y < height; y++)
        {
            var row = data + y * stride;
            for (var x = 0; x < width; x++)
            {
                var to = (y * width + x) * 4;
                (rgba[to], rgba[to + 1], rgba[to + 2], rgba[to + 3]) = (row[x * 4 + 2], row[x * 4 + 1], row[x * 4], row[x * 4 + 3]);
            }
        }
        return rgba;
    }
}
