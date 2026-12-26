using Microsoft.CodeAnalysis;

namespace eQuantic.UI;

/// <summary>A member of a component its parent hands it (<see cref="HandedMembers"/>).</summary>
/// <param name="member">The field, the property or the primary constructor's parameter.</param>
/// <param name="isLoaded">Whether the component's code on the server writes it too, or may (<see cref="ServerWrites"/>).</param>
internal readonly struct HandedMember(ISymbol member, bool isLoaded)
{
    /// <summary>The field, the property or the primary constructor's parameter.</summary>
    public ISymbol Member { get; } = member;

    /// <summary>Whether the component's code on the server writes it too, or may (<see cref="ServerWrites"/>).</summary>
    public bool IsLoaded { get; } = isLoaded;
}
