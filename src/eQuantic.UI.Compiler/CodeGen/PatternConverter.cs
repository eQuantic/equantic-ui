using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;
using eQuantic.UI.Compiler.CodeGen.Extensions;
using eQuantic.UI.Compiler.CodeGen.Ir;
using eQuantic.UI.Compiler.CodeGen.Strategies;
using eQuantic.UI.Compiler.Services;

namespace eQuantic.UI.Compiler.CodeGen;

/// <summary>
/// Shared C#-pattern → JavaScript conversion, used by switch expressions, switch statements (rewritten to
/// an if/else chain) and <c>is</c> patterns. Produces two things for a pattern matched against a value
/// reachable at <c>access</c>:
/// <list type="bullet">
/// <item><see cref="BuildCondition"/> — the boolean test (constant/relational/type/property/positional/
///   list/<c>and</c>/<c>or</c>/<c>not</c>).</item>
/// <item><see cref="CollectBindings"/> — every variable the pattern binds (<c>var</c>/<c>Type t</c>),
///   anywhere in it, with the JS access path to read it.</item>
/// </list>
/// Positional subpatterns resolve their access from the matched type: a tuple is indexed (<c>[i]</c>),
/// while a record/struct uses its <c>Deconstruct</c> element names (<c>.x</c>, <c>.y</c>) — a record is a
/// plain object at runtime, so index access would read <c>undefined</c> — and a <c>Deconstruct</c> the app
/// wrote is called (<see cref="PositionalPart"/>). A property subpattern reads its member as a member
/// access of it reads it, through the same strategies, and once for the operation where reading it may run
/// the app's code (<see cref="Read"/>).
/// </summary>
public static class PatternConverter
{
    public static string BuildCondition(PatternSyntax pattern, string access, ConversionContext context)
    {
        switch (pattern)
        {
            case ConstantPatternSyntax constant:
                // `is null` must be LOOSE: the transpiled world produces undefined wherever C#
                // produced null (Array.find for FirstOrDefault, absent properties, defaults), and
                // `=== null` lets undefined sail past the guard — found when a closed mega menu
                // crashed on `panel.Id` after `if (panel is null) return` didn't return.
                if (constant.Expression is LiteralExpressionSyntax { RawKind: (int)SyntaxKind.NullLiteralExpression })
                    return $"{access} == null";
                // `state switch { ClosedGate => … }` — a bare TYPE name PARSES as a constant
                // pattern but BINDS as a type pattern. Emitted as `=== ClosedGate` it compared the
                // value to the class object itself: always false, and the arm silently dead.
                if (TestsAType(constant, context))
                    return TypeCheck(constant.Expression, access, context);
                return ConstantMatch(constant, constant.Expression, access, context);

            case RelationalPatternSyntax relational:
                // A null never matches a relation, where JavaScript's `null < 5` is true: an input that may
                // be null is tested for a value first, so `n is < 5` over an empty `int?` is false, as in C#.
                // Over a box, the relation is of the value it holds, and only a box of the constant's type has it.
                if (context.SemanticHelper.GetType(relational.Expression) is { } compared && Strategies.Boxing.Carries(compared)
                    && context.SemanticHelper.GetOperation(relational) is IPatternOperation { InputType: var over }
                    && Strategies.Boxing.IsABox(over))
                    return $"({Strategies.Boxing.IsBox(compared, access, context)} && {Relation(relational, $"{access}.value", context)})";
                return MayBeNull(relational, context)
                    ? $"({access} != null && {Relation(relational, access, context)})"
                    : Relation(relational, access, context);

            case DeclarationPatternSyntax declaration:
                return TypeCheck(declaration.Type, access, context);

            // `o is int or long`, `int => …`, `case int:` — a type with nothing bound (C# 9). It had
            // no case here, so it fell to the default below and every such test was `false` (#482).
            case TypePatternSyntax typePattern:
                return TypeCheck(typePattern.Type, access, context);

            case RecursivePatternSyntax recursive:
                return BuildRecursive(recursive, access, context);

            case ListPatternSyntax list:
                return BuildList(list, access, context);

            case UnaryPatternSyntax unary when unary.OperatorToken.IsKind(SyntaxKind.NotKeyword):
                return BuildCondition(unary.Pattern, access, context) switch
                {
                    "true" => "false",
                    "false" => "true",
                    var negated => $"!({negated})",
                };

            case BinaryPatternSyntax binary:
                var or = binary.OperatorToken.IsKind(SyntaxKind.OrKeyword);
                var l = BuildCondition(binary.Left, access, context);
                var r = BuildCondition(binary.Right, or ? access : Matched(binary.Left, access, context), context);
                // A left side that matches everything or nothing (`var _`, `not var _`) decides the
                // combination, or hands it to the right, before the right is read: written as it was,
                // `f() is var _ or 1` was `(true || f() === 1)`, and the input's one read sat where it
                // never runs, where C# reads it first (#1149). The right is built all the same, for
                // what it reports.
                return (l, or) switch
                {
                    ("true", true) => "true",
                    ("false", false) => "false",
                    ("false", true) or ("true", false) => r,
                    _ => $"({l} {(or ? "||" : "&&")} {r})",
                };

            case ParenthesizedPatternSyntax paren:
                return BuildCondition(paren.Pattern, access, context);

            // `o is var (a, b)` takes the value apart as `(var a, var b)` does, and never matches a null.
            case VarPatternSyntax { Designation: var designation }:
                return BuildDesignation(designation, access, context);

            case DiscardPatternSyntax:
                return "true";

            case SlicePatternSyntax:
                return "true"; // length is enforced by the containing list pattern

            default:
                return "false";
        }
    }

    /// <summary>
    /// The test that <paramref name="access"/> matches a constant label or pattern, by
    /// <see cref="ConstantTest"/>'s one rule, with the constant the BOUND tree converted to the
    /// input's type: a decimal is the runtime's Decimal, an object <c>===</c> compares by identity, so
    /// <c>d is 1m</c>, <c>case decimal.One:</c> and a <c>1m =&gt;</c> arm never matched, and its exact
    /// value is written from the bound constant, so <c>d is 1</c> meets 1m.
    /// </summary>
    internal static string ConstantMatch(SyntaxNode label, ExpressionSyntax constant, string access,
        ConversionContext context)
    {
        var value = context.SemanticHelper.GetOperation(label) switch
        {
            IConstantPatternOperation pattern => pattern.Value,
            ISingleValueCaseClauseOperation single => single.Value,
            IPatternCaseClauseOperation { Pattern: IConstantPatternOperation pattern } => pattern.Value,
            _ => null,
        };
        var text = DecimalConstant(label, context) is { } exact
            ? ConstantLiteral.Write(exact, null, context)!
            : context.Converter.ConvertExpression(constant);
        // Compared with a value held as object, the member or the float is boxed as that value is (Boxing).
        if (Strategies.Boxing.BoxedConstant(value) is { } boxed)
            text = JsExprWriter.Write(Strategies.Boxing.Box(boxed, JsExpr.Literal(text), context));
        return ConstantTest(access, text, value, context);
    }

