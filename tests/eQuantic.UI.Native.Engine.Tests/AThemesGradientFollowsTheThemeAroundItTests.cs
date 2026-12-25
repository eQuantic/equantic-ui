using eQuantic.UI.Components;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Engine;
using eQuantic.UI.Primitives;
using eQuantic.UI.Tests;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// A slot's gradient names two roles (#2528), and the theme that fills the slot is wrapped by another that answers
/// those roles differently: the component resolves them in the theme it is built in, so the wrapping theme's colours
/// are the ones drawn. The web's half is <c>ThemeBrushTests</c>.
/// </summary>
public class AThemesGradientFollowsTheThemeAroundItTests
{
    private static readonly ColorToken Red = new(Color.FromRgb(255, 0, 0));
    private static readonly ColorToken Blue = new(Color.FromRgb(0, 0, 255));

    /// <summary>A theme whose button is filled from its surface to its subtle surface.</summary>
    private static readonly IAppTheme Gradients = PhotonTheme.Instance.With(button: new ButtonTheme
    {
        Container = new VariantStyles
        {
            All = new PartStyle
            {
                Background = ThemeBrush.Of(Brush.Linear(GradientDirection.ToRight, Red, Red),
                    ColorRole.Surface, ColorRole.SurfaceSubtle),
            },
        },
    });

    [Fact]
    public void TheWrappingThemesColours_AreTheOnesDrawn()
    {
        var box = new Box(new BoxStyle { Width = 200, Height = 80 },
            new Button(" ") { Expand = true });
        var host = new PhotonHost(box, RecolouredSurfaces.Over(Gradients, Red, Blue), TestSettings.Light, 200, 80);
        var builder = new DisplayListBuilder();
        host.RenderFrame(builder);

        var fill = builder.Build().Commands.ToArray().Single(command => command.Paint.Kind == PaintKind.LinearGradient);
        var y = (fill.Shape.Rect.Y + fill.Shape.Rect.Bottom) / 2;
        var from = fill.Paint.ColorAt(new Point(fill.Shape.Rect.X, y));
        var to = fill.Paint.ColorAt(new Point(fill.Shape.Rect.Right, y));

        (from.R, from.G, from.B).Should().Be(((byte)255, (byte)0, (byte)0), "the wrapping theme's surface");
        (to.R, to.G, to.B).Should().Be(((byte)0, (byte)0, (byte)255), "and its subtle surface");
    }
}
