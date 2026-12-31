using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;
using eQuantic.UI.Compiler.CodeGen.Extensions;
using eQuantic.UI.Compiler.CodeGen.Ir;
using eQuantic.UI.Compiler.CodeGen.Strategies.Expressions;
using eQuantic.UI.Compiler.CodeGen.Strategies.Types;

namespace eQuantic.UI.Compiler.CodeGen.Strategies;

/// <summary>
/// A PLACE JavaScript cannot assign, because it is read and written through calls: a dictionary's
/// entry, read by <c>$eq.mapGet</c> and written by <c>$eq.mapSet</c> (<see cref="DictionaryEntry"/>),
/// an entry of an indexer a twin carries, read by its <c>item</c> and written by its
/// <c>setItem</c> (<see cref="Indexer"/>), and an entry of a list's face (<c>IList&lt;T&gt;</c>,
/// <c>IReadOnlyList&lt;T&gt;</c>), read and written by the runtime's <c>item</c> and <c>setItem</c>, which
/// answer an array's subscript and a twin's indexer alike (#586). It is resolved here, once, and every
/// writer takes it from here: the assignment, the compound, the step, the coalescing assignment, a
/// bool's compound, the null-conditional assignment, the object initializer's entry and the
/// deconstruction. Each of them spelled the kinds beside each other, so a rule of any had a writer for
/// each to be taught in.
/// <para>
/// An array's, a list's or a string's entry counted from the end is one too, though JavaScript assigns
/// its subscript: its position is computed from the receiver (<c>a[a.length - n]</c>), so the receiver
/// is a part read once, where text named it twice (#394).
/// </para>
/// <para>
/// So is an element of a rectangular array (<c>grid[row, column]</c>), which the runtime holds as a class
/// whose <c>item</c> and <c>setItem</c> take one index for each dimension (#2651).
/// </para>
/// <para>
/// An element of a <c>T[]</c> is one where it is WRITTEN (<see cref="Written(ExpressionSyntax, ConversionContext)"/>): JavaScript's own assignment past the end
/// grows the array, where .NET throws (#2886). It is read through the subscript, as every other element is.
/// </para>
/// <para>
/// Its parts are what C# evaluates, in the order it evaluates them: the receiver, then the keys as they
/// are written, and after them the constants the call passes without evaluating anything. A writer
/// builds a template over them (<see cref="JsTemplate"/>), whose writer binds a part once where it is
/// used twice and keeps C#'s order where a key is passed out of it.
/// </para>
/// </summary>
internal sealed class Place
{
    /// <summary>What a place is an entry of, which says how it is read and written.</summary>
    private enum Kind
    {
        /// <summary>A dictionary's, through <c>$eq.mapGet</c> and <c>$eq.mapSet</c>.</summary>
        Entry,

        /// <summary>An indexer's a twin carries, through its own <c>item</c> and <c>setItem</c>, and an element of a
        /// rectangular array, through the class's.</summary>
        Indexer,

        /// <summary>A list face's, through the runtime's <c>item</c> and <c>setItem</c>, handed the
        /// receiver, whichever list the face holds.</summary>
        Face,

        /// <summary>The indexer of an <c>IList</c>, which says nothing of what it holds: through the runtime's <c>itemOfAny</c> and
        /// <c>setItemOfAny</c>, an element an <c>object</c> on its way out and what the list holds on its way in (#3169).</summary>
        FaceOfAny,

        /// <summary>A JSON node's, through the runtime's <c>nodeAt</c> and <c>setNode</c>, which reach a member of the JSON alone and
        /// refuse a node of another kind (<see cref="JsonNodes"/>).</summary>
        Node,

        /// <summary>An array's or a string's counted from the end, through JavaScript's own subscript,
        /// which is what each of them is on this side.</summary>
        Subscript,

        /// <summary>A <c>List&lt;T&gt;</c>'s, read through the subscript and written through the runtime's
        /// <c>listSet</c>, which checks the index and moves the list's version, as .NET's indexer does (#863).</summary>
        ListElement,

        /// <summary>A <c>T[]</c>'s, read through the subscript and written through the runtime's <c>arraySet</c>, which
        /// checks the position once the value ran. A write that reads the element first checks it there, before the value,
        /// as C# does (#2886). One of an array of numbers may check it where it stands (<see cref="_checksInPlace"/>).</summary>
        ArrayElement,

        /// <summary>A property with no setter that keeps its value in a store, which its type's constructor reads through
        /// the getter and writes past it, to the store (#2772). Its names are the property's and the store's.</summary>
        Store,

