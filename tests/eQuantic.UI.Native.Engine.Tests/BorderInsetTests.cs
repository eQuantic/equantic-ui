using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Engine;
using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// A bordered box keeps its child inside its border, on every side the border is drawn on, and a
/// hugging box counts the border in its size (#629). The web lowers a box <c>border-box</c> and
/// Flutter's <c>Container</c> insets its child by its decoration's border; Photon read the padding
/// alone, laid the child over the border, and a hugging box came out two borders smaller than its web
/// twin.
/// </summary>
public class BorderInsetTests
{
    private static LayoutNode Layout(BoxStyle style)
    {
        var box = new Box(style, new Box(new BoxStyle { Width = 10, Height = 10 }));
        // A row, where a box hugs its child: in a column it would stretch across like a block.
        var page = new Row(gap: 0, cross: CrossAlign.Start);
        page.Add(box);
        var root = PhotonRealizer.Realize(page, 200, 200, PhotonTheme.Instance, TestSettings.Light,
            new DisplayListBuilder()).Root;
        return root.Children[0];
    }

    [Fact]
    public void ABorderOnEverySide_InsetsTheChild_AndTheBoxHugsItAndTheBorder()
    {
        var box = Layout(new BoxStyle
        {
            Padding = EdgeInsets.All(4),
            Border = new Border(2, new ColorToken(Color.FromRgb(0, 0, 0))),
        });
        var child = box.Children[0];

        (child.Bounds.X - box.Bounds.X).Should().Be(6, "the padding and the border stand before the child");
        (child.Bounds.Y - box.Bounds.Y).Should().Be(6);
        box.Bounds.Width.Should().Be(22, "the child, the padding twice and the border twice");
        box.Bounds.Height.Should().Be(22);
    }

    [Fact]
    public void ABorderOnOneSide_InsetsTheChildOnThatSideAlone()
    {
        var box = Layout(new BoxStyle
        {
            Padding = EdgeInsets.All(4),
            Border = Border.Only(BorderSides.Start, 3, new ColorToken(Color.FromRgb(0, 0, 0))),
        });
        var child = box.Children[0];

        (child.Bounds.X - box.Bounds.X).Should().Be(7, "the start border stands before the child");
        (child.Bounds.Y - box.Bounds.Y).Should().Be(4, "and no border is drawn on the top");
        box.Bounds.Width.Should().Be(21);
        box.Bounds.Height.Should().Be(18);
    }

    /// <summary>A border centred on the edge keeps the half of it inside the box, one outside it keeps nothing, and one
    /// drawn over the box takes no room at all (#712).</summary>
    [Theory]
    [InlineData(BorderAlign.Center, false, 6, 22)]
    [InlineData(BorderAlign.Outside, false, 4, 18)]
    [InlineData(BorderAlign.Inside, true, 4, 18)]
    public void ABorderOffTheInside_KeepsOnlyItsPartInsideTheEdge(BorderAlign align, bool overlay, float inset, float size)
    {
        var box = Layout(new BoxStyle
        {
            Padding = EdgeInsets.All(4),
            Border = new Border(4, new ColorToken(Color.FromRgb(0, 0, 0))) { Align = align, Overlay = overlay },
        });
        var child = box.Children[0];

        (child.Bounds.X - box.Bounds.X).Should().Be(inset);
        (child.Bounds.Y - box.Bounds.Y).Should().Be(inset);
        box.Bounds.Width.Should().Be(size);
        box.Bounds.Height.Should().Be(size);
    }
}
