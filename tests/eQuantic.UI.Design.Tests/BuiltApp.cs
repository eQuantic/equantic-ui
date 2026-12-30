using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Emit;

namespace eQuantic.UI.Design.Tests;

/// <summary>
/// An app on disk with an icon pack, a library that carries its sources and a class library of its solution, each referenced
/// as the assembly MSBuild resolves, beside the lists a build of the app writes for eqc in the folder of its reference list.
/// </summary>
internal sealed class BuiltApp : IDisposable
{
    public const string Page = """
        using eQuantic.UI.Primitives;
        using StatefulComponent = eQuantic.UI.Primitives.StatefulComponent;

        [Page("/")]
        public sealed class Home : StatefulComponent
        {
            public override VisualNode Build(ComponentContext context)
            {
                var page = new Column();
                page.Add(WHAT);
                return page;
            }
        }
        """;

    private readonly string _root = Directory.CreateTempSubdirectory("eq-built-").FullName;
    private readonly List<string> _references;

    /// <param name="web">Whether the app is a web app, whose build runs eqc. A native app's runs none and writes the reference
    /// list alone.</param>
    /// <param name="library">The folder of the class library, from the one that holds the app's.</param>
    /// <param name="beside">The class library's other files, by name.</param>
    /// <param name="generated">What a source generator of the class library writes: in its assembly, in no list, and in no file.</param>
    /// <param name="name">What the app's project calls its assembly.</param>
    public BuiltApp(bool web = true, string library = "lib", IReadOnlyDictionary<string, string>? beside = null, string? generated = null, string name = "Acme.App")
    {
        var platform = System.IO.File.ReadAllLines(AppReferences.WriteTo(_root));
        Write("app/App.csproj", "<Project />");
        Write("app/Home.cs", Page);
        var project = Write($"{library}/Common.csproj", "<Project />");
        PackSource = Write("packages/acme.icons/1.0.0/tools/source/AcmeIcons.cs", """
            namespace Acme.Icons;
            public static class AcmeIcons
            {
                public static eQuantic.UI.Primitives.IconGlyph Anchor => new("anchor", "M1 1H23V23H1Z");
            }
            """);
        // It takes its usings from its own project, as a pack's file may: it is read, and compiles in no app.
        PackNames = Write("packages/acme.icons/1.0.0/tools/source/AcmeNames.cs", """
            namespace Acme.Icons;
            public sealed class Greeting { public string Says() => string.Concat("an icon".Take(2)); }
            """);
        Write("packages/acme.icons/1.0.0/tools/source/EqIconPack.marker", "");
        PackageSource = Write("packages/acme.crates/1.0.0/tools/source/Crate.cs", """
            namespace Acme.Crates;
            public sealed class Crate { public string Says() => "a crate"; }
            public sealed class Shelf : eQuantic.UI.Primitives.StatelessComponent
            {
                public override eQuantic.UI.Primitives.VisualNode Build(eQuantic.UI.Primitives.ComponentContext context) => new eQuantic.UI.Primitives.Text("a shelf");
            }
            """);
        Write("packages/acme.crates/1.0.0/tools/source/EqSourceLibrary.marker", "symbols: \nCrate.cs\n");
        string[] others = [.. (beside ?? new Dictionary<string, string>()).Select(file => Write($"{library}/{file.Key}", file.Value))];
        LibrarySource = Write($"{library}/Greeting.cs", """
            namespace Common;
            public sealed class Greeting { public string Says() => "a greeting"; }
            public sealed class Memo { public string Says() => "a memo"; }
            public sealed class Banner : eQuantic.UI.Primitives.StatelessComponent
            {
                public override eQuantic.UI.Primitives.VisualNode Build(eQuantic.UI.Primitives.ComponentContext context) => new eQuantic.UI.Primitives.Text("a banner");
            }
            """);

        string AssemblyOf(string at, params string[] sources) => Emitted(at, sources.Select(System.IO.File.ReadAllText), new EmitOptions());

        string Emitted(string at, IEnumerable<string> sources, EmitOptions options)
        {
            var file = Path.Combine(_root, at);
            Directory.CreateDirectory(Path.GetDirectoryName(file)!);
            using var assembly = System.IO.File.Create(file);
            var emitted = CSharpCompilation.Create(Path.GetFileNameWithoutExtension(at),
                    [CSharpSyntaxTree.ParseText("global using System.Linq;"), .. sources.Select(source => CSharpSyntaxTree.ParseText(source))],
                    platform.Select(TestReferences.Of), new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary)).Emit(assembly, options: options);
            return emitted.Success ? file : throw new InvalidOperationException(string.Join('\n', emitted.Diagnostics));
        }

