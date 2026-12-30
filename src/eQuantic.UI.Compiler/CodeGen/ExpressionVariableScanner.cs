using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace eQuantic.UI.Compiler.CodeGen;

/// <summary>
/// The variables a C# expression DECLARES, which the emitted JavaScript assigns without declaring:
/// what C# calls expression variables. A pattern binds them (<c>x is T t</c>, <c>{ Y: var y }</c>, a
/// list or positional designation), an <c>out var n</c> argument declares one where the call's
/// result lands, and each element of a deconstruction does (<c>(var c, var d) = (3, 4)</c> is written
/// <c>[c, d] = [3, 4]</c>). <c>var (a, b) = …</c> and a foreach's own variables declare themselves
/// (<c>let [a, b] = …</c>, <c>for (const [a, b] of …)</c>), so they are left to their statement.
/// <para>
/// ONE owner, and whoever writes the code the expression runs in asks it, with C#'s scope: a
/// statement whose variables live on in the enclosing block (an expression statement, an
/// <c>if</c>, a <c>return</c>, a declaration, a <c>switch</c>, a <c>lock</c>) declares them in front
/// of itself, or leaves them to the switch whose section it stands in; a loop or a <c>using</c>,
/// whose variables Roslyn keeps inside the statement, declares them inside; an initializer, which
/// runs outside any statement, declares them in its own arrow.
/// Before this there were four answers. Pattern variables were declared by the statement; an
/// <c>out var</c> by a <c>let</c> at the top of a METHOD, so every iteration of a loop and every
/// call of a recursive local function shared one slot (.NET 12, JavaScript 22); a deconstruction's
/// elements by nobody; and the harness declared them itself, which is why none of it showed.
/// </para>
/// <para>
/// A lambda, an anonymous method and a local function are not walked: their bodies are their own
/// scope and their own statements declare what they bind, per call. Nor is a switch expression's
/// ARM, whose scope is the arrow that strategy emits: it asks for each arm itself. Nor is a query's
/// body: C# scopes a clause's variables to the clause, and each clause becomes an arrow that
/// declares its own, so two queries in one block may bind the same name.
/// </para>
/// </summary>
public static class ExpressionVariableScanner
{
    /// <summary>
    /// <c>let a: any; let b: any; </c> for every one of <paramref name="names"/>, or an empty string when there is
    /// none: what a writer declares for names no <c>out var</c> types, a pattern's held parts or a lowering's
    /// temporaries. The variables of an expression go through
    /// <see cref="Declarations(ExpressionSyntax?, ConversionContext)"/>, which types each <c>out var</c> (#1865).
    /// <para>
    /// <paramref name="typeAnnotations"/> has no default on purpose. The same converter also emits
    /// plain <c>.js</c> — for the conformance harness, the playground and the design host — and
    /// there <c>let x: any;</c> is a SYNTAX error that costs the whole module, not a type that gets
    /// ignored. A default would mean the next call site gets it wrong silently. In TypeScript the
    /// annotation is required: these are assigned inside the condition or the arrow that binds
    /// them, TypeScript cannot see through that, and an untyped slot reads as "implicitly any in
    /// some locations", which is an error, where an explicit one is a decision.
    /// </para>
    /// </summary>
    public static string Declarations(IEnumerable<string> names, bool typeAnnotations)
    {
        var slot = typeAnnotations ? ": any" : "";
        var declared = names.Distinct(StringComparer.Ordinal).Select(name => $"let {name}{slot};").ToList();
        return declared.Count == 0 ? "" : string.Join(" ", declared) + " ";
    }

    /// <summary>The same names as a declaration LIST, <c>a: any, b: any</c>, for a head that already
    /// has its own <c>let</c>: a <c>for</c> declares them there so that each iteration has its own, as
    /// .NET gives a loop's condition a fresh variable every time round.</summary>
    public static string List(IEnumerable<string> names, bool typeAnnotations)
    {
        var slot = typeAnnotations ? ": any" : "";
        return string.Join(", ", names.Distinct(StringComparer.Ordinal).Select(name => name + slot));
    }

