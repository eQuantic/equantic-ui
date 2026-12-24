using Microsoft.CodeAnalysis;

namespace eQuantic.UI;

/// <summary>What the parent of a component hands it under one name of its twin (<see cref="HandedMembers"/>).</summary>
/// <param name="name">The twin's name.</param>
/// <param name="isLoaded">Whether the component's code on the server writes it too, or may (<see cref="ServerWrites"/>).</param>
/// <param name="members">The members that hold it: one, unless a type and its base each declare one of the name.</param>
internal readonly struct HandedMember(string name, bool isLoaded, IReadOnlyList<ISymbol> members)
{
    /// <summary>The twin's name.</summary>
    public string Name { get; } = name;

    /// <summary>Whether the component's code on the server writes it too, or may (<see cref="ServerWrites"/>).</summary>
    public bool IsLoaded { get; } = isLoaded;

    /// <summary>The members that hold it: one, unless a type and its base each declare one of the name.</summary>
    public IReadOnlyList<ISymbol> Members { get; } = members;
}
