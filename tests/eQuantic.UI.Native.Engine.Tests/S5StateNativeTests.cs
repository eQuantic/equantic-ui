using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Engine;
using eQuantic.UI.Native.Engine.Reference;
using eQuantic.UI.Primitives;
using FluentAssertions;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>Spec S5 on Photon: the hovered Box applies its Hover diff (fill swap here) — the same
/// declarative overlay the web realizes as a :hover rule, driven by the host's pointer tracking.</summary>
public class S5StateNativeTests
{
    [Fact]
    public void HoveredBox_AppliesItsHoverDiffFill()
    {
        var baseFill = new ColorToken(Color.FromRgb(0x11, 0x22, 0x33));
        var hoverFill = new ColorToken(Color.FromRgb(0xAA, 0xBB, 0xCC));
        var box = new Box(new BoxStyle
        {
            Width = 40, Height = 40,
            Background = baseFill,
            Hover = new StyleDiff { Background = hoverFill },
        });

        var host = new PhotonHost(box, PhotonTheme.Instance, TestSettings.Light, 40, 40);

        var rest = new DisplayListBuilder();
        host.RenderFrame(rest);
        FillColors(rest.Build()).Should().Contain(baseFill.Resolve(ThemeMode.Light, ContrastLevel.Standard))
            .And.NotContain(hoverFill.Resolve(ThemeMode.Light, ContrastLevel.Standard));

        host.SetHovered(box);
        var hovered = new DisplayListBuilder();
        host.RenderFrame(hovered);
        FillColors(hovered.Build()).Should().Contain(hoverFill.Resolve(ThemeMode.Light, ContrastLevel.Standard),
            "the hovered Box swaps to its Hover diff fill");
    }

    // ---- #504: every member of the Hover diff applies, not the colours alone -------------------

    private static readonly ColorToken Fill = new(Color.FromRgb(0x11, 0x22, 0x33));
    private static readonly ColorToken Glow = new(Color.FromRgb(0x44, 0x88, 0xFF));

    /// <summary>One frame at rest, then one with the pointer on the box: the host's own tracking.</summary>
    private static (DisplayList AtRest, DisplayList Hovered) RestAndHovered(Box box)
    {
        var host = new PhotonHost(box, PhotonTheme.Instance, TestSettings.Light, 40, 40);
        var rest = new DisplayListBuilder();
        host.RenderFrame(rest);
        host.SetHovered(box);
        var hovered = new DisplayListBuilder();
        host.RenderFrame(hovered);
        return (rest.Build(), hovered.Build());
    }

    private static DrawCommand FillOf(DisplayList list)
    {
        foreach (var command in list.Commands)
            if (command.Kind == DrawCommandKind.FillRRect) return command;
        throw new InvalidOperationException("the box painted no fill");
    }

    /// <summary>The blur of every shadow drawn, in order: the theme's levels and the custom specs
    /// differ in it, so the list says which shadows the frame drew.</summary>
    private static List<float> ShadowBlurs(DisplayList list)
    {
        var blurs = new List<float>();
        foreach (var command in list.Commands)
            if (command.Kind == DrawCommandKind.ShadowRRect) blurs.Add(command.StrokeWidth);
        return blurs;
    }

    private static int Count(DisplayList list, DrawCommandKind kind)
    {
        var count = 0;
        foreach (var command in list.Commands)
            if (command.Kind == kind) count++;
        return count;
    }

    [Fact]
    public void AHoveredBox_MovesByItsHoverTransform()
    {
        var (rest, hovered) = RestAndHovered(new Box(new BoxStyle
        {
            Width = 40, Height = 40, Background = Fill,
            Hover = new StyleDiff { Transform = Transform2D.Translate(0, -2) },
        }));

        var lifted = FillOf(hovered).Transform;
        var resting = FillOf(rest).Transform;
        (lifted.M32 - resting.M32).Should().Be(-2, "the card lifts 2dp under the pointer");
        lifted.M31.Should().Be(resting.M31);
    }

    /// <summary>The glide reads the effective style too: a lift declared with a Transition moves
    /// the box over the transition's duration, as the browser glides the :hover rule, rather than
    /// snapping to it.</summary>
    [Fact]
    public void AHoverLift_GlidesUnderTheBoxsTransition()
    {
        var box = new Box(new BoxStyle
        {
            Width = 40, Height = 40, Background = Fill,
            Transition = new TransitionSpec(StyleChannels.Transform, 100),
            Hover = new StyleDiff { Transform = Transform2D.Translate(0, -2) },
        });
        var host = new PhotonHost(box, PhotonTheme.Instance, TestSettings.Light, 40, 40);
        float LiftAt(float timeMs)
        {
            var builder = new DisplayListBuilder();
            host.RenderFrame(builder, timeMs);
            return FillOf(builder.Build()).Transform.M32;
        }

        var rest = LiftAt(0);
        host.SetHovered(box);
        (LiftAt(1000) - rest).Should().Be(0, "the glide starts from where the box is drawn");
        (LiftAt(1050) - rest).Should().BeInRange(-1.99f, -0.01f, "halfway in time, the box is on its way up");
        (LiftAt(1100) - rest).Should().Be(-2, "settled once the transition's 100 ms are over");
    }

