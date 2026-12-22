using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using eQuantic.UI.Compiler.CodeGen.Ir;

namespace eQuantic.UI.Compiler.CodeGen.Strategies.Statements;

/// <summary><c>for (init; condition; incrementors) body</c>, 1:1.</summary>
public class ForStatementStrategy : IStatementStrategy
{
    public bool CanConvert(StatementSyntax node, ConversionContext context)
    {
        return node is ForStatementSyntax;
    }

    public JsStatement Convert(StatementSyntax node, ConversionContext context)
    {
        var forStmt = (ForStatementSyntax)node;
        if (CapturesALoopVariable(forStmt, context))
            return HoistedLoop(forStmt, context);
        var declaration = ConvertDeclaration(forStmt, Declared(forStmt), context);
        var condition = forStmt.Condition != null
            ? context.Converter.ConvertExpression(forStmt.Condition)
            : "";
        var incrementors = string.Join(", ",
            forStmt.Incrementors.Select(i => context.Converter.ConvertExpression(i)));
        var body = context.Converter.ConvertStatementIr(forStmt.Statement);
        return JsStatement.Headed($"for ({declaration}; {condition}; {incrementors})", body);
    }

    /// <summary>
    /// <c>for (int i = 0; …)</c> declares ONE variable for the whole loop, and a closure made in the
    /// body reads that variable, so after the loop every one of them sees its last value. A head's
    /// <c>let</c> is copied into each iteration in JavaScript, so each closure kept its own: three
    /// closures over <c>i</c> answered 0, 1 and 2 where .NET answers 3, 3 and 3 (#476). When a closure
    /// captures one, the declaration moves in front of the loop, in a block of its own so a second
    /// loop declaring the same name stays legal. What its initializers declare (<c>out var n</c>)
    /// goes with it, declared first as the head declares it, being one for the whole loop as well. A
    /// head of expressions (<c>for (var (i, j) = (0, 3); …)</c>, <c>for (Seed(out var n); …)</c>)
    /// runs them there once, after what they declare, a deconstruction declaring its own. The head
    /// keeps what its condition and incrementors declare, which .NET does give a fresh variable each
    /// time round.
    /// </summary>
    private static JsStatement HoistedLoop(ForStatementSyntax forStmt, ConversionContext context)
    {
        var statements = new List<JsStatement>();
        IReadOnlyList<string> once;
        if (forStmt.Declaration is { } declaration)
        {
            once = declaration.Variables
                .Select(v => v.Initializer?.Value)
                .SelectMany(ExpressionVariableScanner.Names)
                .Distinct(StringComparer.Ordinal)
                .ToList();
            var variables = declaration.Variables.Select(v => Declarator(declaration, v, context));
            var hoisted = once.Count == 0
                ? variables
                : variables.Prepend(ExpressionVariableScanner.List(once, Head(forStmt), context));
            statements.Add(JsStatement.Raw($"let {string.Join(", ", hoisted)};"));
        }
        else
        {
            once = forStmt.Initializers
                .SelectMany(ExpressionVariableScanner.Names)
                .Distinct(StringComparer.Ordinal)
                .ToList();
            if (once.Count > 0)
                statements.Add(JsStatement.Raw($"let {ExpressionVariableScanner.List(once, Head(forStmt), context)};"));
            statements.AddRange(forStmt.Initializers.Select(initializer =>
                JsStatement.Raw($"{context.Converter.ConvertExpression(initializer)};")));
        }
        var eachTime = Declared(forStmt).Except(once, StringComparer.Ordinal).ToList();
        var head = eachTime.Count == 0 ? "" : $"let {ExpressionVariableScanner.List(eachTime, Head(forStmt), context)}";
        var condition = forStmt.Condition != null ? context.Converter.ConvertExpression(forStmt.Condition) : "";
        var incrementors = string.Join(", ", forStmt.Incrementors.Select(i => context.Converter.ConvertExpression(i)));
        var body = context.Converter.ConvertStatementIr(forStmt.Statement);
        statements.Add(JsStatement.Headed($"for ({head}; {condition}; {incrementors})", body));
        return JsStatement.Block(statements);
    }

