using System.Globalization;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;
using eQuantic.UI.Compiler.CodeGen.Extensions;
using eQuantic.UI.Compiler.CodeGen.Ir;
using eQuantic.UI.Compiler.CodeGen.Strategies.Types;

namespace eQuantic.UI.Compiler.CodeGen.Strategies;

/// <summary>
/// A value C# holds as <c>object</c>, <c>ValueType</c>, <c>Enum</c> or an interface whose .NET type the browser
/// cannot read from the value itself (#552, #742, #768, #954, #2499, #3169, #3382). An enum member is its key (or a flags enum's
/// number), a float a number, a char a text of one character and a Guid its text there, so a boxing conversion of any of them boxes it with
/// its type (<c>utils/box.ts</c>), and an unboxing asks the box. A value tuple and a pair are arrays, so boxing one makes an
/// array of its own whose items are boxed so (<c>utils/tuples.ts</c>). A list and an array are one JavaScript array with a
/// value tuple, so the conversion of either to <c>object</c> marks it as compared by reference (<c>utils/marks.ts</c>). Read
/// by <see cref="ValueFlow.Apply"/>, where every conversion the bound tree reports is applied, and by the patterns and the
/// casts that unbox.
/// <para>
/// An int and a double, a long and a ulong stay unboxed: boxing every number would cost every <c>object</c> of an app, and
/// what tells them apart is a limit the wiki states.
/// </para>
/// </summary>
internal static class Boxing
{
    /// <summary>The .NET type name a box carries, which an unboxing and an equality compare.</summary>
    internal static string NameOf(ITypeSymbol type) => type switch
    {
        { SpecialType: SpecialType.System_Single } => "System.Single",
        INamedTypeSymbol named => DefaultText.FullName(named),
        _ => type.ToDisplayString(),
    };

    /// <summary>Whether a value of <paramref name="type"/> is boxed with its type: an enum, a float, a char or a Guid, or a
    /// nullable one, whose value boxes as the underlying type's.</summary>
    internal static bool Carries(ITypeSymbol? type) =>
        type?.UnwrapNullable() is { SpecialType: SpecialType.System_Single or SpecialType.System_Char } or INamedTypeSymbol { TypeKind: TypeKind.Enum }
        || IsAGuid(type);

    /// <summary>Whether a value of <paramref name="type"/> is a Guid, or a nullable one, which the browser holds as its text.</summary>
    internal static bool IsAGuid(ITypeSymbol? type) => type.UnwrapNullable().IsNamed("System.Guid");

    /// <summary>What the formatter is handed to write a value of <paramref name="type"/> in a format: a Guid in its box, which knows the
    /// format's letters, and any other value as it is. The text a Guid is there lost the format (#3339).</summary>
    internal static JsExpr Formattable(ITypeSymbol? type, JsExpr value, ConversionContext context) =>
        IsAGuid(type) ? Box(type!, value, context) : value;

    /// <summary>Whether a value of <paramref name="type"/> leaves a box when it is unboxed: one a box carries, or a tuple
    /// or a pair that holds one, at any depth, whose items are boxed one by one.</summary>
    internal static bool IsBoxed(ITypeSymbol? type) => Carries(type) || ItemsOf(type)?.Any(IsBoxed) == true;

    /// <summary>Whether a value of <paramref name="type"/> is held another way once it is boxed: one that <see cref="IsBoxed"/>, or a
    /// tuple or a pair that holds a list or an array, which is told there what it is told alone (<see cref="Held"/>), at any depth.</summary>
    internal static bool ChangesWhenBoxed(ITypeSymbol? type) =>
        IsBoxed(type) || ItemsOf(type)?.Any(item => IsCollection(item) || ChangesWhenBoxed(item)) == true;

    /// <summary>Whether <paramref name="type"/> is a type parameter that may be a value's, or holds one at any depth. JavaScript is not
    /// handed its type, so the value says which of its items a boxing put in a box (<c>$eq.unboxAny</c>).</summary>
    private static bool HoldsAnyType(ITypeSymbol? type) =>
        type?.UnwrapNullable() is ITypeParameterSymbol { IsReferenceType: false } || ItemsOf(type)?.Any(HoldsAnyType) == true;

    /// <summary>Whether a value read as a <paramref name="type"/> comes out of a box, or some of what it holds does.</summary>
    private static bool IsOpened(ITypeSymbol? type) => IsBoxed(type) || HoldsAnyType(type);

    /// <summary>What a value tuple, a nullable one too, or a pair holds, in order; null for any other type.</summary>
    internal static IReadOnlyList<ITypeSymbol>? ItemsOf(ITypeSymbol? type) => type?.UnwrapNullable() switch
    {
        INamedTypeSymbol { IsTupleType: true } tuple => [.. tuple.TupleElements.Select(element => element.Type)],
        INamedTypeSymbol pair when BoundaryShape.IsPair(pair) => pair.TypeArguments,
        _ => null,
    };

    /// <summary>Whether <paramref name="type"/> is one a value is boxed into: <c>object</c>, <c>ValueType</c>,
    /// <c>Enum</c> or an interface. A member held as <c>IFormattable</c> or <c>Enum</c> stayed the key the browser
    /// holds, so it printed <c>cool</c> for <c>Cool</c>, was every other enum and was refused by its own unboxing
    /// (#2499).</summary>
    internal static bool IsABox(ITypeSymbol? type) =>
        type is { SpecialType: SpecialType.System_Object or SpecialType.System_ValueType or SpecialType.System_Enum }
            or { TypeKind: TypeKind.Interface };