    /// <summary>The decimal a constant pattern or a case label compares with, read from the bound
    /// tree after its conversion to the input's type, or null when it compares something else.</summary>
    internal static decimal? DecimalConstant(SyntaxNode label, ConversionContext context) =>
        context.SemanticHelper.GetOperation(label) switch
        {
            IConstantPatternOperation { Value.ConstantValue: { HasValue: true, Value: decimal value } } => value,
            ISingleValueCaseClauseOperation { Value.ConstantValue: { HasValue: true, Value: decimal value } } => value,
            IPatternCaseClauseOperation
            {
                Pattern: IConstantPatternOperation { Value.ConstantValue: { HasValue: true, Value: decimal value } },
            } => value,
            _ => null,
        };

    public static void CollectBindings(PatternSyntax pattern, string access, ConversionContext context,
        List<(string Name, string Access)> bindings)
    {
        switch (pattern)
        {
            // Each binding under the name every reference reads it by (ToJsIdentifier): as source
            // text, `is int @class` bound `@class` and `is int package` a reserved word.
            case VarPatternSyntax { Designation: var designation }:
                CollectDesignated(designation, access, context, bindings);
                break;

            case DeclarationPatternSyntax { Designation: SingleVariableDesignationSyntax d } declaration:
                bindings.Add((d.Identifier.ValueText.ToJsIdentifier(), Matched(declaration, access, context)));
                break;

            case RecursivePatternSyntax recursive:
                access = Matched(recursive, access, context);
                if (recursive.Designation is SingleVariableDesignationSyntax r)
                    bindings.Add((r.Identifier.ValueText.ToJsIdentifier(), access));
                CollectParts(recursive, access, context, bindings);
                if (recursive.PropertyPatternClause != null)
                    foreach (var sp in recursive.PropertyPatternClause.Subpatterns)
                        if (MemberPath(sp) is { } path)
                            CollectBindings(sp.Pattern, Reached(ReadPath(path, access, recursive, context, checks: null), sp.Pattern, context), context, bindings);
                break;

            case ListPatternSyntax list:
                CollectListBindings(list, access, context, bindings);
                break;

            case ParenthesizedPatternSyntax paren:
                CollectBindings(paren.Pattern, access, context, bindings);
                break;

            case BinaryPatternSyntax binary when binary.OperatorToken.IsKind(SyntaxKind.AndKeyword):
                CollectBindings(binary.Left, access, context, bindings);
                CollectBindings(binary.Right, Matched(binary.Left, access, context), context, bindings);
                break;
        }
    }

    /// <summary>What a <c>var</c> pattern's designation tests: nothing for a name or a discard, and what the positional
    /// pattern it stands for does for several, <c>var (a, (b, _))</c>. It answered true for any value, and read none of the
    /// names (#2918).</summary>
    private static string BuildDesignation(VariableDesignationSyntax designation, string access, ConversionContext context) =>
        designation is ParenthesizedVariableDesignationSyntax several ? BuildRecursive(several, access, context) : "true";

    /// <summary>The variables a <c>var</c> pattern's designation binds, each to the part it stands for.</summary>
    private static void CollectDesignated(VariableDesignationSyntax designation, string access, ConversionContext context,
        List<(string Name, string Access)> bindings)
    {
        if (designation is SingleVariableDesignationSyntax single) bindings.Add((single.Identifier.ValueText.ToJsIdentifier(), access));
        else if (designation is ParenthesizedVariableDesignationSyntax several) CollectParts(several, Matched(several, access, context), context, bindings);
    }

    /// <summary>The variables bound in the parts a positional pattern takes the value at <paramref name="access"/> into.</summary>
    private static void CollectParts(SyntaxNode positional, string access, ConversionContext context,
        List<(string Name, string Access)> bindings)
    {
        if (Parts(positional) is not { } parts) return;
        // Read after the test, which called the app's Deconstruct, if the pattern has one.
        var part = PositionalPart(positional, access, context, out _);
        for (var i = 0; i < parts.Count; i++)
        {
            var reached = Reached(part(i), parts[i], context);
            if (parts[i] is PatternSyntax pattern) CollectBindings(pattern, reached, context, bindings);
            else CollectDesignated((VariableDesignationSyntax)parts[i], reached, context, bindings);
        }
    }

    /// <summary>The patterns a positional one asks of each part, or the designations of a <c>var (a, b)</c>, which C# binds as
    /// one. Null for a pattern that takes nothing apart.</summary>
    private static IReadOnlyList<SyntaxNode>? Parts(SyntaxNode pattern) => pattern switch
    {
        RecursivePatternSyntax { PositionalPatternClause: { } clause } => [.. clause.Subpatterns.Select(part => part.Pattern)],
        ParenthesizedVariableDesignationSyntax several => [.. several.Variables],
        _ => null,
    };

    /// <summary>
    /// How the value at <paramref name="access"/> is read once <paramref name="pattern"/> has matched it, which is what a
    /// designation binds, a subpattern reads and the right side of an <c>and</c> is asked: C# types it as the type the
    /// pattern narrowed it to, so a member, a float or a char is out of its box by then (<see cref="Strategies.Boxing.Read"/>).
    /// <c>c is Tone { } t</c> bound the box, and <c>c is Tone and Tone.Cool</c> compared it with a key (#2499).
    /// </summary>
    private static string Matched(SyntaxNode pattern, string access, ConversionContext context)
    {
        while (pattern is ParenthesizedPatternSyntax parenthesized) pattern = parenthesized.Pattern;
        if (context.SemanticHelper.GetOperation(pattern) is not IPatternOperation { InputType: var input, NarrowedType: var narrowed } matched) return access;
        var read = Strategies.Boxing.Read(input, narrowed, access, context);
        // A value matched as an interface or an object is boxed, a copy of its own that every pattern of the operation asks.
        if ((input.UnwrapNullable() ?? input) is var held && narrowed.IsReferenceType && Strategies.ValueCopies.HasABoxOfItsOwn(held, context))
            return context.MatchParts.Copy(access, narrowed, Strategies.Boxing.ChangesWhenBoxed(held) ? read
                : Strategies.Boxing.Read(input, narrowed, JsExprWriter.Write(Strategies.ValueCopies.Box(held, JsExpr.Opaque(access), context)), context));
        // A struct out of a box known for one is a copy of it, the one every pattern of the operation reads.
        if (Strategies.ValueCopies.IsTakenOutOfItsBox(input, narrowed, context))
            return context.MatchParts.Copy(access, narrowed, read);
        // The value a box or a nullable holds is out of it here, and a copy of it by then.
        return SymbolEqualityComparer.Default.Equals(input, narrowed) ? read : Own(read, narrowed, matched, context);
    }

    /// <summary>The value at <paramref name="access"/> as <paramref name="pattern"/>, which a pattern around it hands it to,
    /// is asked of it (<see cref="Own"/>), a copy too where the pattern keeps it
    /// (<see cref="Strategies.ValueCopies.IsKeptByAPattern"/>).</summary>
    private static string Reached(string access, SyntaxNode pattern, ConversionContext context) =>
        context.SemanticHelper.GetOperation(pattern) is not IPatternOperation { InputType: var input } asked ? access
        : Strategies.ValueCopies.IsKeptByAPattern(asked, context) ? Copied(access, input, context)
        : Own(access, input, asked, context);

