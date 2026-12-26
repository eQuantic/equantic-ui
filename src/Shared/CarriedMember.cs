using Microsoft.CodeAnalysis;

namespace eQuantic.UI;

/// <summary>
/// One value a component carries from its server render to the browser: the member that holds it, what kind of member it is
/// (a name of <c>HydratedMemberKind</c>) and, for a server value, the projection it crosses as.
/// </summary>
internal sealed class CarriedMember
{
    /// <param name="member">The member, as the component's chain constructs the type that declares it.</param>
    /// <param name="kind">The name of its <c>HydratedMemberKind</c>.</param>
    /// <param name="projection">What the browser reads of a server value, or null for a value that crosses whole.</param>
    public CarriedMember(ISymbol member, string kind, string? projection = null) =>
        (Member, Kind, Projection) = (member, kind, projection);

    public ISymbol Member { get; }
    public string Kind { get; }
    public string? Projection { get; }

    public string Name => Member.Name;

    /// <summary>The type that declares it, by the name the runtime gives it.</summary>
    public string DeclaringType => Member.ContainingType.MetadataFullName();
}
