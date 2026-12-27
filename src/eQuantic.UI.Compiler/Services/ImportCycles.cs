namespace eQuantic.UI.Compiler.Services;

/// <summary>
/// The modules that import each other, directly or through others: each set of them is one whose members all reach all the
/// others, so a browser that loads one loads every one, and evaluates them in an order that depends on which it met first.
/// </summary>
internal static class ImportCycles
{
    /// <summary>
    /// The sets of two modules or more among <paramref name="imports"/>, each module's name with the names it imports, every one
    /// of which is a key. A module that stands in no cycle is in none of them.
    /// </summary>
    /// <remarks>Tarjan's, with a stack of its own in place of the call stack: an app's modules can stand in a chain as long as the
    /// app, and a recursion as deep as that ends the process.</remarks>
    public static IReadOnlyList<IReadOnlyCollection<string>> Of(IReadOnlyDictionary<string, IReadOnlyCollection<string>> imports)
    {
        var cycles = new List<IReadOnlyCollection<string>>();
        var met = new Dictionary<string, int>(StringComparer.Ordinal);
        var earliest = new Dictionary<string, int>(StringComparer.Ordinal);
        var open = new Stack<string>();
        var isOpen = new HashSet<string>(StringComparer.Ordinal);
        var walk = new Stack<(string Module, IEnumerator<string> Left)>();

        void Enter(string module)
        {
            met[module] = earliest[module] = met.Count;
            open.Push(module);
            isOpen.Add(module);
            walk.Push((module, imports[module].GetEnumerator()));
        }

        foreach (var start in imports.Keys)
        {
            if (met.ContainsKey(start)) continue;
            Enter(start);
            while (walk.TryPeek(out var step))
            {
                var (module, left) = step;
                if (left.MoveNext())
                {
                    if (!met.TryGetValue(left.Current, out var at)) Enter(left.Current);
                    else if (isOpen.Contains(left.Current)) earliest[module] = Math.Min(earliest[module], at);
                    continue;
                }
                walk.Pop();
                left.Dispose();
                if (walk.TryPeek(out var importer))
                    earliest[importer.Module] = Math.Min(earliest[importer.Module], earliest[module]);
                if (earliest[module] != met[module]) continue;
                // The first of its set the walk met: everything opened since is what it reaches and what reaches it.
                var set = new HashSet<string>(StringComparer.Ordinal);
                string closed;
                do
                {
                    closed = open.Pop();
                    isOpen.Remove(closed);
                    set.Add(closed);
                }
                while (closed != module);
                if (set.Count > 1) cycles.Add(set);
            }
        }
        return cycles;
    }
}