    /// <summary>
    /// The value of <paramref name="type"/> a pattern reaches at <paramref name="access"/>, a copy of it where the operation
    /// <paramref name="pattern"/> is part of runs a member that writes one: <c>holder is { Cell: { Next: 2 } }</c>, over a getter
    /// that counts its reads, leaves the holder's cell as it was, and every pattern of the operation reads the one copy
    /// (<see cref="MatchParts.Copy"/>). What the operation tests itself is a copy already, or the variable C# runs the member
    /// on (<see cref="Strategies.ValueCopies.Settle"/>).
    /// </summary>
    private static string Own(string access, ITypeSymbol? type, IOperation pattern, ConversionContext context) =>
        Strategies.ValueCopies.IsWrittenByAPattern(type, pattern, context) ? Copied(access, type!, context) : access;

    /// <summary>A copy of the value at <paramref name="access"/>, the one every pattern of the operation reads. A field a generic
    /// class declares and nobody assigned holds none.</summary>
    private static string Copied(string access, ITypeSymbol type, ConversionContext context) =>
        context.MatchParts.Copy(access, type, JsExprWriter.WriteIn(Strategies.ValueCopies.CopyOrNull(type, JsExpr.Opaque(access), context), JsPrecedence.Call));

    private static string BuildRecursive(SyntaxNode pattern, string access,
        ConversionContext context)
    {
        var checks = new List<string>();
        var recursive = pattern as RecursivePatternSyntax;
        var parts = Parts(pattern);
        // `OpenGate(var percent)` — the pattern NAMES a type, and the test must be that type's,
        // not a bare null-check: with two positional arms over a hierarchy, `!= null` made the
        // first arm win every time. TypeCheck asks for null alone only where the value is held as the type
        // already, and reports a type no value in the browser says it is.
        if (recursive?.Type is { } patternType)
            checks.Add(TypeCheck(patternType, access, context));
        // `o is (int n, char c)` over an object, and `o is var (n, c)`, ask for an ITuple of that many items, each held as an object
        // (#3169). The bound tree names that interface where another positional pattern has the Deconstruct it calls.
        else if (parts is { } items
            && context.SemanticHelper.GetOperation(pattern) is IRecursivePatternOperation { DeconstructSymbol: not IMethodSymbol, InputType: var over }
            && Strategies.Boxing.IsABox(over))
        {
            context.UsedHelpers.Add(Eq.Import);
            checks.Add($"{Eq.IsTuple}({access}, {items.Count})");
        }
        else if (recursive?.PropertyPatternClause != null || parts != null)
            checks.Add($"{access} != null");
        access = Matched(pattern, access, context);

        if (parts != null)
        {
            var part = PositionalPart(pattern, access, context, out var called);
            if (called is not null) checks.Add(called);
            for (int i = 0; i < parts.Count; i++)
            {
                var reached = Reached(part(i), parts[i], context);
                var sub = parts[i] is PatternSyntax asked ? BuildCondition(asked, reached, context)
                    : BuildDesignation((VariableDesignationSyntax)parts[i], reached, context);
                if (sub != "true") checks.Add(sub);
            }
        }
        if (recursive?.PropertyPatternClause != null)
            foreach (var sp in recursive.PropertyPatternClause.Subpatterns)
            {
                if (MemberPath(sp) is not { } path) continue;
                var sub = BuildCondition(sp.Pattern, Reached(ReadPath(path, access, recursive, context, checks), sp.Pattern, context), context);
                if (sub != "true") checks.Add(sub);
            }

        return checks.Count > 0 ? "(" + string.Join(" && ", checks) + ")" : $"{access} != null";
    }

    private static string BuildList(ListPatternSyntax list, string access, ConversionContext context)
    {
        var (before, after, sliceIndex) = SliceShape(list);
        if (sliceIndex >= 0) UnnamedCalls.Fence((SlicePatternSyntax)list.Patterns[sliceIndex], context);
        var checks = new List<string>
        {
            $"Array.isArray({access})",
            sliceIndex < 0 ? $"{access}.length === {list.Patterns.Count}" : $"{access}.length >= {before + after}",
        };
        for (int i = 0; i < before; i++)
        {
            var sub = BuildCondition(list.Patterns[i], Reached($"{access}[{i}]", list.Patterns[i], context), context);
            if (sub != "true") checks.Add(sub);
        }
        for (int j = 0; j < after; j++)
        {
            var last = list.Patterns[sliceIndex + 1 + j];
            var sub = BuildCondition(last, Reached($"{access}[{access}.length - {after - j}]", last, context), context);
            if (sub != "true") checks.Add(sub);
        }
        return "(" + string.Join(" && ", checks) + ")";
    }

    private static void CollectListBindings(ListPatternSyntax list, string access,
        ConversionContext context, List<(string Name, string Access)> bindings)
    {
        // The list ITSELF, when the pattern names it (`is [1, _] pair`): declared by the scanner,
        // so it must be assigned here, or it reads undefined where C# reads the list.
        if (list.Designation is SingleVariableDesignationSyntax whole)
            bindings.Add((whole.Identifier.ValueText.ToJsIdentifier(), access));
        var (before, after, sliceIndex) = SliceShape(list);
        for (int i = 0; i < before; i++)
            CollectBindings(list.Patterns[i], Reached($"{access}[{i}]", list.Patterns[i], context), context, bindings);
        if (sliceIndex >= 0 && list.Patterns[sliceIndex] is SlicePatternSyntax { Pattern: { } slicePat })
            CollectBindings(slicePat, $"{access}.slice({before}, {access}.length - {after})", context, bindings);
        for (int j = 0; j < after; j++)
        {
            var last = list.Patterns[sliceIndex + 1 + j];
            CollectBindings(last, Reached($"{access}[{access}.length - {after - j}]", last, context), context, bindings);
        }
    }

    private static (int Before, int After, int SliceIndex) SliceShape(ListPatternSyntax list)
    {
        for (int i = 0; i < list.Patterns.Count; i++)
            if (list.Patterns[i] is SlicePatternSyntax)
                return (i, list.Patterns.Count - i - 1, i);
        return (list.Patterns.Count, 0, -1);
    }

