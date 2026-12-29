using System.Linq;
using Microsoft.CodeAnalysis;

namespace eQuantic.UI;

/// <summary>
/// The <c>[ServerAction]</c> of a method, read as the server's registry reads it: on the method, or on the one it
/// overrides, since the attribute is inherited. An override whose base is marked is an action of its own type there, so
/// its body runs on the server and its twin holds a stub. Read on the override alone, it was a method like the rest, and
/// its body crossed (#2817).
/// <para>
/// Two assemblies that cannot reference each other have to answer this identically: eqc, which writes the stub, and the
/// source generator, which decides what of a server's value the browser reads.
/// </para>
/// </summary>
internal static class ServerActionMark
{
    /// <summary>Whether <paramref name="symbol"/> is marked, itself or by the method it overrides.</summary>
    public static bool IsOn(ISymbol symbol) => Of(symbol) is not null;

    /// <summary>The mark of <paramref name="symbol"/>, its own before the one of a method it overrides, or null.</summary>
    public static AttributeData? Of(ISymbol symbol)
    {
        if (WrittenOn(symbol) is { } own) return own;
        for (var at = (symbol as IMethodSymbol)?.OriginalDefinition.OverriddenMethod; at is not null; at = at.OriginalDefinition.OverriddenMethod)
            if (WrittenOn(at) is { } inherited)
                return inherited;
        return null;
    }

    /// <summary>The mark written on <paramref name="symbol"/> itself, on either half of a partial method and by an alias
    /// too: the framework's attribute, which is sealed, so none derives from it and the server finds no other, or one of its
    /// name where it binds to an error type, a compilation that does not reference it.</summary>
    public static AttributeData? WrittenOn(ISymbol symbol) =>
        symbol.GetAttributes().FirstOrDefault(attribute => attribute.AttributeClass is { Name: "ServerAction" or "ServerActionAttribute" } mark
            && (mark.TypeKind == TypeKind.Error || mark.ContainingNamespace.ToDisplayString() == "eQuantic.UI.Primitives"));
}
