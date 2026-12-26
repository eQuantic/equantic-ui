using System.Linq;
using Microsoft.CodeAnalysis;

namespace eQuantic.UI;

/// <summary>
/// Which members of a type the wire carries: what <c>System.Text.Json</c> writes under <c>EqJson.Options</c>, its
/// public instance properties with a public getter, and what <c>[JsonInclude]</c> adds, less what <c>[JsonIgnore]</c>
/// takes out.
///
/// <para>
/// eqc asks it for what a twin writes to a server action, and the hydration manifest for what a value of the app's
/// brings with it to the browser. Two answers would be two wires.
/// </para>
/// </summary>
internal static class WireMember
{
    public static bool IsWritten(ISymbol member)
    {
        if (member.IsStatic || IsIgnored(member)) return false;
        return member switch
        {
            IPropertySymbol { IsIndexer: false, GetMethod: not null, ExplicitInterfaceImplementations.Length: 0 } property =>
                property.DeclaredAccessibility == Accessibility.Public && property.GetMethod.DeclaredAccessibility == Accessibility.Public
                    ? property.Name != "EqualityContract"
                    : HasAttribute(property, "JsonIncludeAttribute"),
            IFieldSymbol { IsImplicitlyDeclared: false } field => HasAttribute(field, "JsonIncludeAttribute"),
            _ => false,
        };
    }

    /// <summary>Whether <paramref name="member"/> has its name on the wire, written or not: a base's member of the same name is
    /// not written under it (<c>MemberNames</c> in the server).</summary>
    public static bool HasItsName(ISymbol member) => !member.IsStatic
        && member is IPropertySymbol { IsIndexer: false, ExplicitInterfaceImplementations.Length: 0 } or IFieldSymbol { IsImplicitlyDeclared: false }
        && (member.DeclaredAccessibility == Accessibility.Public || HasAttribute(member, "JsonIncludeAttribute"));

    /// <summary>Whether <c>[JsonIgnore]</c> takes a member out always, its default condition, or whenever it is written
    /// (<c>WhenWriting</c>). <c>WhenWritingNull</c> and <c>WhenWritingDefault</c> decide by the value, which the wire carries
    /// all the same (<c>ConditionalMembers</c>).</summary>
    private static bool IsIgnored(ISymbol member) =>
        member.GetAttributes().FirstOrDefault(attribute => attribute.AttributeClass?.Name == "JsonIgnoreAttribute") is { } ignore
        && ignore.NamedArguments.FirstOrDefault(argument => argument.Key == "Condition").Value.Value is null or 1 or 4;

    private static bool HasAttribute(ISymbol member, string name) =>
        member.GetAttributes().Any(attribute => attribute.AttributeClass?.Name == name);
}