        /// <summary>A field JavaScript assigns as .NET does, which is a place where the member of a struct around the write
        /// may be running on it (<see cref="_mayBeThis"/>). Its name is the text that reads it over its parts.</summary>
        Field,
    }

    private readonly Kind _kind;
    private readonly IReadOnlyList<JsExpr> _parts;
    private readonly int _evaluated;
    private readonly IReadOnlyList<string> _keys;
    private readonly bool _computed;
    private readonly (string Get, string Set) _names;
    private readonly ConversionContext _context;

    // Whether the member around the write may run on this very variable (HeldValues.MayBeThis), whose `this` JavaScript gives no
    // other object: a value written whole is then the state of the one both name.
    private bool _mayBeThis;

    // Whether a write checks the position itself and calls the runtime's function only to refuse it, as dart2js writes a check
    // of its own: Firefox's engine never copies another module's function into a loop, so each element written there was a call
    // (#3249). An array of numbers or booleans at an int or a uint, which are one JavaScript number: a long's position is a
    // BigInt, and any other element costs more than the call.
    private bool _checksInPlace;

    /// <param name="kind">What the place is an entry of.</param>
    /// <param name="parts">The receiver, the keys C# evaluates, then the constants the call passes.</param>
    /// <param name="evaluated">How many of the parts C# evaluates; the rest are constants.</param>
    /// <param name="keys">The keys the call passes, in its parameters' order, as template text over the
    /// parts' holes.</param>
    /// <param name="computed">Whether the keys are computed from the parts (a from-the-end key's
    /// position).</param>
    /// <param name="names">An indexer's getter and setter on the twin (<see cref="Indexer.NamesOf(IPropertySymbol)"/>).</param>
    /// <param name="context">The conversion the writers build in.</param>
    private Place(Kind kind, IReadOnlyList<JsExpr> parts, int evaluated, IReadOnlyList<string> keys, bool computed,
        (string Get, string Set) names, ConversionContext context)
    {
        _kind = kind;
        _parts = parts;
        _evaluated = evaluated;
        _keys = keys;
        _computed = computed;
        _names = names;
        _context = context;
    }

    /// <summary>The place <paramref name="target"/> names, through its parentheses and its <c>!</c>: a dictionary's
    /// entry, an entry of an indexer a twin carries, or a list face's; null for any other target, whose
    /// writers keep JavaScript's own assignment.</summary>
    public static Place? Of(ExpressionSyntax target, ConversionContext context)
    {
        if (StoreOf(target.Bare(), context) is { } stored) return stored;
        if (Access(target, context) is not { } access) return null;
        if (DictionaryEntry.Of(access, context) is not null)
        {
            DictionaryFace.ReportIfOnTheServer(context.SemanticHelper.GetSymbol(access), access.Expression, access, context);
            return Entry(DictionaryFace.Receiver(access.Expression, context), access.ArgumentList.Arguments[0].Expression, context);
        }

        if (Indexer.LoweredAt(access, context) is not null)
            return Indexed(access, access.ArgumentList, context.Converter.ConvertIr(access.Expression), context);
        if (IsRectangular(access, access.Expression, context))
            return Rectangular(access, access.ArgumentList, context.Converter.ConvertIr(access.Expression), context);
        if (access.ArgumentList.Arguments is not [{ Expression: var key }]) return null;
        var type = context.SemanticHelper.GetType(access.Expression);
        if (context.Held.PositionOf(key) is { } position)
            return new Place(Kind.Subscript, [context.Converter.ConvertIr(access.Expression), position], evaluated: 2, ["{1}"],
                computed: false, (Indexer.Get, Indexer.Set), context);
        if (IndexFromEndStrategy.FromTheEnd(access) is { } hat)
            return Subscripted(access, context.Converter.ConvertIr(access.Expression), hat, type, context);
        return IsAList(type) ? Element(Kind.ListElement, context.Converter.ConvertIr(access.Expression), key, context) : null;
    }

    /// <summary>The place a write of <paramref name="target"/> goes through: its <see cref="Storage"/>, or any variable the
    /// member around the write may be running on (#2962); null for any other target.</summary>
    public static Place? Written(ExpressionSyntax target, ConversionContext context)
    {
        var place = Storage(target, context);
        if (!HeldValues.MayBeThis(target, context)) return place;
        if (place is null)
        {
            var (text, parts) = ReadModifyWrite.Named(context.Converter.ConvertIr(target.Bare()));
            place = new Place(Kind.Field, parts, parts.Count, [], computed: false, (text, text), context);
        }
        place._mayBeThis = true;
        return place;
    }

