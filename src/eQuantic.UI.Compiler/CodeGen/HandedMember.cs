namespace eQuantic.UI.Compiler.CodeGen;

/// <summary>A member of a component its parent hands it (<see cref="HandedMembers"/>).</summary>
/// <param name="Name">The twin's name for it.</param>
/// <param name="IsLoaded">Whether the component's code on the server writes it too, or may (<see cref="ServerWrites"/>).</param>
internal readonly record struct HandedMember(string Name, bool IsLoaded);
