using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Engine;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// A host draws at its <see cref="PhotonHost.Settings"/>, and a change asks for what it needs (#499):
/// a frame always, and in it a build of the components that read a value of the frame that changed and
/// of no other. Photon draws every frame it is asked for, so each test asserts the ASK (the host wants a
/// frame, or does not) and counts the builds, never only the picture, which would come anyway.
/// </summary>
public class AHostDrawsAtItsSettingsTests
{
    private static readonly PhotonTheme Theme = PhotonTheme.Instance;

    private sealed class Log
    {
        public List<string> Entries { get; } = new();
    }

    /// <summary>Reads nothing of the frame.</summary>
    private sealed class Bystander(Log log) : StatelessComponent
    {
        public override VisualNode Build(ComponentContext context)
        {
            log.Entries.Add("bystander");
            return new Text("bystander", TypeRole.BodyM);
        }
    }

    /// <summary>Reads the request for less motion.</summary>
    private sealed class MotionReader(Log log) : StatelessComponent
    {
        public override VisualNode Build(ComponentContext context)
        {
            log.Entries.Add($"motion {context.ReducedMotion}");
            return new Text("motion", TypeRole.BodyM);
        }
    }

    /// <summary>Shows the mode, as a switch does.</summary>
    private sealed class ModeReader(Log log, string name = "mode") : StatelessComponent
    {
        public override VisualNode Build(ComponentContext context)
        {
            log.Entries.Add($"{name} {context.AppMode}");
            return new Text("mode", TypeRole.BodyM);
        }
    }

    /// <summary>Reads the theme, as nearly every component does.</summary>
    private sealed class ThemeReader(Log log) : StatelessComponent
    {
        public override VisualNode Build(ComponentContext context)
        {
            log.Entries.Add("theme");
            return new Text("theme", TypeRole.BodyM, context.Theme.TextMuted);
        }
    }

    /// <summary>Does something of the app's as it mounts, which is inside the frame that drew it first.</summary>
    private sealed class ActsOnMount(Action act) : StatefulComponent
    {
        protected override void OnMount() => act();

        public override VisualNode Build(ComponentContext context) => new Text("acts", TypeRole.BodyM);
    }

    /// <summary>Reads what a build can read of the person's settings.</summary>
    private sealed class SettingsReader(Log log) : StatelessComponent
    {
        public override VisualNode Build(ComponentContext context)
        {
            log.Entries.Add(FormattableString.Invariant($"motion {context.ReducedMotion} scale {context.TypeScale.Factor}"));
            return new Text("settings", TypeRole.BodyM);
        }
    }

    private static Box Fill() => new(new BoxStyle { Width = 60, Height = 30, Background = Theme.Colors(Variant.Primary).Base });

    private static Color[] Fills(DisplayListBuilder builder) =>
        builder.Build().Commands.ToArray().Where(command => command.Kind == DrawCommandKind.FillRRect)
            .Select(command => command.Paint.Color).ToArray();

    [Fact]
    public void AChangeOfMode_WantsAFrame_PaintsTheOtherLegs_AndBuildsNoComponent()
    {
        var log = new Log();
        var host = new PhotonHost(new Column { new Bystander(log), Fill() }, Theme, TestSettings.Light, 300, 200);
        host.RenderFrame(new DisplayListBuilder());
        host.NeedsRender.Should().BeFalse("nothing asked for a frame after the first");
        log.Entries.Clear();

        host.Settings = host.Settings with { Mode = ThemeMode.Dark };

        host.NeedsRender.Should().BeTrue("the next frame paints in the other mode, and the shell draws only when asked");
        var builder = new DisplayListBuilder();
        host.RenderFrame(builder);
        Fills(builder).Should().Contain(Theme.Colors(Variant.Primary).Base.Dark).And
            .NotContain(Theme.Colors(Variant.Primary).Base.Light);
        log.Entries.Should().BeEmpty("a colour is a token the frame resolves when it paints, so no build needs the mode for one");
    }

    /// <summary>
    /// What shows the mode builds when it moves, and nothing else (#2613): the readers of the theme, which are nearly
    /// every component, read colors that hold both modes already. The mode is the app's wherever its reader stands.
    /// </summary>
    [Fact]
    public void AChangeOfMode_BuildsWhatShowsIt_AndNoReaderOfTheTheme()
    {
        var log = new Log();
        var host = new PhotonHost(new Column
        {
            new ModeReader(log), new ThemeReader(log), new Bystander(log),
            new Theme(new PhotonTheme(), new ModeReader(log, "themed")),
            new InFlow(new ModeReader(log, "in flow")),
        }, Theme, TestSettings.Light, 300, 200);
        host.RenderFrame(new DisplayListBuilder());
        log.Entries.Should().BeEquivalentTo("mode Light", "theme", "bystander", "themed Light", "in flow Light");
        log.Entries.Clear();

        host.Settings = host.Settings with { Mode = ThemeMode.Dark };
        host.RenderFrame(new DisplayListBuilder());

        log.Entries.Should().BeEquivalentTo("mode Dark", "themed Dark", "in flow Dark");
    }

