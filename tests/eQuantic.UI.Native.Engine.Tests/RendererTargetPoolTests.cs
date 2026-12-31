using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// The targets a frame draws its own passes into, a group's layer, a backdrop's content and the
/// levels of its blur, come from a pool the renderer keeps across frames (#1952). They were created
/// at the surface's size and disposed in every frame: 20.7 MB of allocation a frame for one layer on
/// a 2880 by 1800 window. The device here only counts, and records the order its passes and the
/// window's are begun and submitted in.
/// </summary>
public class RendererTargetPoolTests
{
    private sealed class CountingDevice : IRhiDevice
    {
        public int Created { get; private set; }
        public int Live { get; private set; }
        public List<string> Log { get; } = new();

        public IRhiRenderTarget CreateRenderTarget(int width, int height)
        {
            Created++;
            Live++;
            return new Target(this, width, height);
        }

        public IRhiTexture CreateTexture(TextureData data) => new Texture(data.Width, data.Height);

        public IRhiCommandList Begin(IRhiRenderTarget target, Color clearColor)
        {
            var pass = (Target)target;
            pass.Released.Should().BeFalse("a pass never draws into a released target");
            Log.Add($"begin {pass.Name}");
            return new Pass(this, pass.Name);
        }

        public void Dispose() { }

        internal sealed class Target(CountingDevice device, int width, int height) : IRhiRenderTarget
        {
            private static int _next;
            public string Name { get; } = $"target{++_next}";
            public bool Released { get; private set; }
            public int Width => width;
            public int Height => height;
            public void ReadPixelsSrgb(Span<byte> destinationRgba) { }

            public void Dispose()
            {
                Released.Should().BeFalse("a target is released once");
                Released = true;
                device.Live--;
            }
        }
    }

    private sealed class Texture(int width, int height) : IRhiTexture
    {
        public int Width => width;
        public int Height => height;
        public void Dispose() { }
    }

    private sealed class Pass(CountingDevice device, string name) : IRhiCommandList
    {
        public void SetPipeline(RhiPipelineKind kind) { }

        public void BindTexture(int slot, IRhiTexture texture, RhiFilter filter = RhiFilter.Nearest)
        {
            if (texture is CountingDevice.Target target)
                target.Released.Should().BeFalse("a pass never reads a released target");
        }

        public void Draw(in DrawUniforms uniforms, in RhiScissor scissor) { }
        public void Submit(bool waitUntilCompleted) => device.Log.Add($"submit {name} wait={waitUntilCompleted}");
        public void Dispose() { }
    }

    /// <summary>A window's frame: its own pass, logged where the device logs its passes.</summary>
    private sealed class Window(CountingDevice device, int width = 64, int height = 64) : IRhiFrameTarget
    {
        public int Width => width;
        public int Height => height;

        public IRhiCommandList Begin(Color clearColor)
        {
            device.Log.Add("begin window");
            return new Pass(device, "window");
        }

        public void Submit(IRhiCommandList commands) => commands.Submit(waitUntilCompleted: false);
    }

    private static DisplayList Layers(int nested = 1, int siblings = 1)
    {
        var builder = new DisplayListBuilder();
        builder.Clear(Color.White);
        for (var s = 0; s < siblings; s++)
        {
            for (var n = 0; n < nested; n++) builder.PushLayer(0.5f);
            builder.FillRect(new Rect(0, 0, 10, 10), Paint.Solid(Color.Black));
            for (var n = 0; n < nested; n++) builder.PopLayer();
        }
        return builder.Build();
    }

    private static DisplayList ABackdrop()
    {
        var builder = new DisplayListBuilder();
        builder.Clear(Color.White);
        builder.FillRect(new Rect(0, 0, 10, 10), Paint.Solid(Color.Black));
        builder.BackdropBlur(new RRect(new Rect(0, 0, 32, 32), new CornerRadii(0)), 8);
        builder.FillRect(new Rect(4, 4, 10, 10), Paint.Solid(Color.Black));
        return builder.Build();
    }

