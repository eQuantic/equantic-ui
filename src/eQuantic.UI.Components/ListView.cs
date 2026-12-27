using System;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Components;

/// <summary>
/// A list that only BUILDS the rows you can see (plan M3, "list with recycling"). The author gives
/// a count, a fixed per-item extent, and a builder by index; the component materializes the
/// visible window plus an overscan margin, holds the rest as spacers, and moves the window as
/// the <see cref="ScrollView"/> reports where it is. Ten thousand rows cost what a screenful
/// costs — on both targets, from this one source.
/// <para>
/// It is a <see cref="CustomScrollView"/> of one <see cref="SliverList"/> (#2065), Flutter's own
/// shape for a <c>ListView</c>: the window converges and builds only when it moves, as the scroll view
/// of slivers does. A list followed by other slivers in one scroll view is a
/// <see cref="CustomScrollView"/> written out.
/// </para>
/// </summary>
public sealed class ListView : StatelessComponent
{
    /// <summary>Every knob is a constructor argument, which the factory mirrors (#2145).</summary>
    public ListView(int count, float itemExtent, Func<int, VisualNode> itemBuilder, SizeValue width = default,
        SizeValue height = default, int overscan = 3)
    {
        Count = count;
        ItemExtent = itemExtent;
        ItemBuilder = itemBuilder;
        Width = width;
        Height = height;
        Overscan = overscan;
    }

    public int Count { get; }
    public float ItemExtent { get; }
    public Func<int, VisualNode> ItemBuilder { get; }

    /// <summary>Rows built beyond each edge of the viewport, so a scroll shows content instead of
    /// a blank margin while the next window builds.</summary>
    public int Overscan { get; }

    public SizeValue Width { get; }
    public SizeValue Height { get; }

    public override VisualNode Build(ComponentContext context) =>
        new CustomScrollView(Count == 0 || ItemExtent <= 0
            ? [new SliverList(0, ItemBuilder, itemExtent: 1)]
            : [new SliverList(Count, ItemBuilder, itemExtent: ItemExtent)])
        {
            Width = Width,
            Height = Height,
            // The overscan in rows is the scroll view's extent built beyond each edge, and the first frame
            // builds against a dozen rows until the realized frame reports the viewport.
            CacheExtent = Overscan * Math.Max(0, ItemExtent),
            ViewportGuess = Math.Max(0, ItemExtent) * 12,
        };
}