    /// <summary>Whether a lambda, an anonymous method or a local function anywhere in the loop reads
    /// a variable that is one for the whole loop: what its declaration declares, and what that
    /// declaration's initializers or the head's own expressions declare (<c>out var n</c>,
    /// <c>var (i, j) = …</c>), which the bound tree answers by symbol. One only an initializer
    /// declared, captured alone, was left in the head, a copy per iteration.</summary>
    private static bool CapturesALoopVariable(ForStatementSyntax forStmt, ConversionContext context)
    {
        var variables = forStmt.Declaration?.Variables.ToList() ?? [];
        var initializing = variables.Where(v => v.Initializer is not null).Select(v => v.Initializer!.Value)
            .Concat(forStmt.Initializers);
        var declarators = variables
            .Select(v => ((SyntaxNode)v, v.Identifier.ValueText))
            .Concat(initializing
                .SelectMany(expression => expression.DescendantNodesAndSelf(node => node is not AnonymousFunctionExpressionSyntax))
                .OfType<SingleVariableDesignationSyntax>()
                .Select(designation => ((SyntaxNode)designation, designation.Identifier.ValueText)))
            .ToList();
        var loopVariables = declarators
            .Select(declarator => context.SemanticHelper.GetDeclaredSymbol(declarator.Item1))
            .Where(symbol => symbol is not null)
            .ToHashSet(SymbolEqualityComparer.Default);
        if (loopVariables.Count == 0) return false;
        // Only a name spelled like one of them can read one, so the model is asked about those alone.
        var names = declarators.Select(declarator => declarator.ValueText).ToHashSet(StringComparer.Ordinal);
        return forStmt.DescendantNodes()
            .Where(n => n is AnonymousFunctionExpressionSyntax or LocalFunctionStatementSyntax)
            .SelectMany(function => function.DescendantNodes().OfType<IdentifierNameSyntax>())
            .Where(name => names.Contains(name.Identifier.ValueText))
            .Any(name => context.SemanticHelper.GetSymbol(name) is { } read && loopVariables.Contains(read));
    }

    /// <summary>
    /// The variables the head's expressions declare — <c>for (…; int.TryParse(xs[i], out var n); …)</c>.
    /// They go in the head's own <c>let</c>, which is the only place with the loop's scope (Roslyn
    /// keeps them inside the statement) and the only one JavaScript copies for each iteration, as
    /// .NET gives the condition a fresh variable every time round: a closure made in the body keeps
    /// its own iteration's value (.NET 12; one slot in front of the loop answered 22).
    /// </summary>
    private static IReadOnlyList<string> Declared(ForStatementSyntax forStmt) =>
        Head(forStmt)
            .SelectMany(ExpressionVariableScanner.Names)
            .Distinct(StringComparer.Ordinal)
            .ToList();

    /// <summary>Every expression of the head, whose <c>out var</c>s the head's declarations are typed from (#1865).</summary>
    private static IEnumerable<ExpressionSyntax?> Head(ForStatementSyntax forStmt) =>
        (forStmt.Declaration?.Variables.Select(v => v.Initializer?.Value) ?? [])
            .Concat(forStmt.Initializers)
            .Append(forStmt.Condition)
            .Concat(forStmt.Incrementors);

