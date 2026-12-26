using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;
using eQuantic.UI.Compiler.CodeGen.Extensions;
using eQuantic.UI.Compiler.Services;
using Microsoft.CodeAnalysis.CSharp;
using eQuantic.UI.Compiler.CodeGen.Ir;

namespace eQuantic.UI.Compiler.CodeGen.Strategies.Statements;

public class LocalDeclarationStrategy : IStatementStrategy
{
    public bool CanConvert(StatementSyntax node, ConversionContext context)
    {
        return node is LocalDeclarationStatementSyntax;
    }

    public JsStatement Convert(StatementSyntax node, ConversionContext context)
    {
        var decl = (LocalDeclarationStatementSyntax)node;

        // EVERY declarator: `float x0, y0, x1, y1;` is four variables, and emitting only the
        // first left `y0 is not defined` waiting at runtime — the mermaid layout was the first
        // shared code to write one and the first hydration to throw on it.
        var statements = new List<JsStatement>();
        foreach (var variable in decl.Declaration.Variables)
        {
            // A reserved JS word takes a trailing underscore — declaration and references go
            // through the same rule, so `var package = …` stays one identifier on both sides.
            var name = variable.Identifier.ValueText.ToJsIdentifier();
            var declared = ExpressionVariableScanner.InFrontOf(decl, variable.Initializer?.Value, context);
            var init = variable.Initializer != null
                ? context.Converter.ConvertIr(variable.Initializer.Value)
                : ValueCopies.Unassigned(context.SemanticHelper.GetType(decl.Declaration.Type), context) ?? JsExpr.Literal("null");

            if (decl.UsingKeyword.IsKind(SyntaxKind.UsingKeyword))
            {
                UsingLowering.Fence(variable, decl.Declaration.Type, decl.AwaitKeyword.IsKind(SyntaxKind.AwaitKeyword), context);
                // A `using var` is a const, unless a method of its own writes it; the BLOCK it sits in wraps what follows in the
                // try/finally that disposes it (CSharpToJsConverter.ConvertBlockIr).
                // Since this strategy only sees the statement, we'll emit a declaration
                // and a comment. The true 100% implementation requires block-aware conversion.
                var keyword = ValueCopies.DeclaredAs([context.SemanticHelper.GetDeclaredSymbol(variable)],
                    context.SemanticHelper.Original(decl).Parent, context);
                statements.Add($"{declared}{keyword} {name} = {JsExprWriter.Write(init)};");
                continue;
            }

            // One another section of the switch names is declared by the switch, for all of its sections.
            if (SwitchBlock.IsShared(variable, context))
            {
                if (variable.Initializer is not null)
                    statements.Add(JsStatement.Hoisted(declared, JsStatement.Expression(JsExpr.Binary(JsExpr.Identifier(name), "=", init))));
                continue;
            }

            var annotation = Annotation(decl.Declaration, variable, context);
            // One typed as never null starts as C#'s null all the same, which nothing reads.
            if (variable.Initializer is null && init is JsLiteral && annotation is not ("" or ": any") && !annotation.EndsWith("| null", StringComparison.Ordinal))
                init = JsExpr.Opaque("null!");
            statements.Add(JsStatement.Hoisted(declared, JsStatement.Let(name, annotation, init)));
        }
        return JsStatement.Sequence(statements);
    }