    /// <summary>A hovered box's custom shadows glide under a <c>Transition</c> over the shadow channel,
    /// as the browser glides the <c>box-shadow</c> list, where they used to snap (#508).</summary>
    [Fact]
    public void AHoverGlow_GlidesUnderTheBoxsTransition()
    {
        var box = new Box(new BoxStyle
        {
            Width = 40, Height = 40, Background = Fill,
            Shadows = [new ShadowSpec(0, 0, 24, 0, Glow)],
            Transition = new TransitionSpec(StyleChannels.Shadow, 100),
            Hover = new StyleDiff { Shadows = [new ShadowSpec(0, 0, 48, 0, Glow)] },
        });
        var host = new PhotonHost(box, PhotonTheme.Instance, TestSettings.Light, 40, 40);
        List<float> BlursAt(float timeMs)
        {
            var builder = new DisplayListBuilder();
            host.RenderFrame(builder, timeMs);
            return ShadowBlurs(builder.Build());
        }

        BlursAt(0).Should().Equal(24);
        host.SetHovered(box);
        BlursAt(1000).Should().Equal([24], "the glide starts from the glow that is drawn");
        BlursAt(1050).Single().Should().BeInRange(24.01f, 47.99f, "halfway in time, on its way");
        BlursAt(1100).Should().Equal([48], "settled after the transition's 100 ms");
    }

    /// <summary>A list that grows glides its new shadow in from nothing, and one that shrinks glides the
    /// shadow it lost out before it stops drawing it: CSS pads the shorter list with transparent ones.</summary>
    [Fact]
    public void AShadowTheHoverAdds_GlidesIn_AndGlidesOutWhenTheHoverEnds()
    {
        var box = new Box(new BoxStyle
        {
            Width = 40, Height = 40, Background = Fill,
            Shadows = [new ShadowSpec(0, 0, 24, 0, Glow)],
            Transition = new TransitionSpec(StyleChannels.Shadow, 100),
            Hover = new StyleDiff { Shadows = [new ShadowSpec(0, 0, 24, 0, Glow), new ShadowSpec(0, 4, 40, 0, Glow)] },
        });
        var host = new PhotonHost(box, PhotonTheme.Instance, TestSettings.Light, 40, 40);
        List<float> BlursAt(float timeMs)
        {
            var builder = new DisplayListBuilder();
            host.RenderFrame(builder, timeMs);
            return ShadowBlurs(builder.Build());
        }

        // The frame draws a list from its last to its first, so the first is on top.
        BlursAt(0).Should().Equal(24);
        host.SetHovered(box);
        BlursAt(1000).Should().Equal([24], "the new shadow starts from nothing, which draws nothing");
        var growing = BlursAt(1050);
        growing.Should().HaveCount(2, "halfway, the new shadow is on its way in");
        growing[0].Should().BeInRange(0.01f, 39.99f);
        growing[1].Should().Be(24);
        BlursAt(1100).Should().Equal([40, 24]);

        host.SetHovered(null);
        BlursAt(2000).Should().Equal([40, 24], "the glide out starts from what is drawn");
        BlursAt(2050).Should().HaveCount(2, "halfway, the shadow the list lost is still on its way out");
        BlursAt(2100).Should().Equal([24], "gone once it has glided out");
    }

    /// <summary>A shadow with no geometry is not a position: the web's list leaves it out and CSS pairs
    /// the shadows around it, so the one that draws glides into the hover's, rather than fading out
    /// while another grows beside it (#508, found by Copilot on #617).</summary>
    [Fact]
    public void AShadowWithNoGeometry_PairsWithNothingInTheGlide()
    {
        var box = new Box(new BoxStyle
        {
            Width = 40, Height = 40, Background = Fill,
            Shadows = [new ShadowSpec(0, 0, 0, 0, Glow), new ShadowSpec(0, 0, 4, 0, Glow)],
            Transition = new TransitionSpec(StyleChannels.Shadow, 100),
            Hover = new StyleDiff { Shadows = [new ShadowSpec(0, 0, 8, 0, Glow)] },
        });
        var host = new PhotonHost(box, PhotonTheme.Instance, TestSettings.Light, 40, 40);
        List<float> BlursAt(float timeMs)
        {
            var builder = new DisplayListBuilder();
            host.RenderFrame(builder, timeMs);
            return ShadowBlurs(builder.Build());
        }

        BlursAt(0).Should().Equal(4);
        host.SetHovered(box);
        BlursAt(1000).Should().Equal(4);
        var midway = BlursAt(1050);
        midway.Should().HaveCount(1, "one shadow on its way from 4 to 8, as the browser draws it");
        midway[0].Should().BeInRange(4.01f, 7.99f);
        BlursAt(1100).Should().Equal(8);
    }

