using System.Text.RegularExpressions;
using eQuantic.UI.Compiler.CodeGen.Extensions;
using eQuantic.UI.Compiler.Services;
using Microsoft.CodeAnalysis;

namespace eQuantic.UI.Compiler.CodeGen;

/// <summary>
/// Each type declared in source whose twin's name a writer wrote into the module, once for every time it
/// wrote it, under that name (#830). A module's <c>./Order</c> is the module of the <c>Order</c> it
/// wrote, and the writer is the one that knows which: the app's own record, or a referenced project's
/// class of the same simple name. Mapped back from the name to every declaration the module's syntax
/// names under it, a cast of a null, a <c>default</c> and a delegate's type reached the referenced
/// project's <c>Order</c>, though none of them writes a reference to it, and the build compiled it for
/// the browser, where its server code was refused.
/// <para>
/// A writer that writes a name and records nothing leaves the name with more uses in the module than
/// writes on record, and the module's imports are then decided as they were before
/// (<see cref="Services.ReferencedNames"/>): a writer this does not know of costs precision, never a
/// type the module does write.
/// </para>
/// </summary>
internal sealed class WrittenTwins
{
    private readonly Dictionary<string, List<INamedTypeSymbol>> _written = new(StringComparer.Ordinal);

    /// <summary>The names of the runtime's twins a writer wrote, which a module imports from the runtime (#1989).</summary>
    private readonly HashSet<string> _runtime = new(StringComparer.Ordinal);

    /// <summary>Every twin's name a writer wrote, the source's and the runtime's: each one is a name the module
    /// imports or declares, or the browser meets a name nothing defines (#1989).</summary>
    public IEnumerable<string> Names => _written.Keys.Concat(_runtime);

    /// <summary>The types written under <paramref name="name"/>, one entry for each write.</summary>
    public IReadOnlyList<INamedTypeSymbol> Under(string name) =>
        _written.TryGetValue(name, out var written) ? written : [];

    /// <summary>Records one write of <paramref name="type"/>'s twin: by its symbol for a type of the source, and by its
    /// name for one the runtime provides.</summary>
    public void Wrote(INamedTypeSymbol? type)
    {
        if (type?.OriginalDefinition is not { } definition) return;
        if (!definition.Locations.Any(location => location.IsInSource))
        {
            if (definition.IsRuntimeProvided()) _runtime.Add(definition.TwinReference());
            return;
        }
        var name = definition.TwinReference();
        if (!_written.TryGetValue(name, out var written)) _written[name] = written = [];
        written.Add(definition);
    }

    /// <summary>
    /// The twin the module's class extends, when it is a type of the source: what has to be evaluated before the class is
    /// (<see cref="Services.ModuleFiles"/>, #2915). Null for a class with no base in the browser and for one over a class the
    /// runtime provides, which the runtime defines before any module of the build.
    /// </summary>
    public string? Base { get; private set; }

    /// <summary>Records the write of a class's base, <paramref name="written"/> as the class's header holds it.</summary>
    public void WroteBase(INamedTypeSymbol type, string? written)
    {
        Wrote(type, written);
        var name = type.OriginalDefinition.TwinReference();
        // An exception with no twin of its own is written under the runtime's exception base, which is no module.
        if (written is not null && type.OriginalDefinition.Locations.Any(location => location.IsInSource) && Uses(written, name) > 0)
            Base = name;
    }

    /// <summary>
    /// Records one write of the function <paramref name="function"/> of <paramref name="home"/>, a static class that
    /// crosses as functions (<see cref="StaticFunctions"/>): the module of the function is <c>./Prices$net</c>, and
    /// the type it means is the class that declares it, as a write of that class's own twin would say.
    /// </summary>
    public void WroteFunction(INamedTypeSymbol home, string function)
    {
        var definition = home.OriginalDefinition;
        if (!definition.Locations.Any(location => location.IsInSource))
        {
            _runtime.Add(function);
            return;
        }
        if (!_written.TryGetValue(function, out var written)) _written[function] = written = [];
        written.Add(definition);
    }

