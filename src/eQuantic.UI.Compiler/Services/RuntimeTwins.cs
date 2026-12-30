using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace eQuantic.UI.Compiler.Services;

/// <summary>
/// The runtime's twins of the SDK's own C#: the libraries the runtime transpiles and embeds under
/// <c>src/eQuantic.UI.Runtime/src/shared/components</c>, and how they are transpiled. The modules are committed and
/// pinned by the Web suite; their maps are a build output (#2164), written by the build that composes the served
/// runtime's map with them. Both read this one place, so the build writes the bytes the pinned modules were made
/// with: the same sources, parsed and bound the same way, through the same compiler settings.
/// </summary>
public static class RuntimeTwins
{
    /// <summary>
    /// The folders of Primitives the runtime transpiles. An app reaches their types as metadata, and their
    /// <c>[TwinIsTranspiled]</c> mark is how its build tells a transpiled twin from a hand-written one, which
    /// <c>TwinIsTranspiledTests</c> holds every type of them to (#1993).
    /// </summary>
    public static readonly IReadOnlyList<string> TranspiledPrimitivesFolders = ["Forms", "Elements", "Sorting", "Gestures", "Motion", "Focus", "Anchoring", "Visibility", "Scrolling"];

    /// <summary>The engines, each its own assembly, transpiled whole: the code editor's, the spreadsheet's and the mask's.</summary>
    private static readonly string[] Engines = ["eQuantic.UI.Code", "eQuantic.UI.Sheet", "eQuantic.UI.Masking"];

    /// <summary>The libraries the runtime provides, each its directory: the components, the charts and the spreadsheets.</summary>
    private static readonly string[] Libraries = ["eQuantic.UI.Components", "eQuantic.UI.Charts", "eQuantic.UI.Spreadsheets"];

    /// <summary>The global usings <c>&lt;ImplicitUsings&gt;</c> writes for a project of <c>Microsoft.NET.Sdk</c>, all seven.</summary>
    public const string ImplicitUsings =
        "global using System;\nglobal using System.Collections.Generic;\nglobal using System.IO;\n"
        + "global using System.Linq;\nglobal using System.Net.Http;\nglobal using System.Threading;\n"
        + "global using System.Threading.Tasks;";

    /// <summary>The engines' sources under <paramref name="srcRoot"/>, every folder of each, less what a build writes.</summary>
    public static IEnumerable<string> EngineSources(string srcRoot) =>
        Engines
            .SelectMany(project => Directory.GetFiles(Path.Combine(srcRoot, project), "*.cs", SearchOption.AllDirectories))
            .Where(path => !path.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}")
                && !path.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}"));

    /// <summary>The pure model the components are written against: the engines and the transpiled folders of Primitives.</summary>
    public static IReadOnlyList<string> ModelSources(string srcRoot) =>
        EngineSources(srcRoot)
            .Concat(TranspiledPrimitivesFolders.SelectMany(folder =>
                Directory.GetFiles(Path.Combine(srcRoot, "eQuantic.UI.Primitives", folder), "*.cs")))
            .OrderBy(path => path, StringComparer.Ordinal)
            .ToArray();

    /// <summary>The libraries' sources: each library IS its directory, so a component added to one is the whole ceremony.</summary>
    public static IReadOnlyList<string> LibrarySources(string srcRoot) =>
        Libraries
            .SelectMany(project => Directory.GetFiles(Path.Combine(srcRoot, project), "*.cs"))
            .OrderBy(path => path, StringComparer.Ordinal)
            .ToArray();

    /// <summary>Every source the runtime's twins are transpiled from, the model first, as they are compiled.</summary>
    public static IReadOnlyList<string> Sources(string srcRoot) => [.. ModelSources(srcRoot), .. LibrarySources(srcRoot)];

    /// <summary>Where the twins are committed, each library module embedded in the runtime.</summary>
    public static string ModulesDirectory(string srcRoot) =>
        Path.Combine(srcRoot, "eQuantic.UI.Runtime", "src", "shared", "components");

    /// <summary>
    /// What a browser can do (#2340), as the runtime's own source declares it (<c>CAPABILITIES</c>, in
    /// <c>standalone-modules.ts</c>): each interface of the SDK, the module that answers it and the class in it.
    /// </summary>
    public static IReadOnlyList<BrowserCapability> BrowserCapabilities(string srcRoot)
    {
        var file = Path.Combine(srcRoot, "eQuantic.UI.Runtime", "src", "standalone-modules.ts");
        var source = File.ReadAllText(file);
        var declared = source.IndexOf("export const CAPABILITIES", StringComparison.Ordinal);
        var capabilities = declared < 0 ? [] : DeclaredCapability.Matches(source, declared)
            .Select(match => new BrowserCapability(match.Groups[1].Value, match.Groups[2].Value, match.Groups[3].Value))
            .ToList();
        return capabilities.Count > 0 ? capabilities
            : throw new InvalidOperationException($"{file} declares no CAPABILITIES, so no page could ask a browser for anything.");
    }

    private static readonly Regex DeclaredCapability =
        new(@"^  (I\w+): \['([^']+)', '(\w+)'\],$", RegexOptions.Multiline | RegexOptions.CultureInvariant);

    /// <summary>The trees of <see cref="Sources"/>, each read and parsed with C#'s defaults, as the pins were made.</summary>
    public static IReadOnlyList<SyntaxTree> Trees(string srcRoot) =>
        Sources(srcRoot).Select(path => CSharpSyntaxTree.ParseText(File.ReadAllText(path), path: path)).ToArray();

    /// <summary>The implicit usings' tree, which every compilation of the twins carries beside the sources.</summary>
    public static SyntaxTree ImplicitUsingsTree(CSharpParseOptions? options = null) =>
        CSharpSyntaxTree.ParseText(ImplicitUsings, options, "GlobalUsings.g.cs");

    /// <summary>The compilation the twins are bound in: <paramref name="trees"/> against <paramref name="references"/>.</summary>
    public static CSharpCompilation Compilation(IEnumerable<SyntaxTree> trees, IEnumerable<MetadataReference> references) =>
        CSharpCompilation.Create("SharedComponents", trees, references,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable));

    /// <summary>
    /// The compiler the twins are written by, over <paramref name="compilation"/>. Not authoritative, deliberately: the
    /// library's own sources are compiled with its assemblies among the references, so a file being compiled is source
    /// while what it depends on resolves from metadata, and a model that cannot bind every call keeps the name
    /// heuristics. Each module carries its map, its sources named from <paramref name="srcRoot"/> and its paths read
    /// from <see cref="ModulesDirectory"/>, where the module is, wherever the map is written.
    /// </summary>
    public static ComponentCompiler Compiler(Compilation compilation, string srcRoot)
    {
        var compiler = new ComponentCompiler
        {
            SymbolsAreAuthoritative = false,
            SourceMaps = SourceMapMode.External,
            SourceRoot = srcRoot,
            SourceMapDirectory = ModulesDirectory(srcRoot),
            // The library asks for capabilities too (a banner for IConsent, an upload for IFilePicker), and it is written
            // before the manifest that says what a browser answers: the list the manifest is written with says it.
            Capabilities = BrowserCapabilities(srcRoot)
                .ToDictionary(capability => capability.Interface, capability => capability.Realization, StringComparer.Ordinal),
        };
        compiler.SetProjectCompilation(compilation);
        return compiler;
    }
}
