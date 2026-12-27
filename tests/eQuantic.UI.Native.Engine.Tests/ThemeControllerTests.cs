using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Engine;
using eQuantic.UI.Native.Hosting;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// The light/dark hand (<see cref="IThemeController"/>): a component calls Apply, the HOST's next
/// frame paints the same tree against the other palette. The controller exists before the window
/// does, so the sink attaches late, and what was applied before it is handed over with it.
/// </summary>
public class ThemeControllerTests
{
    [Fact]
    public void Apply_FlipsTheHostsPalette_OnTheNextFrame()
    {
        var host = new PhotonHost(new Primitives.Box(new BoxStyle { Width = SizeValue.Fill, Height = 10 }),
            PhotonTheme.Instance, TestSettings.Light, 100, 50);
        var controller = new PhotonThemeController();
        controller.Attach(new SystemSettingsFollower(host, TestSettings.Light, chosen: null).Choose);

        var lightBuilder = new DisplayListBuilder();
        host.RenderFrame(lightBuilder);
        var lightFrame = lightBuilder.Build();
        lightFrame.Commands[0].Kind.Should().Be(DrawCommandKind.Clear);
        var light = lightFrame.Commands[0].Paint;

        controller.Apply(ThemeMode.Dark);
        host.NeedsRender.Should().BeTrue("Apply invalidates — the flip must not wait for other input");

        var darkBuilder = new DisplayListBuilder();
        host.RenderFrame(darkBuilder);
        var dark = darkBuilder.Build().Commands[0].Paint;

        dark.Should().NotBe(light, "the background token resolves per mode, and the clear is the background");
    }

    [Fact]
    public void WhatWasAppliedBeforeTheWindow_IsHandedToItWhenItAttaches()
    {
        var controller = new PhotonThemeController();
        controller.Apply(ThemeMode.Dark);
        var chosen = new List<ThemeMode?>();

        controller.Attach(chosen.Add);
        controller.Apply(null);

        chosen.Should().Equal(ThemeMode.Dark, null);
    }

    [Fact]
    public void AControllerNothingWasAppliedTo_ChoosesNothingWhenItAttaches()
    {
        var chosen = new List<ThemeMode?>();

        new PhotonThemeController().Attach(chosen.Add);

        chosen.Should().BeEmpty("the window keeps the mode it opened with");
    }
}
