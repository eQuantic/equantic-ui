using eQuantic.UI.Components;
using eQuantic.UI.Material;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Engine;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// Material 3's checkbox, switch and slider as Photon draws them (#2998), each number from the token files
/// <see cref="MaterialTheme"/> names: read from the display list, the states through <see cref="Simulated"/>.
/// </summary>
public class MaterialSelectionControlsTests
{
    private static readonly IAppTheme M = MaterialTheme.Instance;
    private static MaterialColorRoles Roles => M.Value<MaterialColorRoles>();

    private static Color Light(ColorToken token) => token.Resolve(ThemeMode.Light, ContrastLevel.Standard);
    private static Color Primary => Light(M.Colors(Variant.Primary).Base);
    private static Color Error => Light(M.Colors(Variant.Destructive).Base);
    private static Color OnSurface(float opacity) => Light(M.TextPrimary.WithOpacity(opacity));

    /// <summary>In a row, where a control is as wide as its parts, or in a column that stretches it.</summary>
    private static DrawCommand[] Draw(VisualNode control, IAppTheme? theme = null, bool stretched = false)
    {
        var page = new Column(gap: 0) { Padding = EdgeInsets.All(40), Width = 300 };
        page.Add(stretched ? control : new Row { control });
        var builder = new DisplayListBuilder();
        PhotonRealizer.Realize(page, 300, 200, theme ?? M, TestSettings.Light, builder);
        return builder.Build().Commands.ToArray();
    }

    private static DrawCommand[] Fills(DrawCommand[] commands) =>
        commands.Where(c => c.Kind == DrawCommandKind.FillRRect).ToArray();

    // The first of a size: a control's part is painted before what stands on it, as a glyph as big as its box is.
    private static DrawCommand Sized(DrawCommand[] commands, float width, float height) =>
        Fills(commands).First(c => Math.Abs(c.Shape.Rect.Width - width) < 0.5f && Math.Abs(c.Shape.Rect.Height - height) < 0.5f);

    private static VisualNode As(SimulatedState state, VisualNode control) =>
        state == SimulatedState.None ? control : new Simulated(state, control);

    private static float CenterX(Rect r) => r.X + r.Width / 2;
    private static float CenterY(Rect r) => r.Y + r.Height / 2;

    [Theory]
    [InlineData(false, SimulatedState.None, 16, 16)]
    [InlineData(true, SimulatedState.None, 24, 36)]
    [InlineData(false, SimulatedState.Pressed, 28, 16)]
    [InlineData(true, SimulatedState.Pressed, 28, 36)]
    public void ASwitchsHandle_HasItsStatesSizeAboutOneCentre(bool on, SimulatedState state, float side, float centre)
    {
        var drawn = Draw(As(state, new Switch(on, () => { })));

        var track = Sized(drawn, 52, 32).Shape.Rect;
        track.Should().Be(Sized(Draw(new Switch(!on, () => { })), 52, 32).Shape.Rect, "the track stands still");
        var handle = Sized(drawn, side, side).Shape.Rect;
        CenterX(handle).Should().BeApproximately(track.X + centre, 0.5f);
        CenterY(handle).Should().BeApproximately(track.Y + 16, 0.5f);
    }

    /// <summary>A part anchored to the end of its control is at the control's end, not at the end of the column that
    /// stretches it (#3103).</summary>
    [Fact]
    public void ASwitchsHandle_AndAnAvatarsPresenceDot_StayOnTheirControl_InAColumnThatStretchesThem()
    {
        Draw(new Switch(true, () => { }), stretched: true).Should().Equal(Draw(new Switch(true, () => { })));

        var avatar = new Avatar(name: "Ada", status: PresenceStatus.Online);
        Fills(Draw(avatar, stretched: true)).Select(c => c.Shape.Rect).Should()
            .Equal(Fills(Draw(avatar)).Select(c => c.Shape.Rect));
    }

