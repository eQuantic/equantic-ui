namespace eQuantic.UI.Compiler.Services;

/// <summary>What <see cref="RuntimeSetBuild"/> builds the runtime's set from, and where it writes it (#2196): the bun that
/// bundles, the runtime's TypeScript, the core's entry (the boot) and the dev runtime's (the same boot with the dev loop
/// installed), what the library's twins belong to (<c>modules.generated.json</c>, written by the test that writes the
/// twins), the folder the set is written into (file by file, a file of the same bytes left as it was), where the entries
/// a build writes for the bundler are kept, the source tree the maps name their sources from, and, with
/// <c>--twin-maps</c>, the folder the twins' maps are in, the runtime's project's build output (#2164). Without it a twin's
/// map is read beside the twin, as a set built from a tree before #2164 has it, which is how a base commit's set is
/// measured. With <c>--compressed</c>, the folder each module's compressed copies are written into (#2338); without it the
/// set is written and nothing is compressed.</summary>
public sealed class RuntimeSetOptions
{
    private RuntimeSetOptions(string bunPath, string runtimeSource, string boot, string bootDev, string modulesFile,
        string outputDirectory, string scratch, string namesFrom, string? twinMaps, string? compressed)
    {
        BunPath = bunPath;
        RuntimeSource = runtimeSource;
        Boot = boot;
        BootDev = bootDev;
        ModulesFile = modulesFile;
        OutputDirectory = outputDirectory;
        Scratch = scratch;
        NamesFrom = namesFrom;
        TwinMaps = twinMaps;
        Compressed = compressed;
    }

    internal string BunPath { get; }
    internal string RuntimeSource { get; }
    internal string Boot { get; }
    internal string BootDev { get; }
    internal string ModulesFile { get; }
    internal string OutputDirectory { get; }
    internal string Scratch { get; }
    internal string NamesFrom { get; }
    internal string? TwinMaps { get; }
    internal string? Compressed { get; }

    private static readonly string[] Names =
        ["--bun", "--runtime-source", "--boot", "--boot-dev", "--modules", "--output", "--scratch", "--names-from", "--twin-maps",
            "--compressed"];

    /// <summary>The options a command line of <c>eqc runtime-set</c> holds: each of <c>--bun</c>, <c>--runtime-source</c>,
    /// <c>--boot</c>, <c>--boot-dev</c>, <c>--modules</c>, <c>--output</c>, <c>--scratch</c> and <c>--names-from</c>
    /// followed by its value, <c>--twin-maps</c> where the twins' maps are not beside them, and <c>--compressed</c> where the
    /// modules are compressed too.</summary>
    /// <exception cref="ArgumentException">An option is missing, or has no value after it.</exception>
    public static RuntimeSetOptions FromArguments(IReadOnlyList<string> arguments)
    {
        var values = new Dictionary<string, string>(StringComparer.Ordinal);
        for (var at = 0; at < arguments.Count; at++)
        {
            if (!Names.Contains(arguments[at])) throw new ArgumentException($"eqc runtime-set takes no {arguments[at]}.");
            if (at + 1 >= arguments.Count) throw new ArgumentException($"{arguments[at]} is handed no value.");
            values[arguments[at]] = arguments[++at];
        }
        string Value(string name) => values.GetValueOrDefault(name)
            ?? throw new ArgumentException($"eqc runtime-set is handed no {name}.");
        return new RuntimeSetOptions(Value("--bun"), Value("--runtime-source"), Value("--boot"), Value("--boot-dev"),
            Value("--modules"), Value("--output"), Value("--scratch"), Value("--names-from"), values.GetValueOrDefault("--twin-maps"),
            values.GetValueOrDefault("--compressed"));
    }
}
