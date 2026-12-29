using System.Globalization;
using System.Linq;
using Microsoft.CodeAnalysis;
using eQuantic.UI.Compiler.Services;
using eQuantic.UI.Compiler.CodeGen.Extensions;
using eQuantic.UI.Compiler.CodeGen.Strategies.Linq;

namespace eQuantic.UI.Compiler.CodeGen.Strategies;

/// <summary>
/// How the browser orders a value of a type as .NET's <c>Comparer&lt;T&gt;.Default</c> does: an
/// <c>Ordering</c> of <c>utils/ordering.ts</c>, written as the JavaScript that names it, or null where
/// the values have no faithful order on that side.
/// <para>
/// ONE table, read wherever the browser orders by a type: <c>Max</c> and <c>Min</c>, the key of a LINQ
/// ordering, a sorted collection eqc builds, and one a hydration rebuilds. A value alone cannot say how it orders: a C#
/// string and a C# char are both strings in the browser, and order in the current culture and by code
/// unit. Without it, every sorted collection ordered by <c>&lt;</c>, so a <c>SortedSet&lt;string&gt;</c>
/// put <c>B</c> before <c>a</c>, and one of decimals compared their text, keeping <c>1.0</c> beside
/// <c>1.00</c> and <c>10</c> before <c>9</c>.
/// </para>
/// </summary>
internal static class ValueOrdering
{
    /// <summary>The ordering of a value of <paramref name="type"/>, a <c>Nullable&lt;T&gt;</c> read
    /// as its <c>T</c>, as the JavaScript that names it (<c>'text'</c>, or an enum's members); null
    /// where it has no faithful order in the browser.</summary>
    internal static string? Of(ITypeSymbol type) => Of(type, isAKey: false, isHeld: false);

    /// <summary>
    /// The ordering of the key a LINQ operator orders by: a value's own, and, for a key held as
    /// <c>object</c>, as an interface, as an <c>Enum</c> or as <c>dynamic</c>, what each value shows it is (<c>'boxed'</c>). A
    /// table column's selector is typed so, and its key is one type at every element. A char held so orders
    /// as a text, since the browser holds one as a string. What an interface of the collections holds is a list there and
    /// never a tuple, which is an array in the browser too (<c>'reference'</c>).
    /// </summary>
    internal static string? OfAKey(ITypeSymbol type) => Of(type, isAKey: true, isHeld: false);

    /// <summary>
    /// The ordering a sorted collection keeps its elements or its keys in: a key's own, and for a type .NET's default
    /// comparer cannot order the one that throws once two of them are compared, as .NET's does (<see cref="Throwing"/>), one
    /// inside a tuple included. With none named, the collection compared them by <c>&lt;</c>, which finds any two objects equal,
    /// and kept the first alone. Null for a type parameter, which nothing here says the type of, and for a type of .NET's whose
    /// values the browser holds as numbers or texts of its own (a <c>Half</c>), which <c>&lt;</c> orders.
    /// </summary>
    internal static string? OfACollection(ITypeSymbol type) => Of(type, isAKey: true, isHeld: true);

    /// <summary>
    /// The ordering of a sorted collection made at <paramref name="at"/>, with a <c>CompareTo</c> it would ask that stays on the
    /// server refused there, as a call bound to it is (EQ2010): its twin has none, and the collection would throw .NET's message for a
    /// type that does not compare, which this one does.
    /// </summary>
    internal static string? OfACollection(ITypeSymbol type, SyntaxNode at, ConversionContext context)
    {
        RefusesKept(type, at, context);
        return OfACollection(type);
    }

