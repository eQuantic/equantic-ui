using eQuantic.UI.Native.Engine;

namespace eQuantic.UI.Build;

/// <summary>
/// The same icon, for Android's launcher, whose icons are ADAPTIVE since Android 8, the oldest one an app
/// installs on: the launcher cuts the shape it wants out of the middle 72dp of a drawing of 108, and moves
/// that drawing under the shape when it animates. An app that hands it a plain picture instead is given a
/// circle of the launcher's own, with the picture made smaller inside (#3344).
/// <para>
/// So the artwork is drawn where the shape is cut, whole, as on every other platform, and the 18dp around it
/// go on in the colour its edge ends in: whatever shape is cut, and wherever it is moved to, no edge shows.
/// </para>
/// </summary>
public static class AndroidIcons
{
    /// <summary>
    /// The buckets a launcher actually reads, at 108dp: mdpi is 1×, and each step up is the density
    /// it is named for. Nothing below mdpi — no device that ships today is under it.
    /// </summary>
    private static readonly (string Bucket, int Size)[] Densities =
    [
        ("mipmap-mdpi", 108),
        ("mipmap-hdpi", 162),
        ("mipmap-xhdpi", 216),
        ("mipmap-xxhdpi", 324),
        ("mipmap-xxxhdpi", 432),
    ];

    /// <summary>
    /// Both layers are the artwork, since it is one picture and nothing says which part of it is the mark: the one in
    /// front covers the other, and either is right where it is drawn alone. For the same reason there is no third layer,
    /// the one a wallpaper colours: from Android 16 QPR 2 the system makes it for an app that has none.
    /// </summary>
    private const string Adaptive = """
        <?xml version="1.0" encoding="utf-8"?>
        <adaptive-icon xmlns:android="http://schemas.android.com/apk/res/android">
            <background android:drawable="@mipmap/ic_launcher_artwork" />
            <foreground android:drawable="@mipmap/ic_launcher_artwork" />
        </adaptive-icon>

        """;

    /// <summary>What <see cref="Write"/> leaves in the resource directory, by path: the artwork in each bucket, and the
    /// icon Android is told, which names it. The SDK declares the same six (<c>Sdk.props</c>).</summary>
    public static IEnumerable<string> Files(string resDir) =>
        Densities.Select(density => Path.Combine(resDir, density.Bucket, "ic_launcher_artwork.png"))
            .Append(Path.Combine(resDir, "mipmap-anydpi-v26", "ic_launcher.xml"));

    public static void Write(string resDir, int sourceSize, byte[] sourceRgba)
    {
        var files = Files(resDir).ToArray();
        foreach (var file in files) Directory.CreateDirectory(Path.GetDirectoryName(file)!);

        foreach (var ((_, size), file) in Densities.Zip(files))
        {
            var shown = size * 72 / 108;
            var artwork = shown == sourceSize ? sourceRgba : Downscale.Box(sourceRgba, sourceSize, shown);
            File.WriteAllBytes(file, PngCodec.Encode(size, size, Surrounded(artwork, shown, size)));
        }
        File.WriteAllText(files[^1], Adaptive);
    }

    /// <summary>The artwork in the middle of a larger square, each pixel around it the nearest one of the artwork's.</summary>
    private static byte[] Surrounded(byte[] artwork, int shown, int size)
    {
        var margin = (size - shown) / 2;
        var result = new byte[size * size * 4];
        for (var y = 0; y < size; y++)
        {
            var row = Math.Clamp(y - margin, 0, shown - 1) * shown;
            for (var x = 0; x < size; x++)
            {
                var from = (row + Math.Clamp(x - margin, 0, shown - 1)) * 4;
                Array.Copy(artwork, from, result, (y * size + x) * 4, 4);
            }
        }
        return result;
    }
}
