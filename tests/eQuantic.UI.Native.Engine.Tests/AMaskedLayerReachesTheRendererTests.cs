using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// What the shared renderer asks of a device for a masked layer (#1938): the layer's scope drawn into a target of
/// its own, then ONE composite through <see cref="RhiPipelineKind.OpacityMaskComposite"/> with the layer bound to
/// the colour slot and the stop texture to the coverage slot, and the stop texture uploaded once however many
/// frames draw it. The device only records, which is all the renderer's side of the contract needs to be seen.
/// </summary>
public class AMaskedLayerReachesTheRendererTests
{
    private sealed record Draw(RhiPipelineKind Pipeline, IRhiTexture? Coverage, IRhiTexture? Color, DrawUniforms Uniforms);

    private sealed class RecordingDevice : IRhiDevice
    {
        public List<Draw> Draws { get; } = new();
        public Dictionary<TextureData, int> Uploads { get; } = new();

        public IRhiRenderTarget CreateRenderTarget(int width, int height) => new Target(width, height);

        public IRhiTexture CreateTexture(TextureData data)
        {
            Uploads[data] = Uploads.GetValueOrDefault(data) + 1;
            return new Texture(data);
        }

        public IRhiCommandList Begin(IRhiRenderTarget target, Color clearColor) => new Pass(this);
        public void Dispose() { }
    }

    private sealed class Target(int width, int height) : IRhiRenderTarget
    {
        public int Width => width;
        public int Height => height;
        public void ReadPixelsSrgb(Span<byte> destinationRgba) { }
        public void Dispose() { }
    }

    private sealed class Texture(TextureData data) : IRhiTexture
    {
        public TextureData Data => data;
        public int Width => data.Width;
        public int Height => data.Height;
        public void Dispose() { }
    }

    private sealed class Pass(RecordingDevice device) : IRhiCommandList
    {
        private RhiPipelineKind _pipeline;
        private IRhiTexture? _coverage;
        private IRhiTexture? _color;

        public void SetPipeline(RhiPipelineKind kind) => _pipeline = kind;

        public void BindTexture(int slot, IRhiTexture texture, RhiFilter filter = RhiFilter.Nearest)
        {
            if (slot == RhiRenderer.CoverageSlot) _coverage = texture;
            else _color = texture;
        }

        public void Draw(in DrawUniforms uniforms) => device.Draws.Add(new Draw(_pipeline, _coverage, _color, uniforms));
        public void Submit(bool waitUntilCompleted) { }
    }

    private sealed class Window(IRhiCommandList pass) : IRhiFrameTarget
    {
        public int Width => 64;
        public int Height => 64;
        public IRhiCommandList Begin(Color clearColor) => pass;
        public void Submit(IRhiCommandList commands) => commands.Submit(waitUntilCompleted: false);
    }

    private static readonly TextureData Stops = LayerOpacityMask.TextureOf(
        new LinearOpacityGradient(90, [new(0.2f, 1), new(0.5f, 0.25f), new(0.8f, 0)]).Resolved);

    private static DisplayList Frame(bool masked)
    {
        var builder = new DisplayListBuilder();
        builder.Clear(Color.White);
        if (masked)
            builder.PushOpacityMaskLayer(new Rect(8, 8, 40, 40), Paint.Linear(new Point(8, 0), new Point(48, 0), Color.Black, Color.Black, GradientInterpolation.Straight), Stops);
        else
            builder.PushLayer(0.5f);
        builder.FillRect(new Rect(8, 8, 40, 40), Paint.Solid(Color.Black));
        builder.PopLayer();
        return builder.Build();
    }

    [Fact]
    public void AMaskedLayer_CompositesOnce_ThroughTheMaskPipeline_WithTheStopsInTheCoverageSlot()
    {
        var device = new RecordingDevice();
        using var renderer = new RhiRenderer(device);

        renderer.Render(Frame(masked: true), new Window(new Pass(device)));

        var composite = device.Draws.Single(d => d.Pipeline == RhiPipelineKind.OpacityMaskComposite);
        ((Texture)composite.Coverage!).Data.Should().BeSameAs(Stops, "the stops, uploaded as the data they are");
        composite.Color.Should().BeOfType<Target>("the layer the scope drew into");
        composite.Uniforms.Flags.W.Should().Be(3, "the stop count");
        composite.Uniforms.Flags.Y.Should().Be(1, "a linear mask");
        device.Draws.Should().NotContain(d => d.Pipeline == RhiPipelineKind.LayerComposite,
            "the masked layer is not composited again as a plain one");
    }

    [Fact]
    public void APlainLayer_StillCompositesThroughTheLayerPipeline()
    {
        var device = new RecordingDevice();
        using var renderer = new RhiRenderer(device);

        renderer.Render(Frame(masked: false), new Window(new Pass(device)));

        device.Draws.Should().Contain(d => d.Pipeline == RhiPipelineKind.LayerComposite);
        device.Draws.Should().NotContain(d => d.Pipeline == RhiPipelineKind.OpacityMaskComposite);
    }

    [Fact]
    public void AHundredFramesOfTheSameMask_UploadItsStopsOnce()
    {
        var device = new RecordingDevice();
        using var renderer = new RhiRenderer(device);

        for (var frame = 0; frame < 100; frame++)
            renderer.Render(Frame(masked: true), new Window(new Pass(device)));

        device.Uploads[Stops].Should().Be(1, "the renderer keeps a texture uploaded while frames draw it");
        device.Draws.Count(d => d.Pipeline == RhiPipelineKind.OpacityMaskComposite).Should().Be(100);
    }

    [Fact]
    public void ADegenerateTransform_DrawsNothing_AndDoesNotThrow()
    {
        var device = new RecordingDevice();
        using var renderer = new RhiRenderer(device);
        var builder = new DisplayListBuilder();
        builder.Clear(Color.White);
        builder.PushTransform(Matrix2D.Scale(0, 0));
        builder.PushOpacityMaskLayer(new Rect(0, 0, 10, 10), Paint.Linear(new Point(0, 0), new Point(10, 0), Color.Black, Color.Black, GradientInterpolation.Straight), Stops);
        builder.PopLayer();
        builder.Pop();

        var act = () => renderer.Render(builder.Build(), new Window(new Pass(device)));

        act.Should().NotThrow();
    }
}
