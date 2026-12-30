using eQuantic.UI.Primitives;

namespace eQuantic.UI.Web;

/// <summary>
/// A <see cref="Flexible"/>'s slot, and how it reaches the child through what wraps it (#2590, TS twin:
/// <c>lowering/slot.ts</c>).
/// <para>
/// The item is a grid of one cell, so the browser stretches a child that states no size and leaves one that does. But a
/// wrapper with no geometry of its own, a <see cref="Pressable"/> or a <see cref="Hoverable"/>, draws an element here, and
/// the cell would stretch THAT: a button would stand its content in the middle of the slot, which is where a browser puts a
/// button's content, and would take a press all over the slot around a control of a fixed size. Photon lays the slot out
/// through the wrapper. So each wrapper's element is a cell of its own, and it fills an axis only where what it holds does.
/// </para>
/// </summary>
internal sealed partial class WebLoweringVisitor
{
    /// <summary>What a node stands in, there or through what takes its child's size: a <see cref="Flexible"/>'s slot, a
    /// <see cref="Stack"/>'s layer, or neither.</summary>
    private enum Standing { Apart, Slot, Layer }

    /// <summary>What the node being lowered stands in.</summary>
    private Standing _standing;

    /// <summary>What was lowered in the slot so far: the element nearest the slot, the axes on which it keeps a size of
    /// its own, and whether it is a scroll view that states no height, there or in one of its arms.</summary>
    private (HtmlElement? Element, bool KeepsWidth, bool KeepsHeight, bool HugsAScroller) _slotted = Empty;

    private static readonly (HtmlElement? Element, bool KeepsWidth, bool KeepsHeight, bool HugsAScroller) Empty = (null, true, true, false);

    /// <summary>A slot's own declarations, on the item and on each wrapper's element, and on a box whose height is only bounded
    /// (<see cref="LayOutAFillingChild"/>). The row is <c>minmax(0, 1fr)</c>, so it is
    /// the slot's height and not the content's where the content is taller. The column is <c>100%</c> and not <c>1fr</c>, which
    /// would tell the containers around it that its content can shrink to nothing, and squeeze a word in a table's cell.</summary>
    private static void MakeCell(HtmlStyle style)
    {
        style.Display = Display.Grid;
        style.GridTemplateColumns = "100%";
        style.GridTemplateRows = "minmax(0, 1fr)";
    }

    /// <summary>What a <see cref="Flexible"/> holds, lowered in its slot, and whether that is a scroll view that states no
    /// height, there or through what takes its child's size.</summary>
    private HtmlElement? LowerSlotted(VisualNode child, bool? horizontalAxis, out bool hugsAScroller)
    {
        var outer = (_standing, _slotted);
        (_standing, _slotted) = (Standing.Slot, Empty);
        try
        {
            var lowered = Lower(child, horizontalAxis, LoweringPath.Child);
            hugsAScroller = _slotted.HugsAScroller;
            return lowered;
        }
        finally
        {
            (_standing, _slotted) = outer;
        }
    }

    /// <summary>
    /// One arm of an <see cref="AdaptiveNode"/>. The arms are all lowered and the page shows one, so what an arm holds is
    /// sized by that arm alone, and what wraps the node keeps an axis only when every arm keeps it: around arms that differ,
    /// the wrapper fills the slot and each arm still takes its own size inside it.
    /// </summary>
    private HtmlElement? LowerArm(Func<HtmlElement?> lower)
    {
        if (_standing is not Standing.Slot) return lower();
        var before = _slotted;
        _slotted = Empty;
        var lowered = lower();
        _slotted.KeepsWidth &= before.KeepsWidth;
        _slotted.KeepsHeight &= before.KeepsHeight;
        _slotted.HugsAScroller |= before.HugsAScroller;
        return lowered;
    }

    /// <summary>Runs <paramref name="lower"/> with the slot or the layer carried to what <paramref name="node"/> holds, or
    /// ended there, and places what it lowered: <paramref name="inLine"/> says whether an item of a line is.</summary>
    private HtmlElement? InPlace(VisualNode node, bool inLine, Func<HtmlElement?> lower)
    {
        var standing = _standing;
        var lowered = standing is Standing.Apart ? lower()
            : StandingIn(CarriesTheSlot(node) ? standing : Standing.Apart, lower);
        if (standing is Standing.Slot) SettleSlot(node, lowered);
        else if (inLine || standing is Standing.Layer) HugsItsContent(node, lowered);
        return lowered;
    }

    /// <summary>
    /// A scroll view that states no height, where nothing decides one for it (#2697): an item of a line and a layer of a
    /// stack are as tall as their content, never past the line or the stack, and stand where it aligns them, as on Photon.
    /// A line that stretches the view or has less room for it still sizes it, and a share is a size its slot decided.
    /// </summary>
    private static void HugsItsContent(VisualNode node, HtmlElement? lowered)
    {
        if (StatesNoHeight(node) && lowered?.Style is { } style) (style.Height, style.MaxHeight) = (null, "100%");
    }

    private static bool StatesNoHeight(VisualNode node) => node is ScrollView { Height.Kind: SizeKind.Hug };

    /// <summary>What <paramref name="lower"/> lowers beside the child a node stands in for, outside the slot: an
    /// <see cref="Anchored"/>'s panel and its scrim, which float over the page.</summary>
    private T OutsideTheSlot<T>(Func<T> lower) => StandingIn(Standing.Apart, lower);

    /// <summary>Runs <paramref name="lower"/> for what stands in <paramref name="standing"/>.</summary>
    private T StandingIn<T>(Standing standing, Func<T> lower)
    {
        var outer = _standing;
        _standing = standing;
        try
        {
            return lower();
        }
        finally
        {
            _standing = outer;
        }
    }

    /// <summary>
    /// Whether the slot goes on to what <paramref name="node"/> holds: a component and an adaptive node, which are what they
    /// build, an anchor, and every wrapper the vocabulary calls layout-transparent. Three of those end it, because each
    /// draws an element here that lays out what it holds itself: the two editing surfaces and a <see cref="Navigable"/>,
    /// whose rows it numbers. So does a <see cref="Flexible"/>, which is a slot of its own.
    /// </summary>
    private static bool CarriesTheSlot(VisualNode node) => node switch
    {
        UiComponent or AnimatedBuilder or AdaptiveNode or InheritedComponent or Anchored => true,
        CodeSurface or SheetSurface or Navigable or Flexible => false,
        SingleChildNode wrapper => wrapper.IsLayoutTransparent(),
        _ => false,
    };

    private void SettleSlot(VisualNode node, HtmlElement? lowered)
    {
        if (!CarriesTheSlot(node))
        {
            _slotted = (lowered, DeclaredSize.IsKept(node, horizontal: true), DeclaredSize.IsKept(node, horizontal: false),
                StatesNoHeight(node));
            return;
        }
        // One in flow is as tall as its content, because it travels inside what holds it: so is what wraps it.
        if (node is Pinned) _slotted.KeepsHeight = true;
        // A wrapper that marks its child's element draws none of its own, and one that draws no box (`display: contents`)
        // lets its child stand in the cell around it.
        if (node is not (SingleChildNode or Anchored) || lowered is null || ReferenceEquals(lowered, _slotted.Element)
            || lowered.Style?.Display is not null) return;

        var style = lowered.Style ??= new HtmlStyle();
        MakeCell(style);
        if (_slotted.KeepsWidth) style.JustifySelf = "start";
        else if (style.Width == "fit-content") style.Width = null;
        if (_slotted.KeepsHeight) style.AlignSelf = "start";
        _slotted.Element = lowered;
    }
}
