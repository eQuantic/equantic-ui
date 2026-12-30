using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using eQuantic.UI.Compiler.Services;

namespace eQuantic.UI.Compiler.CodeGen;

/// <summary>
/// The <c>PrintMembers</c> a record's text goes through. C# writes one for every record, which prints the public members,
/// and lets the app declare its own in its place, which is how a record keeps a member out of its text (#3176). The twin
/// writes the members itself where nothing declares one, so no record pays for a method its text does not need, and holds
/// the method where one is declared, by the record or by one it derives from: the text calls it, and a derived record
/// that declares none has the one C# writes for it, its base's members and then its own.
/// </summary>
internal static class OwnPrintMembers
{
    internal const string Name = "PrintMembers";

    /// <summary>The name it holds on the twin, which no other method of the app's takes: a record may declare a
    /// <c>PrintMembers(int)</c> beside the one C# writes.</summary>
    internal const string TwinName = "printMembers$";

    /// <summary>The method the text of <paramref name="record"/> calls, the nearest at or above it that its twin holds, or
    /// null where the twin writes the members itself.</summary>
    internal static IMethodSymbol? CalledBy(INamedTypeSymbol? record)
    {
        for (var at = record; at is { IsRecord: true }; at = at.BaseType)
            if (Of(at) is { } method && (IsDeclared(method) || IsCalledIn(at))) return method;
        return null;
    }

    /// <summary>Whether the app declares this record's own, and C# writes none for it.</summary>
    internal static bool DeclaredIn(INamedTypeSymbol record) => Of(record) is { } method && IsDeclared(method);

    /// <summary>Whether <paramref name="method"/> is the member C# prints a record by, declared or written by C#. One of a type
    /// parameter, or that takes the builder by reference, is another method, beside which C# writes its own.</summary>
    internal static bool Is(IMethodSymbol method) =>
        method is { Name: Name, IsStatic: false, Arity: 0, ContainingType.IsRecord: true, ReturnType.SpecialType: SpecialType.System_Boolean }
        && method.Parameters is [{ RefKind: RefKind.None, Type: { Name: "StringBuilder" } builder }]
        && builder.ContainingNamespace?.ToDisplayString() == "System.Text";

    private static IMethodSymbol? Of(INamedTypeSymbol record) =>
        record.GetMembers(Name).OfType<IMethodSymbol>().FirstOrDefault(Is);

    /// <summary>One read from an assembly says it is C#'s own by its attribute.</summary>
    private static bool IsDeclared(IMethodSymbol method) =>
        !method.IsImplicitlyDeclared
        && !method.GetAttributes().Any(attribute => attribute.AttributeClass?.Name == "CompilerGeneratedAttribute");

    /// <summary>Whether the record's own code names the member C# writes for it, which the twin then has to hold.</summary>
    private static bool IsCalledIn(INamedTypeSymbol record) =>
        record.ReadDeclarations().Any(reference => reference.GetSyntax().DescendantNodes()
            .OfType<IdentifierNameSyntax>().Any(name => name.Identifier.ValueText == Name));
}