    /// <summary>The place <paramref name="target"/> names (<see cref="Of(ExpressionSyntax, ConversionContext)"/>),
    /// or an element of a <c>T[]</c>, which JavaScript reads but does not write as .NET does; null for any other target.</summary>
    public static Place? Storage(ExpressionSyntax target, ConversionContext context) =>
        Of(target, context) ?? (Access(target, context) is { ArgumentList.Arguments: [{ Expression: var key }] } access
            && IsAnElement(context.SemanticHelper.GetType(access.Expression), key, context)
                ? ArrayElement(context.SemanticHelper.GetType(access.Expression), context.Converter.ConvertIr(access.Expression), key, context)
                : null);

    /// <summary>The element access <paramref name="target"/> is, through its parentheses and its <c>!</c>: one a <c>?.</c>
    /// tail starts with is over the receiver its guard took (<see cref="HeldNodes.Guarded"/>).</summary>
    private static ElementAccessExpressionSyntax? Access(ExpressionSyntax target, ConversionContext context) =>
        (context.Held.Guarded(target.Bare()) ?? target.Bare()) as ElementAccessExpressionSyntax;

    /// <summary>Whether <paramref name="type"/> is a <c>List&lt;T&gt;</c>, whose writes move its version.</summary>
    private static bool IsAList(ITypeSymbol? type) =>
        type?.OriginalDefinition.ToDisplayString() == "System.Collections.Generic.List<T>";

    /// <summary>Whether <paramref name="key"/> is a position of a <c>T[]</c>: a number, where a <c>System.Index</c> value has no
    /// form here and a <c>Range</c> names a copy of a stretch.</summary>
    private static bool IsAnElement(ITypeSymbol? type, ExpressionSyntax key, ConversionContext context) =>
        type is IArrayTypeSymbol { Rank: 1 }
        && context.SemanticHelper.GetConvertedType(key)?.ToDisplayString() is not ("System.Index" or "System.Range");

    /// <summary>An element named by its position in a list or a <c>T[]</c>.</summary>
    private static Place Element(Kind kind, JsExpr receiver, ExpressionSyntax key, ConversionContext context)
    {
        context.UsedHelpers.Add(Eq.Import);
        return new Place(kind, [receiver, context.Converter.ConvertIr(key)], evaluated: 2, ["{1}"], computed: false,
            (Indexer.Get, Indexer.Set), context);
    }

    /// <summary>An element of a <c>T[]</c>, whose writes check the position (<see cref="_checksInPlace"/>).</summary>
    private static Place ArrayElement(ITypeSymbol? array, JsExpr receiver, ExpressionSyntax key, ConversionContext context)
    {
        var place = Element(Kind.ArrayElement, receiver, key, context);
        place._checksInPlace = array is IArrayTypeSymbol { ElementType.SpecialType: >= SpecialType.System_Boolean and <= SpecialType.System_Double and not SpecialType.System_Decimal }
            && context.SemanticHelper.GetConvertedType(key)?.SpecialType is SpecialType.System_Int32 or SpecialType.System_UInt32;
        return place;
    }

    /// <summary>
    /// A property with no setter that is read and written at once, <c>W++</c> or <c>Title += "!"</c> in its type's
    /// constructor: C# reads it through its getter, which may be one with a body or an override's, and writes the backing
    /// field. Read from the store as well, <c>int W { get => field + 1; }</c> stepped what the getter never answers. A plain
    /// write names the store alone (<see cref="PropertyStore.WrittenWithNoSetter"/>).
    /// </summary>
    private static Place? StoreOf(ExpressionSyntax target, ConversionContext context)
    {
        if (target is not (IdentifierNameSyntax or MemberAccessExpressionSyntax) || !target.IsReadAndWritten()
            || context.SemanticHelper.GetSymbol(target) is not IPropertySymbol property
            || PropertyStore.WrittenWithNoSetter(property, target) is not { } store) return null;
        var receiver = target is MemberAccessExpressionSyntax access ? context.Converter.ConvertIr(access.Expression) : JsExpr.This;
        return new Place(Kind.Store, [receiver], evaluated: 1, [], computed: false, (TwinName.Of(property.Name), store), context);
    }

    /// <summary>
    /// Whether an access names an element of a rectangular array: by the receiver's type, since the bound tree
    /// names no indexer for an array, and, where no model can be asked, by its keys, which only such an array and
    /// an indexer take more than one of, both read by <c>item</c>.
    /// </summary>
    private static bool IsRectangular(ExpressionSyntax access, ExpressionSyntax? receiver, ConversionContext context) =>
        receiver is not null && context.SemanticHelper.GetType(receiver) is { } type
            ? RectangularArrayStrategy.IsOne(type)
            : ArgumentsOf(access) is { Arguments.Count: > 1 } && context.SemanticHelper.GetOperation(access) is null;

