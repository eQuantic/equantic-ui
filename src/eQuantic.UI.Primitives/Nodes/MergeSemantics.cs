namespace eQuantic.UI.Primitives;

/// <summary>
/// A SUBTREE A READER HEARS AS ONE STOP: what the stops inside it say, joined in reading order.
/// Layout-transparent and non-interactive, like <see cref="Group"/>: it draws nothing, takes no focus,
/// answers no key and adds no geometry. What it changes is how many times a reader stops.
///
/// <para>
/// When a control is among the stops (a checkbox, a switch, a button, a field, a tab, a link…), the one
/// stop IS that control: its role, its value and its states, and the bridge's activate presses it, so a
/// row that draws a switch beside its label is heard as the switch, named by the whole row. The control's
/// own name takes its place in the joined name. A second control stays a stop of its own, after the merged
/// one: one stop cannot be pressed as two things. With no control among them the stop is a
/// <see cref="SemanticRole.Group"/> named by what the subtree says, and nothing inside it is a stop.
/// </para>
///
/// <para>
/// What a reader passes over stays out of the name: a <see cref="Text"/> marked
/// <see cref="Text.ExcludeFromSemantics"/> and an <see cref="ExcludeSemantics"/> inside are not heard here
/// either.
/// </para>
///
/// <para>
/// With a <see cref="HeadingLevel"/> the one stop is a HEADING of that level instead, named by what the
/// subtree says, an image's label included, and never a control: a control inside stays a stop of its
/// own after the heading and is no part of its name, since a heading is not pressed. It is how a part
/// that is not one <see cref="Text"/> (a row of two, a logo, a glyph beside a word) is the screen's
/// heading, as Flutter's <c>Semantics(header: true)</c> makes a subtree one. No <see cref="Text"/> inside
/// is a heading of its own unless it names a level itself.
/// </para>
///
/// <para>
/// The name is Flutter's, whose <c>MergeSemantics</c> merges a subtree into one node the same way. UIKit
/// says it by making a container one accessibility element and SwiftUI with
/// <c>accessibilityElement(children: .combine)</c>: three platforms that would have needed the word if the
/// web had never existed.
/// </para>
/// </summary>
public sealed class MergeSemantics : SingleChildNode
{
    public override string NodeKind => "mergeSemantics";

    /// <param name="child">The subtree heard as one stop.</param>
    /// <param name="headingLevel">The heading's level, 1 to 6, or <c>null</c> (the default) for the merge with
    /// no heading. A constructor parameter and not an <c>init</c> member, so the declarative factory reaches
    /// it. Any other number is refused: HTML has six levels and every other target's outline is read from
    /// the same number, and <c>null</c> already says "no heading".</param>
    public MergeSemantics(VisualNode child, int? headingLevel = null)
        : base(child)
    {
        HeadingLevel = headingLevel is { } level and not (>= 1 and <= 6)
            ? throw new ArgumentOutOfRangeException(nameof(headingLevel), level,
                "A heading level is 1 to 6 — HTML has six, and every other target's outline is read from the "
                + "same number. null is a merge that is not a heading.")
            : headingLevel;
    }

    /// <summary>The level of the heading this merge is, 1 to 6, or <c>null</c> when it is no heading.</summary>
    public int? HeadingLevel { get; }

    public sealed override TResult Accept<TState, TResult>(
        IVisualNodeVisitor<TState, TResult> visitor, TState state) => visitor.Visit(this, state);
}
