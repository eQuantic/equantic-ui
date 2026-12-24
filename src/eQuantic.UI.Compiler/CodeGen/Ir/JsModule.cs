namespace eQuantic.UI.Compiler.CodeGen.Ir;

/// <summary>One <c>import { names } from "from";</c>. The names are whatever the emitter decided the
/// module needs; ordering them is the writer's.</summary>
public sealed record JsImport(IReadOnlyList<string> Names, string From)
{
    /// <summary>One that names nothing and is written all the same, <c>import "./Kid";</c>: the module is evaluated where the
    /// line stands, before the ones below it.</summary>
    internal static JsImport Evaluate(string from) => new([], from) { Evaluates = true };

    /// <summary>Whether the line is there for the module to be evaluated, whatever it names.</summary>
    internal bool Evaluates { get; private init; }

    /// <summary>Whether the import is a line of the module: one that names nothing is noise, unless it is there to evaluate.</summary>
    internal bool IsWritten => Evaluates || Names.Count > 0;
}

/// <summary>
/// A generated module: its imports, then its body. The body is still text — the classes the
/// builder lays out — and the imports are DATA, which is the point: what a module needs from the
/// runtime and from its siblings is the emitter's hardest decision, and a decision that comes out
/// as records can be asserted without parsing the file it ends up in.
/// </summary>
public sealed record JsModule(IReadOnlyList<JsImport> Imports, string Body);

/// <summary>The single writer of a module's text: the import lines, a blank line when there were
/// any, the body. An import that is not written (<see cref="JsImport.IsWritten"/>) leaves no line.</summary>
public static class JsModuleWriter
{
    public static string Write(JsModule module)
    {
        var builder = new System.Text.StringBuilder();
        foreach (var import in module.Imports)
        {
            if (!import.IsWritten) continue;
            if (import.Evaluates)
            {
                builder.Append("import \"").Append(import.From).Append("\";\n");
                continue;
            }
            builder.Append("import { ").Append(string.Join(", ", import.Names.OrderBy(name => name)))
                   .Append(" } from \"").Append(import.From).Append("\";\n");
        }
        if (builder.Length > 0) builder.Append('\n');
        return builder.Append(module.Body).ToString();
    }

    /// <summary>The line, counted from zero, the body starts on: the import lines above it and the
    /// blank line after them. A source map recorded against the body moves down by this (#293).</summary>
    public static int BodyLine(JsModule module)
    {
        var imports = module.Imports.Count(import => import.IsWritten);
        return imports == 0 ? 0 : imports + 1;
    }
}
