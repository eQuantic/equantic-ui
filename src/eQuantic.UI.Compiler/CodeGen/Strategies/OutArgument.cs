using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using eQuantic.UI.Compiler.CodeGen.Extensions;
using eQuantic.UI.Compiler.CodeGen.Ir;

namespace eQuantic.UI.Compiler.CodeGen.Strategies;

/// <summary>
/// The <c>out</c> argument of a method a strategy lowers INLINE — <c>int.TryParse</c>,
/// <c>decimal.TryParse</c>, <c>TryGetValue</c> — where the lowering writes the variable itself,
/// because no body the transpiler writes takes a reference to it (<see cref="VariableReference"/>).
/// <para>
/// One owner, because the copies diverged. The parse lowerings had learnt that a discard receives
/// nothing and that a field is written through <c>this</c>; TryGetValue kept a copy that took the
/// argument's SOURCE TEXT, so <c>out _</c> assigned an undeclared <c>_</c> and <c>out _field</c> an
/// undeclared <c>_field</c> — a ReferenceError at the first hit, since a module is strict.
/// </para>
/// </summary>
internal static class OutArgument
{
    /// <summary>
    /// What a miss leaves in the out: the default of <paramref name="type"/>, as .NET leaves it. In TypeScript a null
    /// default is written <c>null!</c>: an <c>out var</c> is declared by its named type, which a <c>TryGetValue</c>
    /// declares <c>[MaybeNullWhen(false)]</c>, so .NET leaves a null in a variable whose type does not admit one, and
    /// TypeScript refuses <c>arena = null</c> for a <c>GestureArenaPointer</c> where C#'s flow analysis knows the miss
    /// returned before any read (#1858). The one writer of an inline lowering's miss.
    /// </summary>
    public static string Missed(ITypeSymbol? type, ConversionContext context) =>
        DefaultValue.Of(type, context) is var value && value == "null" && context.TypeAnnotations ? "null!" : value;

    /// <summary>What the variable <paramref name="argument"/> names is given of <paramref name="value"/>, an out of
    /// <paramref name="type"/>. An object and a dynamic are one type to C#, which shows no conversion where a <c>dynamic</c>
    /// takes an <c>object</c>: its box is taken off here.</summary>
    public static JsExpr Given(ArgumentSyntax argument, ITypeSymbol? type, JsExpr value, ConversionContext context) =>
        Boxing.IntoADynamic(type, context.SemanticHelper.GetType(argument.Expression), value, context) ?? value;

    /// <summary><c>out _</c>, <c>out var _</c> and <c>out T _</c>: a discard, which nothing reads.
    /// Converted as a name, <c>_</c> read as a member of the component: <c>this._ = …</c> gave it a
    /// property nobody declared.</summary>
    public static bool IsDiscard(ArgumentSyntax argument, ConversionContext context) => argument.Expression switch
    {
        DeclarationExpressionSyntax { Designation: DiscardDesignationSyntax } => true,
        IdentifierNameSyntax { Identifier.ValueText: "_" } discard =>
            context.SemanticHelper.GetSymbol(discard) is null or IDiscardSymbol,
        _ => false,
    };

    /// <summary>What the argument assigns: the variable it declares, which the statement around the call declares
    /// under the same name, or the one it names.</summary>
    public static string Target(ArgumentSyntax argument, ConversionContext context) => argument.Expression switch
    {
        DeclarationExpressionSyntax { Designation: SingleVariableDesignationSyntax single } =>
            single.Identifier.ValueText.ToJsIdentifier(),
        DeclarationExpressionSyntax => "",
        var expression => context.Converter.ConvertExpression(expression),
    };

    /// <summary>A target a second mention cannot change: a bare name, which is a local or a
    /// parameter here (the template writer's own rule: a plain name's second read cannot be
    /// observed). An element or a member (<c>this.x</c>) may have an effect or an accessor of its
    /// own, so it is named once.</summary>
    public static bool IsBareName(string target) =>
        System.Text.RegularExpressions.Regex.IsMatch(target, @"^[A-Za-z_$][A-Za-z0-9_$]*$");

    /// <summary>
    /// The target as a PLACE in a template. A bare name is itself. Anything else is split into the
    /// parts it reads — <c>values[index++]</c> into the array and the index, <c>this.total</c> into
    /// the object — each handed to <paramref name="hole"/>, which gives it a part of the template
    /// and answers the hole that names it, in the order it is handed over. So the template's
    /// writer evaluates each part ONCE, however many branches assign the place, and a named
    /// argument that puts the out first still has its effects run first. The mutable values the
    /// place is a member of go into <paramref name="holders"/>, outermost first, by the same parts.
    /// </summary>
    public static string Place(ArgumentSyntax argument, ConversionContext context, Func<JsExpr, string> hole,
        List<ValueCopies.Holder>? holders = null)
    {
        if (ValueCopies.IsThis(argument.Expression)) return "this";
        var target = Target(argument, context);
        return IsBareName(target) ? target : Place(argument.Expression, context, hole, holders);
    }