    private static DisplayList Nothing()
    {
        var builder = new DisplayListBuilder();
        builder.Clear(Color.White);
        return builder.Build();
    }

    /// <summary>A box's own blur (#2914) takes a target for what it draws, one for each level and one for the answer, of its
    /// own size: they come from the pool too, and a box that moves keeps them.</summary>
    [Fact]
    public void ABlurredLayerDrawnEveryFrame_KeepsItsTargets()
    {
        var device = new CountingDevice();
        using var renderer = new RhiRenderer(device);
        var created = new List<int>();

        for (var frame = 0; frame < 20; frame++)
        {
            var builder = new DisplayListBuilder();
            builder.Clear(Color.White);
            builder.PushLayer(1, 6);
            builder.FillRect(new Rect(200 + frame, 200, 40, 40), Paint.Solid(Color.Black));
            builder.PopLayer();
            renderer.Render(builder.Build(), new Window(device, 1000, 1000));
            created.Add(device.Created);
        }

        created[0].Should().Be(BlurKernel.Gaussian(6, 6).Levels + 2);
        created[^1].Should().Be(created[0], "a box that moves by a pixel draws into a target as large");
    }

    [Fact]
    public void ALayerDrawnEveryFrame_IsOneTarget()
    {
        var device = new CountingDevice();
        using var renderer = new RhiRenderer(device);

        for (var frame = 0; frame < 100; frame++) renderer.Render(Layers(), new Window(device));

        device.Created.Should().Be(1, "the layer's target is the pool's, kept from one frame to the next");
    }

    [Theory]
    [InlineData(2, 1, 2)]   // a layer inside a layer: both are held while the outer one draws
    [InlineData(1, 3, 3)]   // three layers side by side: each is held until the window composites it
    public void TheLayersOfAFrame_AreAsManyTargets_EveryFrame(int nested, int siblings, int targets)
    {
        var device = new CountingDevice();
        using var renderer = new RhiRenderer(device);

        for (var frame = 0; frame < 50; frame++) renderer.Render(Layers(nested, siblings), new Window(device));

        device.Created.Should().Be(targets);
    }

    [Fact]
    public void ABackdropDrawnEveryFrame_TakesItsTargetsFromThePool()
    {
        var device = new CountingDevice();
        using var renderer = new RhiRenderer(device);
        renderer.Render(ABackdrop(), new Window(device));
        var first = device.Created;

        for (var frame = 0; frame < 50; frame++) renderer.Render(ABackdrop(), new Window(device));

        first.Should().BeGreaterThan(2, "the content below the glass, its blur, and the blur's levels");
        device.Created.Should().Be(first, "every later frame draws into the targets the first one made");
    }

    /// <summary>
    /// The order the window path's last pass meets its layers in: every layer is submitted before the
    /// window's pass begins, so on a device that runs its submissions apart the window still reads a
    /// layer that is finished.
    /// </summary>
    [Fact]
    public void EveryLayer_IsSubmittedBeforeTheWindowsPassBegins()
    {
        var device = new CountingDevice();
        using var renderer = new RhiRenderer(device);

        renderer.Render(Layers(nested: 2, siblings: 2), new Window(device));

        var window = device.Log.IndexOf("begin window");
        window.Should().BeGreaterThan(0);
        var layers = device.Log.Take(window).Where(entry => entry.StartsWith("submit ")).ToList();
        layers.Should().HaveCount(4, "four layers, each submitted before the window's pass opens");
        foreach (var submit in layers)
            submit.Should().EndWith(" wait=True", "a layer is finished before the window's pass reads it");
        device.Log.Skip(window).Should().Equal("begin window", "submit window wait=False");
    }