    /// <summary>
    /// The TS annotation, exactly when C# had one that MATTERS: an explicit declared type that is
    /// not what the initializer already is. `VisualNode menu = new Anchored(...)` declares a base
    /// on purpose — the variable is reassigned to a Shortcut two lines later — and an unannotated
    /// `let` makes TypeScript infer the derived type and reject the reassignment. `var` stays bare:
    /// inference was the author's own choice there.
    /// </summary>
    internal static string Annotation(VariableDeclarationSyntax declaration, VariableDeclaratorSyntax variable,
        ConversionContext context)
    {
        // Plain JavaScript has no annotation to write, and `let money: Money = …` there is a
        // SyntaxError that costs the whole module — the playground, the harness and the design host
        // run what this writes as it is. Every branch below answered TypeScript whatever the mode.
        if (!context.TypeAnnotations) return "";

        // A local holding a vocabulary ENUM. TypeScript widens `command ? 'dataEdge' : 'cell'` to
        // `string`, and `string` is wider than the slot this local is on its way to — the keymaps
        // were the first to hit it, choosing a motion and handing it to the controller.
        if (variable.Initializer is not null
            && context.SemanticHelper.GetType(variable.Initializer.Value) is { TypeKind: TypeKind.Enum } chosen
            && !chosen.GetAttributes().Any(a => a.AttributeClass?.Name == "FlagsAttribute")
            && CodeGen.TypeScriptEmitter.VocabularyUnionFor(chosen) is { } union)
        {
            // The name has to travel with the module, like every other runtime-provided one.
            context.UsedRuntimeTypes.Add(union);
            return $": {union}";
        }

        // An EMPTY collection is the one case `var` still needs an annotation: `new List<Token>()`
        // emits `[]`, and TypeScript infers `any[]` from it — every push into it and every read
        // out of it then goes unchecked, which is the opposite of what two type layers are for.
        if (variable.Initializer is not null
            && context.SemanticHelper.GetType(variable.Initializer.Value)
                is INamedTypeSymbol { IsGenericType: true } collection
            // List, HashSet and Dictionary ONLY: a Queue or a Stack lowers to a runtime helper,
            // not an array, and annotating one says it is something it is not.
            && variable.Initializer.Value is BaseObjectCreationExpressionSyntax { Initializer: null } creation
            && (creation.ArgumentList?.Arguments.Count ?? 0) <= 1)
        {
            if (collection.Name is "List" or "HashSet" && collection.TypeArguments.Length == 1)
            {
                var item = collection.TypeArguments[0];
                // A list OF LISTS of simple items still has a TS spelling — `number[][]` — and
                // without it `new List<List<int>>()` infers `never[]` and rejects every push
                // (the mermaid layout's per-rank orders were the first to hit it).
                if (item is INamedTypeSymbol { Name: "List", IsGenericType: true, TypeArguments.Length: 1 } inner
                    && collection.Name == "List"
                    && SimpleItemName(inner.TypeArguments[0], context) is { } innerName)
                    return $": {ArrayOf(ArrayOf(innerName))}";
                // A GENERIC item (KeyValuePair<,>, Task<T>) has no TS name to annotate with — its bare C#
                // name names nothing over there. A tuple has one (see SimpleItemName). A list of one is
                // `any[]`: an empty `[]` evolved its type through `push`, and a list is added to through
                // the runtime's `listAdd`, which moves its version (#863) and evolves nothing.
                if (SimpleItemName(item, context) is not { } itemName) return collection.Name == "List" ? ": any[]" : "";
                return collection.Name == "HashSet" ? $": Set<{itemName}>" : $": {ArrayOf(itemName)}";
            }

            // An empty dictionary is the runtime's class, which TypeScript would infer keyed and
            // valued by `unknown` from a factory given nothing: every read out of it would then be
            // refused. It degrades to `any`, as every dictionary annotation does.
            if (collection.IsDictionary()) return ": any";
            return "";
        }

        // An empty dictionary written the newer way, `Dictionary<string, int> ids = []`, is the runtime's
        // class as `new()` builds it, and degrades to `any` as that one does (#1144).
        if (variable.Initializer?.Value is CollectionExpressionSyntax empty
            && context.SemanticHelper.GetConvertedType(empty).IsDictionary())
            return ": any";

        // The same empty collection written the newer way: `IReadOnlyList<int> found = []` is an array the
        // collection expression writes as `[]`, which TypeScript infers as `any[]` and, in strict mode,
        // refuses once a branch assigns the local (#1086). A set is the runtime's helper, typed already,
        // and an enumerable may be handed something that is not an array, so neither is annotated.
        if (variable.Initializer?.Value is CollectionExpressionSyntax started
            && started.Elements.All(element => element is WithElementSyntax)
            && ListedItem(context.SemanticHelper.GetConvertedType(started)) is { } listed
            && SimpleItemName(listed, context) is { } listedName)
        {
            // A collection declared nullable holds its null too: `int[]? items = []` may be handed null later.
            var array = ArrayOf(listedName);
            return declaration.Type is NullableTypeSyntax
                ? $": {CodeGen.TypeScriptEmitter.OrNull(array)}"
                : $": {array}";
        }

        if (!declaration.Type.IsVar && StartsNull(declaration, variable, context)
            && StartingNullAnnotation(declaration, context) is { } startsNull)
            return startsNull;

        // A local inferred from `this` is the class, where TypeScript types it as the polymorphic `this` and refuses
        // another instance assigned to it, a sibling or a parent (#1995), as it did a declared one (#1483).
        if (declaration.Type.IsVar && variable.Initializer?.Value is ThisExpressionSyntax
            && ThisLocalAnnotation(variable, context) is { } self)
            return self;

        // A tuple declared with no value starts as its zero, `[0, null]`, whose elements TypeScript would type by it, and
        // refuse the text the second one is given next.
        // One a call is handed by reference is written through an accessor, which TypeScript infers nothing from.
        if (variable.Initializer is null)
            return context.SemanticHelper.GetType(declaration.Type) switch
            {
                { IsTupleType: true } => ": any",
                { } type when IsHandedByReference(variable, context) => $": {VariableReference.TypeOf(type, context)}",
                _ => "",
            };

        if (declaration.Type.IsVar) return "";

        return DeclaredTypeAnnotation(declaration, variable.Initializer.Value, context);
    }