    [Fact]
    public void AHoverTransform_ReplacesTheRestingOne()
    {
        var (rest, hovered) = RestAndHovered(new Box(new BoxStyle
        {
            Width = 40, Height = 40, Background = Fill,
            Transform = Transform2D.Rotate(90),
            Hover = new StyleDiff { Transform = Transform2D.Translate(0, -2) },
        }));

        FillOf(rest).Transform.M11.Should().BeApproximately(0, 1e-5f, "a quarter turn at rest");
        FillOf(hovered).Transform.M11.Should().BeApproximately(1, 1e-5f,
            "the hover's transform replaces the resting one, as a CSS rule replaces transform");
    }

    [Fact]
    public void AHoveredBox_RaisesItsElevation_AndKeepsItsGlow()
    {
        var (rest, hovered) = RestAndHovered(new Box(new BoxStyle
        {
            Width = 40, Height = 40, Background = Fill,
            Elevation = 1,
            Shadows = [new ShadowSpec(0, 0, 24, 0, Glow)],
            Hover = new StyleDiff { Elevation = 3 },
        }));

        ShadowBlurs(rest).Should().Equal(Level(1), 24);
        ShadowBlurs(hovered).Should().Equal(Level(3), 24);
    }

    [Fact]
    public void AHoversShadows_ReplaceTheBasesOwnWhole()
    {
        var (rest, hovered) = RestAndHovered(new Box(new BoxStyle
        {
            Width = 40, Height = 40, Background = Fill,
            Elevation = 1,
            Shadows = [new ShadowSpec(0, 0, 24, 0, Glow), new ShadowSpec(0, 2, 4, 0, Glow)],
            Hover = new StyleDiff { Shadows = [new ShadowSpec(0, 4, 32, 2, Glow)] },
        }));

        // Painted from the last to the first: the level under the box's own, its second under its first.
        ShadowBlurs(rest).Should().Equal(Level(1), 4, 24);
        ShadowBlurs(hovered).Should().Equal(Level(1), 32);
    }

    [Fact]
    public void AHoveredBox_FadesByItsHoverOpacity()
    {
        var (rest, hovered) = RestAndHovered(new Box(new BoxStyle
        {
            Width = 40, Height = 40, Background = Fill,
            Hover = new StyleDiff { Opacity = 0.5f },
        }));

        Count(rest, DrawCommandKind.BeginLayer).Should().Be(0);
        var layer = hovered.Commands.ToArray().Single(c => c.Kind == DrawCommandKind.BeginLayer);
        layer.StrokeWidth.Should().Be(0.5f, "the layer's alpha is the hover's opacity");
    }

    [Fact]
    public void AHoveredBox_BlursItsBackdrop()
    {
        var (rest, hovered) = RestAndHovered(new Box(new BoxStyle
        {
            Width = 40, Height = 40, Background = Fill,
            Hover = new StyleDiff { BackdropBlur = 8 },
        }));

        Count(rest, DrawCommandKind.BackdropBlur).Should().Be(0);
        Count(hovered, DrawCommandKind.BackdropBlur).Should().Be(1);
    }

    [Fact]
    public void AHoveredBox_PaintsItsHoverGradient()
    {
        var (rest, hovered) = RestAndHovered(new Box(new BoxStyle
        {
            Width = 40, Height = 40, Background = Fill,
            Hover = new StyleDiff { Background = Brush.Layered(Fill, Brush.Linear(GradientDirection.ToRight, Fill, Glow)) },
        }));

        rest.Commands.ToArray().Should().NotContain(c => c.Paint.Kind == PaintKind.LinearGradient);
        hovered.Commands.ToArray().Should().Contain(c => c.Paint.Kind == PaintKind.LinearGradient);
    }

    /// <summary>A shadow with no offset, blur or spread draws nothing; the web leaves it out of its
    /// list, where it was once a <c>none</c> that made CSS drop the whole declaration.</summary>
    [Fact]
    public void AShadowWithNoGeometry_IsNotDrawn()
    {
        var (rest, _) = RestAndHovered(new Box(new BoxStyle
        {
            Width = 40, Height = 40, Background = Fill,
            Shadows = [new ShadowSpec(0, 0, 0, 0, Glow), new ShadowSpec(0, 2, 4, 0, Glow)],
        }));

        ShadowBlurs(rest).Should().Equal(4);
    }

    /// <summary>The blur of Photon's level, which casts one shadow.</summary>
    private static float Level(int level) => PhotonTheme.Instance.Elevation(level).Single().Blur;

    private static List<Color> FillColors(DisplayList list)
    {
        var colors = new List<Color>();
        foreach (var command in list.Commands)
            if (command.Kind == DrawCommandKind.FillRRect)
                colors.Add(command.Paint.Color);
        return colors;
    }
}