    /// <summary>
    /// How a positional pattern reads its part <c>i</c>, and, for a pattern that goes through a
    /// <c>Deconstruct</c> the app wrote, the test that calls it. Such a <c>Deconstruct</c> is CALLED, as
    /// a deconstruction calls it (<see cref="Strategies.DeconstructionPattern"/>), the one the bound
    /// tree names, and answers an object that holds each part under its parameter's name. Read off the value by those names instead, one that computes a part read
    /// nothing, and one whose out is named after a field that moved a case apart from a property
    /// (#396) read the property: <c>new Point(1, 2) is (1, 2)</c> was false where .NET says true. What
    /// it hands back is held where the pattern-matching operation keeps it (<see cref="MatchParts"/>),
    /// assigned by the first test that reaches it, after the type test, and read by every other test
    /// and binding of the operation, so the operation calls it once for the value, as .NET does. A
    /// record's own <c>Deconstruct</c> and a BCL type's read the members their outs name, and a tuple
    /// reads by index.
    /// </summary>
    private static Func<int, string> PositionalPart(SyntaxNode pattern, string access,
        ConversionContext context, out string? called)
    {
        called = null;
        if (context.SemanticHelper.GetOperation(pattern)
                is not IRecursivePatternOperation { DeconstructSymbol: IMethodSymbol deconstruct }
            || !Strategies.DeconstructionPattern.IsTheApps(deconstruct))
        {
            // The pattern's OWN type decides the deconstruction names — the governing
            // expression's static type may be the base (`GateState`), which deconstructs
            // nothing and left positional access as `[i]` on a plain object: undefined. The bound
            // pattern knows it at every depth, nested in another pattern too.
            var names = PositionalNames(InputType(pattern, context));
            return i => PositionalAccess(access, i, names);
        }
        var outs = deconstruct.Parameters.Where(parameter => parameter.RefKind == RefKind.Out).ToList();
        var parts = JsExprWriter.Write(
            Strategies.DeconstructionPattern.Through(
                deconstruct, InputType(pattern, context), pattern, JsExpr.Opaque(access), context));
        var held = context.MatchParts.Held(access, deconstruct);
        called = $"({held} ?? ({held} = {parts}))";
        return i => $"{held}.{outs[i].Name.ToJsIdentifier()}";
    }

    /// <summary>Deconstruct element names of a non-tuple type (record/struct) for positional access, or
    /// <c>null</c> to fall back to index access (tuples, or unknown types).</summary>
    private static IReadOnlyList<string>? PositionalNames(ITypeSymbol? type)
        => type is { IsTupleType: false } ? type.DeconstructElementNames() : null;

    /// <summary>The type a recursive pattern NAMES (<c>OpenGate(var p)</c> → OpenGate), resolved
    /// through the model; null for type-less patterns or when the model cannot answer.</summary>
    private static ITypeSymbol? PatternType(RecursivePatternSyntax recursive, ConversionContext context)
        => recursive.Type is { } t ? context.SemanticHelper.GetSymbol(t) as ITypeSymbol : null;

    private static string PositionalAccess(string access, int i, IReadOnlyList<string>? names)
        => names != null && i < names.Count ? $"{access}.{names[i]}" : $"{access}[{i}]";

    /// <summary>
    /// The one type test. Public because the binary <c>x is Type</c> form is a separate strategy and
    /// used to carry its OWN copy of this rule — a copy that never learned about vocabulary classes,
    /// which is exactly how one of the two answers went stale without anyone noticing. One rule, one
    /// place, both callers.
    /// </summary>
    /// <summary>
    /// A relational pattern's comparison of a value that is not null. An ENUM's relation compares the
    /// values (#555): a non-flags enum is held as its member's key, which compared alphabetically, and a
    /// 64-bit one's constant is a BigInt.
    /// </summary>
    private static string Relation(RelationalPatternSyntax relational, string access, ConversionContext context)
    {
        if (context.SemanticHelper.GetType(relational.Expression) is INamedTypeSymbol { TypeKind: TypeKind.Enum } enumType
            && context.SemanticHelper.TryGetConstantValue(relational.Expression, out var bound) && bound is not null)
        {
            var value = JsExprWriter.WriteIn(Strategies.Types.EnumShape.ValueOf(enumType, JsExpr.Opaque(access), context),
                JsPrecedence.Relational);
            var limit = Strategies.Types.EnumShape.ValueLiteral(enumType,
                System.Convert.ToDecimal(bound, System.Globalization.CultureInfo.InvariantCulture));
            return $"{value} {relational.OperatorToken.Text} {limit}";
        }
        return $"{access} {relational.OperatorToken.Text} {context.Converter.ConvertExpression(relational.Expression)}";
    }

    /// <summary>Whether a relational pattern's input may be null: a nullable value type, or a reference type
    /// the relation reads a number out of. Without a model the input is taken as a value, as it was.</summary>
    private static bool MayBeNull(RelationalPatternSyntax relational, ConversionContext context) =>
        context.SemanticHelper.GetOperation(relational) is IPatternOperation { InputType: { } input }
        && (input.IsNullableValue() || !input.IsValueType);

    /// <summary>
    /// Whether a constant pattern or a case label, which PARSES as a constant because a type name and a constant
    /// read alike (<c>case Circle:</c>, <c>Outer.Inner =&gt;</c>), BINDS as a type pattern: asked of the bound tree,
    /// never of the spelling, so a qualified name and a name a constant could also be are told apart by what they
    /// are. Emitted as a constant it compared the value with the class object itself, never true (#2222).
    /// </summary>
    internal static bool TestsAType(SyntaxNode label, ConversionContext context) =>
        context.SemanticHelper.GetOperation(label) is ITypePatternOperation
            or IPatternCaseClauseOperation { Pattern: ITypePatternOperation };

    /// <summary>Whether what a value is held as, <paramref name="input"/>, says that an array it is holds what
    /// <paramref name="array"/> does: the sequence is of that type, or of one C# converts to it by reference.</summary>
    private static bool HoldsElementsOf(ITypeSymbol? input, IArrayTypeSymbol array, ConversionContext context) =>
        IsAlways(input.GetEnumerableElementType(), array.ElementType, context);

    /// <summary>Whether a value held as <paramref name="held"/> is a <paramref name="type"/> whenever it is not null: the
    /// same type, or one C# converts to it by reference.</summary>
    private static bool IsAlways(ITypeSymbol? held, ITypeSymbol type, ConversionContext context) =>
        held is not null
        && context.SemanticModel?.Compilation is CSharpCompilation compilation
        && compilation.ClassifyConversion(held, type) is { IsIdentity: true } or { IsReference: true, IsImplicit: true };

    /// <summary>Whether what a value is held as, <paramref name="input"/>, is <paramref name="type"/> or a class that derives
    /// from it, a nullable read as its value: a test of it is then a test for null.</summary>
    private static bool IsHeldAs(ITypeSymbol? input, ITypeSymbol type)
    {
        for (var at = input.UnwrapNullable(); at is not null; at = at.BaseType)
            if (SymbolEqualityComparer.Default.Equals(at, type)) return true;
        return false;
    }

    /// <summary>The test that <paramref name="access"/> is a <paramref name="typeSyntax"/>: a type's name, or the
    /// expression a type pattern's label parsed as when the name is qualified.</summary>
    public static string TypeCheck(ExpressionSyntax typeSyntax, string access, ConversionContext context) =>
        TypeCheck(typeSyntax, Strategies.Boxing.InputOf(typeSyntax, context), access, context);

