using eQuantic.UI.Components;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Engine;
using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// The one order a selection control lays its sets in (#2998), read from the display list under themes that state each
/// set in a colour or a size of its own.
/// </summary>
public class SelectionControlSetsTests
{
    private static readonly PhotonTheme Photon = PhotonTheme.Instance;

    private static ThemeColor Role(Variant variant) => ThemeColor.Of(ColorRole.Base, variant);
    private static Color Light(Variant variant) =>
        Photon.Colors(variant).Base.Resolve(ThemeMode.Light, ContrastLevel.Standard);

    private static PartStyle Filled(Variant variant) => new() { Background = Role(variant) };

    private static DrawCommand[] Draw(VisualNode control, SelectionControlsTheme slot, Density density = Density.Comfortable)
    {
        var builder = new DisplayListBuilder();
        var row = new Row();
        row.Add(control);
        PhotonRealizer.Realize(row, 300, 200, Photon.With(selectionControls: slot), TestSettings.Light, builder,
            density: density);
        return builder.Build().Commands.ToArray();
    }

    private static DrawCommand[] Fills(DrawCommand[] commands, float side) => commands
        .Where(c => c.Kind == DrawCommandKind.FillRRect && Math.Abs(c.Shape.Rect.Width - side) < 0.5f)
        .ToArray();

    [Fact]
    public void AnIndeterminateCheckbox_TakesItsMixedSet_AndNotTheSelectedOne()
    {
        var slot = new SelectionControlsTheme
        {
            Checkbox = new()
            {
                Selected = new() { Box = Filled(Variant.Success) },
                Mixed = new() { Box = Filled(Variant.Warning) },
            },
        };

        Fills(Draw(new Checkbox(true, () => { }), slot), 22).Single().Paint.Color.Should().Be(Light(Variant.Success));
        Fills(Draw(new Checkbox(true, () => { }) { Indeterminate = true }, slot), 22).Single()
            .Paint.Color.Should().Be(Light(Variant.Warning), "checked and indeterminate is indeterminate");
        Fills(Draw(new Checkbox(false, () => { }) { Indeterminate = true }, slot), 22).Single()
            .Paint.Color.Should().Be(Light(Variant.Warning));
        Fills(Draw(new Checkbox(false, () => { }), slot), 22).Should().BeEmpty();
    }

    [Fact]
    public void ASelectedSetsPress_IsTheSwitchThatIsOns()
    {
        var slot = new SelectionControlsTheme
        {
            Switch = new() { Selected = new() { Handle = new() { Pressed = new PartDiff { Background = Role(Variant.Success) } } } },
        };
        Color Handle(bool on) => Fills(Draw(new Simulated(SimulatedState.Pressed, new Switch(on, () => { })), slot), 26)
            .Single().Paint.Color;

        Handle(true).Should().Be(Light(Variant.Success));
        Handle(false).Should().Be(Photon.Surface.Resolve(ThemeMode.Light, ContrastLevel.Standard));
    }

    [Fact]
    public void ANearerSizeAtRest_StandsOverAFartherCompactOne()
    {
        var style = new SelectionControlsTheme { Checkbox = new() { Rest = new() { Box = new() { Width = 30, Height = 30, Background = Role(Variant.Success) } } } };

        // A theme's With merges its slot into the one it derives from, so the farther layer here is the theme's.
        Fills(Draw(new Checkbox(false, () => { }) { Style = style }, new SelectionControlsTheme(), Density.Compact), 30)
            .Should().ContainSingle("the instance states a size and no compact one, which the theme's does not take back");
    }

    [Fact]
    public void ADisabledRadioGroupsTitle_IsAsAtRest_UnlessItsSetSaysOtherwise()
    {
        Color[] Title(PartStyle title) => Draw(
                new RadioGroup(["Card"], 0, _ => { }) { Title = new Text("Pay with"), Disabled = true },
                new SelectionControlsTheme { Radio = new() { Rest = new() { Title = title } } })
            .Where(c => c.Kind == DrawCommandKind.FillRRect).Select(c => c.Paint.Color).ToArray();

        Title(Filled(Variant.Success)).Should().Contain(Light(Variant.Success), "the heading was never dimmed");
        Title(Filled(Variant.Success) with { Disabled = new PartDiff { Background = Role(Variant.Warning) } })
            .Should().Contain(Light(Variant.Warning)).And.NotContain(Light(Variant.Success));
    }

    [Fact]
    public void ARadiosLabel_DrawsADisabledFill_ItStatesNowhereElse()
    {
        var slot = new SelectionControlsTheme
        {
            Radio = new() { Rest = new() { Label = new() { Disabled = new PartDiff { Background = Role(Variant.Success) } } } },
        };
        Color[] Drawn(bool disabled) => Draw(new RadioGroup(["Card"], 0, _ => { }) { Disabled = disabled }, slot)
            .Where(c => c.Kind == DrawCommandKind.FillRRect).Select(c => c.Paint.Color).ToArray();

        Drawn(true).Should().Contain(Light(Variant.Success));
        Drawn(false).Should().NotContain(Light(Variant.Success));
    }

