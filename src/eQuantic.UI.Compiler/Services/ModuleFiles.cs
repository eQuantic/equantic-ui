namespace eQuantic.UI.Compiler.Services;

/// <summary>
/// The files the modules of a build are written to, so that a class is evaluated after the one it extends, whichever module a
/// page names first (#2915). <c>class Circle extends Shape</c> reads <c>Shape</c> as its module is evaluated, and a browser
/// evaluates what a module imports before the module: where <c>Shape</c>'s own code makes a <c>Circle</c>, each imports the
/// other, and the page that names <c>Shape</c> first has <c>Circle</c> evaluated before there is a <c>Shape</c>, and does not
/// load.
/// <para>
/// A module that stands in no such cycle is the file it always was. Modules that import each other AND hold a class and its
/// base are written as a GROUP: each one's text in a file of its own (<c>Shape.own</c>), one file that names them all, bases
/// first (<c>Circle.order</c>, named by the first of them), and under each module's own name a file that asks for the order and
/// hands the module on. So every way into the group goes by the order, and what is evaluated is a base and then what extends it.
/// Inside the group a class takes its base from the base's own file, and every other module of the group through the order,
/// which has no code of its own: a name it hands on is read when the code that uses it runs, and by then every class of the
/// group is there.
/// </para>
/// <para>
/// ONLY AN <c>extends</c> COUNTS. A constant is written where it is read, every other static starts on its first use
/// (<see cref="CodeGen.TypeInitializer"/>), and what a class says of itself (its type's name, its interfaces) is text, so
/// nothing else a module writes reads another as it is evaluated, and a cycle with no class and its base in it is left as it
/// is. A group costs a page nothing it did not load already: modules that import each other are loaded together or not at all.
/// </para>
/// </summary>
public static class ModuleFiles
{
    /// <summary>What a module's own text is named by where another file has its name.</summary>
    private const string Own = ".own";

    /// <summary>What the file that evaluates a group is named by, after the group's first module.</summary>
    private const string Order = ".order";

    /// <summary>
    /// The files of <paramref name="modules"/>, in the order the modules were given: each module's, and those of the groups.
    /// </summary>
    /// <param name="modules">Every module the build writes, each named once.</param>
    /// <param name="bundler">What reads which imports are of a value, where the modules are TypeScript: bun leaves out an
    /// import only an annotation names, so a cycle closed by one is no cycle the browser meets, and taken for one it would
    /// have a page load what it does not use. Null reads every import as one of a value, which is what a module of
    /// JavaScript holds.</param>
    public static IReadOnlyList<ModuleFile> Of(IReadOnlyList<CompilationResult> modules, ModuleBundler? bundler = null)
    {
        var groups = Groups(modules, bundler);
        var files = new List<ModuleFile>();
        foreach (var module in modules)
        {
            if (!groups.TryGetValue(module.ComponentName, out var group))
            {
                files.Add(new ModuleFile(module.ComponentName, module.TypeScript, MapOf(module)));
                continue;
            }
            files.Add(new ModuleFile(module.ComponentName + Own, SiblingImports.Rewritten(module.TypeScript, imported =>
                    imported == module.Base && group.Holds(imported) ? imported + Own
                    : group.Holds(imported) ? group.File
                    : imported),
                MapOf(module)));
            files.Add(new ModuleFile(module.ComponentName,
                $"import \"./{group.File}\";\nexport * from \"./{module.ComponentName}{Own}\";\n", SourceMap: null));
            if (group.BasesFirst[0] == module.ComponentName)
                files.Add(new ModuleFile(group.File,
                    string.Concat(group.BasesFirst.Select(name => $"export * from \"./{name}{Own}\";\n")), SourceMap: null));
        }
        return files;
    }

    /// <summary>
    /// <paramref name="names"/> with each class after the one it extends, where both are among them, and otherwise in the
    /// order given. <paramref name="baseOf"/> answers the name of a module's base, or null.
    /// </summary>
    public static IReadOnlyList<string> BasesFirst(IEnumerable<string> names, Func<string, string?> baseOf)
    {
        var given = names.ToList();
        var among = given.ToHashSet(StringComparer.Ordinal);
        var ordered = new List<string>();
        var placed = new HashSet<string>(StringComparer.Ordinal);
        foreach (var name in given)
        {
            var chain = new Stack<string>();
            for (var current = name; current is not null && among.Contains(current) && placed.Add(current); current = baseOf(current))
                chain.Push(current);
            ordered.AddRange(chain);
        }
        return ordered;
    }

    /// <summary>The modules written as a group, and the file that evaluates it.</summary>
    private sealed record Group(IReadOnlyList<string> BasesFirst, string File)
    {
        private readonly HashSet<string> _members = BasesFirst.ToHashSet(StringComparer.Ordinal);

        public bool Holds(string module) => _members.Contains(module);
    }

    private static Dictionary<string, Group> Groups(IReadOnlyList<CompilationResult> modules, ModuleBundler? bundler)
    {
        var bases = modules.ToDictionary(module => module.ComponentName, module => module.Base, StringComparer.Ordinal);
        var texts = modules.ToDictionary(module => module.ComponentName, module => module.TypeScript, StringComparer.Ordinal);
        bool HoldsAClassAndItsBase(IReadOnlyCollection<string> cycle) => cycle.Any(name => bases[name] is { } extended && cycle.Contains(extended));

        var cycles = ImportCycles.Of(texts.ToDictionary(module => module.Key,
                module => (IReadOnlyCollection<string>)SiblingImports.Of(module.Value).Where(texts.ContainsKey).ToHashSet(StringComparer.Ordinal), StringComparer.Ordinal))
            .Where(HoldsAClassAndItsBase).ToList();
        // Read by bun only where the import lines close such a cycle, which few apps' do.
        if (bundler is not null && cycles.Count > 0)
        {
            var read = bundler.ValueImports(cycles.SelectMany(cycle => cycle).ToDictionary(name => name, name => texts[name], StringComparer.Ordinal));
            cycles = ImportCycles.Of(read.ToDictionary(module => module.Key,
                    module => (IReadOnlyCollection<string>)module.Value.Where(specifier => specifier.StartsWith("./", StringComparison.Ordinal))
                        .Select(specifier => specifier[2..]).Where(read.ContainsKey).ToHashSet(StringComparer.Ordinal), StringComparer.Ordinal))
                .Where(HoldsAClassAndItsBase).ToList();
        }

        var groups = new Dictionary<string, Group>(StringComparer.Ordinal);
        foreach (var cycle in cycles)
        {
            // By name, so the same modules are written the same way whatever order the build compiled them in.
            var ordered = BasesFirst(cycle.Order(StringComparer.Ordinal), name => bases[name]);
            var group = new Group(ordered, ordered[0] + Order);
            foreach (var name in cycle) groups[name] = group;
        }
        return groups;
    }

    private static string? MapOf(CompilationResult module) => string.IsNullOrEmpty(module.SourceMap) ? null : module.SourceMap;
}
