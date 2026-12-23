using eQuantic.UI.Components;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Engine;
using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;
using FluentAssertions;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// What a <see cref="LayoutBuilder"/> or an <see cref="AnimatedBuilder"/> answers stands in the page where the builder does.
/// The host took it for a layer over the page, since both are built late, so nothing in it was inside what holds the builder:
/// a chord of the subtree's own did not answer, and Tab scrolled nothing into view (#2761).
/// </summary>
public class WhatABuilderAnswersTests
{
    public static TheoryData<string> Builders => new() { "none", "layout", "animated" };

    private static VisualNode Through(string builder, VisualNode child) => builder switch
    {
        "layout" => new LayoutBuilder(_ => child),
        "animated" => new AnimatedBuilder(1, _ => child),
        _ => child,
    };

    private static PhotonHost Host(VisualNode root)
    {
        var host = new PhotonHost(root, PhotonTheme.Instance, TestSettings.Light, 300, 200)
        {
            TextRasterizer = new FixedWidthRasterizer(),
            SmoothScroll = false,
        };
        host.RenderFrame(new DisplayListBuilder());
        host.RenderFrame(new DisplayListBuilder());
        return host;
    }

    [Theory]
    [MemberData(nameof(Builders))]
    public void AChordOfTheSubtreesOwn_AnswersForTheKeyboardInIt(string builder)
    {
        var pressed = 0;
        var host = Host(new Shortcut(Through(builder, new Button("Save", onPressed: () => { })), new KeyChord("F7"),
            () => pressed++, focusScoped: true));

        host.KeyDown("Tab").Should().BeTrue();
        host.KeyDown("F7").Should().BeTrue();
        pressed.Should().Be(1);
    }

    [Theory]
    [MemberData(nameof(Builders))]
    public void TabBringsAControlIntoView(string builder)
    {
        float offset = 0;
        var content = new Column(gap: 0);
        content.Add(new Box(new BoxStyle { Width = 100, Height = 600 }));
        content.Add(new Button("Save", onPressed: () => { }));
        var host = Host(new ScrollView(Through(builder, content))
        {
            Width = SizeValue.Fill, Height = 200, OnScrolled = to => offset = to,
        });

        host.KeyDown("Tab").Should().BeTrue();
        host.RenderFrame(new DisplayListBuilder());
        offset.Should().BeGreaterThan(400, "the button is 600 down a view 200 tall");
    }
}
