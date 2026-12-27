namespace eQuantic.UI.Compiler.CodeGen.Ir;

/// <summary>One <c>import { names } from "from";</c>. The names are whatever the emitter decided the
/// module needs, one taken under another name as <c>WebCamera as $WebCamera</c>; ordering them is the writer's.</summary>
public sealed record JsImport(IReadOnlyList<string> Names, string From)
{
    /// <summary><paramref name="imports"/> and <paramref name="more"/> as a module writes them: each module imported from once,
    /// where it first stood, with every name either of the two takes of it.</summary>
    internal static IReadOnlyList<JsImport> Merged(IEnumerable<JsImport> imports, IEnumerable<JsImport> more) =>
        imports.Concat(more)
            .GroupBy(import => import.From, StringComparer.Ordinal)
            .Select(same => same.Skip(1).Any()
                ? new JsImport(same.SelectMany(import => import.Names).Distinct(StringComparer.Ordinal).ToList(), same.Key)
                : same.Single())
            .ToList();
}

/// <summary>
/// A generated module: its imports, then its body. The body is still text — the classes the
/// builder lays out — and the imports are DATA, which is the point: what a module needs from the
/// runtime and from its siblings is the emitter's hardest decision, and a decision that comes out
/// as records can be asserted without parsing the file it ends up in.
/// </summary>
public sealed record JsModule(IReadOnlyList<JsImport> Imports, string Body)
{
    /// <summary>The statements the module runs as it loads, before anything its body declares can run: one a line, above the
    /// body (<see cref="AppCapabilities"/>).</summary>
    public IReadOnlyList<string> Opening { get; init; } = [];
}

/// <summary>The single writer of a module's text: the import lines, a blank line when there were
/// any, the statements it opens with and theirs, the body. An import with no names is not written — a
/// line that imports nothing is noise.</summary>
public static class JsModuleWriter
{
    public static string Write(JsModule module)
    {
        var builder = new System.Text.StringBuilder();
        foreach (var import in module.Imports)
        {
            if (import.Names.Count == 0) continue;
            builder.Append("import { ").Append(string.Join(", ", import.Names.OrderBy(name => name)))
                   .Append(" } from \"").Append(import.From).Append("\";\n");
        }
        if (builder.Length > 0) builder.Append('\n');
        foreach (var statement in module.Opening) builder.Append(statement).Append('\n');
        if (module.Opening.Count > 0) builder.Append('\n');
        return builder.Append(module.Body).ToString();
    }

    /// <summary>The line, counted from zero, the body starts on: the import lines above it, the
    /// statements the module opens with, and the blank line after each group. A source map recorded
    /// against the body moves down by this (#293).</summary>
    public static int BodyLine(JsModule module)
    {
        var imports = module.Imports.Count(import => import.Names.Count > 0);
        return (imports == 0 ? 0 : imports + 1) + (module.Opening.Count == 0 ? 0 : module.Opening.Count + 1);
    }
}