    /// <summary>
    /// Whether a boxing is an argument a call's own lowering reads by the value's type, which the box would hide
    /// from it: <c>Convert</c>'s <c>object</c> overloads, which read an enum and a nullable number as they are written, and
    /// the BCL's <c>CompareTo(object)</c> handed a value of the receiver's own type and an enum's <c>HasFlag(Enum)</c>, which
    /// read a member by its value. What they answer was already .NET's. Called on a value held as <c>Enum</c>, those two ask
    /// the box (<c>$eq.enums</c>), so the argument is boxed as C# boxes it, and so is a flag or a value a cast already made an
    /// <c>Enum</c> or an <c>object</c>, a value of another type, which <c>CompareTo</c> refuses, and a char handed to
    /// <c>Convert</c>, whose text is a number's digits where the char is its code (#3169). An app's own
    /// <c>CompareTo(object)</c> is handed the box, as .NET hands it.
    /// </summary>
    internal static bool ReadThrough(IConversionOperation conversion)
    {
        if (conversion.Parent is not IArgumentOperation { Parent: IInvocationOperation { TargetMethod: var method } call }) return false;
        var value = conversion.Operand.Type.UnwrapNullable();
        if (method.ContainingType.ToDisplayString() == "System.Convert")
            return value?.SpecialType != SpecialType.System_Char || conversion.Operand.Type.IsNullableValue();
        if (method.Name is not ("CompareTo" or "HasFlag") || !conversion.IsImplicit
            || method.ContainingType.ContainingNamespace?.ToDisplayString() != "System") return false;
        var receiver = Unconverted(call.Instance)?.Type.UnwrapNullable();
        return !IsHeldAsEnum(receiver) && (method.Name == "HasFlag" || SymbolEqualityComparer.Default.Equals(value, receiver));
    }

    /// <summary>Whether a value of <paramref name="type"/> is an enum's member held as <c>Enum</c>, a box always.</summary>
    internal static bool IsHeldAsEnum(ITypeSymbol? type) => type?.SpecialType == SpecialType.System_Enum;

    /// <summary>A receiver without the conversion C# applies to it to call a base's method.</summary>
    private static IOperation? Unconverted(IOperation? receiver) =>
        receiver is IConversionOperation { IsImplicit: true } conversion ? conversion.Operand : receiver;

    /// <summary>Whether a conversion is an argument of <c>object</c>'s statics (<c>Equals</c>, <c>ReferenceEquals</c>),
    /// which compare a list by the type it had before the conversion, or an operand of a reference equality
    /// (<c>children != null</c>, which C# binds as <c>object</c>'s <c>==</c>), which JavaScript answers by identity:
    /// a mark would change nothing there, and it was written into every null test of a list. Of a value C# boxes, only
    /// <c>Equals</c> does: each argument of <c>ReferenceEquals</c> is a box of its own.</summary>
    internal static bool PassesThrough(IConversionOperation conversion) =>
        conversion.Parent is IArgumentOperation { Parent: IInvocationOperation { TargetMethod: { IsStatic: true, ContainingType.SpecialType: SpecialType.System_Object } asked } }
            && (asked.Name == nameof(Equals) || !conversion.GetConversion().IsBoxing)
        || conversion.Parent is IBinaryOperation { OperatorKind: BinaryOperatorKind.Equals or BinaryOperatorKind.NotEquals, OperatorMethod: null }
        || IsReadByItsType(conversion);

    /// <summary>Whether a sequence is converted to a face that says nothing of what it holds only for C# to bind what reads it by the
    /// type it had: the array a <c>foreach</c> walks, the source of a LINQ operator, and the array of an <c>Array</c> static but the two
    /// that compare its elements as objects. An argument that is one element of the sequence is none of these: the list handed to
    /// <c>Append</c> over objects is an object as any other is.</summary>
    private static bool IsReadByItsType(IConversionOperation conversion) =>
        conversion.IsImplicit
        && (conversion.Parent is IForEachLoopOperation
            || conversion.Parent is IArgumentOperation { Parameter.OriginalDefinition.Type: not (ITypeParameterSymbol or { SpecialType: SpecialType.System_Object }),
                Parent: IInvocationOperation { TargetMethod: { ContainingType: var home, Name: var name } } }
            && (home.SpecialType == SpecialType.System_Array && name is not ("IndexOf" or "LastIndexOf")
                || home.ToDisplayString() == "System.Linq.Enumerable"));

    /// <summary>Whether a boxing is of a char, a Guid or a tuple a call of .NET's is handed to print, whose lowering writes it by its
    /// type: <c>string.Format("{0}", c)</c> and its siblings. Nothing else reads the box, so none is made (#3169). The console
    /// prints the text of any one value it is handed (#3280), so none is made for it either.</summary>
    internal static bool IsPrinted(IConversionOperation conversion)
    {
        if (!conversion.IsImplicit || conversion.Operand.Type?.UnwrapNullable() is not { } value) return false;
        var printed = value is { SpecialType: SpecialType.System_Char } or INamedTypeSymbol { IsTupleType: true } || IsAGuid(value);
        if (!printed && !ChangesWhenBoxed(value)) return false;
        return TakenBy(conversion) is { } method
            && method.ContainingType.ToDisplayString() switch
            {
                "string" => printed && method.Name is "Format" or "Concat" or "Join",
                "System.Text.StringBuilder" => printed && method.Name is "Append" or "AppendFormat" or "AppendJoin" or "Insert",
                // One value alone is its text, and a format reads its values as string.Format does.
                "System.Console" => method.Name is "Write" or "WriteLine" && (printed || method.Parameters.Length == 1),
                _ => false,
            };
    }