    /// <summary>
    /// Refuses, at <paramref name="at"/>, an order that asks a <c>CompareTo</c> which stays on the server, and answers whether it does: the
    /// type has an order, which the browser holds no part of. A query's own call is told at its clause (<see cref="UnnamedCalls"/>).
    /// </summary>
    internal static bool RefusesKept(ITypeSymbol type, SyntaxNode at, ConversionContext context)
    {
        var asked = PartsOf(type).Where(part => !CarriesCompareTo(part))
            .Select(part => (Part: part, Kept: ComparesWith(part).FirstOrDefault())).Where(one => one.Kept?.IsHostOnly() == true).ToList();
        if (!QueryExpressionStrategy.IsAClause(at))
            foreach (var (part, kept) in asked) kept!.ReportIfHostOnly(at, context, part);
        return asked.Count > 0;
    }

    /// <summary>The type, or the types of the items of a tuple, each of which orders as its own does.</summary>
    internal static IEnumerable<ITypeSymbol> PartsOf(ITypeSymbol type) =>
        (type.UnwrapNullable() ?? type) is var value && value is INamedTypeSymbol { IsTupleType: true } tuple
            ? tuple.TupleElements.SelectMany(item => PartsOf(item.Type)) : [value];

    /// <summary>
    /// Whether .NET's default comparer may order a value of the type, a <c>Nullable&lt;T&gt;</c> read as its <c>T</c>: one that
    /// is comparable, or one whose value may be (<c>object</c>, an <c>Enum</c>, an interface, a type parameter). A class or a
    /// struct that is neither makes .NET's comparer throw once two of its values are compared, unless a class derived from it is
    /// comparable.
    /// </summary>
    internal static bool MayCompare(ITypeSymbol element)
    {
        var value = element.UnwrapNullable() ?? element;
        return value.SpecialType is SpecialType.System_Object or SpecialType.System_ValueType
            || value.TypeKind is TypeKind.Interface or TypeKind.TypeParameter or TypeKind.Dynamic
            || value.AllInterfaces.Any(contract => IsAskedOf(contract, value));
    }

    /// <summary>
    /// Whether the contract is one .NET's default comparer asks of a value of <paramref name="type"/>: <c>IComparable</c>, or an
    /// <c>IComparable&lt;T&gt;</c> of the type itself, or of a base or an interface of a class, which takes one of the class too.
    /// An <c>IComparable&lt;Kelvin&gt;</c> a <c>Celsius</c> implements orders no two of the latter, and .NET throws for them.
    /// </summary>
    internal static bool IsAskedOf(INamedTypeSymbol contract, ITypeSymbol type) =>
        contract.ContainingNamespace?.ToDisplayString() == "System" && (contract.MetadataName == "IComparable"
            || contract.MetadataName == "IComparable`1" && Takes(contract.TypeArguments[0], type));

    private static bool Takes(ITypeSymbol compared, ITypeSymbol type)
    {
        // A tuple's own contract is over the tuple with no names.
        var self = type is INamedTypeSymbol { TupleUnderlyingType: { } unnamed } ? unnamed : type;
        if (SymbolEqualityComparer.Default.Equals(compared, self)) return true;
        if (!type.IsReferenceType) return false;
        if (compared.SpecialType == SpecialType.System_Object) return true;
        for (var above = type.BaseType; above is not null; above = above.BaseType)
            if (SymbolEqualityComparer.Default.Equals(compared, above)) return true;
        return type.AllInterfaces.Contains(compared, SymbolEqualityComparer.Default);
    }

    /// <summary>
    /// The ordering of a type .NET's default comparer cannot order. A class may be the base of one that is comparable, and .NET
    /// asks each object it meets, once it has answered for one beside itself. A struct it boxes at each comparison, so no two are
    /// one, and it throws for a value beside itself too.
    /// </summary>
    internal static string Throwing(ITypeSymbol type) => type.IsReferenceType ? "'reference'" : "'uncomparable'";

