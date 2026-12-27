using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using eQuantic.UI.Compiler.CodeGen.Ir;

using eQuantic.UI.Compiler.CodeGen.Extensions;
namespace eQuantic.UI.Compiler.CodeGen.Strategies;

/// <summary>
/// <c>default(T)</c> as JavaScript. C#'s default is decided by the TYPE, and for a value type it
/// is never null: an <c>int</c> defaults to 0, a <c>bool</c> to false, a <c>long</c> to 0n, an
/// enum to its zero-valued member. The LINQ <c>…OrDefault</c> family returns exactly this when the
/// sequence has nothing to give, so <c>new int[0].SingleOrDefault()</c> is 0 in .NET — emitting
/// <c>null</c> there is a wrong answer that no exception announces.
/// </summary>
public static class DefaultValue
{
    /// <summary>The default of <paramref name="type"/>, or <c>null</c> where the type is a
    /// reference type or unknown. Every struct the value names is imported: the default is text no
    /// syntax spells (<c>new T[n]</c> and <c>default(T)</c> never write <c>new Point()</c>), so the
    /// module's own scan cannot see it, and an unimported twin fails the module when it loads. A type
    /// parameter's is the one its code was handed (<see cref="TypeParameterZeros"/>, #2961).</summary>
    public static string Of(ITypeSymbol? type, ConversionContext context) => Of(type, context, typeParameter: null);

    /// <summary>
    /// The default of <paramref name="type"/> where a type parameter's zero is given: inside a generic
    /// struct's <c>$zero</c>, which takes the zero of each of its type arguments from its caller,
    /// a member of type <c>T</c> is that zero, and a <c>Pair&lt;T&gt;</c> passes it on. The open
    /// declaration cannot know it: <c>default(Pair&lt;int&gt;).First</c> was null where C# has 0
    /// (found by Copilot's review of #608).
    /// </summary>
    internal static string Of(ITypeSymbol? type, ConversionContext context, Func<ITypeParameterSymbol, string?>? typeParameter)
    {
        // A struct the build writes no twin for has no zero in the browser, and none was written:
        // `default(Vault.Pair)`, an array's fill and a field's zero were undefined where C# has a
        // value, silently. EQ2010 where the code asks for one (found by Copilot's third review of #654).
        // A reference type's zero is null, which names nothing, so a `FirstOrDefault()` over a list of
        // the app's [ServerOnly] class is no reference to it (#823).
        // So is a struct of an assembly that only a host has, `default(VectorSegment)` (#2552).
        if (type is INamedTypeSymbol { IsValueType: true } keptOut && context.Converting is { } asked
            && (keptOut.ReportIfKeptOut(asked, context) || !BoundaryShape.IsPlatform(keptOut) && keptOut.ReportIfHostOnlyType(asked, context)))
            return "undefined";
        typeParameter ??= parameter => TypeParameterZeros.At(parameter, context);
        var value = Of(type, named =>
        {
            // The zero of a nested struct whose owner never crosses names a twin nothing writes: EQ2010
            // where an expression asks for it, and the module's import net where an emitter does (a
            // field's zero), found by Copilot's third review of #654.
            if (context.Converting is { } at && named.ReportIfKeptOut(at, context)) return;
            (IsRuntimeProvided(named) ? context.UsedRuntimeTypes : context.UsedAppTypes).Add(named.TwinReference());
            context.WrittenTwins.Wrote(named);
        }, typeParameter, structType => JsExprWriter.WriteIn(TypeParameterZeros.Closed(structType, JsExpr.Identifier(structType.TwinReference()),
            context, argument => Of(argument, context, typeParameter)), JsPrecedence.Call));
        if (value.Contains("$eq.")) context.UsedHelpers.Add(Eq.Import);
        return value;
    }

    /// <summary>Whether a struct's twin comes from the runtime, by the rule the import scan uses
    /// (<see cref="Services.RuntimeProvidedTypeScanner"/>): a runtime-provided namespace, or a type
    /// marked <c>[RuntimeProvided]</c>. Only the rest is one of the app's own modules. Being in
    /// source does not decide it: a source-tree build compiles the library's own structs from source,
    /// and they still come from <c>@equantic/runtime</c> (found in review, #405).</summary>
    private static bool IsRuntimeProvided(INamedTypeSymbol type) =>
        TypeSymbolExtensions.IsRuntimeProvided(type) || !type.Locations.Any(location => location.IsInSource);