        PackAssembly = AssemblyOf("packages/acme.icons/1.0.0/lib/net10.0/Acme.Icons.dll", PackSource, PackNames);
        PackageAssembly = AssemblyOf("packages/acme.crates/1.0.0/lib/net10.0/Acme.Crates.dll", PackageSource);
        // What a build writes of a project: its assembly, and the one the others compile over, which says what they may name and runs nothing.
        string[] written = [.. new[] { LibrarySource }.Concat(others).Select(System.IO.File.ReadAllText), .. generated is null ? Array.Empty<string>() : [generated]];
        foreach (var at in new[] { "obj", "bin" }) Emitted($"{library}/{at}/Debug/net10.0/Common.dll", written, new EmitOptions());
        LibraryAssembly = Emitted($"{library}/obj/Debug/net10.0/ref/Common.dll", written, new EmitOptions(metadataOnly: true, includePrivateMembers: false));
        _references = [.. platform, PackAssembly, PackageAssembly, LibraryAssembly];

        var inTheGraph = Path.GetRelativePath(Folder, project);
        var graph = new
        {
            project = new { restore = new { projectName = name, projectPath = Path.Combine(Folder, "App.csproj") } },
            packageFolders = new Dictionary<string, object> { [Path.Combine(_root, "packages")] = new() },
            libraries = new Dictionary<string, object>
            {
                ["Acme.Crates/1.0.0"] = new { type = "package", path = "acme.crates/1.0.0" },
                ["Common/1.0.0"] = new { type = "project", path = inTheGraph, msbuildProject = inTheGraph },
            },
            targets = new Dictionary<string, object>
            {
                ["net10.0"] = new Dictionary<string, object> { ["Acme.Crates/1.0.0"] = new { type = "package" }, ["Common/1.0.0"] = new { type = "project" } },
            },
        };
        var assets = Write("app/obj/project.assets.json", System.Text.Json.JsonSerializer.Serialize(graph));
        RefsFile = Write("app/obj/Debug/net10.0/equantic.refs.txt", string.Join('\n', _references));
        Listed = [assets, Path.Combine(Folder, "App.csproj"), Path.Combine(_root, "packages"), "acme.crates/1.0.0", inTheGraph];
        if (!web) return;

