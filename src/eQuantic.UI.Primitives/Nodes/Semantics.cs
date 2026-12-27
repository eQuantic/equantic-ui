namespace eQuantic.UI.Primitives;

/// <summary>
/// A PART NAMED BY ITS AUTHOR: a reader hears the subtree as ONE stop, a picture named <see cref="Label"/>, and
/// nothing it draws is heard besides. Layout-transparent and non-interactive, like <see cref="Group"/>: it draws
/// nothing of its own, takes no focus, answers no key and adds no geometry.
///
/// <para>
/// It is for a composite that is neither a control nor a group and has no words of its own to be heard by: a glyph
/// and a decoration a breadcrumb's builder draws for the current crumb, a status drawn as a coloured shape, a rating
/// drawn as stars. A leaf already names itself (<see cref="Icon"/>, <see cref="Image"/>, <see cref="Vector"/>
/// each take a label), a control is named by its own <c>Label</c>, a group by <see cref="Group.Label"/>, and a part
/// with words of its own is heard as one stop by <see cref="MergeSemantics"/>. This is the part that has none of
/// those. Where a reader meets it on its own it is a stop; among the words that name something else, inside a control
/// named by what it holds or a <see cref="LabelPart"/> or a <see cref="DescriptionPart"/>, its label is the word it
/// gives and nothing it holds is read, on every target, as a browser takes a child's <c>aria-label</c> (#2096).
/// </para>
///
/// <para>
/// The stop is a picture (<see cref="SemanticRole.Image"/> on Photon, <c>role="img"</c> on the web) because a part
/// named by its author and holding no words is one, and because on the web a name written on an element whose role
/// does not take one is never read: a generic element with an <c>aria-label</c> is the trap this node exists to
/// avoid. What it holds is passed over, as ARIA's <c>img</c> makes its children presentational and as Flutter's
/// <c>excludeSemantics</c> drops them, so the name is the author's and nothing is heard twice. Wrap no control in
/// it: a control inside would still take a press and a Tab while no reader could tell anyone it is there, as inside
/// <see cref="ExcludeSemantics"/>.
/// </para>
///
/// <para>
/// An empty <see cref="Label"/> names nothing: the node reads as if it were not there and what it holds speaks for
/// itself, so a part named in one state and not in another keeps its shape when that changes.
/// </para>
///
/// <para>
/// The name is Flutter's, <c>Semantics(label: …, image: true, excludeSemantics: true)</c> for this reading. UIKit
/// says it by making a view one accessibility element with its own label, and Android with a content description on
/// a view whose children are not important for accessibility: platforms that would need the node if the web had
/// never existed.
/// </para>
/// </summary>
public sealed class Semantics : SingleChildNode
{
    public override string NodeKind => "semantics";

    public Semantics(VisualNode child, string label = "")
        : base(child)
    {
        Label = label;
    }

    /// <summary>The part's name, what a reader hears for it. Empty names nothing, and the part reads as its
    /// child.</summary>
    public string Label { get; }

    public sealed override TResult Accept<TState, TResult>(
        IVisualNodeVisitor<TState, TResult> visitor, TState state) => visitor.Visit(this, state);
}