    [Fact]
    public void APhotonSwitch_KeepsItsHandleWhereAnInsetOfThreePutIt()
    {
        foreach (var (density, width, height, handle) in new[] { (false, 52f, 32f, 26f), (true, 44f, 26f, 20f) })
        {
            var theme = PhotonTheme.Instance;
            var builder = new DisplayListBuilder();
            PhotonRealizer.Realize(new Switch(true, () => { }), 300, 200, theme, TestSettings.Light, builder,
                density: density ? Density.Compact : Density.Comfortable);
            var drawn = builder.Build().Commands.ToArray();
            var track = Sized(drawn, width, height).Shape.Rect;
            var thumb = Sized(drawn, handle, handle).Shape.Rect;
            (thumb.X - track.X, thumb.Y - track.Y).Should().Be((width - handle - 3, 3f));
        }
    }

    [Fact]
    public void ACheckboxCheckedAndInError_IsFilledWithTheErrorColour()
    {
        Sized(Draw(new Checkbox(true, () => { })), 18, 18).Paint.Color.Should().Be(Primary);
        Sized(Draw(new Checkbox(true, () => { }) { Error = true }), 18, 18).Paint.Color.Should().Be(Error);
        Sized(Draw(new Checkbox(false, () => { }) { Indeterminate = true, Error = true }), 18, 18).Paint.Color
            .Should().Be(Error);

        var unchecked_ = Draw(new Checkbox(false, () => { }) { Error = true });
        Fills(unchecked_).Should().BeEmpty("an unchecked box in error is outlined alone");
        unchecked_.Single(c => c.Kind == DrawCommandKind.Border).Paint.Color.Should().Be(Error);
    }

    [Fact]
    public void AHoveredCheckbox_ShowsAStateLayerOf40AboutItsBox_AndMovesNothing()
    {
        var rest = Draw(new Checkbox(true, () => { }, "Terms"));
        var hovered = Draw(As(SimulatedState.Hovered, new Checkbox(true, () => { }, "Terms")));

        var box = Sized(hovered, 18, 18).Shape.Rect;
        box.Should().Be(Sized(rest, 18, 18).Shape.Rect);
        var layer = Sized(hovered, 40, 40);
        (layer.Shape.Rect.X, layer.Shape.Rect.Y).Should().Be((box.X - 11, box.Y - 11));
        layer.Paint.Color.Should().Be(Light(M.Colors(Variant.Primary).Base.WithOpacity(0.08f)));
        Array.IndexOf(hovered, layer).Should().BeGreaterThan(Array.IndexOf(hovered, Sized(hovered, 18, 18)),
            "a state layer covers its mark");
        Fills(rest).Should().NotContain(c => c.Shape.Rect.Width == 40, "a layer at rest paints nothing");
    }

    [Fact]
    public void ADisabledCheckbox_UnderAPointer_ShowsNoStateLayer()
    {
        var drawn = Draw(As(SimulatedState.Hovered, new Checkbox(true, () => { }) { Disabled = true }));

        Fills(drawn).Should().NotContain(c => c.Shape.Rect.Width == 40);
    }

    [Theory]
    [InlineData(false, 16)]
    [InlineData(true, 24)]
    public void ASwitchsStateLayer_IsAboutItsHandle(bool on, float side)
    {
        var drawn = Draw(As(SimulatedState.Hovered, new Switch(on, () => { })));

        var handle = Sized(drawn, side, side).Shape.Rect;
        var layer = Sized(drawn, 40, 40).Shape.Rect;
        CenterX(layer).Should().BeApproximately(CenterX(handle), 0.5f);
        CenterY(layer).Should().BeApproximately(CenterY(handle), 0.5f);
    }

