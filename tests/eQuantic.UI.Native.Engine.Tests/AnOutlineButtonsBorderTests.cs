using eQuantic.UI.Components;
using eQuantic.UI.Material;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// The outline of an outline button on Photon (#712): Photon's own is drawn in the theme's <c>BorderStrong</c>, a role a
/// theme recolours, and Material's is drawn over the container, as Compose draws it, so it takes no room.
/// </summary>
public class AnOutlineButtonsBorderTests
{
    private static DrawCommand[] Frame(Button button, IAppTheme theme)
    {
        var row = new Row();
        row.Add(button);
        var host = new PhotonHost(row, theme, TestSettings.Light, 320, 80) { SmoothScroll = false };
        var builder = new DisplayListBuilder();
        host.RenderFrame(builder);
        return builder.Build().Commands.ToArray();
    }

    [Fact]
    public void AThemesOwnBorderStrong_OutlinesTheButton()
    {
        var theme = new BrandTheme();

        var outline = Frame(new Button("Continue", Variant.Outline), theme).Single(c => c.Kind == DrawCommandKind.Border);

        outline.Paint.Color.Should().Be(theme.BorderStrong.Light);
    }

    [Fact]
    public void MaterialsOutline_TakesNoRoom()
    {
        var theme = MaterialTheme.Instance;

        var outlined = Frame(new Button("Continue to payment", Variant.Outline), theme)
            .Single(c => c.Kind == DrawCommandKind.Border).Shape.Rect;
        var filled = Frame(new Button("Continue to payment", Variant.Primary), theme)
            .First(c => c.Kind == DrawCommandKind.FillRRect).Shape.Rect;

        // A border command keeps the box's fractional edge and a fill snaps to the pixel: an outline that took room would
        // be a width of its own on each side, 2dp.
        outlined.Width.Should().BeApproximately(filled.Width, 0.5f, "the outline is drawn over the button and takes no room");
        outlined.Height.Should().Be(filled.Height);
    }
}