    /// <summary><c>$eq.box(value, type[, shape])</c>: the boxing of an enum member, a float, a char or a Guid, and an array of its own
    /// for a tuple or a pair that holds one, or a list, each item held as it is once it is an <c>object</c> alone.</summary>
    internal static JsExpr Box(ITypeSymbol type, JsExpr value, ConversionContext context)
    {
        if (ItemsOf(type) is { } items) return BoxItems(type, items, value, context);
        context.UsedHelpers.Add(Eq.Import);
        var underlying = type.UnwrapNullable() ?? type;
        var name = JsExpr.Literal(JsStringLiteral.Quote(NameOf(underlying)));
        return underlying is INamedTypeSymbol { TypeKind: TypeKind.Enum } enumType
            ? JsExpr.Call(JsExpr.Identifier(Eq.Box), value, name, JsExpr.Literal(EnumShape.Of(enumType)))
            : JsExpr.Call(JsExpr.Identifier(Eq.Box), value, name);
    }

    /// <summary>A tuple or a pair of what each item of <paramref name="value"/>, read once, is as an <c>object</c>; a nullable one stays
    /// null. It says which items this boxing put in a box (<c>$eq.boxedAt</c>), for code that takes it out with no type to read them by:
    /// an item that was an <c>object</c> before keeps its own.</summary>
    private static JsExpr BoxItems(ITypeSymbol type, IReadOnlyList<ITypeSymbol> items, JsExpr value, ConversionContext context)
    {
        var made = Made(type, items, "$t", item => AsObject(item.Type, item.Held, context) ?? item.Held, context);
        var at = Enumerable.Range(0, items.Count).Where(index => IsBoxed(items[index]))
            .Select(index => JsExpr.Literal(index.ToString(CultureInfo.InvariantCulture))).ToList();
        if (at.Count > 0)
        {
            context.UsedHelpers.Add(Eq.Import);
            made = JsExpr.Call(JsExpr.Identifier(Eq.BoxedAt), [made, .. at]);
        }
        var parts = JsExprWriter.Write(made);
        return JsExpr.Call(OfAHeld(type.IsNullableValue() ? $"$t == null ? null : {parts}" : parts, context), value);
    }

    /// <summary>The function of a tuple held under <c>$t</c> that answers <paramref name="body"/>.</summary>
    private static JsExpr OfAHeld(string body, ConversionContext context) =>
        JsExpr.Arrow(context.TypeAnnotations ? "$t: any" : "$t", JsExpr.Opaque(body));

    /// <summary>The array of a tuple, or the pair, of what each item held at <paramref name="access"/> is made into.</summary>
    private static JsExpr Made(ITypeSymbol type, IReadOnlyList<ITypeSymbol> items, string access,
        Func<(ITypeSymbol Type, JsExpr Held), JsExpr> made, ConversionContext context)
    {
        var parts = items.Select((item, at) => made((item, JsExpr.Callish($"{access}[{at}]")))).ToList();
        if (type.UnwrapNullable() is INamedTypeSymbol { IsTupleType: true }) return JsExpr.Array(parts);
        context.UsedHelpers.Add(Eq.Import);
        return JsExpr.Call(JsExpr.Identifier(Eq.Pair), parts.ToArray());
    }