    [Fact]
    public void ARadio_RingsTheChosenOptionInPrimaryOverADotOf10_InRowsOf48()
    {
        var drawn = Draw(new RadioGroup(["Card", "Cash"], 0, _ => { }));

        var rings = drawn.Where(c => c.Kind == DrawCommandKind.Border && Math.Abs(c.Shape.Rect.Width - 20) < 0.5f).ToArray();
        rings.Should().HaveCount(2);
        rings[0].Paint.Color.Should().Be(Primary);
        rings[1].Paint.Color.Should().Be(Light(M.TextSecondary));
        (rings[1].Shape.Rect.Y - rings[0].Shape.Rect.Y).Should().BeApproximately(48 + 4, 0.5f);
        var dot = Fills(drawn).Single(c => Math.Abs(c.Shape.Rect.Width - 10) < 0.5f).Shape.Rect;
        CenterX(dot).Should().BeApproximately(CenterX(rings[0].Shape.Rect), 0.5f);
        CenterY(dot).Should().BeApproximately(CenterY(rings[0].Shape.Rect), 0.5f);
    }

    [Fact]
    public void ASlider_IsTwoTracksOf16_ABarOfAHandle6FromEach_AndAStop4FromTheEnd()
    {
        var drawn = Draw(new Slider(0.5f, _ => { }));

        var handle = Sized(drawn, 4, 44).Shape.Rect;
        var tracks = Fills(drawn).Where(c => c.Shape.Rect.Height == 16).Select(c => c.Shape.Rect).OrderBy(r => r.X).ToArray();
        tracks.Should().HaveCount(2);
        (handle.X - tracks[0].Right).Should().BeApproximately(6, 0.5f);
        (tracks[1].X - handle.Right).Should().BeApproximately(6, 0.5f);
        var stop = Sized(drawn, 4, 4).Shape.Rect;
        (tracks[1].Right - stop.Right).Should().BeApproximately(4, 0.5f);
        CenterY(stop).Should().BeApproximately(CenterY(tracks[1]), 0.5f);
    }

    [Theory]
    [InlineData(SimulatedState.Pressed)]
    [InlineData(SimulatedState.Focused)]
    public void ASlidersHandle_NarrowsTo2AboutItsCentre(SimulatedState state)
    {
        var rest = Draw(new Slider(0.5f, _ => { }));
        var drawn = Draw(As(state, new Slider(0.5f, _ => { })));

        var narrowed = Sized(drawn, 2, 44).Shape.Rect;
        CenterX(narrowed).Should().BeApproximately(CenterX(Sized(rest, 4, 44).Shape.Rect), 0.5f);
        Fills(drawn).Where(c => c.Shape.Rect.Height == 16).Select(c => c.Shape.Rect)
            .Should().Equal(Fills(rest).Where(c => c.Shape.Rect.Height == 16).Select(c => c.Shape.Rect));
    }

    [Fact]
    public void ADisabledSlider_DimsEachPart_NotTheGroup()
    {
        var drawn = Draw(new Slider(0.5f, _ => { }) { Disabled = true });

        drawn.Should().NotContain(c => c.Kind == DrawCommandKind.BeginLayer, "Material dims no group");
        Sized(drawn, 4, 44).Paint.Color.Should().Be(OnSurface(0.38f));
    }

    [Fact]
    public void ADisabledSwitchThatIsOn_IsATrackOfOnSurfaceAt012UnderASurfaceHandle()
    {
        var drawn = Draw(new Switch(true, () => { }) { Disabled = true });

        Sized(drawn, 52, 32).Paint.Color.Should().Be(OnSurface(0.12f));
        Sized(drawn, 24, 24).Paint.Color.Should().Be(Light(M.Surface));
    }

    /// <summary>An empty disabled diff is a part drawn as at rest, where one that states none is dimmed (#2998, 2.5).</summary>
    [Fact]
    public void ADisabledPhotonSwitch_DimsItsTrackAndNotItsHandle()
    {
        var theme = PhotonTheme.Instance;
        var drawn = Draw(new Switch(true, () => { }) { Disabled = true }, theme);

        Sized(drawn, 52, 32).Paint.Color.Should().Be(Light(theme.Colors(Variant.Primary).Base.WithOpacity(theme.DisabledOpacity)));
        Sized(drawn, 26, 26).Paint.Color.Should().Be(Light(theme.Surface));
    }
}