    /// <summary>Whether a call of the local's block is handed it by reference, or is an extension's over one it is the
    /// receiver of.</summary>
    private static bool IsHandedByReference(VariableDeclaratorSyntax variable, ConversionContext context) =>
        context.SemanticHelper.GetDeclaredSymbol(variable) is ILocalSymbol local
        && variable.FirstAncestorOrSelf<BlockSyntax>() is { } scope
        && scope.DescendantNodes().OfType<IdentifierNameSyntax>().Any(name => name.Identifier.ValueText == local.Name
            && context.SemanticHelper.GetOperation(name)?.Parent is IArgumentOperation { Parameter: var parameter } && VariableReference.Is(parameter)
            && SymbolEqualityComparer.Default.Equals(context.SemanticHelper.GetSymbol(name), local));

    /// <summary>
    /// The type of a local inferred from <c>this</c>: the class, by the name its twin has, and the null C# lets it hold
    /// where a value assigned to it later may be one (<c>n = n.Next</c>), read from the flow state C# gives each value, or
    /// where it is handed out by <c>out</c> or <c>ref</c>, which may bring one back.
    /// A local that only ever holds instances is the class alone, so a closure that reads it, where TypeScript narrows
    /// nothing, reads an instance as C# does. Null where the class has no name to say.
    /// </summary>
    private static string? ThisLocalAnnotation(VariableDeclaratorSyntax variable, ConversionContext context)
    {
        if (context.SemanticHelper.GetDeclaredSymbol(variable) is not ILocalSymbol local
            || TsNamedType.For(local.Type, context) is not { } named || named == "any")
            return null;
        // A struct's `this` is a value, which no null reaches.
        if (local.Type.IsValueType) return $": {named}";
        bool IsTheLocal(ExpressionSyntax expression) =>
            expression is IdentifierNameSyntax target
            && target.Identifier.ValueText == variable.Identifier.ValueText
            && SymbolEqualityComparer.Default.Equals(context.SemanticHelper.GetSymbol(target), local);
        // A value assigned to it that may be null, its element of a deconstruction included, nested or named twice
        // (`(n, d) = (n.Next, d + 1)`, `(n, n) = (this, n.Next)`): what a tuple on the right gives each place the local
        // takes, and whatever anything else does.
        bool GivesANull(ExpressionSyntax target, ExpressionSyntax? value)
        {
            if (IsTheLocal(target)) return value is null || MayBeNull(value, context);
            if (target is not TupleExpressionSyntax targets) return false;
            var values = value as TupleExpressionSyntax;
            for (var i = 0; i < targets.Arguments.Count; i++)
                if (GivesANull(targets.Arguments[i].Expression,
                        values is not null && i < values.Arguments.Count ? values.Arguments[i].Expression : null))
                    return true;
            return false;
        }
        bool AssignsANull(AssignmentExpressionSyntax assignment) =>
            assignment.IsKind(SyntaxKind.SimpleAssignmentExpression) && GivesANull(assignment.Left, assignment.Right);
        var scope = (SyntaxNode?)variable.FirstAncestorOrSelf<BlockSyntax>() ?? variable.Parent;
        var nodes = scope?.DescendantNodes().ToList() ?? [];
        // A value assigned that may be null, or the local handed out by reference, which may come back holding one.
        var takesANull = nodes.OfType<AssignmentExpressionSyntax>().Any(AssignsANull)
            || nodes.OfType<ArgumentSyntax>()
                .Any(argument => !argument.RefKindKeyword.IsKind(SyntaxKind.None) && !argument.RefKindKeyword.IsKind(SyntaxKind.InKeyword)
                    && IsTheLocal(argument.Expression));
        return takesANull ? $": {CodeGen.TypeScriptEmitter.OrNull(named)}" : $": {named}";
    }

