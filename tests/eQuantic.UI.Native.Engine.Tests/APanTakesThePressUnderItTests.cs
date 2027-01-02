using eQuantic.UI.Code;
using eQuantic.UI.Components;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// A pan that passes the slop takes the press under it (#2752). The control that press held is
/// drawn at rest, even where the scroll has nowhere to go and moves nothing, and a selection it was drawing in the field or
/// the code of a table's cell ends where it is. The control stayed drawn pressed after the finger had lifted, and the next
/// pointer that moved over the field, no button down, went on selecting.
/// </summary>
public class APanTakesThePressUnderItTests
{
    private const float Row = 100;
    private static readonly IAppTheme Theme = PhotonTheme.Instance;

    private static PhotonHost Open(VisualNode root)
    {
        var host = new PhotonHost(root, Theme, TestSettings.Light, 200, 400) { TextRasterizer = new FixedWidthRasterizer() };
        host.RenderFrame(new DisplayListBuilder(), 0);
        return host;
    }

    private static DrawCommand[] Shown(PhotonHost host, float timeMs)
    {
        var drawn = new DisplayListBuilder();
        host.RenderFrame(drawn, timeMs);
        return drawn.Build().Commands.ToArray();
    }

    /// <summary>Frames until the last flick and its scrollbar are gone, and the next frame's time.</summary>
    private static float Settle(PhotonHost host, float from)
    {
        var at = from;
        for (; at < from + 3000; at += 16) host.RenderFrame(new DisplayListBuilder(), at);
        return at;
    }

    [Fact]
    public void ARowPressedAtTheTopOfItsList_IsDrawnAtRest_WhenTheFingerPullsDown()
    {
        var look = new BoxStyle
        {
            Width = 200, Height = Row, Background = Theme.Surface,
            Pressed = new StyleDiff { Background = Theme.Colors(Variant.Primary).Pressed },
        };
        var rows = new Column(gap: 0);
        for (var i = 0; i < 8; i++) rows.Add(new Pressable(new Box(look), () => { }));
        var host = Open(new ScrollView(rows) { Height = SizeValue.Fixed(3 * Row) });
        // The list has been scrolled at this end once: the first pan of a scroll moves it from nowhere, and asks.
        host.PressDown(100, 150, kind: PointerKind.Touch);
        host.PointerMove(100, 190, PointerKind.Touch);
        host.PressUp(100, 190, kind: PointerKind.Touch);
        var at = Settle(host, 16);
        var before = Shown(host, at);
        host.PressDown(100, 150, kind: PointerKind.Touch);
        Shown(host, at + 16).Should().NotEqual(before, "the row is drawn pressed");
        host.NeedsRender.Should().BeFalse("a held press draws one frame, and waits");

        host.PointerMove(100, 190, PointerKind.Touch);

        host.NeedsRender.Should().BeTrue("the pan has the press now, and a shell draws only the frames it is asked for");
        Shown(host, at + 32).Should().Equal(before);
    }

    /// <summary>A table of one cell drawn in its second row, where a finger presses and pans the table by 20.</summary>
    private static PhotonHost PannedFrom(VisualNode cell, out Func<PhotonHost, Rect> where)
    {
        var host = Open(new Box(new BoxStyle { Width = 200, Height = 2 * Row },
            new TableViewport(new UniformTableSpans(100, 80), new UniformTableSpans(1, 200), new TableScroll(),
                role: TableRole.Table)
            {
                Cells = { new TableViewCell(1, 0, new Box(new BoxStyle { Width = 200, Height = 80 }, cell)) },
            }));
        where = shown =>
        {
            var frame = shown.RenderFrame(new DisplayListBuilder(), 6000);
            return frame.TextRegions.Count > 0 ? frame.TextRegions.Single().Bounds : frame.CodeRegions.Single().Bounds;
        };
        var pressed = where(host);
        // It is edited already: a finger edits a field as it lifts, and this one pans (#3432).
        host.PressDown(pressed.X + 80, pressed.Y + 10, kind: PointerKind.Touch);
        host.PressUp(pressed.X + 80, pressed.Y + 10, kind: PointerKind.Touch);
        where(host);
        host.PressDown(pressed.X + 20, pressed.Y + 10, kind: PointerKind.Touch);
        // The finger rests before it lifts, so the table stays where the pan left it.
        for (var at = 16f; at < 400; at += 16)
        {
            host.PointerMove(pressed.X + 20, pressed.Y - 10, PointerKind.Touch);
            host.RenderFrame(new DisplayListBuilder(), 6000 + at);
        }
        host.PressUp(pressed.X + 20, pressed.Y - 10, kind: PointerKind.Touch);
        Settle(host, 6400);
        return host;
    }

    [Fact]
    public void AFieldInATablesCell_SelectsNothingMore_OnceThePanHasThePress()
    {
        var host = PannedFrom(new TextInput("hello world", _ => { }), out var where);
        host.IsFrameDue(20000).Should().BeTrue("the caret blinks, as nothing drags it");
        var selected = host.Selection;

        var field = where(host);
        host.PointerMove(field.X + 60, field.Center.Y);

        host.Selection.Should().Be(selected, "the mouse moving over the field, no button down, selects nothing");
    }

    [Fact]
    public void CodeInATablesCell_SelectsNothingMore_OnceThePanHasThePress()
    {
        // The other places of the name at the caret are asked 50 ms of the process's own clock later. An answer that lands
        // in the last frame drawn asks for one more, and no caret is due in a host that has a frame to draw.
        var editor = new CodeEditor("one two three", "csharp")
        {
            ShowLineNumbers = false, Height = SizeValue.Fixed(80), HighlightOccurrences = false,
        };
        var host = PannedFrom(editor, out var where);
        host.IsFrameDue(20000).Should().BeTrue("the caret blinks, as nothing drags it");
        var selected = editor.Editor.Selection;

        var code = where(host);
        host.PointerMove(code.X + 80, code.Y + 10);

        editor.Editor.Selection.Should().Be(selected, "the mouse moving over the code, no button down, selects nothing");
    }
}
