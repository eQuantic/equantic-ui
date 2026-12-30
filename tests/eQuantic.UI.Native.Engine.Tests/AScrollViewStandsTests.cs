using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Engine;
using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;
using FluentAssertions;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// A scroll view stands where it is asked to over what is built for the room it is given (#2854), and where it stood when
/// its list reorders it (#2853). The browser needs the runtime for both (<c>scroll-view-place.spec.ts</c>); Photon lays a
/// builder out inside the view's own layout and keeps the offset in the view's position, and the two answer alike.
/// </summary>
public class AScrollViewStandsTests
{
    private const float Width = 300;
    private const float Height = 200;

    /// <summary>What a view of 200 holds, 2400 high or more, none of it known before the view is laid out.</summary>
    public enum Held { Builder, BuilderInABuilder, CustomLayout }

    [Theory]
    [InlineData(Held.Builder, false)]
    [InlineData(Held.Builder, true)]
    [InlineData(Held.BuilderInABuilder, false)]
    [InlineData(Held.BuilderInABuilder, true)]
    [InlineData(Held.CustomLayout, false)]
    [InlineData(Held.CustomLayout, true)]
    public void AViewOverWhatIsBuiltForItsRoom_OpensWhereItIsAsked(Held held, bool requested)
    {
        var view = new ScrollView(Content(held))
        {
            Height = SizeValue.Fill,
            Offset = requested ? 0 : 500,
            Request = requested ? new ScrollRequest(1) { Offset = 500 } : null,
        };
        var host = new PhotonHost(view, PhotonTheme.Instance, TestSettings.Light, Width, Height) { SmoothScroll = false };

        Tall(host.RenderFrame(new DisplayListBuilder()).Root).Single()
            .Should().Be(held == Held.BuilderInABuilder ? -200 : -500, "the 300 above it are scrolled too");
    }

    /// <summary>Three keyed views, each scrolled by its own amount, and then the last one first.</summary>
    [Fact]
    public void AReorder_LeavesEachViewWhereItStood()
    {
        var list = new Reordered();
        var host = new PhotonHost(list, PhotonTheme.Instance, TestSettings.Light, Width, 300) { SmoothScroll = false };
        host.RenderFrame(new DisplayListBuilder());
        for (var i = 0; i < 3; i++) host.ScrollBy(Width / 2, 50 + 100 * i, 0, 100 * (i + 1)).Should().BeTrue();
        Tall(host.RenderFrame(new DisplayListBuilder()).Root).Should().Equal(0 - 100, 100 - 200, 200 - 300);

        list.Show("c", "a", "b");

        Tall(host.RenderFrame(new DisplayListBuilder()).Root).Should().Equal(0 - 300, 100 - 100, 200 - 200);
    }

    private static VisualNode Content(Held held) => held switch
    {
        Held.Builder => new LayoutBuilder(_ => TallBox()),
        Held.BuilderInABuilder => new LayoutBuilder(_ =>
        {
            var column = new Column { Width = SizeValue.Fill };
            column.Add(new Box(new BoxStyle { Width = 100, Height = 300 }));
            column.Add(new LayoutBuilder(_ => TallBox()));
            return column;
        }),
        _ => Alone(),
    };

    private static VisualNode Alone()
    {
        var layout = new CustomMultiChildLayout(new AsTallAsItsChild());
        layout.Add(new LayoutId(0, TallBox()));
        return layout;
    }

    private static Box TallBox() => new(new BoxStyle { Width = 100, Height = 2400 });

    /// <summary>Where the top of each tall box is drawn, in the order of the tree.</summary>
    private static IEnumerable<float> Tall(LayoutNode node)
    {
        if (node.Source is Box && node.Bounds.Height == 2400) yield return node.Bounds.Y;
        foreach (var child in node)
            foreach (var top in Tall(child)) yield return top;
    }

    private sealed class AsTallAsItsChild : MultiChildLayoutDelegate
    {
        public override Size Layout(BoxConstraints constraints)
        {
            var child = LayoutChild(0, new BoxConstraints(0, constraints.MaxWidth));
            PositionChild(0, new Point(0, 0));
            return new Size(constraints.MaxWidth, child.Height);
        }
    }

    private sealed class Reordered : StatefulComponent
    {
        private string[] _order = ["a", "b", "c"];

        public void Show(params string[] order) => SetState(() => _order = order);

        public override VisualNode Build(ComponentContext context)
        {
            var column = new Column { Width = SizeValue.Fill };
            foreach (var id in _order) column.Add(new ScrollView(TallBox()) { Key = id, Height = 100, Width = SizeValue.Fill });
            return column;
        }
    }
}
