using eQuantic.UI.Components;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Engine;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// A component a page keeps in a field is drawn where it stands now, and says what it says now, when it moves in what a
/// layer or a builder holds (#3391). The web looked it up by the instance and found where it stood in the frame before.
/// Photon walks the positions themselves, and this holds it to the same answer
/// (<c>FrameLoweringTests</c>, <c>kept-in-a-layer.spec.ts</c>).
/// </summary>
public class AComponentThatMovesInALayerTests
{
    private sealed class Said : StatefulComponent
    {
        public string Says { get; set; } = "kept";

        public override VisualNode Build(ComponentContext context) => new Text(Says);
    }

    private sealed class Page(Func<VisualNode, bool, VisualNode> draw) : StatefulComponent
    {
        private readonly Said _kept = new();
        private bool _moved;

        public void Move() => SetState(() =>
        {
            _moved = true;
            _kept.Says = "changed";
        });

        public override VisualNode Build(ComponentContext context) => draw(_kept, _moved);
    }

    [Theory]
    [InlineData("in a panel")]
    [InlineData("in an overlay")]
    [InlineData("in a builder")]
    [InlineData("in a layout builder")]
    [InlineData("out of a panel")]
    [InlineData("to the next panel")]
    [InlineData("to the panel before")]
    public void IsDrawnWhereItStandsNow(string where)
    {
        var page = new Page((kept, moved) =>
        {
            VisualNode Holds() => moved ? Lines(new Text("new"), kept) : Lines(kept);
            return where switch
            {
                "in a panel" => Panel(Holds()),
                "in an overlay" => new Overlay(Holds()),
                "in a builder" => new AnimatedBuilder(1, _ => Holds()),
                "in a layout builder" => new LayoutBuilder(_ => Holds()),
                "out of a panel" => Lines(moved ? kept : new Text("gone"), Panel(moved ? new Text("empty") : Lines(kept))),
                "to the next panel" => Lines(Panel(Lines(moved ? new Text("one") : kept)), Panel(Lines(moved ? kept : new Text("two")))),
                _ => Lines(Panel(Lines(moved ? kept : new Text("one"))), Panel(Lines(moved ? new Text("two") : kept))),
            };
        });
        var host = new PhotonHost(page, PhotonTheme.Instance, TestSettings.Light, 300, 200);
        Drawn(host).Should().ContainSingle(text => text == "kept");

        page.Move();

        Drawn(host).Should().ContainSingle(text => text == "changed").And.NotContain("kept");
    }

    private static Anchored Panel(VisualNode holds) =>
        new(new Text("anchor"), holds, AnchorPlacement.BottomStart, open: true, panelRole: AnchorPanelRole.Menu);

    private static Column Lines(params VisualNode[] children)
    {
        var column = new Column();
        foreach (var child in children) column.Add(child);
        return column;
    }

    private static List<string> Drawn(PhotonHost host)
    {
        host.RenderFrame(new DisplayListBuilder());
        return host.Semantics().Select(node => node.Label).OfType<string>().ToList();
    }
}