    /// <summary>The same test over a value held as <paramref name="input"/>, for one whose operand is no node of the C#:
    /// an element of <c>OfType&lt;T&gt;()</c>, which is asked what <c>x is T</c> asks (#2626).</summary>
    public static string TypeCheck(ExpressionSyntax typeSyntax, ITypeSymbol? input, string access, ConversionContext context)
    {
        // A nullable is boxed as its value, so `o is int?` asks what `o is int` asks.
        var type = (context.SemanticHelper.GetSymbol(typeSyntax) as ITypeSymbol).UnwrapNullable();
        // A type the platform represents by a value of its own, read off the SYMBOL: the spelling
        // missed `Int32` and `System.Int64`, and asked a long, which is a BigInt here, whether it was
        // a number, so `o is long` was false for every long.
        // An enum, a float or a char tested over a value held as object is asked of its box (Boxing): its key was a string,
        // its number a double and a char a text, so `o is Tone` was any value and `o is string` a member (#552, #954, #3169). A package's
        // enum is not: the package's fence below refuses its test (EQ2004), as it refuses every other type of a
        // package, since a value of it the server hands over arrives with no box to ask. One of the SDK's own is written
        // in a box as an app's is, wherever it is declared.
        var ofAPackage = type is not null && type.IsPackages()
            && !(type.TypeKind == TypeKind.Enum && type.ContainingAssembly?.IsSdk() == true);
        // A value held as the type already is one unless it is null, which is all C# asks: `upload is StoredUpload u`
        // over a `StoredUpload?`. The browser answers that of any type, one it has nothing of included.
        var held = type is not null && IsHeldAs(input, type);
        if (!ofAPackage)
        {
            if (Strategies.Boxing.TestsABox(typeSyntax, input, context))
                return Strategies.Boxing.IsBox(context.SemanticHelper.GetType(typeSyntax)!, access, context);
            // A tuple or a pair is an array, so one held as object is asked how many items it has and what each is.
            if (Strategies.Boxing.IsABox(input) && Strategies.Boxing.ItemsOf(type) is not null)
            {
                var items = Strategies.Boxing.TestOf(type!, access, context, out var untold);
                if (untold is null) return $"({items})";
                context.Report(typeSyntax, ConversionSeverity.Error, "EQ2004",
                    $"A type test of '{typeSyntax}' over a value held as '{input!.ToDisplayString()}' has no JavaScript translation: the browser "
                    + $"holds nothing that says an item of it is a '{untold.ToDisplayString()}'. Keep the value in a member of its own type, or "
                    + "in a class, a record or a struct of your own, and test that.");
                return "false";
            }
        }
        if (type is INamedTypeSymbol known && ScalarCheck(known, access, context) is { } scalar)
            return scalar;
        switch ((typeSyntax is NullableTypeSyntax nullable ? nullable.ElementType : typeSyntax).ValueText())
        {
            case "string": return $"typeof {access} === 'string'";
            case "int" or "double" or "float" or "decimal" or "number":
                return $"typeof {access} === 'number'";
            case "long": return $"typeof {access} === 'bigint'";
            case "bool" or "boolean": return $"typeof {access} === 'boolean'";
        }


        // A class that lowers to a REAL JS class supports `instanceof`. That is the whole VOCABULARY
        // — every `VisualNode` is an `export class` in the runtime, components included (UiComponent
        // derives from VisualNode). An exception is an Error carrying its .NET types, which its own
        // test reads. A class of .NET's says its own name (TypesTheirValuesSay), and a type no value says it is
        // is refused below: an enum lowers to a string literal, a value type to a plain config object.
        //
        // It used to be components ONLY, and the fallback is where that hurt: `leading switch { Icon
        // icon => …, Avatar avatar => … }` emitted `_s != null` for the Icon arm, so the FIRST arm
        // matched everything and the Avatar arm was dead code. A wrong answer with no diagnostic —
        // caught by tsc complaining about `.size` on a VisualNode, which is luck, not a net.
        // A CLASS or a STRUCT: a record struct is a real class on the other side too (a boxed one is
        // exactly what a type pattern over `object` meets), so the same `instanceof` is its test.
        if (type is INamedTypeSymbol { TypeKind: TypeKind.Class or TypeKind.Struct } named)
        {
            // `e is ArgumentException`, a switch arm over exceptions, `e as …` and a typed catch, the
            // same test: was `!= null`, so the first arm took every exception (#474).
            if (ExceptionTypes.Is(named))
            {
                ExceptionTypes.RefuseOpen(named, typeSyntax, tested: true, context);
                return ExceptionTypes.Test(access, named, context);
            }

            // The APP's own classes, records and structs are emitted as real JS classes too, so the
            // honest test is the same `instanceof` — without it, `state switch { ClosedGate => …,
            // OpenGate o => … }` emitted `!= null` for every arm and the FIRST one always won.
            // Known caveat: a value that crossed the SERVER boundary as JSON is a plain object and
            // fails instanceof — pattern-match client-constructed values, not raw prefetch payloads.
            // Either way the name is the twin's, which a nested component's is too (`o is Host.Page`
            // tests `Host$Page`, #584), and it reaches the import list, or the module references a
            // free variable.
            if (named.ReportIfKeptOut(typeSyntax, context)) return "false";
            // A type of an assembly that only a host uses, `node is FlexNode`: the test named a class the runtime
            // does not export, and the page stopped at a ReferenceError (#2552).
            if (!held && named.ReportIfHostOnlyType(typeSyntax, context)) return "false";
            if (IsAJsClass(named))
                return $"{access} instanceof {named.IntroduceTwin(context)}";
        }

        // A package's type has no module and no twin, so nothing in the browser can say a value is one:
        // the test below answered true for any value, and `as` handed the value back (#951).
        if (ofAPackage && !held)
        {
            context.Report(typeSyntax, ConversionSeverity.Error, "EQ2004",
                $"A type test of '{type!.ToDisplayString()}' has no JavaScript translation: {type.PackageReason()}. "
                + type.PackageRemedy());
            return "false";
        }

        // A type the runtime has the shape of alone, or whose value is its data alone, is an object like any other, and no
        // value of it says it is one.
        if (!held && (type?.IsAShape() == true || type.TwinIsData()))
        {
            context.Report(typeSyntax, ConversionSeverity.Error, "EQ2004",
                $"A type test of '{type!.ToDisplayString()}' has no JavaScript translation: the browser holds it as the object its "
                + "members make, with no class to ask. Test for the other types the value may be, or hold it in a member of its own type.");
            return "false";
        }

        // An INTERFACE: what the value's class declares it implements, or a refusal where the browser cannot say
        // (#1464). It fell through to a null check, so any value passed. A package's interface is EQ2004's
        // above, which names its assembly.
        if (type is INamedTypeSymbol { TypeKind: TypeKind.Interface } contract)
            return InterfaceTests.Test(contract, access, typeSyntax, context);

        // A TYPE PARAMETER: the browser carries no type arguments at run time. A closed construction is marked with
        // them as text ($eq.closing), and "is a T" takes a subclass, which no text answers. So nothing can say what T
        // is, and the test fell to the line below, true for any value that is not null: a factory of one recognizer
        // said it made every one (#1846). A construct the model cannot answer is a build error, never a guess.
        if (type is ITypeParameterSymbol parameter)
        {
            context.Report(typeSyntax, ConversionSeverity.Error, "EQ2016",
                $"A type test against the type parameter '{parameter.Name}' has no JavaScript translation: the browser "
                + "carries no type arguments at run time, so nothing says what "
                + $"'{parameter.Name}' is. Pass the test in (a Func<object, bool>, or the Type to compare), or test for a "
                + "class the value is.");
            return "false";
        }

        // An ARRAY is a JavaScript array, and what its elements are only the type the value is held as says: over an
        // `object`, `string[]` would take an `int[]`, and the first array arm of a switch every array.
        if (type is IArrayTypeSymbol { Rank: 1 } array)
        {
            if (!HoldsElementsOf(input, array, context))
            {
                context.Report(typeSyntax, ConversionSeverity.Error, "EQ2004",
                    $"A type test of '{typeSyntax}' over a value held as '{input?.ToDisplayString() ?? "object"}' has no "
                    + "JavaScript translation: every array is one JavaScript array in the browser, which does not say what its elements "
                    + $"are. Test a value whose type says it, such as an 'IEnumerable<{array.ElementType.ToDisplayString()}>', or ask the elements.");
                return "false";
            }
            // The bytes a file or a passkey hands over are a Uint8Array, a `byte[]` too.
            return array.ElementType.SpecialType == SpecialType.System_Byte
                ? $"(Array.isArray({access}) || {access} instanceof Uint8Array)"
                : $"Array.isArray({access})";
        }

        // One of more dimensions is the runtime's own class (#2651), which says no more of its elements. No interface of
        // .NET's says them either, so only a value already held as such an array is known to be one, when it is not null.
        if (type is IArrayTypeSymbol rectangular)
        {
            if (IsAlways(input, rectangular, context)) return $"{access} != null";
            context.Report(typeSyntax, ConversionSeverity.Error, "EQ2004",
                $"A type test of '{typeSyntax}' over a value held as '{input?.ToDisplayString() ?? "object"}' has no "
                + "JavaScript translation: the array the browser holds does not say what its elements are. Keep the value in a "
                + "member of its own type, or in a type of your own, and test that.");
            return "false";
        }

        // A LIST is a JavaScript array too, so a value that is none is no list. Which list it is, and that it is a list,
        // the browser does not carry: `o is List<int>` holds for an array of ints and a list of strings, and for a value
        // tuple, which no mark tells from a list the server sent.
        if (type?.OriginalDefinition.ToDisplayString() == "System.Collections.Generic.List<T>")
            return $"Array.isArray({access})";

        // A LOOKUP is the array of its groups `ToLookup` makes, and nothing in it says so. A value whose type says it is a lookup of
        // these types is one where it is an array: .NET has no other class for it, and one of the app's is no array.
        if (type is INamedTypeSymbol { Name: "Lookup" } lookup && Strategies.Linq.LookupStrategy.IsLookup(lookup)
            && lookup.AllInterfaces.Any(said => Strategies.Linq.LookupStrategy.IsLookup(said) && SymbolEqualityComparer.Default.Equals(said, input)))
            return $"Array.isArray({access})";

        // Every value is an object, and one held as the type already is one unless it is null. With no model nothing says
        // what the type is, so the value is asked for alone.
        if (type is null or { SpecialType: SpecialType.System_Object } or { TypeKind: TypeKind.Dynamic or TypeKind.Error }
            || held || IsAlways(input, type, context))
            return $"{access} != null";

        // Any node, and a class of .NET's whose values say which they are: a dictionary, a set, a queue, a StringBuilder (#3163).
        if (type is INamedTypeSymbol asked && (NodeTest(asked, access, context) ?? VocabularyTest(asked, access, context)
                ?? Strategies.TypesTheirValuesSay.Test(asked, access, context)) is { } said)
            return said;

        // Nothing the browser holds says a value is one: a Guid is a string there, every delegate a function, and it has no
        // Uri at all. The test was for null, so the first of these arms took every value.
        context.Report(typeSyntax, ConversionSeverity.Error, "EQ2004",
            $"A type test of '{type.ToDisplayString()}' over a value held as '{input?.ToDisplayString() ?? "object"}' has no JavaScript "
            + "translation: nothing the browser holds says a value is one. Test for the other types the value may be, or hold it in a "
            + "member of its own type.");
        return "false";
    }