    /// <summary>The same place for a target that is no argument, one of a deconstruction's, where a member a struct
    /// declares as a property is a piece of the variable as its fields are. <paramref name="self"/> writes <c>this</c>,
    /// itself where nothing is given: a function or an accessor the place is read in may have a <c>this</c> of its
    /// own.</summary>
    internal static string Place(ExpressionSyntax target, ConversionContext context, Func<JsExpr, string> hole,
        List<ValueCopies.Holder>? holders = null, Func<string>? self = null)
    {
        target = target.Bare();
        // Never the copy `this` leaves as where it is handed by ref: it is what the write goes to.
        if (target is ThisExpressionSyntax) return self?.Invoke() ?? "this";
        if (target is DeclarationExpressionSyntax { Designation: SingleVariableDesignationSyntax declared })
            return declared.Identifier.ValueText.ToJsIdentifier();

        // An element counted from the end is computed from its receiver, so what it reads is a template
        // no value can be assigned to: the receiver and the position are one part, held once.
        if (Strategies.Place.HeldFor(target, context) is { } held)
            return Strategies.Place.ThroughHeld(hole(held));

        var place = context.Converter.ConvertIr(target);
        // A field of a struct or of a tuple is a piece of the VARIABLE that holds the value, so what it reads is that
        // variable's own place. Held as a value, the variable an earlier out had assigned kept the old one's write.
        if (target is MemberAccessExpressionSyntax { Expression: var variable } field
            && context.SemanticHelper.GetSymbol(field) is IFieldSymbol { IsStatic: false } or IPropertySymbol { IsStatic: false }
            && context.SemanticHelper.GetType(variable) is { IsValueType: true } type)
        {
            var element = type.TupleElementIndex(field.Name.Identifier.ValueText);
            if (element >= 0 || place is JsMember)
            {
                var holder = Place(variable, context, hole, holders, self);
                if (ValueCopies.IsMutableValue(type) && !ValueCopies.IsThis(variable))
                    holders?.Add(new ValueCopies.Holder(type, JsExpr.Opaque(holder), MayBeThis: self is null && HeldValues.MayBeThis(variable, context)));
                return element >= 0 ? $"{holder}[{element}]" : $"{holder}.{((JsMember)place).Name}";
            }
        }
        return place switch
        {
            JsIndex index => $"{hole(index.Target)}[{hole(index.IndexExpression)}]",
            JsMember member => $"{hole(member.Target)}.{member.Name}",
            _ => JsExprWriter.Write(place),
        };
    }

    /// <summary>
    /// A <c>TryParse</c> lowered INLINE over a runtime reader, <paramref name="read"/>, that answers the
    /// value, or undefined where .NET answers false: true with the value in the out argument, or false
    /// with <paramref name="failed"/> there, what .NET leaves. A discard receives nothing and a bare name
    /// is assigned in place. A place that reads parts of its own (<c>slots[i]</c>) reads them where it is
    /// written, before or after the text at <paramref name="readStart"/>: the answer is a part used
    /// twice, so the template writer binds it, and the parts written before it with it.
    /// </summary>
    public static string TryAnswer(ArgumentSyntax result, int readStart, JsExpr read, string failed, ConversionContext context)
    {
        string Answer(string template, List<JsExpr> parts) =>
            JsExprWriter.Write(JsExpr.Template(template, parts));
        if (IsDiscard(result, context)) return Answer("({0} !== undefined)", [read]);
        var target = Target(result, context);
        // The read lands in the variable before the test, so in TypeScript it is said to be what the variable holds:
        // an out var is declared by its named type (#1858), and the reader answers that type or undefined, which the
        // miss replaces with the default at once. Plain JavaScript has no such assertion.
        var landed = context.TypeAnnotations ? "({0})!" : "{0}";
        if (IsBareName(target) && !ValueCopies.IsThis(result.Expression))
            return Answer($"(({target} = {landed}) !== undefined || (({target} = {failed}), false))", [read]);

        var parts = new List<JsExpr>();
        var placeFirst = result.SpanStart < readStart;
        if (!placeFirst) parts.Add(read);
        var place = Place(result, context, part =>
        {
            parts.Add(part);
            return $"{{{parts.Count - 1}}}";
        });
        var found = placeFirst ? $"{{{parts.Count}}}" : "{0}";
        if (placeFirst) parts.Add(read);
        string Assigned(string value) => ValueCopies.Assigned(result.Expression, place, value, context);
        return Answer($"({found} !== undefined ? (({Assigned(found)}), true) : (({Assigned(failed)}), false))", parts);
    }
}
