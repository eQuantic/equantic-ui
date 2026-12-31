using Microsoft.CodeAnalysis;
using eQuantic.UI.Compiler.CodeGen.Extensions;
using eQuantic.UI.Compiler.Services;

namespace eQuantic.UI.Compiler.CodeGen.Strategies;

/// <summary>
/// The records of the app's whose text prints what only the type they were closed over says (#3365): <c>Boxed&lt;Tone&gt;</c> of
/// <c>record Boxed&lt;T&gt;(T Value)</c>. One twin stands for every closing of it, and its <c>toString</c> prints a member of type
/// <c>T</c> by what the value shows it is, where an enum's member is its name in camel case and a float a double. So where the static
/// type names the record, the text is written there by that type's members.
/// </summary>
internal static class ClosedRecords
{
    /// <summary>
    /// Whether the text of a value of <paramref name="type"/> is one its twin cannot write: a generic record's of the app's, whose text C#
    /// writes, that prints an enum's member, a float or a JSON value where the code that prints it says a type parameter.
    /// </summary>
    internal static bool PrintWhatTheirTypeSays(ITypeSymbol? type) =>
        type.UnwrapNullable() is INamedTypeSymbol { IsRecord: true } record && IsWrittenByCSharp(record) && IsSaidByItsTypeAlone(record, new(SymbolEqualityComparer.Default));

    /// <summary>
    /// The members the text of a value typed <paramref name="type"/> is written by, or null where its twin writes it, or where nothing can
    /// (<see cref="WhyUnwritten"/>).
    /// </summary>
    internal static IReadOnlyList<(string Name, ITypeSymbol Type)>? MembersOf(ITypeSymbol type, Compilation? compilation) =>
        PrintWhatTheirTypeSays(type) && type.UnwrapNullable() is INamedTypeSymbol record && WhyUnwritten(record, compilation) is null ? Members(record) : null;

    /// <summary>Why the text of a value typed as <paramref name="record"/>, whose twin cannot write it, is not written by the type either: the
    /// value may be of a class derived from the record, whose text is another, the members are printed by a method of the app's, or one of them
    /// is a record of this same kind, which would be written without end. Null where it is.</summary>
    internal static string? WhyUnwritten(INamedTypeSymbol record, Compilation? compilation) =>
        !IsExact(record, compilation) ? "Seal the record, whose text is then written by the type named here, or write the text out."
        : OwnPrintMembers.CalledBy(record) is { IsImplicitlyDeclared: false } printed ? $"Its members are printed by '{GenericCode.Named(printed.ContainingType)}.{OwnPrintMembers.Name}': write the text out."
        : HoldsItself(record, new(SymbolEqualityComparer.Default)) ? "It holds a record of its own kind, whose text would be written inside it without end: write the text out."
        : null;

    /// <summary>Whether a value of the type is one of that very type.</summary>
    private static bool IsExact(INamedTypeSymbol record, Compilation? compilation) =>
        record.IsValueType || record.IsSealed || compilation is not null && !DerivedClasses.ClosedAs(record, compilation).Any();

    /// <summary>The members its text prints, a base's first.</summary>
    internal static IReadOnlyList<(string Name, ITypeSymbol Type)> Members(INamedTypeSymbol record) =>
        [.. record.BaseType is { IsRecord: true } above ? Members(above) : [], .. Own(record)];

    private static IEnumerable<(string Name, ITypeSymbol Type)> Own(INamedTypeSymbol record) =>
        RecordTypeEmitter.PrintedOwn(record).Select(member => (member.Name, member.Type!));

    /// <summary>Whether C# writes the text of a record: the app writes no <c>ToString</c> for it, nor a sealed one for a record it derives from.
    /// One a base declares and leaves open is the base's alone, since C# writes the derived record's over it.</summary>
    internal static bool IsWrittenByCSharp(INamedTypeSymbol record) =>
        record.Locations.Any(location => location.IsInSource) && WrittenIn(record) is null && !DefaultText.IsSealedInABase(record);

    /// <summary>The <c>ToString()</c> the app declares in a type, or null where it declares none there.</summary>
    internal static IMethodSymbol? WrittenIn(INamedTypeSymbol type) => type.GetMembers(nameof(ToString)).OfType<IMethodSymbol>()
        .FirstOrDefault(method => method is { IsStatic: false, IsImplicitlyDeclared: false, Arity: 0, Parameters.IsEmpty: true });

    /// <summary>Each member the text of <paramref name="record"/> prints that C# prints, as the twin that prints it declares its type and as the
    /// record closes it. A twin prints its base's members with its own, but where a <c>PrintMembers</c> is held: there each record of the line
    /// prints its own, and one the app writes prints the rest.</summary>
    private static IEnumerable<(ITypeSymbol Declared, ITypeSymbol Closed)> Printed(INamedTypeSymbol record)
    {
        for (var at = record; at is { IsRecord: true } && !OwnPrintMembers.DeclaredIn(at); at = at.BaseType)
        {
            var isTheLast = OwnPrintMembers.CalledBy(at.BaseType) is null;
            var printed = isTheLast ? Members(at.OriginalDefinition).Zip(Members(at)) : Own(at.OriginalDefinition).Zip(Own(at));
            foreach (var (declared, closed) in printed) yield return (declared.Type, closed.Type);
            if (isTheLast) yield break;
        }
    }