    /// <summary>
    /// The unboxing to <paramref name="type"/>: an enum asks the box for its member, a primitive value type (a
    /// number, a bool, a char) and a Guid for what a box of its type holds, a box of any other type and a value that cannot be
    /// one refused, a struct or a record struct of the app's, whose twin is a class, for an instance of it (#2488), and a
    /// tuple or a pair for one of its items' types, each out of its box (#3169). A type parameter's type is no value the browser
    /// has, so the value leaves the box it is in, whatever its type, and is held as every value of a type parameter is; a sequence
    /// of the collections, <paramref name="from"/> one, is in none. Null where the target is none of them, which the value passes
    /// through as it is.
    /// </summary>
    internal static JsExpr? Unbox(ITypeSymbol? type, JsExpr value, ConversionContext context, ITypeSymbol? from = null)
    {
        var underlying = type?.UnwrapNullable();
        var nullable = type is not null && !ReferenceEquals(underlying, type);
        if (underlying is ITypeParameterSymbol { IsReferenceType: false })
        {
            if (IsCollection(from)) return null;
            context.UsedHelpers.Add(Eq.Import);
            return JsExpr.Call(JsExpr.Identifier(Eq.UnboxAny), value);
        }
        if (underlying is INamedTypeSymbol { TypeKind: TypeKind.Enum } enumType)
        {
            context.UsedHelpers.Add(Eq.Import);
            var shape = JsExpr.Literal(EnumShape.Of(enumType));
            var name = JsExpr.Literal(JsStringLiteral.Quote(NameOf(enumType)));
            // A nullable target lets null through, and unboxes a value.
            return nullable
                ? JsExpr.Call(JsExpr.Identifier(Eq.EnumUnbox), value, shape, name, JsExpr.Literal("true"))
                : JsExpr.Call(JsExpr.Identifier(Eq.EnumUnbox), value, shape, name);
        }
        if (ItemsOf(underlying) is not null)
        {
            context.UsedHelpers.Add(Eq.Import);
            var arguments = new List<JsExpr>
            {
                value,
                OfAHeld(TestOf(underlying!, "$t", context, out _, unboxing: true), context),
                JsExpr.Literal(JsStringLiteral.Quote(ExceptionTypes.NameOf(underlying!))),
            };
            if (nullable || IsOpened(underlying)) arguments.Add(JsExpr.Literal(nullable ? "true" : "false"));
            if (IsOpened(underlying)) arguments.Add(OfAHeld(Unwrapped(underlying!, "$t", context, unboxing: true), context));
            return JsExpr.Call(JsExpr.Identifier(Eq.UnboxTuple), arguments.ToArray());
        }
        // A struct of the app's is an instance of its twin's class, which `instanceof` reads, as a type pattern reads it.
        if (underlying is INamedTypeSymbol { TypeKind: TypeKind.Struct } structType && PatternConverter.IsAJsClass(structType))
        {
            context.UsedHelpers.Add(Eq.Import);
            var twin = JsExpr.Identifier(structType.IntroduceTwin(context));
            var structName = JsExpr.Literal(JsStringLiteral.Quote(NameOf(structType)));
            return nullable
                ? JsExpr.Call(JsExpr.Identifier(Eq.UnboxTo), value, twin, structName, JsExpr.Literal("true"))
                : JsExpr.Call(JsExpr.Identifier(Eq.UnboxTo), value, twin, structName);
        }
        if (underlying?.SpecialType is not (SpecialType.System_Boolean or SpecialType.System_Char or SpecialType.System_SByte
            or SpecialType.System_Byte or SpecialType.System_Int16 or SpecialType.System_UInt16 or SpecialType.System_Int32
            or SpecialType.System_UInt32 or SpecialType.System_Int64 or SpecialType.System_UInt64 or SpecialType.System_Single
            or SpecialType.System_Double or SpecialType.System_Decimal) && !IsAGuid(underlying))
            return null;
        context.UsedHelpers.Add(Eq.Import);
        return nullable
            ? JsExpr.Call(JsExpr.Identifier(Eq.Unbox), value, JsExpr.Literal(JsStringLiteral.Quote(NameOf(underlying!))), JsExpr.Literal("true"))
            : JsExpr.Call(JsExpr.Identifier(Eq.Unbox), value, JsExpr.Literal(JsStringLiteral.Quote(NameOf(underlying!))));
    }

    /// <summary>
    /// <paramref name="translated"/> with its text (<see cref="HeldAsAParameter"/>), where <paramref name="value"/> is handed to code
    /// of the app's that is generic over its type, as an argument (<see cref="ValueCopies.TakenAs"/>) or as what a field or a
    /// property of a <c>T</c> is given, and as it is anywhere else. A variable lent by <c>ref</c> or <c>out</c> is no value
    /// handed, and what an <c>in</c> reads is told where the reference is written (<see cref="VariableReference"/>).
    /// </summary>
    internal static JsExpr Handed(IOperation value, JsExpr translated, ConversionContext context) =>
        ValueCopies.TakenAs(value) is not null || value.Parent switch
        {
            ISimpleAssignmentOperation given => ReferenceEquals(given.Value, value) && IsAParameters(given.Target),
            ICoalesceAssignmentOperation given => ReferenceEquals(given.Value, value) && IsAParameters(given.Target),
            _ => false,
        } ? HeldAsAParameter(value.Type, translated, context) : translated;

    /// <summary>What a deconstruction gives <paramref name="target"/>, a value of <paramref name="type"/> by then, told as an
    /// assignment of its own tells it (<see cref="Handed(IOperation, JsExpr, ConversionContext)"/>): no operation of the bound
    /// tree is the part a target takes.</summary>
    internal static JsExpr Handed(IOperation? target, ITypeSymbol? type, JsExpr translated, ConversionContext context) =>
        target is not null && IsAParameters(target) ? HeldAsAParameter(type, translated, context) : translated;

    /// <summary>Whether <paramref name="target"/> is a field or a property the app declares as a <c>T</c>.</summary>
    private static bool IsAParameters(IOperation target) =>
        target is IMemberReferenceOperation { Member: var member }
        && member.OriginalDefinition switch { IFieldSymbol field => field.Type, IPropertySymbol property => property.Type, _ => null } is { } type
        && (type.UnwrapNullable() ?? type) is ITypeParameterSymbol
        && member.Locations.Any(location => location.IsInSource);

    /// <summary>A value of <paramref name="type"/> read by code that knows it as a <c>T</c>, which says no more of it than an
    /// <c>object</c> does, with what <see cref="Held"/> tells it.</summary>
    internal static JsExpr HeldAsAParameter(ITypeSymbol? type, JsExpr value, ConversionContext context) =>
        Held(type, context.SemanticModel?.Compilation.ObjectType, value, context) ?? value;