    /// <summary>
    /// The zero of a time struct the runtime twins, by the type's full name, or null for any other
    /// name: what its MinValue or Zero crosses as. A strategy that knows the type only by its spelling,
    /// where no model can be asked, writes the same zero as one that has the symbol.
    /// </summary>
    internal static string? TimeZero(string? fullName) => fullName switch
    {
        "System.DateTime" => $"{Eq.DateTime}.minValue()",
        "System.TimeSpan" => $"{Eq.TimeSpan}.zero",
        "System.DateOnly" => "$eq.time.dateOnly.minValue()",
        "System.TimeOnly" => "$eq.time.timeOnly.minValue()",
        "System.DateTimeOffset" => $"{Eq.DateTimeOffset}.minValue()",
        _ => null,
    };

    /// <param name="type">The type whose default to write.</param>
    /// <param name="named">Told of every struct the value constructs, for its import.</param>
    /// <param name="typeParameter">The zero a type parameter has where its caller gives one, or null.</param>
    /// <param name="twin">The class a struct's zero is one of, its twin where nothing says another.</param>
    private static string Of(ITypeSymbol? type, Action<INamedTypeSymbol>? named,
        Func<ITypeParameterSymbol, string?>? typeParameter = null, Func<INamedTypeSymbol, string>? twin = null)
    {
        if (type is ITypeParameterSymbol parameter && typeParameter?.Invoke(parameter) is { } given) return given;
        switch (type?.SpecialType)
        {
            case SpecialType.System_Boolean:
                return "false";
            case SpecialType.System_SByte or SpecialType.System_Byte
                or SpecialType.System_Int16 or SpecialType.System_UInt16
                or SpecialType.System_Int32 or SpecialType.System_UInt32
                or SpecialType.System_Single or SpecialType.System_Double:
                return "0";
            case SpecialType.System_Int64 or SpecialType.System_UInt64 or SpecialType.System_IntPtr or SpecialType.System_UIntPtr:
                return $"{Eq.Long}(0)";
            case SpecialType.System_Decimal:
                return $"{Eq.Dec}(0)";
            case SpecialType.System_Char:
                return JsStringLiteral.Quote("\0");
            case SpecialType.System_String or SpecialType.System_Object:
                return "null";
        }

        // The time and identity structs the runtime twins: each one's zero is what its MinValue, Zero
        // or Empty crosses as. `new DateTime[1]` held null on the web, where C# holds 0001-01-01.
        if (TimeZero(type?.ToDisplayString()) is { } time) return time;
        switch (type?.ToDisplayString())
        {
            case "System.Guid":
                return "'00000000-0000-0000-0000-000000000000'";
            // The token that never cancels: `default` and `None` are one value.
            case "System.Threading.CancellationToken":
                return Eq.CancellationNone;
            // The registration of nothing, whose token is None: a field of the type that was never
            // assigned was undefined, and threw on its first Dispose where .NET does nothing.
            case "System.Threading.CancellationTokenRegistration":
                return Eq.CancellationRegistration;
        }

        // A KeyValuePair is the pair a dictionary yields, so its zero is the pair of the two zeros (#433).
        if (type is INamedTypeSymbol { OriginalDefinition.MetadataName: "KeyValuePair`2", TypeArguments: [var key, var value] } pair
            && pair.ContainingNamespace?.ToDisplayString() == "System.Collections.Generic")
            return $"{Eq.Pair}({Of(key, named, typeParameter, twin)}, {Of(value, named, typeParameter, twin)})";

        // A span is what it is over, an array or a text, and its default is over nothing: empty, and never null. The factory of
        // a component whose constructor ends in `params ReadOnlySpan<int>` hands it on where its caller leaves it out (#2744).
        if (type is INamedTypeSymbol { OriginalDefinition.MetadataName: "Span`1" or "ReadOnlySpan`1", TypeArguments: [var element] } span
            && span.ContainingNamespace?.ToDisplayString() == "System")
            return element.SpecialType == SpecialType.System_Char ? "''" : "[]";

        // An enum's default is the value 0 as the browser holds it (Types.EnumShape.HeldLiteral): an
        // ordinary enum's member whose value is 0, by its key, and a [Flags] enum's number, a 64-bit
        // enum's a BigInt (#551); .NET still yields the value 0 when the enum declares no such member.
        if (type is INamedTypeSymbol { TypeKind: TypeKind.Enum } enumType)
            return Types.EnumShape.HeldLiteral(enumType, 0);

        // A value the browser holds as DATA (`[TwinIsData]`) is its members, so its zero is each
        // member's zero written out, `{ r: 0, g: 0, b: 0, a: 0 }` for a `Color`, with no twin to build.
        if (type is INamedTypeSymbol data && data.TwinIsData())
            return TwinData.Literal(data, _ => null, member => Of(member, named, typeParameter, twin));

        // A STRUCT's default is its zero instance, and C# never has a null one: the `$zero()` every
        // struct twin the compiler EMITS carries (one of the app's, or one from a namespace it
        // transpiles whole, a generic one included), built without the constructor, or the bare
        // constructor of a vocabulary struct whose hand-written twin says it zeroes it
        // ([ZeroConstructs]). `new CodeGrid()` held a null Point on the web before this; and a bare
        // `new S()` for every struct whose constructor did nothing but zero it ran an all-optional
        // constructor for a zero, started the type's initialization, and from another assembly ran
        // its constructor's defaults, where nothing said which constructors a struct of metadata had.
        if (type is INamedTypeSymbol { TypeKind: TypeKind.Struct } structType && ZeroOf(structType, named, typeParameter, twin) is { } structZero)
        {
            named?.Invoke(structType);
            // Its zero is of the closed type it is the zero of, which its `$zero` is not told (#687).
            return Expressions.ObjectCreationStrategy.ClosureOf(structType) is { } typeArguments
                ? $"{Eq.Closing}({structZero}, '{typeArguments}')"
                : structZero;
        }

        // A tuple is an ARRAY on this side, and its zero is an array of its elements' zeros.
        if (type is INamedTypeSymbol { IsTupleType: true } tuple)
            return "[" + string.Join(", ", tuple.TupleElements.Select(element => Of(element.Type, named, typeParameter, twin))) + "]";

        // A nullable value type defaults to the null one; every reference type does too. A struct
        // whose twin cannot build its zero (a hand-written vocabulary twin not marked
        // [ZeroConstructs]) gets its twin's own default instead, which is what `undefined` asks
        // for: the twin's constructor defaults (`style: BoxStyle = new BoxStyle()`) and its
        // `!== undefined` checks apply for undefined and never for null, and C# has no null struct.
        // ObjectCreationStrategy.DefaultLiteralFor fills an omitted `= default` struct argument by the
        // same rule.
        return type is { IsValueType: true } && !type.IsNullableValue() ? "undefined" : "null";
    }