    [Theory]
    [InlineData(RhiRenderer.RetainFrames, 1)]        // away for exactly as long as it is kept: still there
    [InlineData(RhiRenderer.RetainFrames + 1, 0)]    // one frame longer: released
    public void ATargetNoFrameRents_IsReleasedAsARasterIs(int framesAway, int live)
    {
        var device = new CountingDevice();
        using var renderer = new RhiRenderer(device);
        renderer.Render(Layers(), new Window(device));

        for (var frame = 0; frame < framesAway; frame++) renderer.Render(Nothing(), new Window(device));
        // A target is counted away at the start of the frame after one that left it out.
        renderer.Render(Nothing(), new Window(device));

        device.Live.Should().Be(live);
    }

    [Fact]
    public void AResize_ReleasesTheSizeItLeft()
    {
        var device = new CountingDevice();
        using var renderer = new RhiRenderer(device);

        // A window being resized: every frame a new size, each with its layer.
        for (var width = 64; width < 94; width++) renderer.Render(Layers(), new Window(device, width, 64));

        device.Live.Should().Be(1, "a resize holds one frame's targets, not thirty frames of sizes it has left");
    }

    [Fact]
    public void DisposingTheRenderer_ReleasesThePool()
    {
        var device = new CountingDevice();
        var renderer = new RhiRenderer(device);
        renderer.Render(Layers(nested: 2), new Window(device));
        renderer.Render(ABackdrop(), new Window(device));

        renderer.Dispose();

        device.Live.Should().Be(0);
    }

    [Fact]
    public void AReplayThatLeavesALayerOpen_IsRefusedByBuild()
    {
        var recorded = new DisplayListBuilder();
        recorded.PushLayer(0.5f);
        recorded.FillRect(new Rect(0, 0, 10, 10), Paint.Solid(Color.Black));
        recorded.PopLayer();
        var slice = recorded.PictureFrom(0).Commands[..^1];   // the layer's commands without its EndLayer

        var builder = new DisplayListBuilder();
        foreach (var command in slice) builder.Replay(command, Matrix2D.Identity);

        builder.Invoking(b => b.Build()).Should().Throw<InvalidOperationException>(
            "a replayed scope that never ends has no target the renderer could composite");
    }

    [Fact]
    public void AReplayedEndLayerWithNoLayerOpen_IsRefused_AndLeavesTheBuilderAsItWas()
    {
        var builder = new DisplayListBuilder();
        var end = new DrawCommand { Kind = DrawCommandKind.EndLayer };

        builder.Invoking(b => b.Replay(end, Matrix2D.Identity)).Should().Throw<InvalidOperationException>();
        builder.PushLayer(0.5f);

        builder.Invoking(b => b.Build()).Should().Throw<InvalidOperationException>(
            "the refused replay moved no count, so the layer pushed after it is still open");
    }

    [Fact]
    public void APopWithNoLayerOpen_IsRefused()
    {
        var builder = new DisplayListBuilder();

        var pop = () => builder.PopLayer();

        pop.Should().Throw<InvalidOperationException>(
            "a scope that ends before it begins has no target to composite from");
    }

    // ---- #2038: a layer nothing of which reaches the surface takes no target -------------------------------------

    private static readonly Paint Ink = Paint.Solid(Color.Black);

    private static DisplayList Scene(Action<DisplayListBuilder> compose)
    {
        var builder = new DisplayListBuilder();
        builder.Clear(Color.White);
        compose(builder);
        return builder.Build();
    }

    private static void Masked(DisplayListBuilder builder, Rect box, Action<DisplayListBuilder> content)
    {
        OpacityMaskLayerTests.PushMask(builder, new LinearOpacityGradient(90, [new(0, 1), new(1, 0)]), box);
        content(builder);
        builder.PopLayer();
    }

    private static void Group(DisplayListBuilder builder, Action<DisplayListBuilder> content)
    {
        builder.PushLayer(0.5f);
        content(builder);
        builder.PopLayer();
    }