        var marker = Path.Combine(Path.GetDirectoryName(PackageSource)!, "EqSourceLibrary.marker");
        var projects = Write("app/obj/Debug/net10.0/equantic.projects.txt", string.Join('\n', PackageAssembly, marker, LibraryAssembly, project));
        var sources = Write("app/obj/Debug/net10.0/equantic.sources.txt",
            $"app: {Path.Combine(Folder, "App.csproj")}\nsymbols: \n{File}\nproject: {project}\nsymbols: \ncompiled: {string.Join('\n', [PackSource, LibrarySource, .. others])}\n");
        var packs = Write("app/obj/Debug/net10.0/equantic.ref-sources.txt", Path.GetDirectoryName(PackSource)!);
        Write("app/obj/Debug/net10.0/equantic.eqc.rsp", string.Join('\n', Folder, Path.Combine(Folder, "wwwroot"), "--refs", RefsFile,
            "--projects", projects, "--project-assets", assets, "--assembly-name", name, "--sources", sources, "--ref-sources", packs));
        Listed = [.. Listed, projects, sources, packs, project, Path.Combine(Folder, "App.csproj"), File, project, PackSource, LibrarySource, Path.GetDirectoryName(PackSource)!];
    }

    /// <summary>The app's folder.</summary>
    public string Folder => Path.Combine(_root, "app");

    /// <summary>The page.</summary>
    public string File => Path.Combine(Folder, "Home.cs");

    public string RefsFile { get; }

    public string PackSource { get; }

    /// <summary>Another file of the pack, which no project compiles.</summary>
    public string PackNames { get; }

    public string PackAssembly { get; }

    public string PackageSource { get; }

    public string PackageAssembly { get; }

    public string LibrarySource { get; }

    public string LibraryAssembly { get; }

    /// <summary>Each path the lists hold, one a place it is written.</summary>
    public IReadOnlyList<string> Listed { get; }

    /// <summary>One more class library of the solution, in the folder <paramref name="at"/>, whose build compiled <paramref name="files"/>, each named
    /// from the one that holds the app's folder.</summary>
    public void References(string name, string at, params string[] files)
    {
        var project = Write($"{at}/{name}.csproj", "<Project />");
        var references = System.IO.File.ReadAllLines(RefsFile);
        var assembly = Path.Combine(_root, Path.Combine(at.Split('/')), "obj", "Debug", "net10.0", "ref", $"{name}.dll");
        Directory.CreateDirectory(Path.GetDirectoryName(assembly)!);
        var compiled = files.Select(file => Path.GetFullPath(Path.Combine([_root, .. file.Split('/')]))).ToList();
        var emitted = CSharpCompilation.Create(name, compiled.Select(file => CSharpSyntaxTree.ParseText(System.IO.File.ReadAllText(file))),
            references.Select(TestReferences.Of), new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary)).Emit(assembly);
        if (!emitted.Success) throw new InvalidOperationException(string.Join('\n', emitted.Diagnostics));

        System.IO.File.AppendAllLines(RefsFile, ["", assembly]);
        var lists = Path.GetDirectoryName(RefsFile)!;
        System.IO.File.AppendAllText(Path.Combine(lists, "equantic.projects.txt"), $"\n{assembly}\n{project}");
        System.IO.File.AppendAllText(Path.Combine(lists, "equantic.sources.txt"), $"project: {project}\nsymbols: \n{string.Join('\n', compiled)}\n");
        var assets = Path.Combine(Folder, "obj", "project.assets.json");
        var graph = System.Text.Json.Nodes.JsonNode.Parse(System.IO.File.ReadAllText(assets))!;
        var inTheGraph = Path.GetRelativePath(Folder, project);
        graph["libraries"]![$"{name}/1.0.0"] = new System.Text.Json.Nodes.JsonObject { ["type"] = "project", ["path"] = inTheGraph, ["msbuildProject"] = inTheGraph };
        graph["targets"]!["net10.0"]![$"{name}/1.0.0"] = new System.Text.Json.Nodes.JsonObject { ["type"] = "project" };
        System.IO.File.WriteAllText(assets, graph.ToJsonString());
    }

    /// <summary>The page with <paramref name="node"/> in it.</summary>
    public static string PageOf(string node) => Page.Replace("WHAT", node, StringComparison.Ordinal);

    /// <summary>The reference list as a build writes it once the app references <paramref name="assemblies"/> no more.</summary>
    public void NoLongerReferences(params string[] assemblies) => System.IO.File.WriteAllLines(RefsFile, _references.Except(assemblies));

    /// <summary>The response file of a build that writes no list of what each project compiled.</summary>
    public void SaysNoSources()
    {
        var response = Path.Combine(Path.GetDirectoryName(RefsFile)!, "equantic.eqc.rsp");
        var said = System.IO.File.ReadAllLines(response).ToList();
        said.RemoveRange(said.IndexOf("--sources"), 2);
        System.IO.File.WriteAllLines(response, said);
    }

    /// <summary>The reference list as a build writes it where the pack is a project of the same source tree, in the folder
    /// <paramref name="at"/>, and no package.</summary>
    public void TakesItsPackFromAProject(string at)
    {
        Write($"{at}/Acme.Icons.csproj", "<Project />");
        Write($"{at}/EqIconPack.marker", "");
        Write($"{at}/AcmeIcons.cs", System.IO.File.ReadAllText(PackSource));
        var built = Write($"{at}/bin/Debug/net10.0/Acme.Icons.dll", "");
        System.IO.File.Copy(PackAssembly, built, overwrite: true);
        System.IO.File.WriteAllLines(RefsFile, _references.Select(reference => reference == PackAssembly ? built : reference));
    }

    /// <summary>The app as one that keeps what it builds in <paramref name="at"/>, and the reference list a build writes there.</summary>
    public string KeepsWhatItBuildsIn(string at)
    {
        System.IO.File.Move(Path.Combine(Folder, "obj", "project.assets.json"), Write($"{at}/project.assets.json", ""), overwrite: true);
        return Write($"{at}/debug/equantic.refs.txt", System.IO.File.ReadAllText(RefsFile));
    }

    /// <summary>The manifest of a runtime whose core holds everything but <paramref name="entries"/>, each a module of its own.</summary>
    public string WritesARuntimeOf(params string[] entries) => Write("runtime/runtime.modules.json", System.Text.Json.JsonSerializer.Serialize(new
    {
        set = "0",
        core = Array.Empty<string>(),
        entries = entries.ToDictionary(entry => entry, entry => entry),
        imports = new Dictionary<string, string[]>(),
        capabilities = new Dictionary<string, object>(),
    }));

    /// <summary>Writes a file of the folder the app and what it references are in, and answers its path.</summary>
    public string Write(string at, string text)
    {
        var file = Path.Combine([_root, .. at.Split('/')]);
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        System.IO.File.WriteAllText(file, text);
        return file;
    }

    /// <summary>Every file and folder was last written a day ago, but for the class library's assemblies: they were built just now, after all of it was made. A question
    /// asked at once is then of files whose time says they have not changed.</summary>
    public void WasWrittenYesterday()
    {
        var yesterday = DateTime.UtcNow.AddDays(-1);
        foreach (var file in Directory.EnumerateFiles(_root, "*", SearchOption.AllDirectories)) System.IO.File.SetLastWriteTimeUtc(file, yesterday);
        foreach (var folder in Directory.EnumerateDirectories(_root, "*", SearchOption.AllDirectories)) Directory.SetLastWriteTimeUtc(folder, yesterday);
        WasBuilt();
    }

    /// <summary>The class library is built, and what it leaves out is left out.</summary>
    public void WasBuilt() => System.IO.File.SetLastWriteTimeUtc(LibraryAssembly, DateTime.UtcNow);

    public void Dispose() => Directory.Delete(_root, recursive: true);
}
