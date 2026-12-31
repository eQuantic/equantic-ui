namespace eQuantic.UI.Primitives;

/// <summary>
/// Layout-only space (spec A4): draws nothing, hits nothing, announces nothing. The flexible form
/// collapses to 0 when siblings need the space; <see cref="Fixed"/> is a rigid one-off rhythm break
/// (prefer the parent's Gap).
/// </summary>
public sealed class Spacer : VisualNode
{
    public override string NodeKind => "spacer";

    /// <exception cref="ArgumentOutOfRangeException">A <paramref name="flex"/> below 1.</exception>
    public Spacer(int flex = 1, bool animateChanges = false)
    {
        Flex = flex >= 1 ? flex
            : throw new ArgumentOutOfRangeException(nameof(flex), flex,
                "A spacer's weight is 1 or more: a spacer with no share has no size. A rigid gap is "
                + "Spacer.Fixed(length), Gap(length) through the factories.");
        AnimateChanges = animateChanges;
    }

    // The RIGID form has no weight at all, which is the one zero this node holds: it is written here, past the
    // constructor that refuses a zero an app writes.
    private Spacer(Space fixedLength) => FixedLength = fixedLength;

    /// <summary>
    /// The flexible form's share of the leftover, by weight against its flexible siblings: 1 or
    /// more. A spacer with no share has no size, so a weight below 1 is refused where it is written,
    /// as Flutter asserts <c>flex &gt; 0</c> for its own <c>Spacer</c>, rather than raised to 1
    /// without a word (#691).
    /// A rigid gap is <see cref="Fixed"/>, whose weight is 0.
    /// </summary>
    public int Flex { get; }

    /// <summary>The rigid form's length, a step of the theme's scale or a literal: what <see cref="Fixed"/> was given,
    /// and nothing in a spacer that shares the leftover.</summary>
    public Space FixedLength { get; }

    /// <summary>Spec B14: weight changes animate over Motion.Base — pair with an animated Flexible
    /// so the RATIO glides (constant denominator) instead of jumping when the counterweight snaps.</summary>
    public bool AnimateChanges { get; }

    public static Spacer Fixed(Space length, string? key = null) => new(length) { Key = key };

    public sealed override TResult Accept<TState, TResult>(
        IVisualNodeVisitor<TState, TResult> visitor, TState state) => visitor.Visit(this, state);
}