    /// <summary>
    /// Whether a value of <paramref name="from"/> converted to <paramref name="to"/> may be written later by what takes it. One
    /// handed to a comparison of .NET's is not, nor is one <c>string.Format</c> and <c>string.Concat</c> write there and then by
    /// its type. A collection held as an interface is one where a record or a tuple keeps it, whose text writes its members, and
    /// where a <c>T</c> takes it.
    /// Anywhere else its text is asked of the interface by name, which nearly nothing does, and most methods that answer a list
    /// answer one of these: it writes one text of its own there, never its items.
    /// </summary>
    /// <param name="from">The type the value has.</param>
    /// <param name="to">The type it is converted to.</param>
    /// <param name="conversion">The conversion in the bound tree, which says what takes it, or null where it shows none.</param>
    /// <param name="printed">Whether what takes it writes its members, where no operation says so.</param>
    internal static bool IsKept(ITypeSymbol? from, ITypeSymbol? to, IOperation? conversion, bool printed = false)
    {
        if (from is null || to is null) return true;
        if (TakenBy(conversion) is { } method && !method.Locations.Any(location => location.IsInSource)
            && (!IsCollection(from) && method.Name is nameof(Equals) or nameof(ReferenceEquals) or nameof(IComparable.CompareTo)
                // A cast is what the argument is: the call has the type it names, which says nothing.
                || conversion is IConversionOperation { IsImplicit: true }
                    && method is { Name: nameof(string.Format) or nameof(string.Concat), ContainingType.SpecialType: SpecialType.System_String }
                    && StringConversion.ReachesTheFormatterAsText(from)))
            return false;
        return to.TypeKind != TypeKind.Interface || !IsCollection(to) || !IsHeldByItsName(from) || printed || IsPrintedByItsOwner(conversion);
    }

    /// <summary>Whether what <paramref name="value"/> is given to is a member a record's text or a tuple's writes, through the arms
    /// of a conditional, a switch and a <c>??</c>.</summary>
    private static bool IsPrintedByItsOwner(IOperation? value)
    {
        var (given, taker) = (value, value?.Parent);
        while (taker is IConditionalOperation or ICoalesceOperation or ISwitchExpressionArmOperation or ISwitchExpressionOperation
               or IParenthesizedOperation or IConversionOperation { OperatorMethod: null })
        {
            // `(IReadOnlyList<int>)[1, 2]` on its way to an object, which is told what the value it is given says, and an
            // interface says nothing.
            if (taker is IConversionOperation { Type: { SpecialType: SpecialType.System_Object } or { TypeKind: TypeKind.Dynamic } }) return true;
            (given, taker) = (taker, taker.Parent);
        }
        return given is not null && ValueCopies.TakenAs(given) is not null || taker switch
        {
            ITupleOperation => true,
            IArgumentOperation { Parameter.ContainingSymbol: IMethodSymbol { MethodKind: MethodKind.Constructor, ContainingType: var made } } => WritesItsMembers(made),
            // `KeyValuePair.Create(key, value)`, whose name is a class of its own.
            IArgumentOperation { Parameter.ContainingSymbol: IMethodSymbol { Name: "Create", IsStatic: true, ReturnType: var made } } => BoundaryShape.IsPair(made),
            ISimpleAssignmentOperation { Target: var target } => IsPrintedOf(target),
            ICoalesceAssignmentOperation { Target: var target } => IsPrintedOf(target),
            IPropertyInitializerOperation initializer => initializer.InitializedProperties.Any(property => property.ContainingType.IsRecord),
            IFieldInitializerOperation initializer => initializer.InitializedFields.Any(field => field.ContainingType.IsRecord),
            IReturnOperation answer => IsARecordsMember(answer),
            _ => false,
        };
    }

    /// <summary>Whether what <paramref name="target"/> is given may be written later by its type's name: a member of what writes
    /// its members, and one the app declares as a <c>T</c>.</summary>
    internal static bool IsPrintedOf(IOperation? target) =>
        target is IMemberReferenceOperation { Member.ContainingType: { } owner } && WritesItsMembers(owner) || target is not null && IsAParameters(target);

    /// <summary>Whether the text of a value of <paramref name="type"/> writes its members: a record's, a tuple's, an anonymous
    /// object's and a pair's.</summary>
    private static bool WritesItsMembers(INamedTypeSymbol type) =>
        type.IsRecord || type.IsTupleType || type.IsAnonymousType || BoundaryShape.IsPair(type);

    /// <summary>Whether <paramref name="answer"/> is what the getter of a record's own public property hands back, which its
    /// text writes: <c>public IReadOnlyList&lt;int&gt; Ids =&gt; _ids;</c>. What a lambda in one answers is the lambda's.</summary>
    private static bool IsARecordsMember(IReturnOperation answer) =>
        answer.SemanticModel?.GetEnclosingSymbol(answer.Syntax.SpanStart) is IMethodSymbol
        {
            MethodKind: MethodKind.PropertyGet, IsStatic: false,
            AssociatedSymbol: IPropertySymbol { IsIndexer: false, DeclaredAccessibility: Accessibility.Public, ContainingType.IsRecord: true },
        };

    /// <summary>The method <paramref name="value"/> is an argument of, on its own or as one of the values a call lists.</summary>
    private static IMethodSymbol? TakenBy(IOperation? value)
    {
        var taker = value?.Parent;
        while (taker is IArrayInitializerOperation or IArrayCreationOperation { IsImplicit: true } or ICollectionExpressionOperation { IsImplicit: true }
               or IConversionOperation { IsImplicit: true })
            taker = taker.Parent;
        return (taker as IArgumentOperation)?.Parent is IInvocationOperation { TargetMethod: var method } ? method : null;
    }

    /// <summary>Whether <paramref name="type"/> is a collection, or another class of .NET's, whose text is its type's name.</summary>
    private static bool IsHeldByItsName(ITypeSymbol type) =>
        type is not INamedTypeSymbol { IsTupleType: true } and not INamedTypeSymbol { IsAnonymousType: true } && type.IsReferenceType && !type.TwinIsData();