    /// <summary>An element of a rectangular array, one index for each dimension, in their order.</summary>
    private static Place? Rectangular(ExpressionSyntax access, BracketedArgumentListSyntax arguments, JsExpr receiver,
        ConversionContext context)
    {
        List<JsExpr> parts = [receiver, .. arguments.Arguments.Select(argument => context.Converter.ConvertIr(argument.Expression))];
        return Made(Kind.Indexer, parts, parts.Count, [.. Enumerable.Range(1, parts.Count - 1).Select(Hole)], computed: false,
            (Indexer.Get, Indexer.Set), access, context);
    }

    /// <summary>The place an object initializer's entry writes, <c>[k] = v</c>, over the object it applies to, which the writer
    /// holds as <paramref name="receiver"/>; null for an entry no place is written for.</summary>
    public static Place? Written(ImplicitElementAccessSyntax entry, JsExpr receiver, ConversionContext context)
    {
        var operation = context.SemanticHelper.GetOperation(entry);
        if (operation is IArrayElementReferenceOperation { ArrayReference.Type: { } array } && RectangularArrayStrategy.IsOne(array))
            return Rectangular(entry, entry.ArgumentList, receiver, context);
        if (entry.ArgumentList.Arguments is [{ Expression: var key }])
        {
            if (context.SemanticHelper.GetSymbol(entry) is IPropertySymbol { IsIndexer: true } indexer && indexer.ContainingType.IsDictionary())
                return Entry(DictionaryFace.Of(receiver, indexer.ContainingType, context), key, context);
            if (operation is IPropertyReferenceOperation { Property.ContainingType: var owner } && IsAList(owner))
                return Element(Kind.ListElement, receiver, key, context);
            // An initializer's `[^1] = v` is fenced before it gets here (EQ2008).
            if (operation is IArrayElementReferenceOperation element && IsAnElement(element.ArrayReference.Type, key, context))
                return ArrayElement(element.ArrayReference.Type, receiver, key, context);
        }
        return Indexer.LoweredAt(entry, context) is not null ? Indexed(entry, entry.ArgumentList, receiver, context) : null;
    }

    /// <summary>
    /// What a lowering that evaluates the place itself (a deconstruction's captures, an initializer's
    /// arguments) evaluates, in C#'s order, and writes the place over (<see cref="Over"/>): the receiver,
    /// then each key C# evaluates. Where the keys are computed from them, it is ONE value, the receiver
    /// and the keys as C# computes them, before anything after the place runs: <c>[ring, ring.count -
    /// 1]</c>, a template the writer binds the receiver of where it is read twice. TypeScript is told that it is the two
    /// of them in that order, since it types an array of both by either.
    /// </summary>
    public IReadOnlyList<JsExpr> Evaluated => _computed
        ? [Template(Pair(Held), _parts)]
        : _parts.Take(_evaluated).ToList();

    private string Pair(string held) => _context.TypeAnnotations ? $"([{held}] as const)" : $"[{held}]";

    private string Held => string.Join(", ", _keys.Prepend("{0}"));

    /// <summary>The same place over what its <see cref="Evaluated"/> parts were bound to, the constants
    /// kept: where the keys were computed, the receiver and the keys are read back from the one value.</summary>
    public Place Over(IReadOnlyList<JsExpr> evaluated)
    {
        if (!_computed) return new(_kind, [.. evaluated, .. _parts.Skip(_evaluated)], _evaluated, _keys, false, _names, _context) { _mayBeThis = _mayBeThis, _checksInPlace = _checksInPlace };
        List<JsExpr> held = [.. Enumerable.Range(0, _keys.Count + 1).Select(i => JsExpr.Index(evaluated[0], JsExpr.Literal(i.ToString())))];
        return new(_kind, held, held.Count, [.. _keys.Select((_, i) => Hole(i + 1))], false, _names, _context);
    }

    /// <summary>
    /// What an <c>out</c> or a <c>ref</c> argument writes back through when the write comes after the
    /// call, and a deconstruction's target after the value (<see cref="Taken"/>): the one value a computed place evaluates to, the receiver and the position, taken before the
    /// call. <see cref="ThroughHeld"/> writes the place over it. An array's element is checked there, before the
    /// call, as C# checks it, and a rectangular one's is its place in the array the class holds its elements in.
    /// </summary>
    public static JsExpr? HeldFor(ExpressionSyntax target, ConversionContext context)
    {
        if (Access(target, context) is not { } access) return null;
        if (RectangularArrayStrategy.IsOne(context.SemanticHelper.GetType(access.Expression)))
            return Of(access, context) is { } cell
                ? cell.Template(cell.Pair($"{{0}}.items, {{0}}.at({string.Join(", ", cell._keys)})"), cell._parts)
                : null;
        return context.SemanticHelper.GetType(access.Expression) is IArrayTypeSymbol && Written(access, context) is { _kind: Kind.ArrayElement } place
            ? place.Template(place.Pair($"{{0}}, {place.Checked(place._keys[0])}"), place._parts)
            : null;
    }

