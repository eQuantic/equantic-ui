using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using eQuantic.UI.Compiler.CodeGen.Extensions;
using eQuantic.UI.Compiler.Services;

namespace eQuantic.UI.Compiler.CodeGen.Strategies.Statements;

/// <summary>
/// Where a block's local functions, and the constants they read, are written. C# has one scope, the block, and a local
/// function reads every variable of it. The lowering opens one more for each resource a <c>using</c> declaration names, the
/// <c>try</c> that holds what follows it, so a function goes at the top of the scope where the innermost of the variables it
/// reads is declared: at the block's top it read a name that only the <c>try</c> below it has.
/// <para>
/// Nothing calls it from outside that scope: a call before a variable the function reads is assigned is one C# refuses. A
/// constant is assigned before anything runs, so such a call is C# where it is one of those, and the constants a function
/// reads are written in front of the functions, as a <c>switch</c> writes its own (<see cref="SwitchBlock"/>).
/// </para>
/// </summary>
internal sealed class LocalFunctionScopes
{
    private readonly ILookup<int, StatementSyntax> _byScope;

    private LocalFunctionScopes(ILookup<int, StatementSyntax> byScope, IReadOnlyList<StatementSyntax> others) =>
        (_byScope, Others) = (byScope, others);

    /// <summary>The block's statements that stay where they are written, in the order of the source.</summary>
    public IReadOnlyList<StatementSyntax> Others { get; }

    /// <summary>What is written at the top of the scope open once <paramref name="held"/> of the block's resources are, in
    /// order: the constants first, which are all the block's, and its local functions.</summary>
    public IEnumerable<StatementSyntax> In(int held) => _byScope[held];

    public static LocalFunctionScopes Of(BlockSyntax block, ConversionContext context)
    {
        // The block of a lambda after a `?.` is a rebuilt copy, and what the model answers with stands in the one it was
        // copied from, which has the same statements in the same places.
        var source = context.SemanticHelper.Original(block) is BlockSyntax original ? original.Statements : block.Statements;
        var functions = source.Where(IsFunction).ToList();
        if (functions.Count == 0) return new(functions.ToLookup(_ => 0), block.Statements);

        var scopes = functions.ToDictionary(function => function, _ => 0);
        var constants = new HashSet<StatementSyntax>();
        if (source.Any(statement => UsingOf(statement) is not null) || source.SkipWhile(IsFunctionOrConstant).Any(IsConstant))
            Place(source, scopes, constants, context);

        var at = Enumerable.Range(0, source.Count).ToDictionary(index => source[index], index => block.Statements[index]);
        return new(
            source.Where(constants.Contains).Select(constant => (Statement: constant, Scope: 0))
                .Concat(functions.Select(function => (Statement: function, Scope: scopes[function])))
                .ToLookup(written => written.Scope, written => at[written.Statement]),
            source.Where(statement => !IsFunction(statement) && !constants.Contains(statement)).Select(statement => at[statement]).ToList());
    }

    /// <summary>The <c>using</c> declaration <paramref name="statement"/> is, behind the labels it may stand behind.</summary>
    public static LocalDeclarationStatementSyntax? UsingOf(StatementSyntax statement) =>
        Unlabelled(statement) is LocalDeclarationStatementSyntax declaration && declaration.UsingKeyword.IsKind(SyntaxKind.UsingKeyword)
            ? declaration
            : null;

    /// <summary>Settles the scope of each function of <paramref name="scopes"/>, and which <paramref name="constants"/> go in
    /// front of them.</summary>
    private static void Place(SyntaxList<StatementSyntax> block, Dictionary<StatementSyntax, int> scopes,
        HashSet<StatementSyntax> constants, ConversionContext context)
    {
        var called = new Dictionary<StatementSyntax, List<StatementSyntax>>();
        foreach (var function in scopes.Keys.ToList())
        {
            var calls = called[function] = [];
            foreach (var (declaration, statement) in Read(function, block, context))
                if (IsFunction(statement))
                {
                    if (statement != function) calls.Add(statement);
                }
                else if (IsConstant(statement)) constants.Add(statement);
                else scopes[function] = Math.Max(scopes[function], ScopeOf(declaration, statement, block));
        }

        // A function reads what the ones it calls do, through however many.
        for (var moved = true; moved;)
        {
            moved = false;
            foreach (var function in scopes.Keys.ToList())
                foreach (var other in called[function].Where(other => scopes[other] > scopes[function]))
                    (scopes[function], moved) = (scopes[other], true);
        }

        // One nothing stands in front of is assigned before any call of the block, and stays where it is, unless one that
        // moves is made of it.
        constants.ExceptWith(block.TakeWhile(IsFunctionOrConstant));
        for (var made = new Queue<StatementSyntax>(constants); made.TryDequeue(out var constant);)
            foreach (var (_, statement) in Read(constant, block, context))
                if (constants.Add(statement)) made.Enqueue(statement);
    }

    /// <summary>Where each variable and local function of the block <paramref name="statement"/> names is declared, and the
    /// statement of the block that declares it. What <c>nameof</c> names is text, and read by nothing.</summary>
    private static IEnumerable<(SyntaxNode Declaration, StatementSyntax Statement)> Read(StatementSyntax statement,
        SyntaxList<StatementSyntax> block, ConversionContext context) =>
        from name in statement.DescendantNodes(node => node is not InvocationExpressionSyntax invocation || !invocation.IsNameOf(context.SemanticModel))
            .OfType<SimpleNameSyntax>()
        let symbol = context.SemanticHelper.GetSymbol(name)
        where symbol is ILocalSymbol or IMethodSymbol { MethodKind: MethodKind.LocalFunction }
        from reference in symbol.OriginalDefinition.ReadDeclarations()
        let declaration = reference.GetSyntax()
        let declaring = block.FirstOrDefault(each => each.Span.Contains(declaration.Span))
        where declaring is not null && (declaring != statement || declaration == Unlabelled(statement))
        select (declaration, declaring);

    /// <summary>How many resources are held where <paramref name="declaration"/> declares its variable: those of every
    /// <c>using</c> before <paramref name="statement"/>, which holds it, and of its own the ones before it.</summary>
    private static int ScopeOf(SyntaxNode declaration, StatementSyntax statement, SyntaxList<StatementSyntax> block) =>
        block.TakeWhile(each => each != statement).Sum(each => UsingOf(each)?.Declaration.Variables.Count ?? 0)
            + (UsingOf(statement)?.Declaration.Variables.Count(variable => variable.Span.End < declaration.SpanStart) ?? 0);

    /// <summary>The statement <paramref name="statement"/> is, behind the labels it may stand behind.</summary>
    internal static StatementSyntax Unlabelled(StatementSyntax statement)
    {
        while (statement is LabeledStatementSyntax labeled) statement = labeled.Statement;
        return statement;
    }

    private static bool IsFunction(StatementSyntax statement) => Unlabelled(statement) is LocalFunctionStatementSyntax;

    private static bool IsConstant(StatementSyntax statement) => Unlabelled(statement) is LocalDeclarationStatementSyntax { IsConst: true };

    private static bool IsFunctionOrConstant(StatementSyntax statement) => IsFunction(statement) || IsConstant(statement);
}
