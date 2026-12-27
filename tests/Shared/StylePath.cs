namespace eQuantic.UI.Tests;

/// <summary>
/// A member of the style vocabulary as the suite asks a realizer about it: its <paramref name="Name"/>
/// (<c>BoxStyle.Background:LinearGradient.Stops[].Offset</c>, <c>BoxStyle.Shadows[].Spread</c>, <c>BoxStyle.BorderSides=Top</c>,
/// <c>Text.styleOverride.Italic</c>), where it starts (<paramref name="Root"/>: <see cref="Primitives.BoxStyle"/>, or a
/// node of rule 3), the <paramref name="Steps"/> that reach it, and, for a member whose type is an enum, the
/// <paramref name="Value"/> it is asked at, or for a value asked once per form, the form.
/// </summary>
internal sealed record StylePath(string Name, Type Root, IReadOnlyList<StyleStep> Steps, object? Value)
{
    /// <summary>The last step: the member this path asks about.</summary>
    public StyleStep Last => Steps[^1];

    /// <summary>The type a sample of this path is: the type the last step reaches, its nullability taken off.</summary>
    public Type Leaf => Nullable.GetUnderlyingType(Last.Reached) ?? Last.Reached;

    /// <summary>True when the path is drawn over time: one of its steps is a transition, which only a change shows.</summary>
    public bool IsMotion => Steps.Any(step =>
        (Nullable.GetUnderlyingType(step.Reached) ?? step.Reached) == typeof(Primitives.TransitionSpec));

    public override string ToString() => Name;
}