    private static string? Of(ITypeSymbol type, bool isAKey, bool isHeld)
    {
        var value = type.UnwrapNullable() ?? type;
        if (value is INamedTypeSymbol { TypeKind: TypeKind.Enum } enumeration) return OfEnum(enumeration);
        // A tuple orders by its items in turn, each as its own type does.
        if (value is INamedTypeSymbol { IsTupleType: true } tuple)
        {
            var items = tuple.TupleElements.Select(item => Of(item.Type, isAKey, isHeld)).ToList();
            return items.Contains(null) ? null : $"[{string.Join(", ", items)}]";
        }
        // A Guid crosses as its text, whose lowercase digits stand in the order .NET compares its fields.
        if (value.IsNamed("System.Guid")) return "'value'";
        // An interface that says how its own values compare is asked for that, whoever implements it.
        if (isAKey && value.TypeKind == TypeKind.Interface
            && value.AllInterfaces.Any(contract => contract.MetadataName == "IComparable`1" && IsAskedOf(contract, value)))
            return "'comparable'";
        if (isAKey && (value.SpecialType is SpecialType.System_Object or SpecialType.System_ValueType or SpecialType.System_Enum
                || value.TypeKind is TypeKind.Interface or TypeKind.Dynamic))
            return Boxing.IsCollection(value) ? "'reference'" : "'boxed'";
        return value.SpecialType switch
        {
            SpecialType.System_Double or SpecialType.System_Single => "'real'",
            SpecialType.System_Int32 or SpecialType.System_Int64 or SpecialType.System_Int16
                or SpecialType.System_Byte or SpecialType.System_SByte or SpecialType.System_UInt16
                or SpecialType.System_UInt32 or SpecialType.System_UInt64 or SpecialType.System_IntPtr
                or SpecialType.System_UIntPtr or SpecialType.System_Char
                or SpecialType.System_Boolean => "'value'",
            SpecialType.System_String => "'text'",
            _ when CarriesCompareTo(value) => "'comparable'",
            _ when isHeld && value.TypeKind != TypeKind.TypeParameter && !(MayCompare(value) && BoundaryShape.IsPlatform(value)) => Throwing(value),
            _ => null,
        };
    }

    /// <summary>
    /// The type whose values a call of .NET's orders, by its default comparer or by one it is handed, or null for a call that
    /// orders none: a sort, a search, a <c>Max</c> and the operators that order by a key, a sorted collection made or asked by
    /// its key, a tuple's <c>CompareTo</c>, whose parts are ordered in turn, and a method that takes only a type that is
    /// comparable (<c>ArgumentOutOfRangeException.ThrowIfGreaterThan</c>).
    /// </summary>
    internal static ITypeSymbol? OrderedBy(ISymbol called)
    {
        if (called.ContainingType is not { } home || called.Locations.Any(location => location.IsInSource)) return null;
        var method = called as IMethodSymbol;
        var name = $"{home.ContainingNamespace?.ToDisplayString()}.{home.MetadataName}";
        switch (name)
        {
            case "System.Linq.Enumerable":
                return called.Name switch
                {
                    "Order" or "OrderDescending" => method!.TypeArguments[0],
                    "OrderBy" or "OrderByDescending" or "ThenBy" or "ThenByDescending" or "MaxBy" or "MinBy" => method!.TypeArguments[1],
                    "Max" or "Min" => method!.ReturnType,
                    _ => null,
                };
            case "System.Collections.Generic.List`1" when called.Name is "Sort" or "BinarySearch" && !TakesAComparison(method!):
                return home.TypeArguments[0];
            case "System.Array" when called.Name is "Sort" or "BinarySearch" && method!.IsGenericMethod && !TakesAComparison(method):
                return method.TypeArguments[0];
            case "System.Collections.Generic.SortedSet`1" or "System.Collections.Generic.SortedDictionary`2" or "System.Collections.Generic.SortedList`2"
                when method?.MethodKind == MethodKind.Constructor || UnnamedEquality.Takes(called, home.OriginalDefinition.TypeParameters[0]):
                return home.TypeArguments[0];
        }
        if (method is null) return null;
        if (home.IsTupleType && called.Name == nameof(IComparable.CompareTo)) return home;
        var ordered = method.OriginalDefinition.TypeParameters.FirstOrDefault(parameter => parameter.ConstraintTypes.Any(constraint =>
            constraint is INamedTypeSymbol { MetadataName: "IComparable`1", ContainingNamespace.Name: "System" }));
        return ordered is null ? null : method.TypeArguments[ordered.Ordinal];
    }

