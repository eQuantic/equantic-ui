namespace eQuantic.UI.Build;

/// <summary>
/// What goes inside <c>Contents/MacOS</c>, decided from a directory of build or publish output.
/// <para>
/// This used to be a glob in the SDK's targets, and a glob is where the rules that matter here
/// cannot be tested: each of them was learned from a bundle that failed to sign or an app that
/// failed to launch, and none of them is guessable from the file name alone.
/// </para>
/// <para>
/// The reason the rules are strict rather than generous: <c>codesign</c> refuses to sign a bundle
/// containing a file it cannot sign, and it refuses the WHOLE bundle, not the file. So one stray
/// <c>.pdb</c>, or one static archive under a runtime pack for a platform this app will never run
/// on, leaves the app unsigned — and an unsigned app is quietly refused by the very capabilities
/// that check who is asking (LocalAuthentication simply never shows its sheet, and says nothing).
/// </para>
/// </summary>
public static class MacAppPayload
{
    /// <summary>
    /// The folder of <c>Contents/Resources</c> that holds what cannot stand in <c>Contents/MacOS</c> under its own name
    /// (<see cref="FolderSignedAsABundle"/>). The payload's alone, so that a rebuild may empty it: the icon is beside it.
    /// </summary>
    public const string AsideFolder = "BaseDirectory";

    /// <summary>
    /// The files to place under <c>Contents/MacOS</c>, as paths relative to <paramref name="payloadDir"/>.
    /// <para>
    /// <paramref name="excluded"/> is for what PACKAGING itself writes into the payload directory
    /// — a file or a whole directory. Two of them, both found the same way, by packaging twice:
    /// <list type="bullet">
    /// <item>the publish directory lives under the build output, so a build-output bundle that does
    /// not exclude it ships a second, entire copy of the app inside itself (86 MB of it, measured
    /// on this repo's own desktop sample);</item>
    /// <item>the disk image lands beside the app in the publish directory, so the NEXT publish
    /// copies it into <c>Contents/MacOS</c> — and codesign then refuses the whole bundle, because a
    /// .dmg is a subcomponent it cannot sign.</item>
    /// </list>
    /// The caller passes the paths because MSBuild knows them. Excluding by NAME instead would drop
    /// an app's own data folder that happened to be called "publish", or a disk image it ships on
    /// purpose.
    /// </para>
    /// </summary>
    public static IReadOnlyList<string> Select(string payloadDir, params string[] excluded)
    {
        var root = Path.GetFullPath(payloadDir);
        // A file is excluded by being ITSELF; a directory by being a prefix of what is under it.
        // Appending a separator to every entry (which is right for a directory) silently stopped
        // matching the disk image, whose path names one file.
        var skip = excluded
            .Where(path => !string.IsNullOrWhiteSpace(path))
            .Select(Path.GetFullPath)
            .ToArray();

        var selected = new List<string>();
        foreach (var file in Directory.EnumerateFiles(root, "*", SearchOption.AllDirectories))
        {
            var full = Path.GetFullPath(file);
            if (skip.Any(path => full == path
                || full.StartsWith(EnsureTrailingSeparator(path), StringComparison.Ordinal))) continue;

            var relative = Path.GetRelativePath(root, full);
            if (Includes(relative)) selected.Add(relative);
        }

        // Sorted so a bundle is the same bundle whatever order the file system enumerated in —
        // the copy is idempotent either way, but a stable list is one a test can pin.
        selected.Sort(StringComparer.Ordinal);
        return selected;
    }

    private static bool Includes(string relative)
    {
        var segments = relative.Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);

        // A bundle inside the payload is the OUTPUT of a previous run, never its input. A bundle
        // is a DIRECTORY, so only the segments that name directories can be one — every segment
        // but the last, which names the file.
        //
        // This used to test every segment, including the file's own name, and ate the apphost of
        // any project whose assembly ends in `.app`. `Something.App` is the most ordinary layer
        // name in .NET and the default AssemblyName is the project name, so the one file
        // CFBundleExecutable points at was the one file dropped — leaving Contents/MacOS with the
        // DLLs and no binary, and failing two steps later on `chmod +x` with a message that says
        // nothing about packaging.
        if (segments.Take(segments.Length - 1)
            .Any(segment => segment.EndsWith(".app", StringComparison.OrdinalIgnoreCase)))
            return false;

