namespace eQuantic.UI.Tests;

/// <summary>
/// One step of a <see cref="StylePath"/>: the member <paramref name="Member"/> of a value of <paramref name="Owner"/>,
/// whose declared type is <paramref name="Type"/>. When <paramref name="Each"/> is set the member holds a list and the
/// step goes on into one of its elements: the first of the concrete <paramref name="Kind"/> when one is named, the first
/// element otherwise. A <paramref name="Kind"/> without <paramref name="Each"/> is the kind of a member that holds a
/// closed set (<c>Background:ImagePattern</c>).
/// <para>
/// The member of a style value is a property; the member of a node of rule 3 is the parameter of its widest constructor
/// that bears the name, or its init-only property when no parameter does.
/// </para>
/// </summary>
internal sealed record StyleStep(string Member, Type Owner, Type Type, bool Each = false, Type? Kind = null)
{
    /// <summary>The type of the value this step reaches: the list's element (or its kind), or the member's own type.</summary>
    public Type Reached => Kind ?? (Each ? StyleSurface.ElementOf(Type)! : Type);
}
