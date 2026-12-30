using eQuantic.UI.Components;
using eQuantic.UI.Material;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Engine;
using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// A PRESS ON A PART OF A FIELD IS ITS ENTRY'S (#815): on the container's padding, on a label above it or on the line under
/// it, as Compose's decoration box and Material Web's text field take it, on both targets. A button the field holds keeps
/// its own press, and a control of two entries gives it to neither.
/// </summary>
public class APressOnAFieldFocusesItsEntryTests
{
    private static PhotonHost Host(VisualNode node, IAppTheme theme)
    {
        var host = new PhotonHost(node, theme, TestSettings.Light, 400, 300) { TextRasterizer = new FixedWidthRasterizer() };
        host.RenderFrame(new DisplayListBuilder());
        return host;
    }

    private static void Press(PhotonHost host, float x, float y)
    {
        host.PressDown(x, y);
        host.PressUp(x, y);
        host.RenderFrame(new DisplayListBuilder());
    }

    [Theory]
    [InlineData(200, 4)]
    [InlineData(200, 52)]
    [InlineData(2, 28)]
    public void APressOnTheContainersRoom_FocusesTheEntry(float x, float y)
    {
        var host = Host(new TextInput("Ada", _ => { }, title: "Name"), MaterialTheme.Instance);

        Press(host, x, y);

        host.TextTarget.Should().NotBeNull();
    }

    [Fact]
    public void APressOnTheRoomWhileEditing_KeepsTheEntry()
    {
        var host = Host(new TextInput("Ada", _ => { }, title: "Name"), MaterialTheme.Instance);
        Press(host, 100, 30);
        host.TextTarget.Should().NotBeNull();

        Press(host, 200, 4);

        host.TextTarget.Should().NotBeNull();
    }

    [Fact]
    public void APressUnderTheLastOfSeveralLines_PutsTheCaretOnThatLine()
    {
        var typed = "";
        var host = Host(new TextInput("a\nbb", value => typed = value, title: "Name", lines: 2), MaterialTheme.Instance);

        // Under the lines, in the container's own 8 at the bottom.
        var under = host.Semantics().Single(s => s.Role == SemanticRole.TextField).Bounds.Bottom + 4;
        Press(host, 300, under);
        host.TextInput("x");

        typed.Should().Be("a\nbbx");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AFingerOnTheRoomAroundSeveralLines_OpensTheKeyboardOnATapAlone(bool scrolls)
    {
        var host = Host(new TextInput("a\nbb", _ => { }, title: "Name", lines: 2), MaterialTheme.Instance);

        host.PressDown(200, 4, kind: PointerKind.Touch);
        host.TextTarget.Should().BeNull("the finger may be there to scroll the page");
        if (scrolls) host.PointerMove(200, 64, PointerKind.Touch);
        host.PressUp(200, scrolls ? 64 : 4, PointerKind.Touch);

        (host.TextTarget is null).Should().Be(scrolls);
    }

    [Theory]
    [InlineData(10, 8)]
    [InlineData(10, 86)]
    public void APressOnTheLabelAboveOrTheLineUnder_FocusesTheEntry(float x, float y)
    {
        // Photon's field: the label above, 48 of container under it and the helper under that.
        var host = Host(new TextInput("Ada", _ => { }, title: "Name", helper: "Help"), PhotonTheme.Instance);

        Press(host, x, y);

        host.TextTarget.Should().NotBeNull();
    }

    [Fact]
    public void APressOutsideTheField_EndsEditing()
    {
        var host = Host(new TextInput("Ada", _ => { }, title: "Name"), MaterialTheme.Instance);
        Press(host, 100, 30);

        Press(host, 200, 200);

        host.TextTarget.Should().BeNull();
    }

    [Fact]
    public void APressOnAPanelsRoom_IsNotTheEntryOfTheControlThatAnchorsIt()
    {
        // An entry, and under it a panel a 20dp box anchors, both in one control: the panel stands from 44 down.
        var anchoring = new Primitives.Control(new Column(gap: 0)
        {
            new TextEntry("a", _ => { }),
            new Anchored(new Box(new BoxStyle { Width = 100, Height = 20 }),
                new Box(new BoxStyle { Width = 200, Height = 80, Background = PhotonTheme.Instance.Surface }), open: true),
        });
        var host = Host(anchoring, PhotonTheme.Instance);

        Press(host, 50, 80);

        host.TextTarget.Should().BeNull();
    }

    [Fact]
    public void AControlOfTwoEntries_GivesTheRoomToNeither()
    {
        var two = new Primitives.Control(new Box(new BoxStyle { Width = SizeValue.Fill, Padding = EdgeInsets.All(40) },
            new Column(gap: 0) { new TextEntry("a", _ => { }), new TextEntry("b", _ => { }) }));
        var host = Host(two, PhotonTheme.Instance);

        Press(host, 8, 8);

        host.TextTarget.Should().BeNull();
    }
}