    /// <summary>
    /// The test that <paramref name="access"/> is a node of the vocabulary, where <paramref name="type"/> is <c>VisualNode</c>, or
    /// null for any other type. A component is a node in C#, and in the runtime a class of its own beside the nodes', which extends
    /// what every component of a page does: so the two are asked. The rule for a node's class reads a type's bases, and
    /// <c>VisualNode</c> has none, so <c>o is VisualNode</c> was whether the value is there.
    /// </summary>
    private static string? NodeTest(INamedTypeSymbol type, string access, ConversionContext context) =>
        type is { Name: "VisualNode", ContainingType: null } && type.ContainingNamespace?.ToDisplayString() == "eQuantic.UI.Primitives"
        && type.ContainingAssembly.GetTypeByMetadataName("eQuantic.UI.Primitives.UiComponent") is { } component
            ? $"({access} instanceof {type.IntroduceTwin(context)} || {access} instanceof {component.IntroduceTwin(context)})"
            : null;

    /// <summary>
    /// The test that <paramref name="access"/> is a <paramref name="type"/> of the visual vocabulary that is no node, a brush or a
    /// gradient, or null for any other type. The runtime exports a class of its name for each, unless the type says it is a shape or
    /// its data alone, or stays on the server. It is asked only of a value held as something wider: one held as the type may still
    /// be the number its twin takes, which is not an instance yet.
    /// </summary>
    private static string? VocabularyTest(INamedTypeSymbol type, string access, ConversionContext context) =>
        type is { IsStatic: false, IsGenericType: false, ContainingType: null, TypeKind: TypeKind.Class or TypeKind.Struct }
        && type.IsInARuntimeNamespace(Services.RuntimeProvidedTypeScanner.HandWrittenNamespaces)
        && !type.IsAShape() && !type.TwinIsData() && !type.IsHostOnly()
            ? $"{access} instanceof {type.IntroduceTwin(context)}"
            : null;

