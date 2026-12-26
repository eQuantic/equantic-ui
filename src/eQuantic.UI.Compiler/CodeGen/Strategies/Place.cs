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

        /// <summary>An array's or a string's counted from the end, through JavaScript's own subscript,
        /// which is what each of them is on this side.</summary>
        Subscript,

        /// <summary>A <c>List&lt;T&gt;</c>'s, read through the subscript and written through the runtime's
        /// <c>listSet</c>, which checks the index and moves the list's version, as .NET's indexer does (#863).</summary>
        ListElement,

        /// <summary>A property with no setter that keeps its value in a store, which its type's constructor reads through
        /// the getter and writes past it, to the store (#2772). Its names are the property's and the store's.</summary>
        Store,
    }

    private readonly Kind _kind;
    private readonly IReadOnlyList<JsExpr> _parts;
    private readonly int _evaluated;
    private readonly IReadOnlyList<string> _keys;
    private readonly bool _computed;
    private readonly (string Get, string Set) _names;
    private readonly ConversionContext _context;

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
        var node = target.Bare();
        if (StoreOf(node, context) is { } stored) return stored;
        if (node is not ElementAccessExpressionSyntax access) return null;
        if (DictionaryEntry.Of(access, context) is not null)
            return Entry(context.Converter.ConvertIr(access.Expression), access.ArgumentList.Arguments[0].Expression, context);
        if (Indexer.LoweredAt(access, context) is not null)
            return Indexed(access, access.ArgumentList, context.Converter.ConvertIr(access.Expression), context);
        if (IsRectangular(access, access.Expression, context))
            return Rectangular(access, access.ArgumentList, context.Converter.ConvertIr(access.Expression), context);
        if (IndexFromEndStrategy.FromTheEnd(access) is { } hat)
            return Subscripted(access, context.Converter.ConvertIr(access.Expression), hat, IsAList(access.Expression, context), context);
        if (!IsAList(access.Expression, context) || access.ArgumentList.Arguments is not [{ Expression: var key }]) return null;
        context.UsedHelpers.Add(Eq.Import);
        return new Place(Kind.ListElement, [context.Converter.ConvertIr(access.Expression), context.Converter.ConvertIr(key)],
            evaluated: 2, ["{1}"], computed: false, (Indexer.Get, Indexer.Set), context);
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

    /// <summary>Whether <paramref name="receiver"/> is a <c>List&lt;T&gt;</c>, whose writes move its version.</summary>
    private static bool IsAList(ExpressionSyntax receiver, ConversionContext context) =>
        context.SemanticHelper.GetType(receiver)?.OriginalDefinition.ToDisplayString() == "System.Collections.Generic.List<T>";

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

    /// <summary>The place an element named without its receiver is, the writer holding the
    /// <paramref name="receiver"/>: a null-conditional's binding (<c>a?[k] = v</c>, over its guarded
    /// value) and an object initializer's entry (<c>[k] = v</c>, over the object it applies to).</summary>
    public static Place? Of(ExpressionSyntax target, JsExpr receiver, ConversionContext context)
    {
        if (ArgumentsOf(target) is not { } arguments || target is ElementAccessExpressionSyntax) return null;
        if (context.SemanticHelper.GetSymbol(target) is IPropertySymbol { IsIndexer: true } indexer
            && indexer.ContainingType.IsDictionary() && arguments.Arguments.Count == 1)
            return Entry(receiver, arguments.Arguments[0].Expression, context);
        if (Indexer.LoweredAt(target, context) is not null) return Indexed(target, arguments, receiver, context);
        if (target is ElementBindingExpressionSyntax
            && IsRectangular(target, target.FirstAncestorOrSelf<ConditionalAccessExpressionSyntax>()?.Expression, context))
            return Rectangular(target, arguments, receiver, context);
        // An initializer's `[^1] = v` is fenced before it gets here (EQ2008): only `a?[^1]` is left.
        return arguments.Arguments is [{ Expression: PrefixUnaryExpressionSyntax hat }] && hat.IsKind(SyntaxKind.IndexExpression)
            ? Subscripted(target, receiver, hat,
                target.FirstAncestorOrSelf<ConditionalAccessExpressionSyntax>() is { } conditional && IsAList(conditional.Expression, context),
                context)
            : null;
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
        if (!_computed) return new(_kind, [.. evaluated, .. _parts.Skip(_evaluated)], _evaluated, _keys, false, _names, _context);
        List<JsExpr> held = [.. Enumerable.Range(0, _keys.Count + 1).Select(i => JsExpr.Index(evaluated[0], JsExpr.Literal(i.ToString())))];
        return new(_kind, held, held.Count, [.. _keys.Select((_, i) => Hole(i + 1))], false, _names, _context);
    }

    /// <summary>
    /// What an <c>out</c> or a <c>ref</c> argument writes back through when the write comes after the
    /// call: the one value a computed place evaluates to, the receiver and the position, taken before the
    /// call. <see cref="ThroughHeld"/> writes the place over it. A rectangular array's element is its place in
    /// the array the class holds its elements in, checked before the call, as C# checks it.
    /// </summary>
    public static JsExpr? HeldFor(ExpressionSyntax target, ConversionContext context)
    {
        target = target.Bare();
        if (target is ElementAccessExpressionSyntax cell && RectangularArrayStrategy.IsOne(context.SemanticHelper.GetType(cell.Expression)))
            return Rectangular(cell, cell.ArgumentList, context.Converter.ConvertIr(cell.Expression), context) is { } element
                ? element.Template(element.Pair($"{{0}}.items, {{0}}.at({string.Join(", ", element._keys)})"), element._parts)
                : null;
        return target is ElementAccessExpressionSyntax access && IndexFromEndStrategy.HatOf(access, context) is not null
            && Of(access, context) is { _computed: true } place
            ? place.Evaluated[0]
            : null;
    }

    /// <summary>The place a value of <see cref="HeldFor"/> names, as template text over its hole.</summary>
    public static string ThroughHeld(string hole) => $"{hole}[0][{hole}[1]]";

    /// <summary>The read.</summary>
    public JsExpr Read() => Template(ReadText(_keys), _parts);

    /// <summary>The write, which answers <paramref name="value"/>, as C#'s assignment does.</summary>
    public JsExpr Write(JsExpr value) => Template(WriteText(_keys, Hole(_parts.Count)), [.. _parts, value]);

    /// <summary>
    /// A read-modify-write (a compound, a step, a bool's compound): the current value read, the next
    /// one written, the receiver and each key evaluated once (<see cref="ReadModifyWrite"/>).
    /// <paramref name="answerOld"/> answers the value before the write.
    /// </summary>
    public JsExpr Modify(IReadOnlyList<JsExpr> operands, Func<JsExpr, IReadOnlyList<JsExpr>, JsExpr> next, bool answerOld)
    {
        var (text, parts) = ReadModifyWrite.Spelled([.. _parts], value => WriteText(_keys, value), ReadText(_keys),
            operands, next, answerOld, _context);
        return Template(text, parts);
    }

    /// <summary>
    /// <c>??=</c>: the write, of <paramref name="value"/>, only where the read is null, as C# calls the
    /// setter only then. The value is evaluated only when it is written.
    /// </summary>
    public JsExpr Coalesce(JsExpr value) =>
        Template($"({ReadText(_keys)} ?? {WriteText(_keys, Hole(_parts.Count))})", [.. _parts, value]);

    private static string Hole(int index) => "{" + index + "}";

    private string ReadText(IReadOnlyList<string> keys) => _kind switch
    {
        Kind.Entry => DictionaryEntry.Read("{0}", keys[0]),
        Kind.Face => $"{Eq.ListItem}({string.Join(", ", keys.Prepend("{0}"))})",
        Kind.Subscript or Kind.ListElement => $"{{0}}[{keys[0]}]",
        Kind.Store => $"{{0}}.{_names.Get}",
        _ => $"{{0}}.{_names.Get}({string.Join(", ", keys)})",
    };

    private string WriteText(IReadOnlyList<string> keys, string value) => _kind switch
    {
        Kind.Entry => DictionaryEntry.Write("{0}", keys[0], value),
        Kind.Face => $"{Eq.ListSetItem}({string.Join(", ", keys.Prepend("{0}").Append(value))})",
        Kind.Subscript => $"({{0}}[{keys[0]}] = {value})",
        Kind.ListElement => $"{Eq.ListSet}({{0}}, {keys[0]}, {value})",
        Kind.Store => $"({{0}}.{_names.Set} = {value})",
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
        var written = new Written(access, arguments, context);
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
            parts.Add(Default(argument, context));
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
        // A list face counts whichever list it holds through the runtime, an array's length and a twin's
        // count alike (#586); a twin's own indexer counts by the member the bound tree names.
        var kind = KindOf((IPropertySymbol)index.IndexerSymbol, context);
        var counted = kind == Kind.Face ? $"{Eq.Count}({{0}})" : $"{{0}}.{count.Name.ToCamelCase()}";
        return CountedBack(kind, receiver, context.Converter.ConvertIr(hat.Operand), counted,
            Indexer.NamesOf((IPropertySymbol)index.IndexerSymbol), access, context);
    }

    /// <summary>
    /// A from-the-end key over an array, a list or a string, which JavaScript subscripts as it is:
    /// <c>a[^n]</c> is <c>a[a.length - n]</c>, read and written through the subscript, the receiver read
    /// once and the offset before the length, as C# reads them (#394). It was text that named the
    /// receiver twice, so <c>Get()[^1]</c> and every write through it called <c>Get</c> twice.
    /// </summary>
    private static Place? Subscripted(ExpressionSyntax access, JsExpr receiver, PrefixUnaryExpressionSyntax hat, bool list,
        ConversionContext context)
    {
        if (list) context.UsedHelpers.Add(Eq.Import);
        return CountedBack(list ? Kind.ListElement : Kind.Subscript, receiver, context.Converter.ConvertIr(hat.Operand), "{0}.length",
            (Indexer.Get, Indexer.Set), access, context);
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
    /// The value a key the call leaves out takes: the constant the bound tree passes for it (its
    /// declared default, or what a caller-info attribute supplies), in the parameter's type, or the
    /// type's zero for a <c>default</c> that is no constant, a struct's.
    /// </summary>
    private static JsExpr Default(IArgumentOperation omitted, ConversionContext context) =>
        omitted.Value.ConstantValue is { HasValue: true } constant
        && ConstantLiteral.Write(constant.Value, omitted.Parameter!.Type, context) is { } literal
            ? JsExpr.Literal(literal)
            : JsExpr.Opaque(DefaultValue.Of(omitted.Parameter!.Type, context));

    /// <summary>
    /// The most parts a place takes: a template's holes are single digits, and a writer adds one part
    /// after them, its value or its operand.
    /// </summary>
    private const int MostParts = 9;

    /// <summary>Whether an indexer's place is read through the twin's own members or, for a list face's,
    /// through the runtime's, which the module then imports.</summary>
    private static Kind KindOf(IPropertySymbol indexer, ConversionContext context)
    {
        if (!Indexer.IsListFace(indexer)) return Kind.Indexer;
        context.UsedHelpers.Add(Eq.Import);
        return Kind.Face;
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
    private sealed class Written(ExpressionSyntax access, BracketedArgumentListSyntax arguments, ConversionContext context)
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