    /// <summary>Each scene's layers are entirely past the 64 by 64 window, by the window's own reckoning of what
    /// a command paints: its shape under its transform, its stroke, its blur and its clip.</summary>
    public static TheoryData<string> PastTheSurface => new()
    {
        "a group below the window",
        "a masked box beyond its right edge",
        "a masked box whose content is on screen",
        "a group whose fill the clip cuts away",
        "a group moved off by its transform",
        "a group inside a group, both below the window",
        "a group holding only a backdrop",
        "an empty group",
    };

    private static DisplayList PastTheSurfaceScene(string name) => Scene(b =>
    {
        switch (name)
        {
            case "a group below the window":
                Group(b, g => g.FillRect(new Rect(0, 70, 64, 40), Ink));
                break;
            case "a masked box beyond its right edge":
                Masked(b, new Rect(80, 0, 40, 40), m => m.FillRect(new Rect(80, 0, 40, 40), Ink));
                break;
            case "a masked box whose content is on screen":
                // The mask's rect is past the edge: whatever the content, nothing of the layer shows.
                Masked(b, new Rect(0, 90, 40, 40), m => m.FillRect(new Rect(0, 0, 64, 64), Ink));
                break;
            case "a group whose fill the clip cuts away":
                b.PushClip(new RRect(new Rect(40, 40, 10, 10), new CornerRadii(0)));
                Group(b, g => g.FillRect(new Rect(0, 0, 20, 20), Ink));
                b.PopClip();
                break;
            case "a group moved off by its transform":
                b.PushTransform(Matrix2D.Translation(0, 200));
                Group(b, g => g.FillRect(new Rect(0, 0, 64, 64), Ink));
                b.Pop();
                break;
            case "a group inside a group, both below the window":
                Group(b, g => Group(g, inner => inner.FillRect(new Rect(0, 100, 64, 40), Ink)));
                break;
            case "a group holding only a backdrop":
                // Inside a layer a backdrop is fenced and draws nothing, on every renderer.
                Group(b, g => g.BackdropBlur(new RRect(new Rect(0, 0, 64, 64), new CornerRadii(0)), 8));
                break;
            case "an empty group":
                Group(b, _ => { });
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(name), name, "No scene of that name: it would test an empty frame.");
        }
    });

    [Theory]
    [MemberData(nameof(PastTheSurface))]
    public void ALayerPastTheSurface_TakesNoTarget_AndDrawsNothingOfIt(string name)
    {
        var device = new CountingDevice();
        using var renderer = new RhiRenderer(device);

        renderer.Render(PastTheSurfaceScene(name), new Window(device));

        device.Created.Should().Be(0, "nothing of the layer reaches the window, so it takes no target");
        device.Log.Should().Equal(["begin window", "submit window wait=False"], "and no pass of its own");
    }

    /// <summary>Each scene's layer has one part, sometimes a single pixel, on the 64 by 64 window.</summary>
    public static TheoryData<string> AcrossTheEdge => new()
    {
        "a group over the right edge",
        "a masked box over the bottom edge",
        "a group past the edge whose stroke reaches in",
        "a group past the edge whose shadow's blur reaches in",
        "a group past the edge but for part of the last column",
        "a group past the edge whose rotation brings it in",
        "a group past the edge whose stretched edge's ramp reaches in",
        "a group on screen holding one below the window",
    };

    private static DisplayList AcrossTheEdgeScene(string name) => Scene(b =>
    {
        switch (name)
        {
            case "a group over the right edge":
                Group(b, g => g.FillRect(new Rect(50, 0, 40, 40), Ink));
                break;
            case "a masked box over the bottom edge":
                Masked(b, new Rect(0, 50, 40, 40), m => m.FillRect(new Rect(0, 50, 40, 40), Ink));
                break;
            case "a group past the edge whose stroke reaches in":
                Group(b, g => g.StrokeRRect(new RRect(new Rect(66, 0, 20, 20), new CornerRadii(0)), 8, Ink));
                break;
            case "a group past the edge whose shadow's blur reaches in":
                Group(b, g => g.ShadowRRect(new RRect(new Rect(70, 0, 20, 20), new CornerRadii(0)), 0, 0, 16, 0, Color.Black));
                break;
            case "a group past the edge but for part of the last column":
                // Column 63's centre, 63.5, is 0.1 outside the fill, inside its half-pixel ramp: it paints that column at 40%.
                Group(b, g => g.FillRect(new Rect(63.6f, 0, 20, 20), Ink));
                break;
            case "a group past the edge whose rotation brings it in":
                b.PushTransform(Matrix2D.Rotation(MathF.PI / 4));
                Group(b, g => g.FillRect(new Rect(70, -20, 20, 20), Ink));
                b.Pop();
                break;
            case "a group past the edge whose stretched edge's ramp reaches in":
                // Stretched 16 times along x, the fill starts at device x 65. The Reference ramps an edge over half a
                // pixel at the AVERAGE scale, 4, which is two device pixels along x: column 63 is 0.094 local units
                // in, 0.375 at that scale, and paints at 12%.
                b.PushTransform(new Matrix2D(16, 0, 0, 1, 0, 0));
                Group(b, g => g.FillRect(new Rect(65f / 16, 0, 2, 20), Ink));
                b.Pop();
                break;
            case "a group on screen holding one below the window":
                Group(b, g =>
                {
                    g.FillRect(new Rect(0, 0, 10, 10), Ink);
                    Group(g, inner => inner.FillRect(new Rect(0, 100, 64, 40), Ink));
                });
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(name), name, "No scene of that name: it would test an empty frame.");
        }
    });

    [Theory]
    [MemberData(nameof(AcrossTheEdge))]
    public void ALayerAcrossTheEdge_StillTakesItsTarget(string name)
    {
        var device = new CountingDevice();
        using var renderer = new RhiRenderer(device);

        renderer.Render(AcrossTheEdgeScene(name), new Window(device));

        device.Created.Should().Be(1, "part of the layer reaches the window, and only the layer that does takes a target");
    }

    /// <summary>
    /// A presence exit replays a layer's recorded commands shifted by an offset (<see cref="DisplayListBuilder.Replay"/>).
    /// The commands carry the offset, so the layer that slides off the window stops taking a target the frame it is
    /// gone, and one that slides on takes it again.
    /// </summary>
    [Theory]
    [InlineData(0, 1)]
    [InlineData(70, 0)]
    [InlineData(-70, 0)]
    [InlineData(60, 1)]
    public void AReplayedLayer_IsReadWhereItsOffsetPutsIt(float offset, int targets)
    {
        var recorded = new DisplayListBuilder();
        recorded.PushLayer(0.5f);
        recorded.FillRect(new Rect(0, 0, 10, 10), Ink);
        recorded.PopLayer();
        var builder = new DisplayListBuilder();
        builder.Clear(Color.White);
        foreach (var command in recorded.PictureFrom(0).Commands) builder.Replay(command, Matrix2D.Translation(offset, 0));

        var device = new CountingDevice();
        using var renderer = new RhiRenderer(device);
        renderer.Render(builder.Build(), new Window(device));

        device.Created.Should().Be(targets);
    }

    [Fact]
    public void TheGoldenSceneOfLayersPastTheEdge_TakesATargetForEachLayerThatShows()
    {
        var device = new CountingDevice();
        using var renderer = new RhiRenderer(device);

        renderer.Render(Golden.GoldenScenes.Build("layers-across-and-past-the-edge"),
            new Window(device, Golden.GoldenScenes.Width, Golden.GoldenScenes.Height));

        device.Created.Should().Be(4,
            "the group over the right edge, the masked box over the bottom, the group whose shadow reaches in and the "
            + "group on screen; never the one it holds below the surface, nor the three past it");
    }
}
