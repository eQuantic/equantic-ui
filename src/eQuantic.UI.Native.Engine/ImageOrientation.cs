namespace eQuantic.UI.Native.Engine;

/// <summary>
/// Which way a picture is shown from the way its pixels are stored: one of the eight turns EXIF numbers, four of them
/// mirrored. A camera stores what its sensor read and says how it was held, and a browser shows the picture upright.
/// </summary>
public readonly record struct ImageOrientation
{
    // Counted from zero, so the one nobody stated is upright.
    private readonly byte _turn;

    /// <param name="exif">EXIF's number, 1 to 8. Any other is no orientation, and the picture is shown as it is stored.</param>
    public ImageOrientation(int exif) => _turn = exif is >= 1 and <= 8 ? (byte)(exif - 1) : (byte)0;

    /// <summary>Shown as it is stored.</summary>
    public static ImageOrientation Upright => default;

    /// <summary>EXIF's number for it, 1 to 8.</summary>
    public int Exif => _turn + 1;

    /// <summary>The size a picture of <paramref name="width"/> by <paramref name="height"/> stored pixels is shown at: from
    /// 5 on it is stored on a side, so its width is shown as its height.</summary>
    public (int Width, int Height) Shown(int width, int height) => Exif >= 5 ? (height, width) : (width, height);
}
