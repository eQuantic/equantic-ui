using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using eQuantic.UI.Compiler.CodeGen.Extensions;
using eQuantic.UI.Compiler.CodeGen.Ir;
using eQuantic.UI.Compiler.Services;

namespace eQuantic.UI.Compiler.CodeGen.Strategies.Statements;

/// <summary>
/// Where a block's local functions are written, and the variables they need there. C# has one scope, the block, and a local
/// function names every variable of it. The lowering opens one more for each resource a <c>using</c> declaration names, the
/// <c>try</c> that holds what follows it, so a function goes at the top of the scope where the innermost of the variables it
/// names is declared: at the block's top it read a name that only the <c>try</c> below it has.
/// <para>
/// C# refuses a call before a variable the function READS is assigned, so what is called from outside that scope, or ahead of
/// a variable's declaration, names it in one of two ways, and the block declares it in front of its functions for both. A
/// constant is assigned before anything runs, and its declaration moves there. A variable the function writes
/// (<c>Set(); int n = 1; … void Set() => n = 5;</c>) is declared there, holding its type's zero, and assigned where the
/// source declares it, as a <c>switch</c> writes the ones its sections share (<see cref="SwitchBlock"/>).
/// </para>
/// </summary>
internal sealed class LocalFunctionScopes
{
    private readonly ILookup<int, StatementSyntax> _byScope;

    private LocalFunctionScopes(ILookup<int, StatementSyntax> byScope, IReadOnlyList<StatementSyntax> others, IReadOnlyList<JsStatement> variables) =>
        (_byScope, Others, Variables) = (byScope, others, variables);

    /// <summary>The variables declared in front of everything the block holds.</summary>
    public IReadOnlyList<JsStatement> Variables { get; }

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
        if (functions.Count == 0) return new(functions.ToLookup(_ => 0), block.Statements, []);

        var named = functions.ToDictionary(function => function, function => Named(function, source, context).ToList());
        var calls = functions.SelectMany(function => named[function].Where(each => IsFunction(each.Statement)),
            (caller, each) => (Caller: caller, Called: each.Statement)).ToList();
        var ahead = Ahead(source, named, calls, context);

        // A function names what the ones it calls do, through however many.
        var scopes = functions.ToDictionary(function => function, function => named[function]
            .Where(each => !IsFunction(each.Statement) && (!ahead.Contains(each.Statement) || IsResource(each.Declaration, each.Statement)))
            .Select(each => ScopeOf(each.Declaration, each.Statement, source)).DefaultIfEmpty(0).Max());
        Settle(calls, (caller, called) =>
        {
            if (scopes[called] <= scopes[caller]) return false;
            scopes[caller] = scopes[called];
            return true;
        });