    /// <summary>Whether C# gives <paramref name="value"/> a state that may be null: a null, a nullable member, or one
    /// nullable annotations are off for. A value the model cannot be asked of may be one.</summary>
    private static bool MayBeNull(ExpressionSyntax value, ConversionContext context) =>
        !context.SemanticHelper.Knows(value) || context.SemanticModel is not { } model
        || model.GetTypeInfo(value).Nullability.FlowState != NullableFlowState.NotNull;

    /// <summary>The item of a collection an empty <c>[]</c> writes as an array: an array's, or a list's
    /// (<c>List</c>, <c>IList</c>, <c>IReadOnlyList</c>). Null for any other target.</summary>
    private static ITypeSymbol? ListedItem(ITypeSymbol? target) => target switch
    {
        IArrayTypeSymbol { Rank: 1 } array => array.ElementType,
        INamedTypeSymbol { TypeArguments: [var item] } named
            when named.OriginalDefinition.ToString() is "System.Collections.Generic.List<T>"
                or "System.Collections.Generic.IList<T>" or "System.Collections.Generic.IReadOnlyList<T>" => item,
        _ => null,
    };

    /// <summary>
    /// Whether the local STARTS as null: initialized with <c>null</c>, or with <c>default</c> of a
    /// type that holds a null, or declared nullable with no initializer (which this strategy writes
    /// as <c>= null</c>). A local with no initializer and a type that holds no null is definitely
    /// assigned before C# lets anything read it, and is not one.
    /// </summary>
    private static bool StartsNull(VariableDeclarationSyntax declaration, VariableDeclaratorSyntax variable,
        ConversionContext context)
    {
        if (variable.Initializer is null) return declaration.Type is NullableTypeSyntax;
        var value = variable.Initializer.Value;
        if (value.IsKind(SyntaxKind.NullLiteralExpression)) return true;
        if (!value.IsKind(SyntaxKind.DefaultLiteralExpression) && value is not DefaultExpressionSyntax) return false;
        return context.SemanticHelper.GetType(declaration.Type) is { } type
            && (type.IsReferenceType || type.OriginalDefinition.SpecialType == SpecialType.System_Nullable_T);
    }