    [Fact]
    public void ACheckboxsMark_DrawsADisabledFill_ItStatesNowhereElse()
    {
        var slot = new SelectionControlsTheme
        {
            Checkbox = new() { Rest = new() { Mark = new() { Disabled = new PartDiff { Background = Role(Variant.Success) } } } },
        };
        Color[] Drawn(bool disabled) => Draw(new Checkbox(true, () => { }) { Disabled = disabled }, slot)
            .Where(c => c.Kind == DrawCommandKind.FillRRect).Select(c => c.Paint.Color).ToArray();

        Drawn(true).Should().Contain(Light(Variant.Success));
        Drawn(false).Should().NotContain(Light(Variant.Success));
    }

    [Fact]
    public void ARadiosOptionContent_IsHandedTheLabelsIconSize()
    {
        var theme = Photon.With(selectionControls: new SelectionControlsTheme { Radio = new() { Rest = new() { Label = new() { IconSize = 28 } } } });
        var host = new PhotonHost(new RadioGroup(["Card"], -1, _ => { }) { OptionBuilder = _ => new Icon(Icons.Check) },
            theme, TestSettings.Light, 300, 200);

        static float? Side(LayoutNode node) =>
            node.Source is Icon ? node.Bounds.Width : node.Children.Select(Side).FirstOrDefault(side => side is not null);

        Side(host.RenderFrame(new DisplayListBuilder()).Root).Should().Be(28);
    }

    [Fact]
    public void ADisabledCheckboxsStateLayer_TakesItsDisabledLook()
    {
        var slot = new SelectionControlsTheme
        {
            Checkbox = new()
            {
                Rest = new() { StateLayer = new() { Width = 40, Height = 40, Disabled = new PartDiff { Background = Role(Variant.Success) } } },
            },
        };

        Fills(Draw(new Checkbox(false, () => { }) { Disabled = true }, slot), 40).Single()
            .Paint.Color.Should().Be(Light(Variant.Success));
    }

    [Fact]
    public void ADisabledSlider_IsDimmedAsOneGroup_UnderTheDefaultTheme()
    {
        int Layers(bool disabled) => Draw(new Slider(0.5f, _ => { }) { Disabled = disabled }, new SelectionControlsTheme())
            .Count(c => c.Kind == DrawCommandKind.BeginLayer);

        Layers(false).Should().Be(0);
        Layers(true).Should().Be(1, "the container states no disabled look, so the group is drawn faded as one");
    }

    [Fact]
    public void ADisabledSlidersContainer_TakesItsDisabledLook()
    {
        var slot = new SelectionControlsTheme
        {
            Slider = new() { Container = new() { Disabled = new PartDiff { Background = Role(Variant.Success) } } },
        };

        Draw(new Slider(0.5f, _ => { }) { Disabled = true }, slot)
            .Should().Contain(c => c.Kind == DrawCommandKind.FillRRect && c.Paint.Color == Light(Variant.Success));
    }

    [Fact]
    public void ASlidersHandle_UnderARealPress_TakesItsPressedLook()
    {
        var slot = new SelectionControlsTheme
        {
            Slider = new() { Handle = new() { Pressed = new PartDiff { Width = 40, Height = 40 } } },
        };
        var host = new PhotonHost(new Slider(0.5f, _ => { }), Photon.With(selectionControls: slot), TestSettings.Light, 300, 200);
        DrawCommand[] Frame()
        {
            var builder = new DisplayListBuilder();
            host.RenderFrame(builder);
            return builder.Build().Commands.ToArray();
        }
        var handle = Fills(Frame(), 24).Single().Shape.Rect;

        host.PressDown(handle.X + handle.Width / 2, handle.Y + handle.Height / 2);

        Fills(Frame(), 40).Should().ContainSingle("the handle stands in a control, which a press reaches");
    }

    [Fact]
    public void ARadiosNumbers_AreTheStylesOverTheThemes()
    {
        var theme = new SelectionControlsTheme { Radio = new() { RowHeight = 60, OptionGap = 8 } };
        var group = new RadioGroup(["Card", "Cash"], 0, _ => { },
            style: new SelectionControlsTheme { Radio = new() { RowHeight = 70 } });

        var dots = Draw(group, theme).Where(c => c.Kind == DrawCommandKind.Border && Math.Abs(c.Shape.Rect.Width - 22) < 0.5f)
            .Select(c => c.Shape.Rect.Y).ToArray();

        dots.Should().HaveCount(2);
        (dots[1] - dots[0]).Should().BeApproximately(78, 0.5f, "rows of the style's 70, the theme's 8 apart");
    }
}