    /// <summary>
    /// An app that keeps the mode itself applies it as its screen mounts (#2613): the frame that mounted it drew the
    /// system's, so the next one is wanted, once. The end of a frame wrote over the request, and the window stayed in
    /// the mode the app had left until the person touched it.
    /// </summary>
    [Fact]
    public void AModeAppliedAsAComponentMounts_IsDrawnByTheNextFrame()
    {
        var log = new Log();
        PhotonHost host = null!;
        host = new PhotonHost(new Column
        {
            new ActsOnMount(() => host.Settings = host.Settings with { Mode = ThemeMode.Dark }), new ModeReader(log), Fill(),
        }, Theme, TestSettings.Light, 300, 200);
        host.RenderFrame(new DisplayListBuilder());
        log.Entries.Should().Equal("mode Light");
        log.Entries.Clear();

        host.NeedsRender.Should().BeTrue("the frame drew light, and the app is dark since");
        var builder = new DisplayListBuilder();
        host.RenderFrame(builder);

        Fills(builder).Should().Contain(Theme.Colors(Variant.Primary).Base.Dark);
        log.Entries.Should().Equal("mode Dark");
        host.NeedsRender.Should().BeFalse("the frame drew what the host holds");
    }

    /// <summary>What a language applied as a screen mounts asks for: every build again, in the next frame.</summary>
    [Fact]
    public void ARebuildAskedForAsAComponentMounts_IsDoneByTheNextFrame()
    {
        var log = new Log();
        PhotonHost host = null!;
        host = new PhotonHost(new Column { new ActsOnMount(() => host.Invalidate()), new Bystander(log) },
            Theme, TestSettings.Light, 300, 200);
        host.RenderFrame(new DisplayListBuilder());
        log.Entries.Clear();

        host.NeedsRender.Should().BeTrue();
        host.RenderFrame(new DisplayListBuilder());

        log.Entries.Should().Equal("bystander");
        host.NeedsRender.Should().BeFalse();
    }

    [Fact]
    public void AChangeOfAnotherSetting_DoesNotBuildWhatShowsTheMode()
    {
        var log = new Log();
        var host = new PhotonHost(new Column { new ModeReader(log), new MotionReader(log) }, Theme, TestSettings.Light, 300, 200);
        host.RenderFrame(new DisplayListBuilder());
        log.Entries.Clear();

        host.Settings = host.Settings with { ReducedMotion = true, Contrast = ContrastLevel.More };
        host.RenderFrame(new DisplayListBuilder());

        log.Entries.Should().Equal("motion True");
    }

    [Fact]
    public void AChangeOfContrast_WantsAFrame_AndBuildsNoComponent()
    {
        var log = new Log();
        var host = new PhotonHost(new Column { new Bystander(log), Fill() }, Theme, TestSettings.Dark, 300, 200);
        host.RenderFrame(new DisplayListBuilder());
        log.Entries.Clear();

        host.Settings = host.Settings with { Contrast = ContrastLevel.More };

        host.NeedsRender.Should().BeTrue();
        var builder = new DisplayListBuilder();
        host.RenderFrame(builder);
        Fills(builder).Should().Contain(Theme.Colors(Variant.Primary).Base.MoreDark);
        log.Entries.Should().BeEmpty("no build can read the contrast");
    }

    [Fact]
    public void TheSameSettingsAgain_WantNoFrame()
    {
        var host = new PhotonHost(new Column { Fill() }, Theme, TestSettings.Light, 300, 200);
        host.RenderFrame(new DisplayListBuilder());

        host.Settings = new SystemSettings
        {
            Mode = ThemeMode.Light, Contrast = ContrastLevel.Standard, ReducedMotion = false, TypeScale = TypeScale.None,
        };

        host.NeedsRender.Should().BeFalse("a record equal to the one the host holds changes nothing a frame draws");
    }

    [Fact]
    public void LessMotion_BuildsTheReaderAgain_AndNotItsNeighbour()
    {
        var log = new Log();
        var host = new PhotonHost(new Column { new MotionReader(log), new Bystander(log) }, Theme, TestSettings.Light, 300, 200);
        host.RenderFrame(new DisplayListBuilder());
        log.Entries.Should().Equal("motion False", "bystander");
        log.Entries.Clear();

        host.Settings = host.Settings with { ReducedMotion = true };

        host.NeedsRender.Should().BeTrue();
        host.RenderFrame(new DisplayListBuilder());
        log.Entries.Should().Equal(["motion True"], "the reader builds with the new answer, and the bystander read nothing");
    }

    [Fact]
    public void ALargerTypeScale_BuildsTheReaderAgain_AndNotItsNeighbour()
    {
        var log = new Log();
        var host = new PhotonHost(new Column { new SettingsReader(log), new Bystander(log) }, Theme, TestSettings.Light, 300, 200);
        host.RenderFrame(new DisplayListBuilder());
        log.Entries.Clear();

        host.Settings = host.Settings with { TypeScale = TypeScale.Proportional(1.3f) };

        host.NeedsRender.Should().BeTrue();
        host.RenderFrame(new DisplayListBuilder());
        log.Entries.Should().Equal(["motion False scale 1.3"]);
    }

    /// <summary>The record a host is built with is what its first frame draws at, every member of it.</summary>
    [Fact]
    public void AHostBuiltByHand_DrawsItsFirstFrameAtEveryMember()
    {
        var log = new Log();
        var settings = new SystemSettings
        {
            Mode = ThemeMode.Dark, Contrast = ContrastLevel.More, ReducedMotion = true, TypeScale = TypeScale.Proportional(1.3f),
        };
        var host = new PhotonHost(new Column { new SettingsReader(log), Fill() }, Theme, settings, 400, 300);
        var builder = new DisplayListBuilder();
        host.RenderFrame(builder);

        log.Entries.Should().Equal("motion True scale 1.3");
        Fills(builder).Should().Contain(Theme.Colors(Variant.Primary).Base.MoreDark, "the dark leg at More");
    }
}