    /// <summary>
    /// The test that <paramref name="access"/> is a <paramref name="type"/> no syntax names, the type an interface's typed
    /// <c>Equals</c> is over, or null where nothing the browser holds says a value is one: an enum's member, a package's type,
    /// one whose value is its data alone. It asks what <c>x is T</c> asks and refuses nothing, since the C# tested nothing. The value is
    /// one generic code hands over, so an item of a tuple is in no box and is asked what it is without one (#3169).
    /// <paramref name="byName"/> asks a class for the name its twin declares, with no import (<see cref="TypesAskedByName"/>).
    /// </summary>
    internal static string? TypeTest(ITypeSymbol type, string access, ConversionContext context, bool byName = false)
    {
        switch (type.UnwrapNullable())
        {
            case IArrayTypeSymbol { Rank: 1 }:
                return $"(Array.isArray({access}) || {access} instanceof Uint8Array)";
            case INamedTypeSymbol list when list.OriginalDefinition.ToDisplayString() == "System.Collections.Generic.List<T>":
                return $"Array.isArray({access})";
            case INamedTypeSymbol { TypeKind: TypeKind.Interface } contract:
                return InterfaceTests.TestOf(contract, access, context);
            case INamedTypeSymbol items when Strategies.Boxing.ItemsOf(items) is not null:
                return Strategies.Boxing.TestOf(items, access, context, out var untold, unboxing: true) is var told && untold is null ? $"({told})" : null;
            case INamedTypeSymbol { TypeKind: TypeKind.Class or TypeKind.Struct } named:
                if ((ScalarCheck(named, access, context) ?? NodeTest(named, access, context)
                        ?? Strategies.TypesTheirValuesSay.Test(named, access, context)) is { } answered) return answered;
                if (ExceptionTypes.Is(named)) return ExceptionTypes.Test(access, named, context);
                if (VocabularyTest(named, access, context) is { } vocabulary) return vocabulary;
                return IsAJsClass(named) && !named.IsPackages() && !named.IsKeptOut() && !named.IsHostOnly()
                    && !named.IsAShape() && !named.TwinIsData() && TwinBase.RefusalOf(named) is null
                    ? byName ? InterfaceTests.Declares(access, TypesAskedByName.NameOf(named), context) : $"{access} instanceof {named.IntroduceTwin(context)}"
                    : null;
            default:
                return null;
        }
    }

    /// <summary>
    /// The test that a value IS a constant, as a constant pattern asks it, by the constant's bound
    /// value. A null is any absence, as <c>is null</c> is. A decimal is an object on this side and
    /// compares by value, and so does a NaN, which a pattern matches where <c>===</c> never does.
    /// Anything else is <c>===</c> its literal. One rule for <c>x is 5</c>, <c>case Limits.Max:</c>
    /// and the binary <c>x is Limits.Max</c>, which parses as a type test and binds as a constant
    /// (#451).
    /// </summary>
    internal static string ConstantTest(string access, string constant, IOperation? value, ConversionContext context)
    {
        if (value?.ConstantValue is { HasValue: true } known)
        {
            if (known.Value is null) return $"{access} == null";
            if (known.Value is decimal or double.NaN or float.NaN)
            {
                context.UsedHelpers.Add(Eq.Import);
                return $"{Eq.Equals}({access}, {constant})";
            }
        }
        // A member, a float or a char compared with a value held as object is a box compared with a box (Boxing).
        if (Strategies.Boxing.BoxedConstant(value) is not null)
        {
            context.UsedHelpers.Add(Eq.Import);
            return $"{Eq.Equals}({access}, {constant})";
        }
        return $"{access} === {constant}";
    }

    /// <summary>
    /// The test for a type the browser holds as a value of its own: a string (a char is one too), a
    /// bool, a long as a BigInt, an integer as a whole number, a real as any number, and a decimal, the
    /// dates and .NET's regular expressions as the runtime's classes. Null for every other type. A boxed double holding a whole
    /// number still tests as an int, since both are one JavaScript number.
    /// </summary>
    private static string? ScalarCheck(INamedTypeSymbol type, string access, ConversionContext context)
    {
        switch (type.SpecialType)
        {
            case SpecialType.System_String:
                return $"typeof {access} === 'string'";
            // A char is one UTF-16 code unit, a string of one here: any longer string is not one.
            case SpecialType.System_Char:
                return $"typeof {access} === 'string' && {access}.length === 1";
            case SpecialType.System_Boolean:
                return $"typeof {access} === 'boolean'";
            case SpecialType.System_Int64 or SpecialType.System_UInt64 or SpecialType.System_IntPtr or SpecialType.System_UIntPtr:
                return $"typeof {access} === 'bigint'";
            case SpecialType.System_Int32 or SpecialType.System_Int16 or SpecialType.System_SByte
                or SpecialType.System_Byte or SpecialType.System_UInt16 or SpecialType.System_UInt32:
                return $"Number.isInteger({access})";
            case SpecialType.System_Double or SpecialType.System_Single:
                return $"typeof {access} === 'number'";
            case SpecialType.System_Decimal or SpecialType.System_DateTime:
                context.UsedRuntimeTypes.Add(type.Name);
                return $"{access} instanceof {type.Name}";
        }
        if (type.ContainingNamespace?.ToDisplayString() == "System"
            && type.Name is "TimeSpan" or "DateOnly" or "TimeOnly" or "DateTimeOffset")
        {
            context.UsedRuntimeTypes.Add(type.Name);
            return $"{access} instanceof {type.Name}";
        }
        if (Strategies.Types.RegexStrategy.TwinOf(type) is { } twin)
        {
            context.UsedRuntimeTypes.Add(twin);
            return $"{access} instanceof {twin}";
        }
        return null;
    }

    /// <summary>
    /// Whether a value of this type is an instance of a class of its own on the other side, a prototype
    /// <c>instanceof</c> reads: a type of the transpiled libraries or the vocabulary
    /// (<see cref="LowersToAJsClass"/>), or one of the app's (<see cref="IsEmittedAppType"/>). The one rule a
    /// type test and a comparison of runtime types (<c>RuntimeTypeEqualityStrategy</c>) both read.
    /// </summary>
    internal static bool IsAJsClass(INamedTypeSymbol type) => LowersToAJsClass(type) || IsEmittedAppType(type);

    /// <summary>
    /// Whether this is one of the APP's own types, whose twin the compiler emits as a class. A class
    /// declared in source always was. A STRUCT is when it is the app's and its twin is emitted
    /// (<see cref="RecordTypeEmitter.CanEmit"/>, the parser's own rule): a vocabulary struct declared
    /// in source — a probe, the library's own build — still has a hand-written twin, some of them
    /// plain objects, and <c>instanceof</c> against one is a TypeError rather than an answer.
    /// </summary>
    private static bool IsEmittedAppType(INamedTypeSymbol type)
    {
        if (!type.Locations.Any(location => location.IsInSource)) return false;
        if (type.TypeKind == TypeKind.Class) return true;
        return !type.IsRuntimeProvided() && RecordTypeEmitter.EmitsTwin(type);
    }