    /// <summary>
    /// The annotation of a local that starts as null (see <see cref="StartsNull"/>): its declared type,
    /// with the null it holds. TypeScript has nothing to infer from a null: it types <c>let path =
    /// null</c> as it goes, and a closure that reads it sees <c>any</c>, which the runtime's own build
    /// refuses; the patch reader resets its paths from a local function and was the first to hit it.
    /// Null, and no annotation, for a type TypeScript cannot name here: a type parameter, and what
    /// maps to <c>any</c>. A type whose C# name names nothing in TypeScript crosses as its stand-in
    /// (<see cref="TsStandIn"/>): an enum as the union its members lower to, an exception as Error,
    /// a delegate as its function, and an interface as an <c>any</c> that is SAID, since the null
    /// alone is the implicit one a closure trips over.
    /// </summary>
    private static string? StartingNullAnnotation(VariableDeclarationSyntax declaration, ConversionContext context)
    {
        var declared = context.SemanticHelper.GetType(declaration.Type);
        if (declared is null) return null;
        var underlying = declared is INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T } wrapper
            ? wrapper.TypeArguments[0]
            : declared;
        if (underlying is ITypeParameterSymbol) return null;

        string ts;
        if (TsStandIn.For(underlying, context.UsedRuntimeTypes) is { } standIn)
        {
            if (standIn == "any") return ": any";
            ts = standIn;
        }
        // The written type mapped by its text, then each type of it eqc writes under another name named by
        // its twin and imported: `Cart.Item c = null;` declared `Item`, and `function f = null;` the word
        // `function`, neither of them a type the module has.
        else
        {
            // The text names each top-level type as written, a write of it (#830); a nested one's twin is
            // introduced below, which records it.
            var mapped = CodeGen.TypeScriptEmitter.CSharpTypeToTypeScript(declaration.Type.ValueText());
            context.WrittenTwins.Wrote(underlying, mapped);
            ts = CodeGen.TypeScriptEmitter.NestedTwinsInside(mapped, underlying, (part, _) => part.IntroduceTwin(context));
        }