    /// <summary>
    /// The declarations a statement writes in FRONT of itself for <paramref name="expression"/>, one
    /// of the expressions whose variables C# puts in the enclosing block (see
    /// <see cref="BlockNames"/>). Nothing when the statement stands directly in a switch section: C#
    /// scopes those to the whole switch block, which a later section can assign, so the switch
    /// declares them once for all of its sections. A <c>let</c> in the section it was written in
    /// was in its temporal dead zone for every other one. Each <c>out var</c> is declared by the type the bound tree
    /// gives it (<see cref="Declarations(ExpressionSyntax?, ConversionContext)"/>).
    /// </summary>
    internal static string InFrontOf(StatementSyntax statement, ExpressionSyntax? expression, ConversionContext context) =>
        statement.Parent is SwitchSectionSyntax || context.DeclaredAhead.Contains(statement) ? "" : Declarations(expression, context);

    /// <summary>
    /// The declarations of what <paramref name="expression"/> declares, asking the bound tree: in TypeScript
    /// an <c>out var</c> of a named type is declared by that type, <c>let arena!: GestureArenaPointer;</c>, every other
    /// variable as <c>any</c>. An <c>out var</c> declared <c>any</c> made what it reached untyped, and a walk of a list
    /// read from it, <c>listWalk(arena.members)</c>, inferred <c>unknown</c> elements, which the runtime's tsc refuses at
    /// the first use (#1858). Definitely assigned (<c>!</c>), since the call that declares it assigns it inside an
    /// arrow TypeScript does not follow, and a miss writes the null .NET leaves as <c>null!</c>
    /// (<see cref="Strategies.OutArgument.Missed"/>).
    /// </summary>
    internal static string Declarations(ExpressionSyntax? expression, ConversionContext context) =>
        Declarations(Names(expression), [expression], context, context.TypeAnnotations);

    /// <summary>
    /// As <see cref="Declarations(ExpressionSyntax?, ConversionContext)"/>, for names gathered into one scope from more
    /// than one expression, each <c>out var</c> among them typed from the expression that declares it (#1865): a
    /// switch's sections, a switch expression's arms, a <c>catch</c>'s filters. A name no <c>out var</c> of
    /// <paramref name="from"/> declares (a pattern's binding, a deconstruction's element) is <c>any</c>.
    /// </summary>
    internal static string Declarations(IEnumerable<string> names, IEnumerable<ExpressionSyntax?> from, ConversionContext context) =>
        Declarations(names, from, context, context.TypeAnnotations);

    /// <summary>As <see cref="Declarations(IEnumerable{string}, IEnumerable{ExpressionSyntax?}, ConversionContext)"/>, written
    /// with or without types as <paramref name="typeAnnotations"/> says, for a writer whose annotations are its own
    /// rather than its context's (an initializer, a constructor's base call).</summary>
    internal static string Declarations(IEnumerable<string> names, IEnumerable<ExpressionSyntax?> from, ConversionContext context,
        bool typeAnnotations)
    {
        if (!typeAnnotations) return Declarations(names, typeAnnotations: false);
        var typed = OutVariableTypes(from, context);
        var declared = names.Distinct(StringComparer.Ordinal)
            .Select(name => typed.TryGetValue(name, out var type) ? $"let {name}!: {type};" : $"let {name}: any;").ToList();
        return declared.Count == 0 ? "" : string.Join(" ", declared) + " ";
    }

    /// <summary>
    /// The names as a declaration LIST for a head that has its own <c>let</c> (a loop's, a switch chain's), each
    /// <c>out var</c> typed from the expression of <paramref name="from"/> that declares it (#1865). A definite
    /// assignment is no part of a <c>for</c> head's grammar (<c>for (let n!: T; …)</c> is a syntax error), so a typed
    /// name starts as <c>undefined!</c>, which the stripped JavaScript writes <c>let n = undefined</c>, as an
    /// uninitialized <c>let</c> starts. Every other name is <c>any</c>.
    /// </summary>
    internal static string List(IEnumerable<string> names, IEnumerable<ExpressionSyntax?> from, ConversionContext context,
        IEnumerable<string>? untyped = null)
    {
        if (!context.TypeAnnotations) return List(names, typeAnnotations: false);
        var typed = OutVariableTypes(from, context, untyped);
        return string.Join(", ", names.Distinct(StringComparer.Ordinal)
            .Select(name => typed.TryGetValue(name, out var type) ? $"{name}: {type} = undefined!" : $"{name}: any"));
    }