    /// <summary>
    /// Whether the default of <paramref name="type"/> constructs a twin (<c>new Cell()</c>, a struct's
    /// <c>$zero()</c>, or a tuple or a pair holding one): code that runs, and names another module,
    /// where every other default is a value. Asked by the type initializer (TypeInitializer.Orders),
    /// which builds such a static on first use and never while its module is evaluated.
    /// </summary>
    internal static bool Constructs(ITypeSymbol? type)
    {
        var constructs = false;
        Of(type, _ => constructs = true);
        return constructs;
    }

    /// <summary>
    /// How the twin of <paramref name="type"/> gives its zero instance (see
    /// <see cref="Of(ITypeSymbol?, ConversionContext)"/>), or null where it has none to give: the
    /// <c>$zero()</c> of a twin the compiler writes, or the bare constructor of a hand-written one
    /// marked <c>[ZeroConstructs]</c>. A generic struct's <c>$zero</c> takes the zero of each of its
    /// type arguments, which only the closed type here knows: <c>Pair.$zero(0)</c> for a
    /// <c>Pair&lt;int&gt;</c>.
    /// </summary>
    private static string? ZeroOf(INamedTypeSymbol type, Action<INamedTypeSymbol>? named,
        Func<ITypeParameterSymbol, string?>? typeParameter, Func<INamedTypeSymbol, string>? twin)
    {
        if (type.SpecialType != SpecialType.None) return null;
        // Nullable<T> is a struct too, and its default is null — handled above, never here.
        if (type.OriginalDefinition.SpecialType == SpecialType.System_Nullable_T) return null;
        if (type.GetAttributes().Any(a => a.AttributeClass?.Name == "ZeroConstructsAttribute")) return $"new {type.Name}()";
        // In source, only when a twin is emitted at all: a struct declared only by an empty partial
        // declaration has no class, and its zero would name one nothing wrote.
        var written = type.Locations.Any(location => location.IsInSource)
            ? RecordTypeEmitter.EmitsTwin(type)
            : type.IsTranspiledRuntime() || type.TwinIsTranspiled();
        if (!written) return null;
        var zeros = TypeParameterZeros.ArgumentsOf(type).Select(argument => Of(argument, named, typeParameter, twin));
        return $"{twin?.Invoke(type) ?? type.TwinReference()}.$zero({string.Join(", ", zeros)})";
    }

    /// <summary>The default of the ELEMENT of a sequence-typed expression.</summary>
    public static string OfElement(ITypeSymbol? sequence, ConversionContext context) =>
        Of(ElementType(sequence), context);

    private static ITypeSymbol? ElementType(ITypeSymbol? sequence) => sequence switch
    {
        IArrayTypeSymbol array => array.ElementType,
        INamedTypeSymbol named => named.AllInterfaces
            .Concat(named.OriginalDefinition.MetadataName == "IEnumerable`1" ? new[] { named } : [])
            .FirstOrDefault(i => i.OriginalDefinition.MetadataName == "IEnumerable`1")
            ?.TypeArguments.FirstOrDefault(),
        _ => null,
    };
}
