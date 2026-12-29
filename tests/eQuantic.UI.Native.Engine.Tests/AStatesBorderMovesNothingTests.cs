using eQuantic.UI.Native.Components;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// A state's border is drawn in the resting border's room (#712): a hover that widens it moves no content, on Photon as
/// on the web (<c>borders.spec.ts</c>).
/// </summary>
public class AStatesBorderMovesNothingTests
{
    private static readonly ColorToken Ink = new(Color.FromRgb(0x10, 0x20, 0x30));

    [Fact]
    public void AHoverThatWidensTheBorder_LeavesTheContentWhereItStood()
    {
        var box = new Box(new BoxStyle
        {
            Padding = EdgeInsets.All(4),
            Border = new Border(1, new ColorToken(Color.Black)),
            Hover = new StyleDiff { Border = new Border(3, new ColorToken(Color.Black)) },
        }, new Box(new BoxStyle { Width = 10, Height = 10, Background = Ink }));
        var host = new PhotonHost(new Column(gap: 0) { box }, PhotonTheme.Instance, TestSettings.Light, 100, 100);

        var (rest, resting) = Drawn(host);
        host.PointerMove(5, 5);
        var (hovered, widened) = Drawn(host);

        (resting, widened).Should().Be((1f, 3f), "the hover is drawn, its border three wide");
        (hovered.X, hovered.Y).Should().Be((rest.X, rest.Y), "the border a state widens takes no room of its own");
    }

    /// <summary>Where the content is drawn, and how wide the border around it is.</summary>
    private static (Rect Content, float Border) Drawn(PhotonHost host)
    {
        var builder = new DisplayListBuilder();
        host.RenderFrame(builder);
        var ink = Ink.Resolve(ThemeMode.Light, ContrastLevel.Standard);
        var commands = builder.Build().Commands.ToArray();
        return (commands.Single(command => command.Kind == DrawCommandKind.FillRRect && command.Paint.Color == ink).Shape.Rect,
            commands.Single(command => command.Kind == DrawCommandKind.Border).Border!.Value.Widths.Start);
    }
}
