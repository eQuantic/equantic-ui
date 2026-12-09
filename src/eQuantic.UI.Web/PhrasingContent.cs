namespace eQuantic.UI.Web;

/// <summary>
/// Whether the markup the realizer wrote for a subtree is PHRASING CONTENT ONLY (TS twin: <c>isPhrasing</c>):
/// text and the elements that sit inside a line of text, which is all an <c>h1</c>–<c>h6</c> may hold. It is
/// the one question that decides how a <see cref="Primitives.MergeSemantics"/> that is a heading is
/// written: an <c>h{level}</c> when the answer is yes, so a title that is text stays the heading a crawler
/// reads, and a <c>div</c> with <c>role="heading"</c> and <c>aria-level</c> when it is no, since a row or a
/// button cannot sit inside a heading element.
///
/// <para>
/// It reads what the realizer ITSELF emitted and never the vocabulary node the developer handed over, so no
/// component and no node kind is named here: a <c>span</c> (a text and its runs), an <c>a</c> (a run with a
/// destination) holding phrasing, a <c>br</c>, an <c>img</c>, and an <c>svg</c> with everything inside it. Any
/// other element, a <c>div</c> from a box, a row, a column or a stack, a <c>button</c>, an <c>input</c>,
/// makes it no. What is not a <see cref="RealizedElement"/> is no either, since nothing is known of what it
/// writes.
/// </para>
/// </summary>
internal static class PhrasingContent
{
    /// <summary>Whether <paramref name="lowered"/> and everything inside it is phrasing content.</summary>
    public static bool Holds(IComponent lowered)
    {
        if (lowered is not RealizedElement element) return false;
        switch (element.Tag)
        {
            case "svg":
            case "br":
            case "img":
                return true;
            case "span":
            case "a":
                foreach (var child in element.Children)
                    if (!Holds(child)) return false;
                return true;
            default:
                return false;
        }
    }
}