    /// <summary>
    /// A declarator of the head as a local declaration writes one: the name every reference reads
    /// (<c>ToJsIdentifier</c>, <c>@class</c> renamed), the type C# declared where TypeScript would infer
    /// another, and the initializer. <c>for (Element? at = this; …; at = at.Parent)</c> was written
    /// <c>let at = this</c>, which TypeScript types as the class's polymorphic <c>this</c> and then
    /// refuses <c>at = at.parent</c>, where a local declared the same way keeps <c>Element | null</c>
    /// (#1483). A declarator with no initializer is written <c>undefined</c> and annotated with nothing, but for a value
    /// C# may fill one member at a time, which starts as its zero (<see cref="ValueCopies.Unassigned"/>).
    /// </summary>
    private static string Declarator(VariableDeclarationSyntax declaration, VariableDeclaratorSyntax v,
        ConversionContext context) =>
        v.Initializer is null
            ? ValueCopies.Unassigned(context.SemanticHelper.GetType(declaration.Type), context) is { } zero
                ? $"{v.Identifier.ValueText.ToJsIdentifier()}{LocalDeclarationStrategy.Annotation(declaration, v, context)} = {JsExprWriter.Write(zero)}"
                : $"{v.Identifier.ValueText.ToJsIdentifier()} = undefined"
            : $"{v.Identifier.ValueText.ToJsIdentifier()}{LocalDeclarationStrategy.Annotation(declaration, v, context)} = "
              + context.Converter.ConvertExpression(v.Initializer.Value);

    private static string ConvertDeclaration(ForStatementSyntax forStmt, IReadOnlyList<string> declared,
        ConversionContext context)
    {
        // Declared FIRST, so a declarator or an initializer that assigns one of them finds it bound
        // rather than in its temporal dead zone.
        var names = declared.Count == 0 ? "" : ExpressionVariableScanner.List(declared, Head(forStmt), context);

        // for (int i = 0; ...)
        if (forStmt.Declaration != null)
        {
            var variables = forStmt.Declaration.Variables.Select(v => Declarator(forStmt.Declaration, v, context));
            return $"let {string.Join(", ", declared.Count == 0 ? variables : variables.Prepend(names))}";
        }

        // for (i = 0; ...)
        if (forStmt.Initializers.Count > 0)
        {
            var converted = forStmt.Initializers.Select(i => context.Converter.ConvertExpression(i)).ToList();
            if (declared.Count == 0) return string.Join(", ", converted);

            // A head holds a declaration OR expressions, never both, and the names need its `let`.
            // A deconstruction that declares itself (`var (i, j) = (0, 3)`) comes back as a `let` of
            // its own, which is one more declarator of the head's.
            var deconstructions = forStmt.Initializers
                .Select((initializer, i) => converted[i].StartsWith(LetPrefix, StringComparison.Ordinal)
                    ? DeclaredDeconstruction(initializer)
                    : null)
                .ToList();
            if (deconstructions.All(designation => designation is not null))
                return $"let {names}, {string.Join(", ", converted.Select(text => text[LetPrefix.Length..]))}";

            // Otherwise the initializers become the initializer of one more binding, which runs them
            // once, in order, after the names exist: a deconstruction among them assigns names the
            // head declares. `$` cannot begin a C# identifier, so the binding shadows nothing.
            var assigned = declared
                .Concat(deconstructions.Where(d => d is not null).SelectMany(d => ExpressionVariableScanner.Designated(d!)))
                .Distinct(StringComparer.Ordinal)
                .ToList();
            var expressions = converted.Select((text, i) => deconstructions[i] is null ? text : $"({text[LetPrefix.Length..]})");
            return $"let {ExpressionVariableScanner.List(assigned, Head(forStmt), context)}, $init = void ({string.Join(", ", expressions)})";
        }

        return declared.Count == 0 ? "" : $"let {names}";
    }

    /// <summary>What a deconstruction declaration's assignment strategy writes in front of it.</summary>
    private const string LetPrefix = "let ";

    /// <summary>The designation of an initializer that is a deconstruction declaring its own names
    /// (<c>var (i, j) = (0, 3)</c>), which converts to <c>let [i, j] = …</c>; null for any other.</summary>
    private static VariableDesignationSyntax? DeclaredDeconstruction(ExpressionSyntax initializer) =>
        initializer is AssignmentExpressionSyntax
        {
            Left: DeclarationExpressionSyntax { Designation: ParenthesizedVariableDesignationSyntax designation },
        }
            ? designation
            : null;

    public int Priority => 0;
}
