using eQuantic.UI.Primitives;

namespace eQuantic.UI.Web;

/// <summary>
/// Whether what holds a node gives it a width, and how that reaches it through what wraps it (#3252, TS twin:
/// <c>lowering/given-width.ts</c>).
/// <para>
/// A <see cref="Link"/> is laid out as wide as what it holds, and the anchor it lowers to is a block, as wide as whatever
/// holds it, so it says <c>fit-content</c>. A line, a grid, a slot and a table's cell give what stands in them a width all
/// the same, and one that says its own is not stretched there, so in those it says none. No declaration does both, and
/// what holds the link is as often as not a wrapper, which draws an element between the two, so it is carried down here as
/// Photon carries its flex stretch.
/// </para>
/// </summary>
internal sealed partial class WebLoweringVisitor
{
    /// <summary>Whether what holds the node being lowered gives it a width, there or through what wraps it.</summary>
    private bool _givenItsWidth;

    /// <summary>Lowers what a container holds, saying whether it <paramref name="gives"/> it a width.</summary>
    private T GivenItsWidth<T>(bool gives, Func<T> lower)
    {
        var outer = _givenItsWidth;
        _givenItsWidth = gives;
        try
        {
            return lower();
        }
        finally
        {
            _givenItsWidth = outer;
        }
    }

    /// <summary>
    /// Whether a width <paramref name="node"/> is given goes on to what it holds: a component and an adaptive node, which
    /// are what they build, an anchor, a <see cref="Navigable"/>, whose rows are laid out as its parent lays it out, and
    /// every wrapper the vocabulary calls layout-transparent. Anything else lays out what it holds itself.
    /// </summary>
    private static bool HandsItsWidthOn(VisualNode node) => node switch
    {
        UiComponent or AnimatedBuilder or AdaptiveNode or InheritedComponent or Anchored or Navigable => true,
        SingleChildNode wrapper => wrapper.IsLayoutTransparent(),
        _ => false,
    };
}
