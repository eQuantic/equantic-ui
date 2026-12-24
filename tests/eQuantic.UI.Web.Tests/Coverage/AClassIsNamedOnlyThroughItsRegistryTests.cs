using System.Text.RegularExpressions;
using FluentAssertions;

namespace eQuantic.UI.Web.Tests.Coverage;

/// <summary>
/// A name that is shared (a class an atomic rule is drawn by, an id a paint server is declared under) is minted by the
/// registry that owns it, which compares the declaration it was minted for before it hands the name out (#1947). A hash
/// alone only proposes a name, so a lowering that writes <c>eq-</c> and a hash of its own declaration names a shared
/// thing the registry never saw, and two declarations that share a hash share the rule.
/// <para>
/// This test reads the sources of the web realizer and of the runtime and fails on a call to the hash outside the
/// registries (<see cref="Registries"/>), so a brush a later change adds (a fill as a layer, a shader) inherits the rule
/// or meets this test. The remaining calls are a LIST that may only shrink, each file with its count and the reason: the
/// ids a description, a tooltip, a panel or a table's cells are named by name an element of the page rather than a shared
/// definition, and are held by their own issue. The count stops a listed file quietly growing one more call.
/// </para>
/// </summary>
public class AClassIsNamedOnlyThroughItsRegistryTests
{
    private const string UpdateVariable = "EQ_UPDATE_SHARED_NAMES_BASELINE";

    /// <summary>The files that own a name: the atomic registries (C# and TypeScript) and the gradient id's first proposal,
    /// which the sink that holds the definitions owns.</summary>
    private static readonly string[] Registries =
    [
        "src/eQuantic.UI.Web/StyleAtomizer.cs",
        "src/eQuantic.UI.Web/WebRealizer.cs",
        "src/eQuantic.UI.Runtime/src/shared/style-atomizer.ts",
        "src/eQuantic.UI.Runtime/src/shared/tile-artwork.ts",
    ];

    /// <summary>
    /// Where a call to the hash is, in a source's text: the line numbers of the lines that call it, a comment or a
    /// definition left out. An instance, built over the text it reads.
    /// </summary>
    private sealed class HashCalls(string text, bool typeScript)
    {
        private static readonly Regex CSharp = new(@"\bStyleAtomizer\s*\.\s*(Hash|HashName|AtomicClass)\s*\(", RegexOptions.Compiled);
        private static readonly Regex TypeScript = new(@"(?<![\w.])(hashDeclaration|hashName|atomicClass)\s*\(", RegexOptions.Compiled);

        public List<(int Line, string Text)> Found()
        {
            var calls = new List<(int, string)>();
            var pattern = typeScript ? TypeScript : CSharp;
            var lines = text.Split('\n');
            for (var i = 0; i < lines.Length; i++)
            {
                var line = lines[i].TrimStart();
                if (line.StartsWith("//") || line.StartsWith('*') || line.StartsWith("/*")) continue;
                if (line.Contains("function hashDeclaration(") || line.Contains("function hashName(") || line.Contains("function atomicClass(")) continue;
                if (pattern.IsMatch(line)) calls.Add((i + 1, line.TrimEnd()));
            }
            return calls;
        }
    }

    [Fact]
    public void ANameIsMintedOutsideItsRegistryOnlyWhereTheBaselineSaysWhy()
    {
        var found = Scan();
        if (Environment.GetEnvironmentVariable(UpdateVariable) == "1") Regenerate(found);
        var committed = Committed();

        var unlisted = found.Where(file => !committed.ContainsKey(file.Key) || file.Value.Count > committed[file.Key].Count).ToList();
        Assert.True(unlisted.Count == 0,
            "A shared name is minted by the registry that owns it (StyleSink and the runtime's own mint for a class, "
            + "GradientSink and the runtime's GradientRegistry for a paint server's id): ask it for the name instead of hashing "
            + "a declaration, or two declarations that share a hash share a rule (#1947). If this is an element's id and not a "
            + "shared definition, add the file to the baseline BY HAND with its count and the reason:\n  "
            + string.Join("\n  ", unlisted.SelectMany(file => file.Value.Select(call => $"{file.Key}:{call.Line}  {call.Text}"))));

        var stale = committed.Where(entry => !found.TryGetValue(entry.Key, out var calls) || calls.Count < entry.Value.Count)
            .Select(entry => entry.Key).OrderBy(key => key, StringComparer.Ordinal).ToList();
        Assert.True(stale.Count == 0,
            $"{stale.Count} entry(ies) name fewer calls than the baseline says: regenerate ({UpdateVariable}=1) so the list "
            + "shrinks on record. Regenerating is for a REMOVAL: it keeps every reason already written and never adds an entry:\n  "
            + string.Join("\n  ", stale));

        var unexplained = committed.Where(entry => entry.Value.Reason.Length == 0).Select(entry => entry.Key).ToList();
        Assert.True(unexplained.Count == 0,
            "A baseline entry with no reason is an exemption nobody decided:\n  " + string.Join("\n  ", unexplained));
    }