    /// <summary>
    /// The place a deconstruction writes, over what <paramref name="bind"/> keeps of what C# evaluates before the value: the
    /// receiver, then each key. An element's position is checked there too where C# takes the element's address
    /// (<see cref="IsAddressed"/>), so a target the array has not lets nothing be read or written (#2886).
    /// </summary>
    public static Place? Taken(ExpressionSyntax target, Func<JsExpr, JsExpr> bind, ConversionContext context)
    {
        if (Written(target, context) is not { } place) return null;
        var isAddressed = Access(target, context) is { } access
            && context.SemanticHelper.GetType(access.Expression) is IArrayTypeSymbol { ElementType: var type } && IsAddressed(type);
        if (!isAddressed || HeldFor(target, context) is not { } element) return place.Over([.. place.Evaluated.Select(bind)]);
        var held = bind(element);
        return new Place(Kind.Subscript, [JsExpr.Index(held, JsExpr.Literal("0")), JsExpr.Index(held, JsExpr.Literal("1"))], evaluated: 2,
            ["{1}"], computed: false, place._names, context) { _mayBeThis = place._mayBeThis };
    }

    /// <summary>
    /// Whether C# takes the address of an element a deconstruction writes, before the value: where the element is a value, or
    /// of a class nothing derives from. An array of any other class may be one of a derived class's, which C# asks of each
    /// write, and the position with it, as a plain assignment does.
    /// </summary>
    internal static bool IsAddressed(ITypeSymbol element) => element is { IsValueType: true } or { IsSealed: true, TypeKind: not TypeKind.Array };

    /// <summary>The place a value of <see cref="HeldFor"/> names, as template text over its hole.</summary>
    public static string ThroughHeld(string hole) => $"{hole}[0][{hole}[1]]";

    /// <summary>The read.</summary>
    public JsExpr Read() => Template(ReadText(_keys), _parts);

    /// <summary>The write, which answers <paramref name="value"/>, as C#'s assignment does.</summary>
    public JsExpr Write(JsExpr value) => Template(Whole(Hole(_parts.Count), written => WriteText(_keys, written)), [.. _parts, value]);

    /// <summary>The write as a statement of its own, which answers nothing, so the parts and the value are constants of a block
    /// and the check, which C# makes once the value ran, stands in the write.</summary>
    public JsExpr WriteAlone(JsExpr value) => _checksInPlace
        ? new JsTemplate($"({{0}}[{Checked(_keys[0])}] = {Hole(_parts.Count)})", [.. _parts, value]) { PartsFirst = true }
        : Write(value);

    /// <summary>
    /// A read-modify-write (a compound, a step, a bool's compound): the current value read, the next
    /// one written, the receiver and each key evaluated once (<see cref="ReadModifyWrite"/>).
    /// <paramref name="answerOld"/> answers the value before the write.
    /// </summary>
    public JsExpr Modify(IReadOnlyList<JsExpr> operands, Func<JsExpr, IReadOnlyList<JsExpr>, JsExpr> next, bool answerOld)
    {
        // The old value of a variable that may be `this` is read as a copy, since the write may go to that very object.
        var (text, parts) = ReadModifyWrite.Spelled([.. _parts], WriteBack, answerOld && _mayBeThis ? $"{ReadFirst()}.$clone()" : ReadFirst(),
            operands, next, answerOld, _context);
        return Template(text, parts);
    }

    /// <summary>
    /// <c>??=</c>: the write, of <paramref name="value"/>, only where the read is null, as C# calls the
    /// setter only then. The value is evaluated only when it is written.
    /// </summary>
    public JsExpr Coalesce(JsExpr value) =>
        Template($"({ReadFirst()} ?? {WriteBack(Hole(_parts.Count))})", [.. _parts, value]);

    /// <summary>The read of a write that reads the entry first.</summary>
    public JsExpr First() => Template(ReadFirst(), _parts);

    /// <summary>The write after <see cref="First"/>.</summary>
    public JsExpr Back(JsExpr value) => Template(WriteBack(Hole(_parts.Count)), [.. _parts, value]);

    private static string Hole(int index) => "{" + index + "}";

