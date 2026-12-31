using System.Collections.Frozen;

namespace eQuantic.UI.Server.Json;

/// <summary>The names a component's code builds a held value by (<see cref="HeldTypes"/>).</summary>
/// <param name="names">Each type as .NET writes it, <c>Type.ToString()</c>.</param>
internal sealed class HeldNames(IEnumerable<string> names)
{
    /// <summary>What a topic's subscriber, or a component that names no type, can build: .NET's own scalars alone.</summary>
    public static readonly HeldNames None = new([]);

    private readonly FrozenSet<string> _names = names.ToFrozenSet(StringComparer.Ordinal);

    /// <summary>These and <paramref name="other"/>'s, which is this one where the other adds none.</summary>
    public HeldNames And(HeldNames other) => other._names.Count == 0 ? this : _names.Count == 0 ? other : new([.. _names, .. other._names]);

    public bool Holds(Type type) => _names.Contains(type.ToString());
}
