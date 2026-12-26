using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Engine;
using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// A state layer takes no room (#2998, task 1.2): a box of 40 positioned at -11 about a mark of 18, in the mark's own
/// stack, leaves the row, the mark and the label where they stand without it. The web's half is
/// <c>AStateLayerMovesNothingInTheBrowserTests</c>.
/// </summary>
public class AStateLayerMovesNothingTests
{
    private static VisualNode Row(bool layered)
    {
        var mark = new Primitives.Box(new BoxStyle { Width = 18, Height = 18 });
        var stack = new Stack();
        stack.Add(mark);
        if (layered) stack.Add(new Positioned(new Primitives.Box(new BoxStyle { Width = 40, Height = 40 }), top: -11, start: -11));
        var row = new Row(gap: 12) { Cross = CrossAlign.Center };
        row.Add(stack);
        row.Add(new Text("Label", TypeRole.BodyM));
        return row;
    }

    private static List<Rect> Boxes(VisualNode node)
    {
        var result = PhotonRealizer.Realize(node, 400, 400, PhotonTheme.Instance, TestSettings.Light, new DisplayListBuilder());
        var found = new List<Rect>();
        void Walk(LayoutNode at)
        {
            found.Add(at.Bounds);
            foreach (var child in at.Children) Walk(child);
        }
        Walk(result.Root);
        return found;
    }

    [Fact]
    public void TheRowTheMarkAndTheLabelStandWhereTheyStood()
    {
        var plain = Boxes(Row(layered: false));
        var layered = Boxes(Row(layered: true));

        var layer = layered.First(r => r.Width == 40 && r.Height == 40);
        var mark = plain.First(r => r.Width == 18 && r.Height == 18);
        (layer.X, layer.Y).Should().Be((mark.X - 11, mark.Y - 11), "it is centred on the mark");
        layered.Where(r => !(r.Width == 40 && r.Height == 40)).Should().Equal(plain,
            "every other box, the row's and the stack's included, is where it was without the layer");
    }
}