    /// <summary>The instrument in the condition it exists for: a lowering that names a class from its own hash is
    /// found, with its line, and the registry's own definitions and the comments that talk about it are not.</summary>
    [Fact]
    public void ACallToTheHashIsFoundWithItsLine_AndADefinitionOrAComment_IsNot()
    {
        var typeScript = string.Join('\n',
            "// the hash: hashDeclaration(text) names it",
            "export function hashDeclaration(text: string): string {",
            "  return text;",
            "}",
            "const named = `eq-${hashDeclaration(declaration)}`;",
            "const probed = atomicClass(state, 1);",
            "const read = isAtomicClass(cls);",
            "const proposed = `eq-${hashName(state, 0)}`;");
        new HashCalls(typeScript, typeScript: true).Found().Select(call => call.Line).Should().Equal(5, 6, 8);

        var csharp = string.Join('\n',
            "/// <see cref=\"StyleAtomizer.Hash\"/> and StyleAtomizer.Hash(text)",
            "var id = $\"eq-tip-{StyleAtomizer.Hash(words)}\";",
            "var name = StyleAtomizer.AtomicClass(state, 0);",
            "var proposed = $\"eq-{StyleAtomizer.HashName(state, 0)}\";");
        new HashCalls(csharp, typeScript: false).Found().Select(call => call.Line).Should().Equal(2, 3, 4);
    }

    /// <summary>The scan reads the sources it is about, or the test above asks about nothing and passes.</summary>
    [Fact]
    public void TheScan_ReadsTheRegistriesAndTheLoweringsItGuards()
    {
        var root = RepoRoot();
        foreach (var registry in Registries) File.Exists(Path.Combine(root, registry)).Should().BeTrue(registry);
        Sources(root).Count().Should().BeGreaterThan(100, "the web realizer and the runtime are many files");
    }

    private static IEnumerable<string> Sources(string root)
    {
        static bool Built(string path) => path.Contains("/obj/") || path.Contains("/bin/") || path.Contains("/node_modules/");
        var web = Directory.EnumerateFiles(Path.Combine(root, "src", "eQuantic.UI.Web"), "*.cs", SearchOption.AllDirectories);
        var runtime = Directory.EnumerateFiles(Path.Combine(root, "src", "eQuantic.UI.Runtime", "src"), "*.ts", SearchOption.AllDirectories)
            .Where(path => !path.EndsWith(".spec.ts", StringComparison.Ordinal));
        return web.Concat(runtime).Where(path => !Built(path.Replace('\\', '/')));
    }

    private static SortedDictionary<string, List<(int Line, string Text)>> Scan()
    {
        var root = RepoRoot();
        var found = new SortedDictionary<string, List<(int Line, string Text)>>(StringComparer.Ordinal);
        foreach (var path in Sources(root))
        {
            var relative = Path.GetRelativePath(root, path).Replace('\\', '/');
            if (Registries.Contains(relative)) continue;
            var calls = new HashCalls(File.ReadAllText(path), path.EndsWith(".ts", StringComparison.Ordinal)).Found();
            if (calls.Count > 0) found[relative] = calls;
        }
        return found;
    }

    private static Dictionary<string, (int Count, string Reason)> Committed()
    {
        var committed = new Dictionary<string, (int, string)>(StringComparer.Ordinal);
        foreach (var line in File.ReadAllLines(BaselinePath()))
        {
            if (line.Length == 0 || line.StartsWith('#')) continue;
            var fields = line.Split("  ", 3, StringSplitOptions.TrimEntries);
            committed[fields[0]] = (int.Parse(fields[1]), fields.Length > 2 ? fields[2] : "");
        }
        return committed;
    }

    /// <summary>Rewrites the list with the counts that still stand, each reason as written. It never ADDS an entry: a file
    /// that newly calls the hash has no reason anybody wrote.</summary>
    private static void Regenerate(SortedDictionary<string, List<(int Line, string Text)>> found)
    {
        var lines = File.ReadAllLines(BaselinePath());
        var kept = lines.Where(line => line.Length > 0 && !line.StartsWith('#')).Select(line =>
        {
            var fields = line.Split("  ", 3, StringSplitOptions.TrimEntries);
            return found.TryGetValue(fields[0], out var calls)
                ? $"{fields[0]}  {Math.Min(calls.Count, int.Parse(fields[1]))}  {(fields.Length > 2 ? fields[2] : "")}"
                : null;
        }).OfType<string>();
        File.WriteAllText(BaselinePath(), string.Join("\n", lines.TakeWhile(line => line.StartsWith('#')).Concat(kept)) + "\n");
    }

    private static string BaselinePath() => Path.Combine(
        RepoRoot(), "tests", "eQuantic.UI.Web.Tests", "Coverage", "shared-names.baseline.txt");

    private static string RepoRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "eQuantic.UI.sln")))
            directory = directory.Parent;
        return directory?.FullName ?? throw new InvalidOperationException("repository root not found");
    }
}
