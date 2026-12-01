namespace eQuantic.UI.Primitives;

/// <summary>
/// Which kind of <see cref="Pattern"/> a pattern is (#1937, #1938): what <see cref="Pattern.PatternKind"/> answers,
/// and so what a pattern carries when it crosses the wire, which carries no type. A realizer still draws a pattern
/// through <see cref="IPatternVisitor{TState, TResult}"/>; this names the kind where only data travels, a component's
/// state or a Server Action's result, so the browser rebuilds the kind that was sent.
/// <para>
/// APPEND-ONLY, as every enum of the vocabulary is: a constant is baked into the assembly that reads
/// it, so renumbering is silent (<c>EnumValueAbiTests</c>).
/// </para>
/// </summary>
public enum PatternKind : byte
{
    /// <summary>A <see cref="GridPattern"/>.</summary>
    Grid = 0,

    /// <summary>A <see cref="DrawingPattern"/>.</summary>
    Drawing = 1,

    /// <summary>An <see cref="ImagePattern"/>.</summary>
    Image = 2,
}