        var at = Enumerable.Range(0, source.Count).ToDictionary(index => source[index], index => block.Statements[index]);
        var assigned = source.Where(statement => ahead.Contains(statement) && !IsConstant(statement)).Select(statement => Unlabelled(at[statement])).ToList();
        context.DeclaredAhead.UnionWith(assigned);
        return new(
            source.Where(statement => IsConstant(statement) && ahead.Contains(statement)).Select(constant => (Statement: constant, Scope: 0))
                .Concat(functions.Select(function => (Statement: function, Scope: scopes[function])))
                .ToLookup(written => written.Scope, written => at[written.Statement]),
            source.Where(statement => !IsFunction(statement) && !(IsConstant(statement) && ahead.Contains(statement))).Select(statement => at[statement]).ToList(),
            Declared(assigned, context));
    }

    /// <summary>The <c>using</c> declaration <paramref name="statement"/> is, behind the labels it may stand behind.</summary>
    public static LocalDeclarationStatementSyntax? UsingOf(StatementSyntax statement) =>
        Unlabelled(statement) is LocalDeclarationStatementSyntax declaration && declaration.UsingKeyword.IsKind(SyntaxKind.UsingKeyword)
            ? declaration
            : null;

    /// <summary>The statement <paramref name="statement"/> is, behind the labels it may stand behind.</summary>
    public static StatementSyntax Unlabelled(StatementSyntax statement)
    {
        while (statement is LabeledStatementSyntax labeled) statement = labeled.Statement;
        return statement;
    }

    /// <summary>The statements that declare a variable or a constant a function names where the function is named first, by a
    /// statement of the block or by a function named there: that one has to be there already.</summary>
    private static HashSet<StatementSyntax> Ahead(SyntaxList<StatementSyntax> block, Dictionary<StatementSyntax, List<Name>> named,
        IReadOnlyList<(StatementSyntax Caller, StatementSyntax Called)> calls, ConversionContext context)
    {
        var first = named.Keys.ToDictionary(function => function, _ => int.MaxValue);
        var functions = named.Keys.Select(function => ((LocalFunctionStatementSyntax)Unlabelled(function)).Identifier.ValueText).ToHashSet(StringComparer.Ordinal);
        foreach (var each in block.Where(statement => !IsFunction(statement)).SelectMany(statement => Named(statement, block, context, functions.Contains)))
            if (IsFunction(each.Statement)) first[each.Statement] = Math.Min(first[each.Statement], each.At);
        Settle(calls, (caller, called) =>
        {
            if (first[caller] >= first[called]) return false;
            first[called] = first[caller];
            return true;
        });

        var ahead = named.SelectMany(function => function.Value, (function, each) => (First: first[function.Key], Name: each))
            .Where(each => !IsFunction(each.Name.Statement) && !IsResource(each.Name.Declaration, each.Name.Statement)
                && each.First < each.Name.Declaration.Span.End)
            .Select(each => each.Name.Statement).ToHashSet();
        // What a constant is made of goes with it.
        for (var made = new Queue<StatementSyntax>(ahead.Where(IsConstant)); made.TryDequeue(out var constant);)
            foreach (var each in Named(constant, block, context).Where(each => ahead.Add(each.Statement))) made.Enqueue(each.Statement);
        return ahead;
    }

    /// <summary>The declarations of what each of <paramref name="statements"/> declares into the block, which then assigns it.</summary>
    private static IReadOnlyList<JsStatement> Declared(IReadOnlyList<StatementSyntax> statements, ConversionContext context)
    {
        var locals = statements.OfType<LocalDeclarationStatementSyntax>().Where(statement => UsingOf(statement) is null)
            .SelectMany(statement => statement.Declaration.Variables);
        var names = ExpressionVariableScanner.Declarations(statements.SelectMany(ExpressionVariableScanner.BlockNamesWithTheirOwn),
            statements.SelectMany(ExpressionVariableScanner.BlockExpressions), context).TrimEnd();
        return new[] { LocalDeclarationStrategy.InFrontOf(locals, context), names }.Where(text => text.Length > 0).Select(JsStatement.Raw).ToList();
    }

    /// <summary>A name <see cref="Named"/> found: where it stands, what declares it, and the statement of the block that does.</summary>
    private readonly record struct Name(int At, SyntaxNode Declaration, StatementSyntax Statement);

    /// <summary>The variables and local functions of the block <paramref name="statement"/> names, but its own. What
    /// <c>nameof</c> names is text, and read by nothing.</summary>
    private static IEnumerable<Name> Named(StatementSyntax statement, SyntaxList<StatementSyntax> block, ConversionContext context,
        Func<string, bool>? asked = null) =>
        from name in statement.DescendantNodes(node => node is not InvocationExpressionSyntax invocation || !invocation.IsNameOf(context.SemanticModel))
            .OfType<SimpleNameSyntax>()
        where asked is null || asked(name.Identifier.ValueText)
        let symbol = context.SemanticHelper.GetSymbol(name)
        where symbol is ILocalSymbol or IMethodSymbol { MethodKind: MethodKind.LocalFunction }
        from reference in symbol.OriginalDefinition.ReadDeclarations()
        let declaration = reference.GetSyntax()
        let declaring = block.FirstOrDefault(each => each.Span.Contains(declaration.Span))
        where declaring is not null && declaring != statement
        select new Name(name.SpanStart, declaration, declaring);

    /// <summary>Takes every call again until <paramref name="take"/> learns nothing from one.</summary>
    private static void Settle(IReadOnlyList<(StatementSyntax Caller, StatementSyntax Called)> calls, Func<StatementSyntax, StatementSyntax, bool> take)
    {
        while (calls.Count(call => take(call.Caller, call.Called)) > 0) { }
    }

    /// <summary>How many resources are held where <paramref name="declaration"/> declares its variable: those of every
    /// <c>using</c> before <paramref name="statement"/>, which holds it, and of its own the ones before it.</summary>
    private static int ScopeOf(SyntaxNode declaration, StatementSyntax statement, SyntaxList<StatementSyntax> block) =>
        block.TakeWhile(each => each != statement).Sum(each => UsingOf(each)?.Declaration.Variables.Count ?? 0)
            + (UsingOf(statement)?.Declaration.Variables.Count(variable => variable.Span.End < declaration.SpanStart) ?? 0);

    /// <summary>Whether <paramref name="declaration"/> is a resource <paramref name="statement"/> holds, which nothing may write.</summary>
    private static bool IsResource(SyntaxNode declaration, StatementSyntax statement) =>
        declaration is VariableDeclaratorSyntax variable && UsingOf(statement) is { } held && held.Declaration.Variables.Contains(variable);

    private static bool IsFunction(StatementSyntax statement) => Unlabelled(statement) is LocalFunctionStatementSyntax;

    private static bool IsConstant(StatementSyntax statement) => Unlabelled(statement) is LocalDeclarationStatementSyntax { IsConst: true };
}
