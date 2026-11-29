using System.Collections.Concurrent;
using System.Collections.Immutable;
using System.Runtime.CompilerServices;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using eQuantic.UI.Compiler.CodeGen.Extensions;
using eQuantic.UI.Compiler.Services;

namespace eQuantic.UI.Compiler.CodeGen;

/// <summary>
/// Whether a function reaches itself through what its body calls, directly or through other functions (#1991).
/// TypeScript infers a function's return from what it returns, and a return that depends on the function itself has
/// nothing to infer from: <c>tsc</c> gives it <c>any</c>, which the runtime's strict build refuses (TS7023, and
/// TS7022 for a local its result initializes). Such a function's twin declares the return C# declares, and every
/// other one leaves it to inference, which reads the value it returns right.
/// <para>
/// A call is followed into every method and local function with a body in source, in the compilation or in a
/// project it references. A local function is a function of its own: what its body calls is its own calls, not those
/// of the member around it. A lambda is not, since its body is part of what the function around it returns. A call
/// is found by its name, and only a name some function in source is declared with is bound, so the names a body
/// calls on the vocabulary or the BCL are never bound for this.
/// </para>
/// <para>
/// Each function's calls are read once a compilation, and reading them binds its body, which may be another file's:
/// the files read are kept beside the calls and noted again wherever the answer is taken, so a served eqc compiles a
/// module again when a save changes a body its answer walked (#1281).
/// </para>
/// </summary>
internal static class Recursion
{
    /// <summary>One call graph a compilation.</summary>
    private static readonly ConditionalWeakTable<Compilation, CallGraph> Graphs = new();

    /// <summary>Whether <paramref name="function"/>, a method or a local function, reaches itself through its calls.</summary>
    public static bool ReachesItself(IMethodSymbol function, Compilation compilation)
    {
        var graph = Graphs.GetValue(compilation, static c => new CallGraph(c));
        var start = Normalized(function);
        var seen = new HashSet<IMethodSymbol>(SymbolEqualityComparer.Default) { start };
        var pending = new Stack<IMethodSymbol>(graph.CallsOf(start));
        while (pending.TryPop(out var next))
        {
            if (SymbolEqualityComparer.Default.Equals(next, start)) return true;
            if (!seen.Add(next)) continue;
            foreach (var callee in graph.CallsOf(next)) pending.Push(callee);
        }
        return false;
    }

    /// <summary>The function a call reaches, as its declaration names it: an extension method called on its receiver
    /// is the method it was reduced from, a partial method is its implementation, and a generic one is its open
    /// definition, so a call with type arguments reaches the method that declares them.</summary>
    private static IMethodSymbol Normalized(IMethodSymbol method)
    {
        // The definition first: a constructed method knows no implementation part of its own.
        var declared = (method.ReducedFrom ?? method).OriginalDefinition;
        return declared.PartialImplementationPart ?? declared;
    }

    /// <summary>The functions one function calls, and the files reading them read.</summary>
    private sealed record Calls(IMethodSymbol[] Callees, string[] Read);

    /// <summary>The calls of each function of one compilation, read once each.</summary>
    private sealed class CallGraph(Compilation compilation)
    {
        private readonly ConcurrentDictionary<IMethodSymbol, Calls> _calls = new(SymbolEqualityComparer.Default);
        private readonly Lazy<HashSet<string>> _names = new(() => FunctionNames(compilation));

        public IMethodSymbol[] CallsOf(IMethodSymbol function)
        {
            var calls = _calls.GetOrAdd(function, ReadCalls);
            SourceReads.Note(calls.Read);
            return calls.Callees;
        }

        private Calls ReadCalls(IMethodSymbol function)
        {
            using var reads = SourceReads.Begin();
            var callees = new HashSet<IMethodSymbol>(SymbolEqualityComparer.Default);
            foreach (var reference in function.ReadDeclarations())
            {
                var declaration = reference.GetSyntax();
                var body = declaration switch
                {
                    MethodDeclarationSyntax method => (SyntaxNode?)method.Body ?? method.ExpressionBody,
                    LocalFunctionStatementSyntax local => (SyntaxNode?)local.Body ?? local.ExpressionBody,
                    _ => null,
                };
                if (body is null || compilation.ModelOf(declaration.SyntaxTree) is not { } model) continue;
                foreach (var name in body.DescendantNodes(node => node is not LocalFunctionStatementSyntax)
                             .OfType<SimpleNameSyntax>())
                {
                    if (!_names.Value.Contains(name.Identifier.ValueText)) continue;
                    // Every candidate where the call binds to none: an overload left open is still one it may make.
                    var info = model.GetSymbolInfo(name);
                    foreach (var candidate in info.Symbol is { } bound ? ImmutableArray.Create(bound) : info.CandidateSymbols)
                        if (candidate is IMethodSymbol
                            {
                                MethodKind: MethodKind.Ordinary or MethodKind.LocalFunction or MethodKind.ReducedExtension,
                            } called)
                            callees.Add(Normalized(called));
                }
            }
            return new Calls([.. callees], [.. reads.Files]);
        }

        /// <summary>Every name a method or a local function is declared with in source, in the compilation and in the
        /// projects it references: the only names a call this graph follows can be made by. They only narrow which
        /// names are bound, and a compilation's own functions are all among them, so they decide no answer.</summary>
        private static HashSet<string> FunctionNames(Compilation compilation)
        {
            var names = new HashSet<string>(StringComparer.Ordinal);
            var trees = compilation.SyntaxTrees.Concat(compilation.ReferencedCompilations().SelectMany(referenced => referenced.SyntaxTrees));
            foreach (var tree in trees)
            foreach (var node in tree.GetRoot().DescendantNodes())
            {
                if (node is MethodDeclarationSyntax method) names.Add(method.Identifier.ValueText);
                else if (node is LocalFunctionStatementSyntax local) names.Add(local.Identifier.ValueText);
            }
            return names;
        }
    }
}