    /// <summary>
    /// A value of <paramref name="from"/> on its way into <paramref name="to"/>, where its static type stops saying what it is,
    /// with what only that type says: a list and an array are compared by reference from then on, and either, a tuple, an
    /// anonymous object, a value held as data and a class of .NET's own carry the text .NET writes for them
    /// (<see cref="StringConversion.HeldText"/>), which the browser cannot read from what it holds. Null for a value that says
    /// both itself.
    /// </summary>
    internal static JsExpr? Held(ITypeSymbol? from, ITypeSymbol? to, JsExpr value, ConversionContext context)
    {
        if (from is null || !IsABox(to) && to is not { TypeKind: TypeKind.Dynamic }) return null;
        if (!IsCollection(from) || to!.TypeKind == TypeKind.Interface)
            return StringConversion.HeldText(from, context) is { } text ? Call(Eq.Held, text) : null;
        return StringConversion.HeldText(from, context) is { } name ? Call(Eq.Reference, name) : Call(Eq.Reference);

        JsExpr Call(string helper, params JsExpr[] told)
        {
            context.UsedHelpers.Add(Eq.Import);
            return JsExpr.Call(JsExpr.Identifier(helper), [value, .. told]);
        }
    }

    /// <summary>What the collection expression <paramref name="list"/> makes, told the text of the type C# makes for its interface
    /// where that is written later (<see cref="IsPrintedByItsOwner"/>), as a conversion to one tells it: the bound tree shows none.</summary>
    internal static JsExpr Made(ICollectionExpressionOperation list, JsExpr made, ConversionContext context)
    {
        if (!IsPrintedByItsOwner(list) || StringConversion.MadeText(list, context) is not { } text) return made;
        context.UsedHelpers.Add(Eq.Import);
        return JsExpr.Call(JsExpr.Identifier(Eq.Held), made, text);
    }

    /// <summary>Whether a value of the type is a list, an array, or what an interface of the collections holds, which no tuple is.</summary>
    internal static bool IsCollection(ITypeSymbol? type) =>
        type is IArrayTypeSymbol
        || type is INamedTypeSymbol { OriginalDefinition: var definition } named
        && (definition.ToDisplayString() == "System.Collections.Generic.List<T>"
            || named.TypeKind == TypeKind.Interface
            && (named.SpecialType == SpecialType.System_Collections_IEnumerable
                || named.AllInterfaces.Any(face => face.SpecialType == SpecialType.System_Collections_IEnumerable)));

    /// <summary>
    /// What a sequence of <paramref name="from"/> holds, where <paramref name="to"/>, the face it goes into, no longer says it and an
    /// element is held another way once it is boxed: a <c>char[]</c> held as an <c>IEnumerable</c>, an <c>Array</c> or an <c>object</c>.
    /// Null for any other conversion. A text is one of those faces' own, whose walk splits it.
    /// </summary>
    internal static ITypeSymbol? ItemNoLongerSaid(ITypeSymbol? from, ITypeSymbol? to) =>
        SaysNoItem(to) && IsASequence(from) && from.GetEnumerableElementType() is { } item && ChangesWhenBoxed(item) ? item : null;

    /// <summary>Whether a value of <paramref name="type"/> is enumerated for its elements: a <c>Func&lt;char&gt;</c> names a type too.</summary>
    private static bool IsASequence(ITypeSymbol? type) =>
        type is IArrayTypeSymbol
        || type is INamedTypeSymbol { SpecialType: not SpecialType.System_String } named
            && (named.OriginalDefinition.SpecialType == SpecialType.System_Collections_Generic_IEnumerable_T
                || named.AllInterfaces.Any(face => face.SpecialType == SpecialType.System_Collections_IEnumerable));

    /// <summary>Whether a type a sequence may be held as says nothing of what it holds: <c>object</c>, <c>Array</c> and the
    /// interfaces of the collections with no type argument, whose enumerator hands over each element as an <c>object</c>.</summary>
    internal static bool SaysNoItem(ITypeSymbol? type) =>
        type is { SpecialType: SpecialType.System_Object or SpecialType.System_Array or SpecialType.System_Collections_IEnumerable }
        || type is INamedTypeSymbol { TypeKind: TypeKind.Interface } && type.OriginalDefinition.ToDisplayString() is "System.Collections.ICollection" or "System.Collections.IList";

    /// <summary><c>$eq.unbox(value, 'System.String', true)</c>: a cast to <c>string</c> of a value held as an <c>object</c> or an interface,
    /// which takes a text and a null and throws for anything else, as .NET's does. It was the value as it was, so a char's box went on
    /// where a text was promised (#3169).</summary>
    internal static JsExpr AText(JsExpr value, ConversionContext context)
    {
        context.UsedHelpers.Add(Eq.Import);
        return JsExpr.Call(JsExpr.Identifier(Eq.Unbox), value, JsExpr.Literal(JsStringLiteral.Quote("System.String")), JsExpr.Literal("true"));
    }

    /// <summary><c>$eq.boxingItems(sequence, box)</c>: the sequence, which keeps the box C# puts an element of <paramref name="item"/>
    /// in when it hands one over as an <c>object</c>.</summary>
    internal static JsExpr BoxingItems(ITypeSymbol item, JsExpr sequence, ConversionContext context)
    {
        context.UsedHelpers.Add(Eq.Import);
        return JsExpr.Call(JsExpr.Identifier(Eq.BoxingItems), sequence,
            JsExpr.Arrow(context.TypeAnnotations ? "$i: any" : "$i", AsObject(item, JsExpr.Identifier("$i"), context) ?? JsExpr.Identifier("$i")));
    }