    /// <summary>
    /// Records what <paramref name="written"/>, a name or an annotation a writer built as text, writes of
    /// <paramref name="type"/>: each type of the source or of the runtime within it (its elements, its type
    /// arguments, what it is nested in) once for each use of its twin's name the text holds. A name two types of it
    /// share (<c>Pair&lt;App.Order, Domain.Order&gt;</c>) says nothing of which use is whose, so it is recorded for
    /// neither: its uses are left off the record, and the module's import of it is decided as before. Recorded for
    /// both, each use counted twice could match the uses of a writer that recorded nothing.
    /// </summary>
    public void Wrote(ITypeSymbol? type, string? written)
    {
        if (type is null || string.IsNullOrEmpty(written)) return;
        var named = new HashSet<INamedTypeSymbol>(SymbolEqualityComparer.Default);
        Collect(type, named);
        foreach (var twin in named.GroupBy(each => each.TwinReference(), StringComparer.Ordinal))
        {
            if (twin.Skip(1).Any()) continue;
            for (var use = Uses(written, twin.Key); use > 0; use--)
                Wrote(twin.First());
        }
    }

    /// <summary>The names a writer wrote for a type that none of <paramref name="isOfAProject"/>'s files declares: in a
    /// referenced project's module, the app's own classes it builds (#2967).</summary>
    public IReadOnlyList<string> DeclaredOutside(Func<string, bool> isOfAProject) =>
        _written.Where(written => written.Value.Any(type => type.ReadDeclarations()
                .Any(reference => !string.IsNullOrEmpty(reference.SyntaxTree.FilePath) && !isOfAProject(reference.SyntaxTree.FilePath))))
            .Select(written => written.Key).Order(StringComparer.Ordinal).ToList();

    public void Clear()
    {
        _written.Clear();
        _runtime.Clear();
        Base = null;
    }

    /// <summary>
    /// The twins' names a writer wrote into <paramref name="code"/>, a module's text without its imports, that the
    /// module neither imports nor declares (#1989): the browser would meet each one as a name nothing defines.
    /// </summary>
    public IReadOnlyList<string> Unimported(string code, string typeScript) =>
        Names.Distinct(StringComparer.Ordinal)
            .Where(name => Uses(code, name) > 0
                && !Regex.IsMatch(typeScript, $@"\bimport\s*(?:type\s*)?\{{[^}}]*(?<![\w$]){Regex.Escape(name)}(?![\w$])[^}}]*\}}")
                && !Regex.IsMatch(code, $@"\b(?:class|const|let|var|function|interface|type)\s+{Regex.Escape(name)}(?![\w$])"))
            .Order(StringComparer.Ordinal)
            .ToList();

    /// <summary>
    /// How many times <paramref name="code"/> uses <paramref name="name"/> as a name of its own: never as a
    /// member, after a dot. Everything else is counted, a string's text and a comment included, since a use
    /// counted that writes nothing only sends the module back to the imports it had before, where a use
    /// missed would let a write nobody recorded go uncounted. A spread (<c>...Order</c>) is a use.
    /// </summary>
    public static int Uses(string code, string name) =>
        Regex.Matches(QuotedNames.Replace(code, "''"), $@"(?<![\w$])(?<!(?<!\.\.)\.){Regex.Escape(name)}(?![\w$])").Count;

    /// <summary>
    /// A string literal that holds a name and nothing else (<c>'Order'</c>, <c>'App.Model.Order'</c>): a type's
    /// name as text, in a typeId or in an exception's chain, which is no use of the binding. Only such a literal
    /// is left out: in JavaScript a quote, a run of name characters and a quote can only be a literal, while a
    /// wider pattern could take the code between two literals for one, and miss a use.
    /// </summary>
    private static readonly Regex QuotedNames = new(@"'[\w.$]*'|""[\w.$]*""", RegexOptions.CultureInvariant);

    private static void Collect(ITypeSymbol type, HashSet<INamedTypeSymbol> named)
    {
        switch (type)
        {
            case IArrayTypeSymbol array:
                Collect(array.ElementType, named);
                return;
            case INamedTypeSymbol each:
                foreach (var argument in each.TypeArguments) Collect(argument, named);
                if (each.ContainingType is { } owner) Collect(owner, named);
                if (each.OriginalDefinition.Locations.Any(location => location.IsInSource) || each.OriginalDefinition.IsRuntimeProvided())
                    named.Add(each.OriginalDefinition);
                return;
        }
    }
}
