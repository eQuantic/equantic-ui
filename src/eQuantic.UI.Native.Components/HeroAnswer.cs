using eQuantic.UI.Native.Engine;
using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Components;

/// <summary>
/// What one of a Hero's builders answers (#1561), as a tree of its own: laid out in the room the flight gives it and drawn
/// there, no part of what the page built. A component in it keeps its state from one frame to the next, and leaves with
/// the flight.
/// </summary>
internal sealed class HeroAnswer(ComponentBoundary boundary) : IDisposable
{
    private readonly BuildOwner _owner = boundary.Owner();

    /// <summary>
    /// Draws what <paramref name="built"/> answers over <paramref name="box"/>, which it fills as it would fill a parent
    /// that states both its sizes. Answers false, having drawn nothing, when the builder threw.
    /// </summary>
    /// <param name="built">The builder's answer. The same one, handed again, is drawn again and not asked again.</param>
    /// <param name="box">The room, in the builder's space.</param>
    /// <param name="stands">What the arriving Hero was drawn with: the answer is drawn in the look in effect there.</param>
    /// <param name="layout">The context the answer is laid out in, apart from the page's and in the page's window: an arm,
    /// a fluid size and a window's share are the ones the page would take.</param>
    /// <param name="builder">What it is drawn into.</param>
    /// <param name="pictures">The pictures the answer may show.</param>
    public bool Draw(HeroBuilt built, Rect box, EmitState stands, LayoutContext layout, DisplayListBuilder builder,
        params ReadOnlySpan<HeroDrawing?> pictures)
    {
        VisualNode root = ReferenceEquals(stands.Section, stands.Theme) ? built : new Theme(stands.Section, built);
        var element = _owner.Build(root, layout.Components, layout.WindowWidth, rebuildAll: false);
        if (built.Threw) return false;

        var laidOut = LayoutEngine.Layout(root, box.Width, box.Height, layout, StretchKind.Flex, element,
            stands.Content, StretchKind.Flex);
        Show(pictures, true);
        builder.PushTransform(Matrix2D.Translation(box.X, box.Y));
        EmitVisitor.Shared.Emit(stands.Apart(builder) with { Node = laidOut });
        builder.Pop();
        Show(pictures, false);
        _owner.EndFrame();
        return true;
    }

    private static void Show(ReadOnlySpan<HeroDrawing?> pictures, bool shows)
    {
        foreach (var picture in pictures)
            if (picture is not null) picture.Shows = shows;
    }

    /// <summary>Takes the tree down: every component in it hears, once, that it left.</summary>
    public void Dispose() => _owner.UnmountAll();
}
