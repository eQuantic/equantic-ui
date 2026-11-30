namespace eQuantic.UI.Primitives;

/// <summary>
/// Which kind of <see cref="OpacityGradient"/> a mask is (#1938): what <see cref="OpacityGradient.GradientKind"/>
/// answers, and so what a mask carries when it crosses the wire, which carries no type. A realizer still draws a mask
/// through <see cref="IOpacityGradientVisitor{TState, TResult}"/>; this names the kind where only data travels, a
/// component's state or a Server Action's result, so the browser rebuilds the kind that was sent.
/// <para>
/// APPEND-ONLY, as every enum of the vocabulary is: a constant is baked into the assembly that reads
/// it, so renumbering is silent (<c>EnumValueAbiTests</c>).
/// </para>
/// </summary>
public enum OpacityGradientKind : byte
{
    /// <summary>A <see cref="LinearOpacityGradient"/>.</summary>
    Linear = 0,

    /// <summary>A <see cref="RadialOpacityGradient"/>.</summary>
    Radial = 1,
}