        // Debug symbols are not payload. They are also not merely wasteful: codesign cannot sign
        // one, and refuses the bundle that holds it.
        if (relative.EndsWith(".pdb", StringComparison.OrdinalIgnoreCase)) return false;

        // runtimes/ is an ALLOWLIST, not a denylist: only RIDs a macOS process can actually load
        // belong in the bundle. The denylist this replaces named win/linux/android/ios and let
        // `browser-wasm` through — Microsoft.Data.Sqlite ships a static archive (e_sqlite3.a) under
        // it, which is not Mach-O, and codesign refused the entire bundle. The next RID the
        // ecosystem invents is excluded here by construction instead of re-opening this.
        if (segments is ["runtimes", var rid, ..])
            return rid.StartsWith("osx", StringComparison.OrdinalIgnoreCase)
                || rid.StartsWith("unix", StringComparison.OrdinalIgnoreCase);

        return true;
    }

    /// <summary>
    /// Rebuilds <c>Contents/MacOS</c> from the payload — REBUILDS, not tops up.
    /// <para>
    /// A copy alone never removes anything, so a file the payload stopped including (a package
    /// dropped, a RID newly excluded) stayed in the bundle forever and kept failing codesign long
    /// after the exclusion was fixed. Removing the directory first is exactly the sentence "the
    /// bundle is the payload".
    /// </para>
    /// <para>
    /// A folder <c>codesign</c> would take for a bundle (<see cref="FolderSignedAsABundle"/>) goes under
    /// <see cref="AsideFolder"/>, and a link stands in its place, so the app finds its files where
    /// <c>AppContext.BaseDirectory</c> says (#2965). The link is relative and stays inside the bundle, as a signature asks.
    /// </para>
    /// </summary>
    public static int Populate(string payloadDir, string bundleDir, params string[] excluded)
    {
        var files = Select(payloadDir, excluded);
        var destination = Path.Combine(bundleDir, "Contents", "MacOS");
        var aside = Path.Combine(bundleDir, "Contents", "Resources", AsideFolder);
        foreach (var previous in new[] { destination, aside })
            if (Directory.Exists(previous)) Directory.Delete(previous, recursive: true);
        Directory.CreateDirectory(destination);

        var linked = new HashSet<string>(StringComparer.Ordinal);
        foreach (var relative in files)
        {
            var folder = FolderSignedAsABundle(payloadDir, relative);
            var target = Path.Combine(folder is null ? destination : aside, relative);
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            File.Copy(Path.Combine(payloadDir, relative), target, overwrite: true);
            if (folder is not null && linked.Add(folder)) Link(Path.Combine(destination, folder), Path.Combine(aside, folder));
        }

        return files.Count;
    }

    private static void Link(string path, string target)
    {
        var parent = Path.GetDirectoryName(path)!;
        Directory.CreateDirectory(parent);
        Directory.CreateSymbolicLink(path, Path.GetRelativePath(parent, target));
    }

    /// <summary>
    /// The outermost folder of <paramref name="relative"/> that <c>codesign</c> takes for a nested bundle and that is none,
    /// or null. Under <c>Contents/MacOS</c> it is one by its name alone, any name with a dot in it (<c>assets-v1.2</c>,
    /// <c>.config</c>), and the whole app is refused as "bundle format unrecognized". A bundle a package ships, a
    /// framework, is signed where it is.
    /// </summary>
    private static string? FolderSignedAsABundle(string payloadDir, string relative)
    {
        var segments = relative.Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        for (var depth = 1; depth < segments.Length; depth++)
        {
            if (!segments[depth - 1].Contains('.')) continue;
            var folder = Path.Combine(segments[..depth]);
            return IsBundle(Path.Combine(payloadDir, folder)) ? null : folder;
        }

        return null;
    }

    /// <summary>Whether <paramref name="folder"/> has an <c>Info.plist</c> in one of the three places <c>codesign</c>
    /// takes one from: under <c>Contents</c>, under <c>Resources</c>, or in the folder itself.</summary>
    private static bool IsBundle(string folder) =>
        new[] { "Contents", "Resources", "" }.Any(place => File.Exists(Path.Combine(folder, place, "Info.plist")));

    private static string EnsureTrailingSeparator(string path) =>
        path.EndsWith(Path.DirectorySeparatorChar) ? path : path + Path.DirectorySeparatorChar;
}