    /// <summary>
    /// The <c>out var</c> types of several expressions whose names one declaration holds. They may be separate C# scopes
    /// (a switch expression's arms, a <c>catch</c>'s filters, a switch's guards), each free to declare the same name, so
    /// a name is typed only when every declaration of it among them is an <c>out var</c> of that one type: declared with
    /// another type, untyped, as a pattern's binding, or named in <paramref name="untyped"/>, it stays <c>any</c>, which
    /// every one of them may assign (found by the review of #1865).
    /// </summary>
    private static Dictionary<string, string> OutVariableTypes(IEnumerable<ExpressionSyntax?> expressions, ConversionContext context,
        IEnumerable<string>? untyped = null)
    {
        // Agreed by the declarations' types, and only then written: naming a type of the source registers its twin and
        // records it as a write (#830), and a name the declarations disagree on is written `any`, so its types were
        // writes the module never made, which kept every name of them on the walk (#2040).
        var agreed = new Dictionary<string, OutVariable?>(StringComparer.Ordinal);
        foreach (var expression in expressions)
        {
            var declared = OutVariables(expression, context);
            foreach (var name in Names(expression))
            {
                var variable = declared.GetValueOrDefault(name);
                if (!agreed.TryAdd(name, variable) && !Equals(agreed[name], variable)) agreed[name] = null;
            }
        }
        foreach (var name in untyped ?? []) agreed[name] = null;
        var typed = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var (name, variable) in agreed)
            if (variable is { } held && TypeOf(held, context) is { } type) typed[name] = type;
        return typed;
    }

    /// <summary>An <c>out var</c>'s type, and whether the variable admits a null, which two declarations of one name
    /// agree on or not. Its TypeScript is asked of it once it is known to be written (<see cref="TypeOf"/>).</summary>
    private sealed record OutVariable(ITypeSymbol Type, bool AdmitsNull)
    {
        public bool Equals(OutVariable? other) =>
            other is not null && SymbolEqualityComparer.Default.Equals(Type, other.Type) && AdmitsNull == other.AdmitsNull;

        public override int GetHashCode() => HashCode.Combine(SymbolEqualityComparer.Default.GetHashCode(Type), AdmitsNull);
    }

    /// <summary>What a declaration writes for <paramref name="variable"/>: a named type (<see cref="TsNamedType.For"/>), or
    /// a list or an array of a named item (<c>GestureRecognizer[]</c>), or null where the type has nothing to say there
    /// and the name keeps <c>any</c>. Asked only of a variable that is written, since naming a type is a write of it.</summary>
    private static string? TypeOf(OutVariable variable, ConversionContext context) =>
        (TsNamedType.For(variable.Type, context) ?? Strategies.Statements.LocalDeclarationStrategy.ListType(variable.Type, context))
            is { } type && type != "any"
            ? variable.AdmitsNull ? TypeScriptEmitter.OrNull(type) : type
            : null;

    /// <summary>Each <c>out var</c> <paramref name="expression"/> declares outside a lambda, by its name: its type and
    /// whether it admits a null, which <see cref="TypeOf"/> writes once the declaration is known to be written.</summary>
    private static Dictionary<string, OutVariable> OutVariables(ExpressionSyntax? expression, ConversionContext context)
    {
        var typed = new Dictionary<string, OutVariable>(StringComparer.Ordinal);
        if (expression is null) return typed;
        // The scopes Names leaves to themselves are left here too: a lambda's body, a switch expression's arm and a
        // query's body declare their own, and an out var of the same name there is another variable.
        foreach (var declaration in expression.DescendantNodesAndSelf(node =>
                     node == expression || node is not (LambdaExpressionSyntax or AnonymousFunctionExpressionSyntax
                         or SwitchExpressionArmSyntax or QueryBodySyntax))
                     .OfType<DeclarationExpressionSyntax>())
        {
            if (declaration is not { Designation: SingleVariableDesignationSyntax single, Parent: ArgumentSyntax argument }
                || !argument.RefKindKeyword.IsKind(Microsoft.CodeAnalysis.CSharp.SyntaxKind.OutKeyword)
                || context.SemanticHelper.GetDeclaredSymbol(single) is not ILocalSymbol local)
                continue;
            var declared = local.Type.WithNullableAnnotation(NullableAnnotation.NotAnnotated);
            // Whether it holds a null is said by the type the declaration writes, and by the parameter. A `var` local
            // says nothing, since Roslyn annotates every one nullable and keeps its null-state in the flow, so the
            // parameter decides it: `out Shape? found` admits a null a later `found = null` writes, and TryGetValue's
            // `out TValue`, [MaybeNullWhen(false)], does not. A type written nullable (`out Shape? seen` against that
            // same TryGetValue) admits one whatever the parameter says.
            var admitsNull = (!declaration.Type.IsVar && local.Type.NullableAnnotation == NullableAnnotation.Annotated)
                || context.SemanticHelper.GetOperation(argument) is Microsoft.CodeAnalysis.Operations.IArgumentOperation
                    { Parameter.Type.NullableAnnotation: NullableAnnotation.Annotated };
            typed.TryAdd(single.Identifier.ValueText.ToJsIdentifier(), new OutVariable(declared, admitsNull));
        }
        return typed;
    }

    /// <summary>
    /// The names a statement declares into the block it stands in, which Roslyn measured for each
    /// kind: an expression statement's, an <c>if</c>'s condition's, a <c>return</c>'s, a
    /// <c>throw</c>'s, a <c>yield return</c>'s, a declaration's initializers', a <c>lock</c>'s and a
    /// <c>switch</c>'s governing expression's. A loop's and a <c>using</c>'s stay inside the
    /// statement, so they are none of the block's.
    /// </summary>
    public static IReadOnlyList<string> BlockNames(StatementSyntax statement) =>
        BlockExpressions(statement).SelectMany(Names).Distinct(StringComparer.Ordinal).ToList();

    /// <summary>As <see cref="BlockNames"/>, those of a <c>var (a, b) = …</c> that writes its own <c>let</c> among them.</summary>
    internal static IEnumerable<string> BlockNamesWithTheirOwn(StatementSyntax statement) =>
        statement is ExpressionStatementSyntax { Expression: AssignmentExpressionSyntax { Left: DeclarationExpressionSyntax declared } }
            ? Designated(declared.Designation).Concat(BlockNames(statement))
            : BlockNames(statement);

    /// <summary>The expressions whose variables <paramref name="statement"/> declares into the block it stands in, as
    /// <see cref="BlockNames"/> reads them.</summary>
    internal static IEnumerable<ExpressionSyntax?> BlockExpressions(StatementSyntax statement) =>
        statement switch
        {
            ExpressionStatementSyntax expressionStatement => [expressionStatement.Expression],
            IfStatementSyntax ifStatement => [ifStatement.Condition],
            ReturnStatementSyntax returnStatement => [returnStatement.Expression],
            ThrowStatementSyntax throwStatement => [throwStatement.Expression],
            YieldStatementSyntax yieldStatement => [yieldStatement.Expression],
            LocalDeclarationStatementSyntax declaration =>
                declaration.Declaration.Variables.Select(variable => variable.Initializer?.Value),
            LockStatementSyntax lockStatement => [lockStatement.Expression],
            SwitchStatementSyntax switchStatement => [switchStatement.Expression],
            _ => [],
        };

    /// <summary>The JavaScript names of the variables <paramref name="expression"/> declares, in the
    /// order they are written, each once. A name goes through
    /// <see cref="StringExtensions.ToJsIdentifier"/>, as every reference to it does.</summary>
    public static IReadOnlyList<string> Names(ExpressionSyntax? expression)
    {
        if (expression is null) return [];
        // A lambda is its OWN scope, and Walk only skips lambdas it finds as children — handed one
        // directly it walked straight into the body and hoisted a binding out of the lambda that
        // owns it, into the enclosing method.
        if (expression is LambdaExpressionSyntax or AnonymousFunctionExpressionSyntax) return [];
        var names = new List<string>();
        // The expression ITSELF, then its children: Walk only inspects children, so a condition
        // that IS the pattern (`if (next is Accordion fresh)`) bound a name nobody declared.
        Visit(expression, names);
        Walk(expression, names);
        return names.Distinct(StringComparer.Ordinal).ToList();
    }

    /// <summary>Every name <paramref name="designation"/> binds, nested ones included, as
    /// <see cref="Names"/> spells them; a discard binds none.</summary>
    internal static IReadOnlyList<string> Designated(VariableDesignationSyntax designation)
    {
        var names = new List<string>();
        Designate(designation, names);
        return names;
    }

    /// <summary>
    /// The binding a designation WRITES where it declares itself — <c>var (a, (b, _))</c> in a
    /// deconstruction or a foreach — spelled exactly as <see cref="Names"/> and every reference spell
    /// it: <c>[a, [b, ]]</c>. A discard is a hole: a name there would be a binding, and two of them a
    /// duplicate declaration. A nested designation is a nested pattern, where the deconstruction
    /// once wrote a hole for it and left both its names undeclared.
    /// </summary>
    public static string BindingPattern(VariableDesignationSyntax designation) => designation switch
    {
        SingleVariableDesignationSyntax single => single.Identifier.ValueText.ToJsIdentifier(),
        ParenthesizedVariableDesignationSyntax parenthesized =>
            "[" + string.Join(", ", parenthesized.Variables.Select(BindingPattern)) + "]",
        _ => "",
    };

    private static void Walk(SyntaxNode node, List<string> names)
    {
        foreach (var child in node.ChildNodes())
        {
            if (child is LambdaExpressionSyntax or AnonymousFunctionExpressionSyntax or LocalFunctionStatementSyntax)
                continue;
            // A switch expression's ARMS are the IIFE's scope and it declares them itself; its
            // GOVERNING expression is not, so the arm is skipped rather than the whole switch. A
            // query's clauses are arrows of their own, and its source is not, so the body is skipped.
            if (child is SwitchExpressionArmSyntax or QueryBodySyntax) continue;
            Visit(child, names);
            Walk(child, names);
        }
    }

    private static void Visit(SyntaxNode node, List<string> names)
    {
        switch (node)
        {
            case IsPatternExpressionSyntax isPattern:
                Collect(isPattern.Pattern, names);
                break;
            // `var (a, b) = …` is written `let [a, b] = …` by the assignment itself.
            case DeclarationExpressionSyntax { Parent: AssignmentExpressionSyntax assignment } when DeclaresItself(assignment):
                break;
            case DeclarationExpressionSyntax declaration:
                Designate(declaration.Designation, names);
                break;
        }
    }

    /// <summary>Whether <paramref name="assignment"/> is a <c>var (a, b) = …</c> that writes its own <c>let</c>. One that is
    /// a statement of a switch section does not: its variables are the switch block's, which declares them for all of its
    /// sections (<see cref="Strategies.Statements.SwitchBlock"/>), and the section assigns them.</summary>
    internal static bool DeclaresItself(AssignmentExpressionSyntax assignment) =>
        assignment.Left is DeclarationExpressionSyntax { Designation: ParenthesizedVariableDesignationSyntax }
        && assignment.Parent is not ExpressionStatementSyntax { Parent: SwitchSectionSyntax };

    /// <summary>As <see cref="DeclaresItself(AssignmentExpressionSyntax)"/>, where its block has not declared the variables
    /// already (<see cref="ConversionContext.DeclaredAhead"/>).</summary>
    internal static bool DeclaresItself(AssignmentExpressionSyntax assignment, ConversionContext context) =>
        DeclaresItself(assignment) && !(assignment.Parent is { } statement && context.DeclaredAhead.Contains(statement));

    private static void Collect(PatternSyntax pattern, List<string> names)
    {
        switch (pattern)
        {
            case DeclarationPatternSyntax { Designation: var designation }:
                Designate(designation, names);
                break;
            case VarPatternSyntax { Designation: var designation }:
                Designate(designation, names);
                break;
            case RecursivePatternSyntax recursive:
                if (recursive.Designation is { } own) Designate(own, names);
                if (recursive.PositionalPatternClause is { } positional)
                    foreach (var sub in positional.Subpatterns) Collect(sub.Pattern, names);
                if (recursive.PropertyPatternClause is { } property)
                    foreach (var sub in property.Subpatterns) Collect(sub.Pattern, names);
                break;
            case ListPatternSyntax list:
                foreach (var element in list.Patterns) Collect(element, names);
                if (list.Designation is { } whole) Designate(whole, names);
                break;
            case SlicePatternSyntax { Pattern: { } slice }:
                Collect(slice, names);
                break;
            case BinaryPatternSyntax binary:
                Collect(binary.Left, names);
                Collect(binary.Right, names);
                break;
            case UnaryPatternSyntax unary:
                Collect(unary.Pattern, names);
                break;
            case ParenthesizedPatternSyntax parenthesized:
                Collect(parenthesized.Pattern, names);
                break;
        }
    }

    /// <summary>Every name a designation binds, nested ones included; a discard binds none.</summary>
    private static void Designate(VariableDesignationSyntax designation, List<string> names)
    {
        switch (designation)
        {
            case SingleVariableDesignationSyntax single:
                names.Add(single.Identifier.ValueText.ToJsIdentifier());
                break;
            case ParenthesizedVariableDesignationSyntax parenthesized:
                foreach (var variable in parenthesized.Variables) Designate(variable, names);
                break;
        }
    }
}