    /// <summary>
    /// What <paramref name="value"/> is once C# holds it as an <c>object</c>, for a value a translation hands to one
    /// with no conversion in the bound tree to apply it (a guard's <c>ActualValue</c>, which .NET boxes inside the call),
    /// or null where that is the value itself.
    /// </summary>
    internal static JsExpr? AsObject(ITypeSymbol type, JsExpr value, ConversionContext context)
    {
        var any = context.SemanticModel?.Compilation.ObjectType;
        var named = DefaultText.NameKept(type, any) is { } name ? DefaultText.Keeping(name, type, value, context) : null;
        return AsHeld(type, any, true, null, named ?? value, context) ?? named;
    }

    /// <summary>
    /// The one way a value of <paramref name="from"/> goes into <paramref name="to"/>, where its static type stops saying what it is.
    /// First what C# makes of it there: a box for a member, a float and a char, and an array of its own for a tuple or a pair that
    /// holds one, or a list (<see cref="Box"/>). Then what .NET writes for it and how it is compared, told of that array where one
    /// was made (<see cref="Held"/>), unless nothing asks its text later, <paramref name="isKept"/> false. Then the box the elements
    /// of a sequence go into (<see cref="BoxingItems"/>). Null where the value is held as it was.
    /// </summary>
    /// <param name="from">The type the code gives the value.</param>
    /// <param name="to">What holds it.</param>
    /// <param name="isKept">Whether something may ask its text, or compare it, after this.</param>
    /// <param name="own">What the value is made into before it is told its text, where no box made it: a copy, a sized array.</param>
    /// <param name="value">The value as it is written.</param>
    /// <param name="context">The conversion.</param>
    internal static JsExpr? AsHeld(ITypeSymbol? from, ITypeSymbol? to, bool isKept, Func<JsExpr, JsExpr>? own, JsExpr value, ConversionContext context)
    {
        if (JsonNodes.IsOne(from) && to is { SpecialType: SpecialType.System_Object }) return isKept ? JsonNodes.Held(value, context) : null;
        var made = IsRemade(from, to) ? Box(from!, value, context) : null;
        if (Carries(from) && made is not null) return made;
        if (isKept && Held(from, to, made ?? own?.Invoke(value) ?? value, context) is { } told) made = told;
        return ItemNoLongerSaid(from, to) is { } item ? BoxingItems(item, made ?? value, context) : made;
    }

    /// <summary>Whether a value of <paramref name="from"/> is a box, or an array of its own, once it is held as <paramref name="to"/>.</summary>
    internal static bool IsRemade(ITypeSymbol? from, ITypeSymbol? to) => IsABox(to) && ChangesWhenBoxed(from);

    /// <summary>
    /// Whether a type test of <paramref name="typeSyntax"/> (<c>o is Tone</c>, <c>Tone t =&gt;</c>, <c>case float f:</c>)
    /// meets a value boxed here: the type is one a box carries and <paramref name="input"/>, what the value is held as,
    /// is one a value is boxed into (<see cref="IsABox"/>). Over its own type the value is not boxed. A nullable type's
    /// test is its value's, which is what is boxed.
    /// </summary>
    internal static bool TestsABox(ExpressionSyntax typeSyntax, ITypeSymbol? input, ConversionContext context) =>
        IsABox(input) && Carries(context.SemanticHelper.GetType(typeSyntax));

    /// <summary>
    /// How a value held as <paramref name="input"/> is read once a test has said it is a <paramref name="type"/>: out of
    /// its box where that is a member, a float, a char or a Guid, or a tuple that holds one, in one where such a value is read as a
    /// type it is boxed into (<c>tone is Enum e</c>), told the text its type writes where it is held as one from then on
    /// (<see cref="AsHeld"/>), and as it is otherwise.
    /// </summary>
    internal static string Read(ITypeSymbol? input, ITypeSymbol? type, string access, ConversionContext context) =>
        IsABox(input) && IsOpened(type) ? Unwrapped(type!, access, context)
        : AsHeld(input, type, true, null, JsExpr.Opaque(access), context) is { } held ? JsExprWriter.Write(held)
        : access;

    /// <summary><paramref name="value"/>, a name, as a <paramref name="type"/> out of the box it may be in, with nothing asked of it: a
    /// member, a float, a char, a Guid, a tuple or a pair that holds one, or a type parameter's value. Any other type's is the value itself.</summary>
    internal static JsExpr Unboxed(ITypeSymbol type, JsExpr value, ConversionContext context)
    {
        if (!IsOpened(type)) return value;
        context.UsedHelpers.Add(Eq.Import);
        var held = JsExprWriter.Write(value);
        return ItemsOf(type) is null
            ? JsExpr.Call(JsExpr.Identifier(Eq.UnboxAny), value)
            : JsExpr.Callish(type.IsNullableValue()
                ? $"({held} == null ? null : {Unwrapped(type, held, context, unboxing: true)})"
                : Unwrapped(type, held, context, unboxing: true));
    }

