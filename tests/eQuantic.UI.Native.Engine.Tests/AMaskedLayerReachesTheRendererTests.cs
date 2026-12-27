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

        public void Draw(in DrawUniforms uniforms, in RhiScissor scissor) => device.Draws.Add(new Draw(_pipeline, _coverage, _color, uniforms));
        public void Submit(bool waitUntilCompleted) { }
        public void Dispose() { }
    }

    private sealed class Window(IRhiCommandList pass) : IRhiFrameTarget
    {
        public int Width => 64;
        public int Height => 64;
        public IRhiCommandList Begin(Color clearColor) => pass;
        public void Submit(IRhiCommandList commands) => commands.Submit(waitUntilCompleted: false);
    }

    private static readonly TextureData Stops = new MaskStops(new LinearOpacityGradient(90, [new(0.2f, 1), new(0.5f, 0.25f), new(0.8f, 0)]).Resolved).Texture();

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
        device.Draws.Should().BeEmpty("a singular transform cannot invert the mask's local space, so nothing composites");
    }

    /// <summary>A masked layer whose begin carries what <paramref name="spoil"/> makes of it, over a black square.</summary>
    private static DisplayList Spoiled(Func<DrawCommand, DrawCommand> spoil)
    {
        var frame = Frame(masked: true);
        var commands = frame.Commands.ToArray();
        var begin = Array.FindIndex(commands, command => command.OpacityMask is not null);
        commands[begin] = spoil(commands[begin]);
        return new DisplayList(commands, frame.Textures.ToArray());
    }

    public static TheoryData<string> Undrawable => new()
    {
        "a rect of no width", "a rect of negative height", "a centre that is not a number", "an end that is infinite",
        "an alpha that is not a number", "a rect that is not a number", "a transform that is not a number",
    };

    private static DrawCommand Spoil(DrawCommand begin, string how) => how switch
    {
        "a rect of no width" => begin with { Shape = new RRect(new Rect(8, 8, 0, 40)) },
        "a rect of negative height" => begin with { Shape = new RRect(new Rect(8, 8, 40, -4)) },
        "a centre that is not a number" => begin with { Paint = begin.Paint with { GradientStart = new Point(float.NaN, 0) } },
        "an end that is infinite" => begin with { Paint = begin.Paint with { GradientEnd = new Point(float.PositiveInfinity, 0) } },
        "an alpha that is not a number" => begin with { StrokeWidth = float.NaN },
        "a rect that is not a number" => begin with { Shape = new RRect(new Rect(float.NaN, 8, 40, 40)) },
        "a transform that is not a number" => begin with { Transform = Matrix2D.Translation(float.NaN, 0) },
        _ => throw new ArgumentOutOfRangeException(nameof(how)),
    };

    /// <summary>
    /// A mask with no area, or a number in it that is not one, composites NOTHING, on the GPU and on the Reference
    /// backend alike: the renderer asks no shader for it, so the shader's NaN guards, which Metal's fast math may fold
    /// away, are never what decides, and the Reference, which read a geometry that is not a number as "past the last
    /// stop" and a rect of no area as nothing, agrees with it. A rect of no width once reached the shader, which drew
    /// a fringe of one pixel along the line where the Reference drew nothing.
    /// </summary>
    [Theory]
    [MemberData(nameof(Undrawable))]
    public void AMaskTheTargetsCannotDraw_ReachesNoShader_AndTheReferenceDrawsNothingOfIt(string how)
    {
        var frame = Spoiled(begin => Spoil(begin, how));
        var device = new RecordingDevice();
        using var renderer = new RhiRenderer(device);

        renderer.Render(frame, new Window(new Pass(device)));

        device.Draws.Should().NotContain(d => d.Pipeline == RhiPipelineKind.OpacityMaskComposite, $"{how} draws nothing on the GPU");
        DrawUniforms.TryBuildOpacityMask(frame.Commands[Array.FindIndex(frame.Commands.ToArray(), c => c.OpacityMask is not null)],
            Stops, out _).Should().BeFalse();

        using var reference = new Reference.ReferenceBackend();
        using var surface = reference.CreateSurface(64, 64);
        reference.Render(frame, surface);
        var pixels = new byte[64 * 64 * 4];
        surface.ReadPixelsSrgb(pixels);
        pixels.Chunk(4).Should().OnlyContain(pixel => pixel[0] == 255 && pixel[1] == 255 && pixel[2] == 255,
            $"{how} composites nothing over the white ground on the Reference either");
    }

    [Fact]
    public void TheShaderBlock_IsRefused_ForACommandThatIsNoMaskedLayer()
    {
        var plain = Frame(masked: false).Commands[1];

        DrawUniforms.TryBuildOpacityMask(plain, Stops, out _).Should().BeFalse("a plain layer carries no mask to pack");
    }
}
