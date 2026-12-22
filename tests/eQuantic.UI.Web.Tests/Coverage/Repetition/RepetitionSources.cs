namespace eQuantic.UI.Web.Tests.Coverage.Repetition;

/// <summary>
/// The code whose repetition is measured, keyed by its path from the repository root with forward
/// slashes. Two sets, both HAND-WRITTEN: the runtime's TypeScript, and the C# the transpiled twins
/// come from.
/// <para>
/// The twins themselves (<c>shared/components/</c>, which a test writes) and the <c>*.generated.ts</c>
/// files are left out, with the specs and the fixtures: what they repeat comes from the C# they are
/// written from, and is measured and fixed there. The C# roster is the transpiler's own, read from
/// <see cref="SharedComponentTranspilationTests"/> and not listed a second time, so a project that
/// joins the twins joins the measure.
/// </para>
/// </summary>
public sealed class RepetitionSources(string root)
{
    private const string RuntimeSource = "src/eQuantic.UI.Runtime/src";

    public IReadOnlyDictionary<string, IReadOnlyList<CodeLine>> Read()
    {
        var files = new SortedDictionary<string, IReadOnlyList<CodeLine>>(StringComparer.Ordinal);
        foreach (var path in TypeScriptFiles())
            files[Relative(path)] = new TypeScriptCodeLines(Relative(path)).Read(File.ReadAllText(path));
        foreach (var path in CSharpFiles())
            files[Relative(path)] = new CSharpCodeLines().Read(File.ReadAllText(path));
        return files;
    }

    private IEnumerable<string> TypeScriptFiles() =>
        Directory.EnumerateFiles(Path.Combine(root, RuntimeSource), "*.ts", SearchOption.AllDirectories)
            .Where(path =>
            {
                var relative = Relative(path);
                return !relative.EndsWith(".spec.ts", StringComparison.Ordinal)
                    && !relative.EndsWith(".d.ts", StringComparison.Ordinal)
                    && !relative.EndsWith(".generated.ts", StringComparison.Ordinal)
                    && !relative.Contains("/__fixtures__/", StringComparison.Ordinal)
                    && !relative.StartsWith($"{RuntimeSource}/shared/components/", StringComparison.Ordinal);
            });

    private IEnumerable<string> CSharpFiles() =>
        SharedComponentTranspilationTests.SharedSources()
            .Concat(SharedComponentTranspilationTests.SharedModelSources())
            .Concat(SharedComponentTranspilationTests.EngineSources(root))
            .Select(Path.GetFullPath)
            .Distinct(StringComparer.Ordinal);

    private string Relative(string path) =>
        Path.GetRelativePath(root, path).Replace(Path.DirectorySeparatorChar, '/');
}