    /// <summary>The value of <paramref name="type"/> that a test found boxed at <paramref name="access"/>, a name read as often
    /// as it is written: what the box holds, or a new tuple or pair of what each item's holds. An unboxing takes an item in no box too
    /// (<see cref="Eq.IsItemOf"/>), which is what it holds. One that holds a type parameter's value is opened by what the boxing said of
    /// it, so an item that was an <c>object</c> before keeps its own box.</summary>
    private static string Unwrapped(ITypeSymbol type, string access, ConversionContext context, bool unboxing = false)
    {
        if (unboxing || HoldsAnyType(type)) context.UsedHelpers.Add(Eq.Import);
        if (HoldsAnyType(type)) return $"{Eq.UnboxAny}({access})";
        return ItemsOf(type) is { } items
            ? JsExprWriter.Write(Made(type, items, access, item => !IsBoxed(item.Type)
                ? item.Held
                : JsExpr.Opaque(item.Type.IsNullableValue()
                    ? $"({JsExprWriter.Write(item.Held)} == null ? null : {Unwrapped(item.Type, JsExprWriter.Write(item.Held), context, unboxing)})"
                    : Unwrapped(item.Type, JsExprWriter.Write(item.Held), context, unboxing)), context))
            : unboxing ? $"{Eq.UnboxAny}({access})" : $"{access}.value";
    }

    /// <summary>
    /// The test that a value held as <c>object</c> at <paramref name="access"/>, a name, is a tuple or a pair of
    /// <paramref name="type"/>'s items: its shape and its count, and the type of each item the browser can tell.
    /// <paramref name="untold"/> is the first item it cannot, whose test a type pattern refuses and an unboxing leaves out. An
    /// item held as <c>object</c> itself is one of any type, and a null one of any type a null is. An <paramref name="unboxing"/> takes
    /// an item that no box says the type of where the same value alone is taken.
    /// </summary>
    internal static string TestOf(ITypeSymbol type, string access, ConversionContext context, out ITypeSymbol? untold, bool unboxing = false)
    {
        var items = ItemsOf(type)!;
        context.UsedHelpers.Add(Eq.Import);
        var tests = new List<string>
        {
            type.UnwrapNullable() is INamedTypeSymbol { IsTupleType: true } ? $"{Eq.IsTuple}({access}, {items.Count})" : $"{Eq.IsPair}({access})",
        };
        untold = null;
        for (var at = 0; at < items.Count; at++)
        {
            var item = items[at];
            if (item is { SpecialType: SpecialType.System_Object } or { TypeKind: TypeKind.Dynamic }) continue;
            var part = $"{access}[{at}]";
            string? test;
            if (ItemsOf(item) is not null)
            {
                test = TestOf(item, part, context, out var inside, unboxing);
                untold ??= inside;
            }
            else
                test = !Carries(item) ? PatternConverter.TypeTest(item, part, context) : unboxing ? IsItemOf(item, part, context) : IsBox(item, part, context);
            if (test is null)
            {
                untold ??= item;
                continue;
            }
            tests.Add(item.IsReferenceType || item.IsNullableValue() ? $"({part} == null || {test})" : test);
        }
        return string.Join(" && ", tests);
    }

    /// <summary>The type the value of a type test is held as, from the bound tree, or null where it shows none.</summary>
    internal static ITypeSymbol? InputOf(ExpressionSyntax typeSyntax, ConversionContext context)
    {
        // `o as Tone?` is asked of the type inside the `?`, and the test is written around it.
        var test = typeSyntax.Parent is NullableTypeSyntax nullable ? nullable.Parent : typeSyntax.Parent;
        return test is null ? null : context.SemanticHelper.GetOperation(test) switch
        {
            IPatternOperation pattern => pattern.InputType,
            // `case Tone:` parses as a constant label and binds as a type pattern: its clause holds the pattern.
            IPatternCaseClauseOperation { Pattern: var pattern } => pattern.InputType,
            IIsTypeOperation type => type.ValueOperand.Type,
            IConversionOperation { IsTryCast: true } cast => cast.Operand.Type,
            _ => null,
        };
    }

    /// <summary><c>$eq.isItemOf(value, type[, shape])</c>: the test of an item a tuple's unboxing takes for an enum, a float, a char or a Guid.</summary>
    private static string IsItemOf(ITypeSymbol item, string access, ConversionContext context)
    {
        context.UsedHelpers.Add(Eq.Import);
        var type = item.UnwrapNullable()!;
        var shape = type is INamedTypeSymbol { TypeKind: TypeKind.Enum } enumType ? $", {EnumShape.Of(enumType)}" : "";
        return $"{Eq.IsItemOf}({access}, {JsStringLiteral.Quote(NameOf(type))}{shape})";
    }

    /// <summary><c>$eq.isBox(value, type)</c>: the test of a boxed value for an enum, a float, a char or a Guid.</summary>
    internal static string IsBox(ITypeSymbol type, string access, ConversionContext context)
    {
        context.UsedHelpers.Add(Eq.Import);
        return $"{Eq.IsBox}({access}, {JsStringLiteral.Quote(NameOf(type.UnwrapNullable()!))})";
    }

    /// <summary>
    /// The type of the constant a pattern or a case label compares with, where it is an enum member, a float or a char and
    /// the value it is compared with is held boxed (<see cref="IsABox"/>), as the pattern's input or the switch's
    /// value types it: that value is a box, and the constant is boxed to be compared with it. Null otherwise.
    /// </summary>
    internal static ITypeSymbol? BoxedConstant(IOperation? value)
    {
        var constant = value;
        while (constant is IConversionOperation conversion) constant = conversion.Operand;
        var input = value?.Parent switch
        {
            IPatternOperation pattern => pattern.InputType,
            ISingleValueCaseClauseOperation { Parent: ISwitchCaseOperation { Parent: ISwitchOperation over } } => over.Value.Type,
            _ => null,
        };
        return constant?.Type is { } type && Carries(type) && !type.IsNullableValue() && IsABox(input) ? type : null;
    }
}
