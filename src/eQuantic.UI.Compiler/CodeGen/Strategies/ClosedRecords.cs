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
    /// writes, that prints an enum's member, a float or a JSON value where its declaration says a type parameter.
    /// </summary>
    internal static bool PrintWhatTheirTypeSays(ITypeSymbol? type) =>
        type.UnwrapNullable() is INamedTypeSymbol { IsRecord: true } record && !DefaultText.IsNameable(record)
        && record.Locations.Any(location => location.IsInSource) && !WritesItsOwn(record)
        && Members(record.OriginalDefinition).Zip(Members(record)).Any(each => each.First.Type.MentionsTypeParameter() && IsSaidByItsTypeAlone(each.Second.Type));

    /// <summary>
    /// The members the text of a value typed <paramref name="type"/> is written by, or null where its twin writes it, or where the value may be
    /// a class derived from the record, whose text is another. That one is refused where it is written
    /// (<see cref="WrittenParameters.Unwritten(Microsoft.CodeAnalysis.IOperation?, Compilation)"/>).
    /// </summary>
    internal static IReadOnlyList<(string Name, ITypeSymbol Type)>? MembersOf(ITypeSymbol type, Compilation? compilation) =>
        PrintWhatTheirTypeSays(type) && type.UnwrapNullable() is INamedTypeSymbol record && IsExact(record, compilation) ? Members(record) : null;

    /// <summary>Whether a value of the type is one of that very type.</summary>
    internal static bool IsExact(INamedTypeSymbol record, Compilation? compilation) =>
        record.IsValueType || record.IsSealed || compilation is not null && !DerivedClasses.Of(record, compilation).Any();

    /// <summary>The members its text prints, a base's first.</summary>
    internal static IReadOnlyList<(string Name, ITypeSymbol Type)> Members(INamedTypeSymbol record) =>
        [.. record.BaseType is { IsRecord: true } above ? Members(above) : [], .. RecordTypeEmitter.PrintedOwn(record).Select(member => (member.Name, member.Type!))];

    /// <summary>Whether the app writes the text: a <c>ToString</c> or a <c>PrintMembers</c> of its own, the record's or a base's.</summary>
    private static bool WritesItsOwn(INamedTypeSymbol record)
    {
        if (OwnPrintMembers.CalledBy(record) is not null) return true;
        for (var at = record; at is { IsRecord: true }; at = at.BaseType)
            if (at.GetMembers(nameof(ToString)).OfType<IMethodSymbol>().Any(method => method is { IsStatic: false, IsImplicitlyDeclared: false, Parameters.IsEmpty: true })) return true;
        return false;
    }

    private static bool IsSaidByItsTypeAlone(ITypeSymbol type) => type.UnwrapNullable() switch
    {
        INamedTypeSymbol { IsTupleType: true } tuple => tuple.TupleElements.Any(item => IsSaidByItsTypeAlone(item.Type)),
        INamedTypeSymbol pair when BoundaryShape.IsPair(pair) => pair.TypeArguments.Any(IsSaidByItsTypeAlone),
        { } value => WrittenParameters.SaysNothingOfIt(value) || PrintWhatTheirTypeSays(value),
        null => false,
    };
}
