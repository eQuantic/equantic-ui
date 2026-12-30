using eQuantic.UI.Native.Components;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>A state's border colours glide a side at a time (#712): each side is on its own way from the resting colour to
/// the state's, as CSS interpolates <c>border-color</c>'s four values.</summary>
public class AStatesBorderColourGlidesBySideTests
{
    private static ColorToken Rgb(byte r, byte g, byte b) => new(Color.FromRgb(r, g, b));

    [Fact]
    public void HalfwayUnderAHover_EachSideIsHalfwayToItsOwnColour()
    {
        var box = new Box(new BoxStyle
        {
            Width = 40,
            Height = 40,
            Border = new Border(4, Rgb(0, 0, 0)),
            Hover = new StyleDiff
            {
                Border = new Border(new(4, Rgb(255, 0, 0)), new(4, Rgb(0, 255, 0)), new(4, Rgb(0, 0, 255)), new(4, Rgb(0, 0, 0))),
            },
            Transition = new TransitionSpec(StyleChannels.Colors, 200),
        });
        var host = new PhotonHost(new Column(gap: 0) { box }, PhotonTheme.Instance, TestSettings.Light, 100, 100);
        Color[] Borders(float at)
        {
            var builder = new DisplayListBuilder();
            host.RenderFrame(builder, at);
            return builder.Build().Commands.ToArray().Where(c => c.Kind == DrawCommandKind.Border).Select(c => c.Paint.Color).ToArray();
        }

        Borders(0).Should().ContainSingle("at rest the four sides are one colour");
        host.PointerMove(10, 10);
        Borders(16);
        var halfway = Borders(116);

        halfway.Should().HaveCount(4, "three sides on their way and the bottom one staying black");
        halfway.Should().ContainSingle(c => c.R > 0 && c.R < 255 && c.G == 0 && c.B == 0, "the start side towards red");
        halfway.Should().ContainSingle(c => c.G > 0 && c.G < 255 && c.R == 0 && c.B == 0, "the top side towards green");
        halfway.Should().ContainSingle(c => c.B > 0 && c.B < 255 && c.R == 0 && c.G == 0, "the end side towards blue");
    }
}
