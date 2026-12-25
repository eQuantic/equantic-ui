namespace eQuantic.UI.Code.CSharp;

/// <summary>Where the assemblies of the .NET an app is written for are.</summary>
internal static class FrameworkAssemblies
{
    private const string Framework = "Microsoft.NETCore.App";

    private static readonly Lazy<IReadOnlyList<string>> Found = new(() =>
        Published(AppContext.BaseDirectory) is { } published ? Assemblies(published)
            : Runtime() is { } runtime ? Pack(runtime) is { } pack ? Assemblies(pack) : Trusted(runtime) : []);

    /// <summary>The paths, or none where the runtime is inside the app's one file and nothing was published beside it.</summary>
    public static IReadOnlyList<string> Paths => Found.Value;

    /// <summary>The reference pack <paramref name="app"/> was compiled against, which its publish writes beside it (the package's
    /// <c>buildTransitive</c> targets), or null in an app that runs from its build.</summary>
    internal static string? Published(string app)
    {
        var folder = Path.Combine(app, "csharp-references");
        return File.Exists(Path.Combine(folder, "System.Runtime.dll")) ? folder : null;
    }

    /// <summary>The folder of the runtime, <c>shared/Microsoft.NETCore.App/10.0.1</c> or an app's own when it carries one.</summary>
    private static string? Runtime()
    {
        var folder = System.Runtime.InteropServices.RuntimeEnvironment.GetRuntimeDirectory();
        return File.Exists(Path.Combine(folder, "System.Private.CoreLib.dll")) ? Path.TrimEndingDirectorySeparator(folder) : null;
    }

    /// <summary>
    /// The reference pack beside <paramref name="runtime"/>: the one of its own version, or the newest of the same major and minor,
    /// whose surface is the same. Null where the runtime is not in a .NET installation, or no SDK is.
    /// </summary>
    internal static string? Pack(string runtime)
    {
        if (!Version.TryParse(Path.GetFileName(runtime).Split('-')[0], out var version)) return null;
        var packs = Path.Combine(runtime, "..", "..", "..", "packs", Framework + ".Ref");
        if (!Directory.Exists(packs)) return null;
        return Directory.EnumerateDirectories(packs)
            .Select(folder => (Folder: folder, Name: Path.GetFileName(folder)))
            .Select(pack => (pack.Folder, pack.Name, Version: Version.TryParse(pack.Name.Split('-')[0], out var of) ? of : null))
            .OrderByDescending(pack => pack.Name == Path.GetFileName(runtime))
            // A release over a preview of the same number.
            .ThenByDescending(pack => pack.Version).ThenBy(pack => pack.Name.Contains('-'))
            // The folder of its surface is in the packs of its major and minor, and in no other.
            .Select(pack => Path.GetFullPath(Path.Combine(pack.Folder, "ref", $"net{version.Major}.{version.Minor}")))
            .FirstOrDefault(Directory.Exists);
    }

    private static List<string> Assemblies(string folder) =>
        Directory.EnumerateFiles(folder, "*.dll").Order(StringComparer.Ordinal).ToList();

    /// <summary>The runtime's own managed assemblies: a folder of a runtime holds native libraries of the same extension, and the
    /// list the host resolved holds none.</summary>
    internal static List<string> Trusted(string runtime) =>
        ((AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES") as string) ?? "").Split(Path.PathSeparator)
            .Where(path => string.Equals(Path.GetDirectoryName(path), runtime, StringComparison.Ordinal))
            .Order(StringComparer.Ordinal).ToList();
}
