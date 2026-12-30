using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using eQuantic.UI.Compiler.CodeGen.Extensions;
using eQuantic.UI.Compiler.Services;

namespace eQuantic.UI.Compiler.CodeGen.Strategies.Statements;

/// <summary>
/// Which scope of the lowered block each of its local functions is written in. C# has one scope, the block, and a local
/// function reads every variable of it. The lowering opens one more for each resource a <c>using</c> declaration names, the
/// <c>try</c> that holds what follows it, so a function goes where the innermost of the variables it reads is declared: at
/// the block's top it read a name that only the <c>try</c> below it has.
/// <para>
/// Nothing calls it from outside that scope: a call before a variable the function reads is assigned is one C# refuses.
/// </para>
/// </summary>
internal sealed class LocalFunctionScopes
{
    private readonly ILookup<int, LocalFunctionStatementSyntax> _byScope;

    private LocalFunctionScopes(ILookup<int, LocalFunctionStatementSyntax> byScope) => _byScope = byScope;

    /// <summary>The block's local functions that are written at the top of the scope open once
    /// <paramref name="held"/> of its resources are, in the order of the source.</summary>
    public IEnumerable<LocalFunctionStatementSyntax> In(int held) => _byScope[held];

    public static LocalFunctionScopes Of(BlockSyntax block, ConversionContext context)
    {
        var functions = block.Statements.OfType<LocalFunctionStatementSyntax>().ToList();
        if (functions.Count == 0 || !block.Statements.Any(IsUsing)) return new(functions.ToLookup(_ => 0));

        var scopes = functions.ToDictionary(function => function, _ => 0);
        var called = new Dictionary<LocalFunctionStatementSyntax, List<LocalFunctionStatementSyntax>>();
        foreach (var function in functions)
        {
            var calls = called[function] = [];
            foreach (var declaration in Read(function, context))
                if (declaration.AncestorsAndSelf().OfType<LocalFunctionStatementSyntax>().FirstOrDefault(scopes.ContainsKey) is { } other)
                {
                    if (other != function && declaration == other) calls.Add(other);
                }
                else if (block.Span.Contains(declaration.Span)) scopes[function] = Math.Max(scopes[function], ScopeOf(declaration, block));
        }
        // A function reads what the ones it calls do, through however many.
        for (var moved = true; moved;)
        {
            moved = false;
            foreach (var function in functions)
                foreach (var other in called[function].Where(other => scopes[other] > scopes[function]))
                    (scopes[function], moved) = (scopes[other], true);
        }
        return new(functions.ToLookup(function => scopes[function]));
    }

    /// <summary>Where each variable and local function <paramref name="function"/> names is declared. What <c>nameof</c>
    /// names is text, and read by nothing.</summary>
    private static IEnumerable<SyntaxNode> Read(LocalFunctionStatementSyntax function, ConversionContext context) =>
        function.DescendantNodes(node => node is not InvocationExpressionSyntax invocation || !invocation.IsNameOf(context.SemanticModel))
            .OfType<SimpleNameSyntax>()
            .Select(name => context.SemanticHelper.GetSymbol(name))
            .Where(symbol => symbol is ILocalSymbol or IMethodSymbol { MethodKind: MethodKind.LocalFunction })
            .SelectMany(symbol => symbol!.OriginalDefinition.ReadDeclarations())
            .Select(reference => reference.GetSyntax());

    /// <summary>How many resources are held where <paramref name="declaration"/> declares its variable: those of every
    /// <c>using</c> before its statement, and of its own the ones before it.</summary>
    private static int ScopeOf(SyntaxNode declaration, BlockSyntax block)
    {
        var held = 0;
        foreach (var statement in block.Statements)
        {
            var isIn = statement.Span.Contains(declaration.Span);
            if (IsUsing(statement))
                held += ((LocalDeclarationStatementSyntax)statement).Declaration.Variables.Count(variable => !isIn || variable.Span.End < declaration.SpanStart);
            if (isIn) break;
        }
        return held;
    }

    internal static bool IsUsing(StatementSyntax statement) =>
        statement is LocalDeclarationStatementSyntax declaration && declaration.UsingKeyword.IsKind(SyntaxKind.UsingKeyword);
}
