using System.Text.Json;

namespace eQuantic.UI.Code.CSharp;

/// <summary>Where the assemblies of the .NET an app is written for are.</summary>
internal static class FrameworkAssemblies
{
    private const string Framework = "Microsoft.NETCore.App";

    // Beside the executable too: a single file that extracts itself runs from the folder it extracted to, and what was published
    // beside it stays where it is.
    private static readonly Lazy<IReadOnlyList<string>> Found = new(() =>
        (Published(AppContext.BaseDirectory) ?? Published(Path.GetDirectoryName(Environment.ProcessPath))) is { } published ? Assemblies(published)
            : Runtime() is { } runtime ? Pack(runtime) is { } pack ? Assemblies(pack) : Trusted(runtime) : []);

    /// <summary>The paths, or none where the runtime is inside the app's one file and nothing was published beside it.</summary>
    public static IReadOnlyList<string> Paths => Found.Value;

    /// <summary>
    /// The symbols the .NET SDK defines in a build that references <paramref name="references"/>, from the version of their
    /// <c>System.Runtime</c>: the framework, its version, and that each version up to it is reached. None for a project that
    /// references no .NET of 5.0 or later.
    /// </summary>
    internal static IEnumerable<string> Symbols(IReadOnlyList<string> references)
    {
        var runtime = references.FirstOrDefault(path => Path.GetFileName(path) == "System.Runtime.dll");
        if (runtime is null || System.Reflection.AssemblyName.GetAssemblyName(runtime).Version is not { Major: >= 5 } version) return [];
        return
        [
            "NET", $"NET{version.Major}_{version.Minor}", "NETCOREAPP",
            .. Enumerable.Range(5, version.Major - 4).Select(major => $"NET{major}_0_OR_GREATER"),
            .. new[] { "1_0", "1_1", "2_0", "2_1", "2_2", "3_0", "3_1" }.Select(of => $"NETCOREAPP{of}_OR_GREATER"),
        ];
    }

    /// <summary>The reference pack <paramref name="app"/> was compiled against, which its publish writes beside it (the package's
    /// <c>buildTransitive</c> targets), and its build too when the app carries its .NET, or null in one that runs on the machine's.</summary>
    internal static string? Published(string? app)
    {
        if (app is null) return null;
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
    /// list the host resolved holds none. An app that carries its .NET has it in one folder with what is the app's.</summary>
    internal static List<string> Trusted(string runtime)
    {
        var assemblies = ((AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES") as string) ?? "").Split(Path.PathSeparator)
            .Where(path => string.Equals(Path.GetDirectoryName(path), runtime, StringComparison.Ordinal));
        if (!File.Exists(Path.Combine(runtime, Framework + ".deps.json")))
        {
            var carried = Carried(runtime);
            assemblies = assemblies.Where(path => carried.Contains(Path.GetFileName(path)));
        }
        return assemblies.Order(StringComparer.Ordinal).ToList();
    }

    /// <summary>The names of the assemblies <paramref name="app"/> has from the .NET it carries, which the list a build writes of
    /// what the app is made of says apart from the app's own and its packages'.</summary>
    internal static HashSet<string> Carried(string app)
    {
        var names = new HashSet<string>(StringComparer.Ordinal);
        foreach (var list in Directory.EnumerateFiles(app, "*.deps.json"))
        {
            using var read = JsonDocument.Parse(File.ReadAllBytes(list));
            if (!read.RootElement.TryGetProperty("targets", out var targets)) continue;
            foreach (var library in targets.EnumerateObject().SelectMany(target => target.Value.EnumerateObject()))
            {
                if (!library.Name.StartsWith($"runtimepack.{Framework}.", StringComparison.Ordinal) || !library.Value.TryGetProperty("runtime", out var files)) continue;
                names.UnionWith(files.EnumerateObject().Select(file => Path.GetFileName(file.Name)));
            }
        }
        return names;
    }
}
