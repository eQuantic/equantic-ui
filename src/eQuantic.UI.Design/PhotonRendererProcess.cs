using System.Diagnostics;
using System.Globalization;

namespace eQuantic.UI.Design;

/// <summary>
/// How the engine starts the Photon renderer: one short-lived process a frame, which loads and runs the edited page's
/// own code. It gets what a .NET program needs to start and nothing else the engine's process holds: inside a server
/// the environment carries connection strings and keys, and a page could read them.
/// </summary>
internal static class PhotonRendererProcess
{
    /// <summary>The largest frame drawn on either side, in pixels: a request's size is the memory its frame takes.</summary>
    public const int LargestSide = 8192;

    /// <summary>The largest file read back from a frame, in bytes: the page's own code can write there too.</summary>
    public const long LargestFile = 64 * 1024 * 1024;

    /// <summary>What the renderer wrote at <paramref name="path"/>, or null when that is not a file of its own with something
    /// in it, up to <see cref="LargestFile"/>. The length read is the one looked at, whatever is written there after.</summary>
    public static byte[]? ReadWritten(string path)
    {
        var file = new FileInfo(path);
        if (!file.Exists || file.LinkTarget is not null || file.Length is 0 or > LargestFile) return null;

        var content = new byte[file.Length];
        using var stream = file.OpenRead();
        return stream.ReadAtLeast(content, content.Length, throwOnEndOfStream: false) == content.Length ? content : null;
    }

    // Where the runtime and its files are, the system's own folders, temporary files, and the language of the
    // messages it writes. Compared without case, as Windows names them.
    private static readonly HashSet<string> Passed = new(StringComparer.OrdinalIgnoreCase)
    {
        "PATH", "PATHEXT", "HOME", "USERPROFILE", "LOCALAPPDATA", "PROGRAMDATA", "SYSTEMROOT", "SYSTEMDRIVE", "WINDIR",
        "TMPDIR", "TEMP", "TMP", "LANG", "LC_ALL",
        "DOTNET_ROOT", "DOTNET_ROOT_X64", "DOTNET_ROOT_ARM64", "DOTNET_ROOT(x86)", "DOTNET_CLI_HOME",
    };

    public static ProcessStartInfo Start(
        string renderer, string assembly, string type, string output, int width, int height, string? density, string? references)
    {
        var info = new ProcessStartInfo("dotnet")
        {
            ArgumentList =
            {
                renderer,
                "--assembly", assembly,
                "--type", type,
                "--out", output,
                "--width", width.ToString(CultureInfo.InvariantCulture),
                "--height", height.ToString(CultureInfo.InvariantCulture),
                "--density", density ?? "comfortable",
                "--refs", references ?? "",
            },
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
        foreach (var name in info.Environment.Keys.Where(name => !Passed.Contains(name)).ToList())
            info.Environment.Remove(name);
        return info;
    }
}