    /// <summary>Whether nothing but the type of a value says its text. A record says so of what it prints of its type parameters, which is read
    /// once for its declaration (<see cref="ParametersPrintedBy"/>), so one that holds a record of its own kind is read to an end.</summary>
    private static bool IsSaidByItsTypeAlone(ITypeSymbol type, HashSet<ISymbol> read) => type.UnwrapNullable() switch
    {
        null or ITypeParameterSymbol => false,
        INamedTypeSymbol { IsTupleType: true } tuple => tuple.TupleElements.Any(item => IsSaidByItsTypeAlone(item.Type, read)),
        INamedTypeSymbol pair when BoundaryShape.IsPair(pair) => pair.TypeArguments.Any(half => IsSaidByItsTypeAlone(half, read)),
        INamedTypeSymbol { IsRecord: true } record when IsWrittenByCSharp(record) =>
            ParametersPrintedBy(record.OriginalDefinition) is { Count: > 0 } printed
                && GenericCode.ClosedBy(record).Any(closed => printed.Contains(closed.Parameter) && IsSaidByItsTypeAlone(closed.Argument, read))
            || read.Add(record.OriginalDefinition) && Printed(record.OriginalDefinition)
                .Any(each => each.Declared.MentionsTypeParameter() && !each.Closed.MentionsTypeParameter() && IsSaidByItsTypeAlone(each.Closed, read)),
        { } value => WrittenParameters.SaysNothingOfIt(value),
    };

    /// <summary>The type parameters whose values the text of a record prints, itself or in a record it holds.</summary>
    private static HashSet<ISymbol> ParametersPrintedBy(INamedTypeSymbol definition)
    {
        var known = new Dictionary<ISymbol, HashSet<ISymbol>>(SymbolEqualityComparer.Default) { [definition] = new(SymbolEqualityComparer.Default) };
        for (var grew = true; grew;)
        {
            grew = false;
            foreach (var record in known.Keys.OfType<INamedTypeSymbol>().ToList())
                foreach (var parameter in Printed(record).Where(each => each.Declared.MentionsTypeParameter()).SelectMany(each => In(each.Closed)).ToList())
                    grew |= known[record].Add(parameter);

            IEnumerable<ISymbol> In(ITypeSymbol type)
            {
                switch (type.UnwrapNullable())
                {
                    case ITypeParameterSymbol parameter: return [parameter];
                    case INamedTypeSymbol { IsTupleType: true } tuple: return tuple.TupleElements.SelectMany(item => In(item.Type));
                    case INamedTypeSymbol pair when BoundaryShape.IsPair(pair): return pair.TypeArguments.SelectMany(In);
                    case INamedTypeSymbol { IsRecord: true } record when IsWrittenByCSharp(record):
                        if (!known.TryGetValue(record.OriginalDefinition, out var printed))
                        {
                            known[record.OriginalDefinition] = printed = new(SymbolEqualityComparer.Default);
                            grew = true;
                        }
                        return GenericCode.ClosedBy(record).Where(closed => printed.Contains(closed.Parameter)).SelectMany(closed => In(closed.Argument));
                    default: return [];
                }
            }
        }

        return known[definition];
    }

    /// <summary>Whether the text of <paramref name="record"/>, written by its type, comes to a record of a kind it is inside of, and whose
    /// declaration is what brings it there: <c>Node&lt;Tone&gt;</c> of <c>record Node&lt;T&gt;(T Value, Node&lt;T&gt;? Next)</c>. A
    /// <c>Boxed&lt;Boxed&lt;Tone&gt;&gt;</c> is no such one, since its argument is what holds the other.</summary>
    private static bool HoldsItself(INamedTypeSymbol record, HashSet<ISymbol> inside)
    {
        var isFirst = inside.Add(record.OriginalDefinition);
        if (!isFirst && IsHeldByItsOwn(record.OriginalDefinition)) return true;
        var holds = Members(record).SelectMany(member => RecordsIn(member.Type)).Where(PrintWhatTheirTypeSays).Any(held => HoldsItself(held, inside));
        if (isFirst) inside.Remove(record.OriginalDefinition);
        return holds;
    }

    private static bool IsHeldByItsOwn(INamedTypeSymbol definition)
    {
        var (seen, waiting) = (new HashSet<ISymbol>(SymbolEqualityComparer.Default), new Stack<INamedTypeSymbol>([definition]));
        while (waiting.TryPop(out var record))
            foreach (var held in Members(record).SelectMany(member => NamedIn(member.Type)).Where(type => type.IsRecord))
            {
                if (SymbolEqualityComparer.Default.Equals(held.OriginalDefinition, definition)) return true;
                if (seen.Add(held.OriginalDefinition)) waiting.Push(held.OriginalDefinition);
            }
        return false;
    }

    private static IEnumerable<INamedTypeSymbol> NamedIn(ITypeSymbol type) =>
        type is INamedTypeSymbol named ? named.TypeArguments.SelectMany(NamedIn).Prepend(named) : [];

    private static IEnumerable<INamedTypeSymbol> RecordsIn(ITypeSymbol type) => type.UnwrapNullable() switch
    {
        INamedTypeSymbol { IsTupleType: true } tuple => tuple.TupleElements.SelectMany(item => RecordsIn(item.Type)),
        INamedTypeSymbol pair when BoundaryShape.IsPair(pair) => pair.TypeArguments.SelectMany(RecordsIn),
        INamedTypeSymbol { IsRecord: true } record => [record],
        _ => [],
    };
}