    /// <summary>The text of the read a write starts with, which checks a <c>T[]</c>'s position: C# takes the element's address
    /// there, before the value runs.</summary>
    private string ReadFirst() => _kind == Kind.ArrayElement ? $"{{0}}[{Checked(_keys[0])}]" : ReadText(_keys);

    /// <summary>The text of the write after <see cref="ReadFirst"/>, which found the position there.</summary>
    private string WriteBack(string value) =>
        Whole(value, written => _kind == Kind.ArrayElement ? $"({{0}}[{_keys[0]}] = {written})" : WriteText(_keys, written));

    /// <summary>The text that gives the place <paramref name="value"/>, by <paramref name="write"/>, or by the state of
    /// <c>this</c> while the place holds it.</summary>
    private string Whole(string value, Func<string, string> write) =>
        _mayBeThis ? ValueCopies.WholeOf(ReadText(_keys), value, write(value)) : write(value);

    /// <summary>The text of a position of a <c>T[]</c>, refused where the array has none such. An array that is null has no
    /// length to compare with, so the runtime's function refuses it too, in .NET's words.</summary>
    private string Checked(string key)
    {
        var asked = $"{Eq.ArrayIndex}({{0}}, {key})";
        if (!_checksInPlace) return asked;
        var fromZero = _parts[1] is JsLiteral { Text: [>= '0' and <= '9', ..] } ? "" : $"{key} >= 0 && ";
        return $"{fromZero}{key} < {{0}}?.length ? {key} : {asked}";
    }

    private string ReadText(IReadOnlyList<string> keys) => _kind switch
    {
        Kind.Entry => DictionaryEntry.Read("{0}", keys[0]),
        Kind.Face => $"{Eq.ListItem}({string.Join(", ", keys.Prepend("{0}"))})",
        Kind.FaceOfAny => $"{Eq.ListItemOfAny}({string.Join(", ", keys.Prepend("{0}"))})",
        Kind.Node => $"{Eq.NodeAt}({{0}}, {keys[0]})",
        Kind.Subscript or Kind.ListElement or Kind.ArrayElement => $"{{0}}[{keys[0]}]",
        Kind.Store => $"{{0}}.{_names.Get}",
        Kind.Field => _names.Get,
        _ => $"{{0}}.{_names.Get}({string.Join(", ", keys)})",
    };

    private string WriteText(IReadOnlyList<string> keys, string value) => _kind switch
    {
        Kind.Entry => DictionaryEntry.Write("{0}", keys[0], value),
        Kind.Face => $"{Eq.ListSetItem}({string.Join(", ", keys.Prepend("{0}").Append(value))})",
        Kind.FaceOfAny => $"{Eq.ListSetItemOfAny}({string.Join(", ", keys.Prepend("{0}").Append(value))})",
        Kind.Node => $"{Eq.SetNode}({{0}}, {keys[0]}, {value})",
        Kind.Subscript => $"({{0}}[{keys[0]}] = {value})",
        Kind.ListElement => $"{Eq.ListSet}({{0}}, {keys[0]}, {value})",
        Kind.ArrayElement => $"{Eq.ArraySet}({{0}}, {keys[0]}, {value})",
        Kind.Store => $"({{0}}.{_names.Set} = {value})",
        Kind.Field => $"({_names.Set} = {value})",
        _ => $"{{0}}.{_names.Set}({string.Join(", ", keys.Append(value))})",
    };

    private JsExpr Template(string text, IReadOnlyList<JsExpr> parts) =>
        JsExpr.Template(text, parts);

    private static Place Entry(JsExpr receiver, ExpressionSyntax key, ConversionContext context)
    {
        context.UsedHelpers.Add(Eq.Import);
        return new Place(Kind.Entry, [receiver, context.Converter.ConvertIr(key)], evaluated: 2, ["{1}"], computed: false,
            (Indexer.Get, Indexer.Set), context);
    }

    /// <summary>The argument list of an element named by its keys, written with its receiver or without.</summary>
    private static BracketedArgumentListSyntax? ArgumentsOf(SyntaxNode node) => node switch
    {
        ElementAccessExpressionSyntax access => access.ArgumentList,
        ElementBindingExpressionSyntax binding => binding.ArgumentList,
        ImplicitElementAccessSyntax implicitAccess => implicitAccess.ArgumentList,
        _ => null,
    };

