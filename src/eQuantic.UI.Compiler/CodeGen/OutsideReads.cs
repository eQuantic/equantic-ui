using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using eQuantic.UI.Compiler.CodeGen.Extensions;
using eQuantic.UI.Compiler.Services;

namespace eQuantic.UI.Compiler.CodeGen;

/// <summary>
/// Whether code may answer otherwise though the object it is part of holds the same (#2922): it reads a static the app's
/// code can change, the time, the culture or a random number, itself or through what it calls. A computed property that does
/// is no longer the answer that crossed, and a field that starts so is another on each side.
/// </summary>
internal sealed class OutsideReads(Compilation compilation)
{
    /// <summary>Of each member asked of so far, whether its own code reads what is outside its object, and what it calls.</summary>
    private readonly Dictionary<ISymbol, (bool IsRead, IReadOnlyList<ISymbol> Calls)> _outside = new(SymbolEqualityComparer.Default);

    /// <summary>Whether the code of <paramref name="member"/> does.</summary>
    public bool Of(ISymbol member) => AnyOf([member.OriginalDefinition]);

    /// <summary>Whether <paramref name="code"/> does.</summary>
    public bool In(SyntaxNode code)
    {
        if (compilation.ModelOf(code.SyntaxTree) is not { } model) return false;
        var calls = new List<ISymbol>();
        return ReadsIn(code, model, calls) || AnyOf(calls);
    }

    private bool AnyOf(IEnumerable<ISymbol> called)
    {
        // Every member it reaches is asked, each once: one that calls back is no answer of its own.
        var seen = new HashSet<ISymbol>(called, SymbolEqualityComparer.Default);
        var rest = new Queue<ISymbol>(seen);
        while (rest.TryDequeue(out var at))
        {
            if (!_outside.TryGetValue(at, out var known)) known = _outside[at] = Read(at);
            if (known.IsRead) return true;
            foreach (var next in known.Calls.Where(seen.Add)) rest.Enqueue(next);
        }

        return false;
    }

    private (bool IsRead, IReadOnlyList<ISymbol> Calls) Read(ISymbol member)
    {
        var calls = new List<ISymbol>();
        foreach (var declaration in member.ReadDeclarations().Select(reference => reference.GetSyntax()))
            if (compilation.ModelOf(declaration.SyntaxTree) is { } model && BrowserCode.BodiesOf(declaration).Any(body => ReadsIn(body, model, calls))) return (true, []);
        return (false, calls);
    }

    /// <summary>Whether <paramref name="code"/> itself reads it, and what it calls, put in <paramref name="calls"/>.</summary>
    private static bool ReadsIn(SyntaxNode code, SemanticModel model, List<ISymbol> calls)
    {
        if (Construction.Varies(code, model)) return true;
        foreach (var node in code.DescendantNodesAndSelf())
        {
            // What C# calls there with no name to say so is called all the same.
            calls.AddRange(CalledByCSharp.At(node, model).Select(CodeOf));
            switch (node is SimpleNameSyntax or BaseObjectCreationExpressionSyntax ? model.GetSymbolInfo(node).Symbol : null)
            {
                case IFieldSymbol { IsStatic: true, IsConst: false, IsReadOnly: false } or IPropertySymbol { IsStatic: true, SetMethod: not null }:
                    return true;
                case (IMethodSymbol or IPropertySymbol) and { } called:
                    calls.Add(CodeOf(called));
                    break;
            }
        }

        return false;
    }

    /// <summary>What holds the code a call of <paramref name="called"/> runs: the type, for a constructor nothing writes, whose
    /// code is the initializers of its members.</summary>
    private static ISymbol CodeOf(ISymbol called) => called switch
    {
        IMethodSymbol { MethodKind: MethodKind.Constructor, IsImplicitlyDeclared: true } => called.ContainingType.OriginalDefinition,
        IMethodSymbol { ReducedFrom: { } extension } => extension.OriginalDefinition,
        _ => called.OriginalDefinition,
    };
}