    private static bool TakesAComparison(IMethodSymbol method) => method.Parameters.Any(parameter => parameter.Type.TypeKind == TypeKind.Delegate);

    /// <summary>
    /// An enum orders by its value, as .NET's comparer orders it. A flags enum is that value already
    /// in the browser, so it orders as a number. Any other crosses as its member's camelCase name,
    /// which ordered alphabetically, so its members are written out with their values.
    /// </summary>
    private static string OfEnum(INamedTypeSymbol enumeration)
    {
        if (enumeration.IsFlagsEnum()) return "'value'";
        return Types.EnumShape.KeyToValue(enumeration);
    }

    /// <summary>
    /// Whether a value of this type orders by a <c>compareTo</c> it carries on this side: a decimal and
    /// the dates, whose runtime types have one, and a type of the app's own that is comparable through
    /// a <c>CompareTo</c> it wrote, which its twin carries by that name, one written as an explicit member of
    /// the interface or given by an interface of the app's included (#3283), and one marked <c>[ServerOnly]</c> not, which the
    /// twin leaves out. So does a type of the SDK's the runtime has a twin of, a <c>CellRef</c> say. Nothing else has one to call: an enum is comparable in the BCL but crosses as a name, a type that is not
    /// comparable makes .NET's default comparer throw, and a type parameter may be answered by a number.
    /// </summary>
    private static bool CarriesCompareTo(ITypeSymbol type)
    {
        if (type.SpecialType is SpecialType.System_Decimal or SpecialType.System_DateTime
            || type.IsNamed("System.TimeSpan") || type.IsNamed("System.DateOnly")
            || type.IsNamed("System.TimeOnly") || type.IsNamed("System.DateTimeOffset"))
            return true;
        return ComparesWith(type).FirstOrDefault() is { } asked && !asked.IsHostOnly()
            && (asked.Locations.Any(location => location.IsInSource) || asked.ContainingType.HasARuntimeTwin());
    }

    /// <summary>
    /// The contracts <paramref name="type"/> takes, in the order .NET looks for the one to run over two values of
    /// <paramref name="ordered"/>: an heir's own before its base's, and of one class's the contract over the type itself before those over a
    /// base or an interface of it, which a contravariant one answers too. <c>D : C, IComparable&lt;D&gt;</c> is sorted by its own
    /// <c>CompareTo</c>, whatever <c>C</c>'s says of two <c>D</c>s (#3278).
    /// </summary>
    internal static IEnumerable<INamedTypeSymbol> AsLookedUp(ITypeSymbol type, ITypeSymbol? ordered)
    {
        for (var at = type; at is not null; at = at.BaseType)
            foreach (var taken in at.Interfaces.SelectMany(face => face.AllInterfaces.Prepend(face)).OrderBy(HowFar)) yield return taken;
        // A type parameter declares none, and takes what it is constrained to.
        foreach (var taken in type.AllInterfaces) yield return taken;

        int HowFar(INamedTypeSymbol taken) => taken.TypeArguments is [var over] && SymbolEqualityComparer.Default.Equals(over, ordered) ? 0 : 1;
    }

    /// <summary>The methods .NET's default comparer asks two values of the type with, the one it runs first: an
    /// <c>IComparable&lt;T&gt;</c>'s, and an <c>IComparable</c>'s where the type takes none.</summary>
    private static IEnumerable<IMethodSymbol> ComparesWith(ITypeSymbol type) => AsLookedUp(type, type)
        .Where(contract => IsAskedOf(contract, type)).OrderBy(contract => contract.IsGenericType ? 0 : 1)
        .SelectMany(contract => contract.GetMembers("CompareTo"))
        .Select(type.FindImplementationForInterfaceMember)
        .OfType<IMethodSymbol>()
        .Where(method => method.MethodKind is MethodKind.Ordinary or MethodKind.ExplicitInterfaceImplementation);
}