    /// <summary>
    /// An entry of an indexer a twin carries, its keys as the bound tree passes them (its
    /// <see cref="IArgumentOperation"/>s, in the order C# evaluates them): each key in its parameter's
    /// place, the elements of a params key in the array C# packs them into, and a key the call leaves
    /// out as the default the bound tree passes for it, after the keys C# evaluates, since nothing
    /// evaluates a constant. Every call passes every key, so the twin's <c>item</c> and <c>setItem</c>
    /// take them bare. Taken as written, <c>grid[1] = 5</c> over <c>this[int row, int col = 0]</c> put 5
    /// in <c>col</c> and left the value undefined, and <c>grid[col: 1, row: 2]</c> read row 1.
    /// </summary>
    private static Place? Indexed(ExpressionSyntax access, BracketedArgumentListSyntax arguments, JsExpr receiver,
        ConversionContext context)
    {
        var operation = context.SemanticHelper.GetOperation(access);
        if (operation is IImplicitIndexerReferenceOperation fromTheEnd)
            return FromTheEnd(access, arguments, receiver, fromTheEnd, context);
        if (operation is not IPropertyReferenceOperation { Property: var indexer } reference) return null;
        // One a type takes from an interface that stays on the server is in no twin (#3190).
        indexer.ReportIfFulfilledOnTheServer(access, context, reference.Instance?.Type);
        var written = new KeysAsWritten(access, arguments, context);
        var parts = new List<JsExpr> { receiver };
        var keys = new string?[indexer.Parameters.Length];
        var omitted = new List<IArgumentOperation>();
        foreach (var argument in reference.Arguments)
        {
            if (argument.Parameter is not { } parameter || parameter.Ordinal >= keys.Length) return null;
            if (argument.ArgumentKind == ArgumentKind.DefaultValue)
            {
                omitted.Add(argument);
                continue;
            }
            keys[parameter.Ordinal] = Hole(parts.Count);
            // The elements a call lists are packed into the array the twin takes: a params collection's
            // as an array's, whose value is the whole access and would be converted again.
            parts.Add(BoundArguments.PackedElements(argument) is { } packed
                ? JsExpr.Array([.. packed.Select(element => written.Convert(element.Syntax))])
                : written.Convert(argument.Syntax));
        }
        var evaluated = parts.Count;
        foreach (var argument in omitted)
        {
            keys[argument.Parameter!.Ordinal] = Hole(parts.Count);
            parts.Add(BoundArguments.LeftOut(argument, context));
        }
        return keys.Any(key => key is null)
            ? null
            : Made(KindOf(indexer, context), parts, evaluated, keys!, computed: false, Indexer.NamesOf(indexer), access, context);
    }

    /// <summary>
    /// A from-the-end key over a type that counts its elements, which C# binds to its <c>this[int]</c>:
    /// <c>ring[^1]</c> is <c>ring[ring.Count - 1]</c>, through the count the bound tree names (a
    /// <c>Count</c> or a <c>Length</c>). The position is computed from the receiver, after the offset,
    /// as C# reads them: receiver, offset, count, and only then a value. It went to the array lowering,
    /// which read <c>ring.length</c>, and its write passed the bare index to <c>setItem</c>. A writer
    /// that reads and writes the entry computes the position for each, before it evaluates a value,
    /// reading the count twice where C# reads it once, which only a count with an effect can tell.
    /// An index that is a System.Index value rather than <c>^n</c> has no translation and is refused.
    /// </summary>
    private static Place? FromTheEnd(ExpressionSyntax access, BracketedArgumentListSyntax arguments, JsExpr receiver,
        IImplicitIndexerReferenceOperation index, ConversionContext context)
    {
        if (index.Argument is not IUnaryOperation { OperatorKind: UnaryOperatorKind.Hat }
            || arguments.Arguments is not [{ Expression: PrefixUnaryExpressionSyntax hat }]
            || index.LengthSymbol is not IPropertySymbol count)
        {
            context.Unhandled(access, "index-from-end");
            return null;
        }
        // Neither is in a twin where the type takes it from an interface that stays on the server (#3190).
        if (!count.ReportIfFulfilledOnTheServer(access, context, index.Instance.Type))
            index.IndexerSymbol.ReportIfFulfilledOnTheServer(access, context, index.Instance.Type);
        // A list face counts whichever list it holds through the runtime, an array's length and a twin's
        // count alike (#586); a twin's own indexer counts by the member the bound tree names.
        var kind = KindOf((IPropertySymbol)index.IndexerSymbol, context);
        var counted = kind switch
        {
            Kind.Face or Kind.FaceOfAny => $"{Eq.Count}({{0}})",
            Kind.Node => "{0}.length",
            _ => $"{{0}}.{count.Name.ToCamelCase()}",
        };
        return CountedBack(kind, receiver, context.Converter.ConvertIr(hat.Operand), counted,
            Indexer.NamesOf((IPropertySymbol)index.IndexerSymbol), access, context);
    }