    /// <summary>
    /// Whether this type exists as a real class on the other side — every vocabulary node does, and
    /// so does every class and record of the code engine, the component library and the charts,
    /// which the compiler transpiles whole. That is what makes <c>instanceof</c> the honest test for
    /// them; anywhere else the vocabulary's twins may be written by hand, and a type test there asks for the
    /// class the runtime exports (<c>VocabularyTest</c>) or is refused. A class that says the runtime provides it (<c>HtmlStyle</c>, <c>DynamicElement</c>) is
    /// one it exports, unless it says it is a shape alone.
    /// </summary>
    private static bool LowersToAJsClass(INamedTypeSymbol type)
    {
        if (type.IsTranspiledRuntime() || type.TwinIsTranspiled() || type.IsAnExportedClass())
            return true;
        for (var baseType = type.BaseType; baseType != null; baseType = baseType.BaseType)
        {
            if (baseType.Name is "VisualNode" or "UiComponent"
                && baseType.ContainingNamespace?.ToDisplayString() == "eQuantic.UI.Primitives")
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>
    /// The members a subpattern names, outermost first: one for <c>{ X: … }</c>, the whole path for
    /// the extended <c>{ A.B.C: … }</c>. Each is the name the model binds to its member, beside the
    /// in-tree node that READS it: the name itself for the first, and for each one after, the member
    /// access <c>A.B</c> the path spells, whose receiver is the member before it. The path was
    /// lower-cased as ONE name, so <c>{ Changes.Count: > 0 }</c> read <c>changes.Count</c>, undefined,
    /// and was quietly always false.
    /// </summary>
    private static List<(SimpleNameSyntax Name, ExpressionSyntax Read)>? MemberPath(SubpatternSyntax sp)
    {
        if (sp.NameColon is { } nameColon) return [(nameColon.Name, nameColon.Name)];
        if (sp.ExpressionColon is not { } expressionColon) return null;
        var path = new List<(SimpleNameSyntax Name, ExpressionSyntax Read)>();
        var at = expressionColon.Expression;
        while (at is MemberAccessExpressionSyntax member)
        {
            path.Insert(0, (member.Name, member));
            at = member.Expression;
        }
        // C# accepts nothing else before the colon (CS8918): a name, then members of it.
        if (at is not IdentifierNameSyntax first) return null;
        path.Insert(0, (first, first));
        return path;
    }

    /// <summary>
    /// The value a subpattern's path is read from, member by member, with the null test of every member
    /// before the last: <c>{ A.B: p }</c> is <c>{ A: { B: p } }</c>, so a null on the way answers false, as
    /// C#'s does, rather than reading through it. Its first member is read from the value the pattern
    /// tests, whose type is the BOUND pattern's (<see cref="InputType"/>), and each one after from the
    /// member before it, whose type is the model's answer for the path's own member access.
    /// </summary>
    private static string ReadPath(List<(SimpleNameSyntax Name, ExpressionSyntax Read)> path, string access,
        RecursivePatternSyntax recursive, ConversionContext context, List<string>? checks)
    {
        var at = access;
        for (var i = 0; i < path.Count; i++)
        {
            if (i > 0) checks?.Add($"{at} != null");
            var receiver = i == 0
                ? InputType(recursive, context)
                : context.SemanticHelper.GetType(((MemberAccessExpressionSyntax)path[i].Read).Expression);
            if (i > 0 && context.SemanticHelper.GetOperation(recursive) is { } pattern) at = Own(at, receiver.UnwrapNullable(), pattern, context);
            at = Read(at, receiver, path[i].Name, path[i].Read, context);
        }
        return at;
    }

    /// <summary>
    /// The type of the value a recursive pattern reads its members from, as the bound tree narrows it: the
    /// type it names (<c>Stats { Count: 4 }</c> over an <c>object</c>), or the type of what it tests. Asked
    /// of the pattern itself, so a pattern nested in another, in a positional part or in a list's element
    /// knows it as the outermost does: handed down from the subject alone, a nested one knew nothing, and
    /// <c>{ Roles: { Count: 1 } }</c> over a set counted a <c>length</c> it does not have.
    /// </summary>
    private static ITypeSymbol? InputType(SyntaxNode pattern, ConversionContext context) =>
        context.SemanticHelper.GetOperation(pattern) is IRecursivePatternOperation { NarrowedType: { } narrowed }
            ? narrowed
            : pattern is RecursivePatternSyntax recursive ? PatternType(recursive, context) : null;

    /// <summary>
    /// A property pattern names a MEMBER, and reads it as a member access of it reads it, because it IS
    /// one: the read is written as a member access on a placeholder that stands for the value read from
    /// (<see cref="Placeholders"/>), and handed to the converter, which translates it as it translates any
    /// other. The placeholder is that value already translated, of the type the model gives it, a
    /// nullable's value's (a pattern tests it is there first), and the access stands for the in-tree node
    /// that reads the member, so the model answers for it with the member's symbol.
    /// <para>
    /// Every strategy that translates a member access translates the pattern's read with it, and every
    /// fence that refuses one refuses the other. The pattern used to keep a table of its own: a field in
    /// its slot, a sorted set's ends, a <c>Count</c> by its receiver's type and anything else by its
    /// camelCase name. A tuple's <c>Item1</c> was read as a field, where a tuple is an array; a
    /// dictionary's <c>Keys</c> as a property the Map has not; a nested pattern's <c>Count</c> with no
    /// receiver type, as an array's <c>length</c>; and a .NET member no browser value carries was named
    /// with no diagnostic (#920). Each answered false where .NET answered true.
    /// </para>
    /// <para>
    /// A member whose read may run the app's code is read once for the pattern-matching operation, however
    /// many of its tests and bindings read it (<see cref="MayRunTheAppsCode"/>): what is answered here is the
    /// name the operation reads it by, which it settles once it is written (<see cref="MatchParts"/>).
    /// </para>
    /// </summary>
    private static string Read(string at, ITypeSymbol? receiver, SimpleNameSyntax name, ExpressionSyntax read,
        ConversionContext context)
    {
        var access = SyntaxFactory.MemberAccessExpression(SyntaxKind.SimpleMemberAccessExpression,
            context.Placeholders.For(JsExpr.Opaque(at)), name.WithoutTrivia());
        context.SemanticHelper.MapType(access.Expression, receiver.UnwrapNullable());
        context.SemanticHelper.MapSynthetic(access, read);
        context.SemanticHelper.MapSynthetic(access.Name, name);
        var member = context.SemanticHelper.GetSymbol(name);
        // The model types a name before a colon as nothing: the member's own type is the read's.
        context.SemanticHelper.MapType(access, member switch
        {
            IPropertySymbol property => property.Type,
            IFieldSymbol field => field.Type,
            _ => null,
        });
        // Spliced as it is, the receiver of the next member of a path among other places: written as one.
        var written = JsExprWriter.WriteIn(context.Converter.ConvertIr(access), JsPrecedence.Call);
        return member is not null && MayRunTheAppsCode(member) ? context.MatchParts.Member(at, member, written) : written;
    }

    /// <summary>
    /// Whether reading <paramref name="member"/> can run the app's code, so the operation reads it once instead of at
    /// every mention: a property the app declares with an accessor of its own, and one an override or an implementation
    /// may answer for (abstract, virtual, an override, an interface's), whoever declares it. An exception of the app's
    /// answers for .NET's <c>Message</c>, and a collection of the app's for <c>IReadOnlyCollection&lt;T&gt;.Count</c>,
    /// read through .NET's type (#3058). Nothing in the build says that no class does: a library, and the SDK's own
    /// components, are compiled before the app that hands them one.
    /// A field, an auto-property the twin keeps under its own name (<see cref="PropertyStore.IsKeptUnderItsName"/>)
    /// and a property of another assembly's nobody can override (a list's <c>Count</c>, a string's <c>Length</c>) are
    /// written where the pattern reads them.
    /// </summary>
    private static bool MayRunTheAppsCode(ISymbol member) => member is IPropertySymbol property
        && (property.IsAbstract || property.IsVirtual || property.IsOverride
            || property.OriginalDefinition.ReadDeclarations().Any(reference =>
                reference.GetSyntax() is PropertyDeclarationSyntax declared && !PropertyStore.IsKeptUnderItsName(declared)));
}
