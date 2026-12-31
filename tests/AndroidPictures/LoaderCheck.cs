using eQuantic.UI.Native.Shell.Android;

namespace eQuantic.UI.Tests.AndroidPictures;

/// <summary>
/// Reads every picture of the table through the shell's loader and says in the device's log what each came to, one line a
/// case, then how many there were. The script counts the lines, so a case that never ran fails as one that is wrong does.
/// </summary>
internal static class LoaderCheck
{
    /// <summary>A picture written to the app's own folder, for the page to draw from a path.</summary>
    public static readonly string WrittenFile = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "from-a-file.webp");

    public static void Run()
    {
        var loader = new AndroidImageLoader();
        var said = 0;
        void Say(string name, string? wrong)
        {
            said++;
            global::Android.Util.Log.Info("Pictures", wrong is null ? $"ok {name}" : $"WRONG {name}: {wrong}");
        }

        foreach (var picture in (PictureCase[])[.. PictureCases.Everywhere, .. PictureCases.WebP, PictureCases.WideGamut])
            Say(picture.Name, Read(() => loader.Load(picture.Source) is { } image
                ? picture.Difference(image.Width, image.Height, image.Rgba)
                : "no picture"));

        var file = PictureCases.WebP[0];
        File.WriteAllBytes(WrittenFile, file.Bytes);
        Say("a-file", Read(() => loader.Load(WrittenFile) is { } image
            ? file.Difference(image.Width, image.Height, image.Rgba)
            : "no picture"));

        // What is no picture answers null, and the page keeps its place for it.
        foreach (var (name, source) in new[]
        {
            ("no-file", WrittenFile + ".gone"),
            ("a-folder", Path.GetDirectoryName(WrittenFile)!),
            ("no-picture", "data:image/png;base64,AQIDBAU="),
            ("nothing", "data:image/png;base64,"),
            ("an-address", "https://example.com/picture.png"),
        })
            Say(name, Read(() => loader.Load(source) is { } image ? $"a picture of {image.Width}x{image.Height}" : null));

        // A photograph whose file stops halfway is one that is not read, or read as far as it goes. Never a crash.
        Say("cut", Read(() => loader.Load("data:image/jpeg;base64," + PictureCases.Cut) is { } image
            && (image.Width, image.Height, image.Rgba.Length) != (64, 64, 64 * 64 * 4) ? "of another size" : null));

        try
        {
            loader.Load("data:image/png;base64," + PictureCases.TooLarge);
            Say("too-large", "was not refused");
        }
        catch (NotSupportedException refused)
        {
            Say("too-large", refused.Message.Contains("65536 × 65537", StringComparison.Ordinal) ? null : refused.Message);
        }

        global::Android.Util.Log.Info("Pictures", $"done {said}");
    }

    private static string? Read(Func<string?> read)
    {
        try
        {
            return read();
        }
        catch (Exception thrown)
        {
            return $"threw {thrown.GetType().Name}: {thrown.Message}";
        }
    }
}