    /// <summary>
    /// A from-the-end key over an array, a list or a string, which JavaScript subscripts as it is:
    /// <c>a[^n]</c> is <c>a[a.length - n]</c>, read and written through the subscript, the receiver read
    /// once and the offset before the length, as C# reads them (#394). It was text that named the
    /// receiver twice, so <c>Get()[^1]</c> and every write through it called <c>Get</c> twice.
    /// </summary>
    private static Place? Subscripted(ExpressionSyntax access, JsExpr receiver, PrefixUnaryExpressionSyntax hat, ITypeSymbol? type,
        ConversionContext context)
    {
        var kind = IsAList(type) ? Kind.ListElement : type is IArrayTypeSymbol ? Kind.ArrayElement : Kind.Subscript;
        if (kind != Kind.Subscript) context.UsedHelpers.Add(Eq.Import);
        return CountedBack(kind, receiver, context.Converter.ConvertIr(hat.Operand), "{0}.length", (Indexer.Get, Indexer.Set), access, context);
    }

    /// <summary>
    /// The place of a key counted back from <paramref name="counted"/>, the count's text over the receiver's
    /// hole. A literal offset reads nothing, so the count may come first. Any other is read first, and a
    /// receiver read by its name is then bound once, as C# spills it, where an offset that has an effect
    /// could reassign the name between the two reads (and the template's writer, seeing a name read after
    /// a call, would bind the value of the write ahead of the count).
    /// </summary>
    private static Place? CountedBack(Kind kind, JsExpr receiver, JsExpr offset, string counted,
        (string Get, string Set) names, SyntaxNode at, ConversionContext context)
    {
        if (offset is JsLiteral)
            return Made(kind, [receiver, offset], evaluated: 2, [$"{counted} - {{1}}"], computed: true, names, at, context);
        var once = receiver is JsIdentifier { Name: not ("this" or "super") } && !JsExprWriter.IsInlinable(offset)
            ? JsExpr.Group(receiver)
            : receiver;
        return Made(kind, [once, offset], evaluated: 2, [$"-{{1}} + {counted}"], computed: true, names, at, context);
    }

    /// <summary>
    /// The most parts a place takes: a template's holes are single digits, and a writer adds one part
    /// after them, its value or its operand.
    /// </summary>
    private const int MostParts = 9;

    /// <summary>Whether an indexer's place is read through the twin's own members or, for a list face's and a JSON node's,
    /// through the runtime's, which the module then imports.</summary>
    private static Kind KindOf(IPropertySymbol indexer, ConversionContext context)
    {
        var isNodes = JsonNodes.IsIndexer(indexer);
        if (!isNodes && !Indexer.IsListFace(indexer)) return Kind.Indexer;
        context.UsedHelpers.Add(Eq.Import);
        return isNodes ? Kind.Node : Boxing.SaysNoItem(indexer.ContainingType) ? Kind.FaceOfAny : Kind.Face;
    }

    /// <summary>An indexer's place, unless it takes more parts than a template holds, which is refused
    /// (EQ1004) rather than written into holes no template fills.</summary>
    private static Place? Made(Kind kind, List<JsExpr> parts, int evaluated, IReadOnlyList<string> keys, bool computed,
        (string Get, string Set) names, SyntaxNode at, ConversionContext context)
    {
        if (parts.Count <= MostParts) return new Place(kind, parts, evaluated, keys, computed, names, context);
        context.Unhandled(at, $"indexer's (it passes {parts.Count - 1} keys, and one read and write holds {MostParts - 1})");
        return null;
    }

    /// <summary>
    /// The keys as the access writes them, found by the in-tree argument the bound tree names: a strategy
    /// that rebuilt the access (the null-conditional's, a query's) copied its arguments position by
    /// position, and the copy is the one to convert.
    /// </summary>
    private sealed class KeysAsWritten(ExpressionSyntax access, BracketedArgumentListSyntax arguments, ConversionContext context)
    {
        private readonly BracketedArgumentListSyntax? _original = ArgumentsOf(context.SemanticHelper.Original(access));

        /// <summary>The written expression of a node of the bound tree (an argument, or an element of
        /// a params key), converted.</summary>
        public JsExpr Convert(SyntaxNode bound)
        {
            var argument = bound.AncestorsAndSelf().OfType<ArgumentSyntax>().FirstOrDefault();
            var at = argument is null || _original is null ? -1 : _original.Arguments.IndexOf(argument);
            var expression = at >= 0 && at < arguments.Arguments.Count
                ? arguments.Arguments[at].Expression
                : argument?.Expression ?? (ExpressionSyntax)bound;
            return context.Converter.ConvertIr(expression);
        }
    }
}