        if (ts is "any" or "void") return null;
        if (!ts.EndsWith(" | null", StringComparison.Ordinal)) ts = CodeGen.TypeScriptEmitter.OrNull(ts);
        // A decimal is the runtime's class, a name the C# never spells: the module imports it only
        // when something says so.
        if (System.Text.RegularExpressions.Regex.IsMatch(ts, @"(?<![\w$])Decimal(?![\w$])"))
            context.UsedRuntimeTypes.Add("Decimal");
        return $": {ts}";
    }

    /// <summary>
    /// The TS spelling of a SIMPLE item type, or null when TS has none to write: a generic item and an
    /// array are left to inference. A type whose C# name names nothing in TypeScript is its stand-in
    /// (<see cref="TsStandIn"/>), a function parenthesised to be an element: a list of exceptions, of
    /// an interface, of an enum or of Action named a type no module defines (#296). A primitive is the
    /// mapper's, where this called a long, a decimal, a date and an object all a number. A nested class
    /// is its twin, and a nullable item holds its null.
    /// </summary>
    private static string? SimpleItemName(ITypeSymbol item, ConversionContext context)
    {
        // A NULLABLE item holds the null C# lets it hold, `T | null`: written without it, pushing that null
        // into the list, or a pair with a null in it, failed the type check (Copilot on #1068).
        if (item is INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T } wrapper)
            return SimpleItemName(wrapper.TypeArguments[0], context) is { } value
                ? CodeGen.TypeScriptEmitter.OrNull(value)
                : null;
        // A nullable reference and a type parameter declared `T?` alike, which crosses as `T | null` as a
        // parameter of that type does (Copilot on #1068).
        if (item.NullableAnnotation == NullableAnnotation.Annotated)
            return SimpleItemName(item.WithNullableAnnotation(NullableAnnotation.NotAnnotated), context) is { } reference
                ? CodeGen.TypeScriptEmitter.OrNull(reference)
                : null;
        // A TUPLE crosses as an array literal, so its name is the TS tuple of its elements' names, as a
        // tuple a method returns is written: left to inference, an empty list of pairs pushed array
        // literals and became an array of arrays, which no tuple slot takes (the code block's selected
        // stretches were the first to hit it, #1012).
        if (item is INamedTypeSymbol { IsTupleType: true } tuple)
        {
            var names = new List<string>();
            foreach (var element in tuple.TupleElements)
            {
                if (SimpleItemName(element.Type, context) is not { } name) return null;
                names.Add(name);
            }
            return $"[{string.Join(", ", names)}]";
        }
        if (item is INamedTypeSymbol { IsGenericType: true }) return null;
        if (TsStandIn.Inside(item, context.UsedRuntimeTypes) is { } standIn) return standIn;
        // A NESTED class is its twin, named by its owner and imported as any reference to it is: its own
        // name, `Item` for `Cart.Item`, names nothing (Copilot on #1068).
        if (item is INamedTypeSymbol nested && nested.RenamedTwin() is not null) return nested.IntroduceTwin(context);
        // A type parameter is named as its declaration names it, `class$` for `@class` (Copilot on #1068).
        if (item is ITypeParameterSymbol) return item.Name.ToJsIdentifier();
        if (item is INamedTypeSymbol { SpecialType: SpecialType.None } named) return TsNamedType.Named(named, context);
        if (item.SpecialType == SpecialType.None) return null;
        var ts = CodeGen.TypeScriptEmitter.CSharpTypeToTypeScript(
            item.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat));
        // A decimal is the runtime's class, which the module imports only when something says so.
        if (ts == "Decimal") context.UsedRuntimeTypes.Add("Decimal");
        return ts;
    }

    /// <summary>
    /// A list's or an array's TypeScript type, <c>GestureRecognizer[]</c>, where its item has a name to say
    /// (<see cref="ListedItem"/>, <see cref="SimpleItemName"/>), or null. What an <c>out var</c> holding one is declared
    /// as (#1858): left <c>any</c>, a walk of it inferred <c>unknown</c> elements.
    /// </summary>
    internal static string? ListType(ITypeSymbol? type, ConversionContext context) =>
        ListedItem(type) is { } item && SimpleItemName(item, context) is { } name ? ArrayOf(name) : null;

    /// <summary>An array of <paramref name="item"/>, a union parenthesised: <c>string | null[]</c> is a string
    /// or an array of nulls.</summary>
    private static string ArrayOf(string item) =>
        item.EndsWith(" | null", StringComparison.Ordinal) ? $"({item})[]" : $"{item}[]";

    /// <summary>
    /// Takes the initializer's VALUE, not the declarator: `int x;` is legal C# and carries no
    /// initializer, and the caller already refuses that case. Passing the declarator made the
    /// guarantee live in the caller while the dereference lived here, which reads as a null
    /// dereference to anyone — the compiler included — who looks at this method alone.
    /// </summary>
    private static string DeclaredTypeAnnotation(VariableDeclarationSyntax declaration,
        ExpressionSyntax initializer, ConversionContext context)
    {
        var declared = context.SemanticHelper.GetType(declaration.Type);
        var actual = context.SemanticHelper.GetType(initializer);
        if (declared is null || actual is null) return "";
        // The same type needs no annotation, unless TypeScript would infer a narrower one from the initializer: it
        // drops the null C# declared room for (`Element? at = Parent`), and types a class's own reference as the
        // polymorphic `this`, so a later `at = at.Parent` was refused (#1483).
        if (SymbolEqualityComparer.Default.Equals(declared, actual)
            && declaration.Type is not NullableTypeSyntax && initializer is not ThisExpressionSyntax)
            return "";

        if (TsNamedType.For(declared, context) is not { } name) return "";
        if (name == "any") return ": any";
        // `VisualNode?` crosses as the union it is — an annotation that rejects the null the C#
        // explicitly allowed would refuse `VisualNode? icon = selected ? new Icon(…) : null`.
        return $": {(declaration.Type is NullableTypeSyntax ? CodeGen.TypeScriptEmitter.OrNull(name) : name)}";
    }

    public int Priority => 0;
}
