using eQuantic.UI.Native.Engine.Reference;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// What the shared renderer asks of a device for a command (#2608): a draw bounded by the pixels the command can
/// reach. Every draw of a GPU pass is a fullscreen triangle, so a draw with no bound shaded the whole surface whatever
/// it painted, and a thousand 4 by 4 fills cost a thousand passes over 2560 by 1600 pixels. A device only records here,
/// which is all the renderer's side of the contract needs to be seen: a draw without its scissor cannot be expressed
/// (<see cref="IRhiCommandList.Draw"/> takes it), so these tests read WHAT the renderer hands as one.
/// </summary>
public class ADrawShadesOnlyWhatItCanReachTests
{
    private sealed record Draw(RhiPipelineKind Pipeline, RhiScissor Scissor);

    private sealed class RecordingDevice : IRhiDevice
    {
        public List<Draw> Draws { get; } = new();

        public IRhiRenderTarget CreateRenderTarget(int width, int height) => new Target(width, height);
        public IRhiTexture CreateTexture(TextureData data) => new Texture(data);
        public IRhiCommandList Begin(IRhiRenderTarget target, Color clearColor) => new Pass(this, target.Width, target.Height);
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
        public int Width => data.Width;
        public int Height => data.Height;
        public void Dispose() { }
    }

    /// <summary>A pass that refuses what the real ones would: a rectangle with no pixel, or one outside the target.</summary>
    private sealed class Pass(RecordingDevice device, int width, int height) : IRhiCommandList
    {
        private RhiPipelineKind _pipeline;

        public void SetPipeline(RhiPipelineKind kind) => _pipeline = kind;
        public void BindTexture(int slot, IRhiTexture texture, RhiFilter filter = RhiFilter.Nearest) { }

        public void Draw(in DrawUniforms uniforms, in RhiScissor scissor)
        {
            scissor.IsEmpty.Should().BeFalse("the renderer draws nothing for a command that reaches no pixel");
            (scissor.X >= 0 && scissor.Y >= 0 && scissor.X + scissor.Width <= width && scissor.Y + scissor.Height <= height)
                .Should().BeTrue($"{scissor} lies inside the {width} by {height} target, which Metal and Vulkan require");
            device.Draws.Add(new Draw(_pipeline, scissor));
        }

        public void Submit(bool waitUntilCompleted) { }
        public void Dispose() { }
    }

    private sealed class Window(RecordingDevice device, int width, int height) : IRhiFrameTarget
    {
        public int Width => width;
        public int Height => height;
        public IRhiCommandList Begin(Color clearColor) => new Pass(device, width, height);
        public void Submit(IRhiCommandList commands) => commands.Submit(waitUntilCompleted: false);
    }

    private static List<Draw> Drawn(DisplayList frame, int width, int height)
    {
        var device = new RecordingDevice();
        using var renderer = new RhiRenderer(device);
        renderer.Render(frame, new Window(device, width, height));
        return device.Draws;
    }

    private static DisplayList Frame(Action<DisplayListBuilder> compose)
    {
        var builder = new DisplayListBuilder();
        builder.Clear(Color.White);
        compose(builder);
        return builder.Build();
    }

    private static bool Holds(RhiScissor scissor, int x, int y) =>
        x >= scissor.X && x < scissor.X + scissor.Width && y >= scissor.Y && y < scissor.Y + scissor.Height;

    private static int Right(RhiScissor scissor) => scissor.X + scissor.Width;
    private static int Bottom(RhiScissor scissor) => scissor.Y + scissor.Height;

    private static readonly Paint Ink = Paint.Solid(Color.Black);

    [Fact]
    public void ASmallFill_OnALargeSurface_IsDrawnInAScissorAroundIt()
    {
        var draws = Drawn(Frame(b => b.FillRRect(new RRect(new Rect(8, 8, 4, 4)), Ink)), 2560, 1600);

        var draw = draws.Should().ContainSingle().Subject;
        Holds(draw.Scissor, 8, 8).Should().BeTrue();
        Holds(draw.Scissor, 11, 11).Should().BeTrue();
        draw.Scissor.Width.Should().BeLessThanOrEqualTo(8, "the square's own pixels and the ring its edge's anti-aliasing reaches");
        draw.Scissor.Height.Should().BeLessThanOrEqualTo(8);
    }

    [Fact]
    public void AThousandSmallFills_AreEachDrawnInAScissorOfTheirOwn_OnAnySurface()
    {
        var frame = Frame(b =>
        {
            for (var i = 0; i < 1000; i++)
                b.FillRRect(new RRect(new Rect(8 + (i % 40) * 12, 8 + (i / 40) * 12, 4, 4)), Ink);
        });

        foreach (var (width, height) in new[] { (640, 400), (2560, 1600) })
        {
            var draws = Drawn(frame, width, height);

            draws.Should().HaveCount(1000);
            draws.Should().OnlyContain(d => d.Scissor.Width <= 8 && d.Scissor.Height <= 8,
                $"a fill of a 4 by 4 square shades about 64 pixels, never the {width * height} of a {width} by {height} surface");
        }
    }

    [Fact]
    public void ACommandBelowTheSurface_IsNotDrawn_AndOneAcrossItsEdgeIsCutToIt()
    {
        var draws = Drawn(Frame(b =>
        {
            b.FillRRect(new RRect(new Rect(10, 130, 20, 20)), Ink);   // wholly below a 100-high surface
            b.FillRRect(new RRect(new Rect(-10, 90, 40, 40)), Ink);   // across its left and bottom edges
        }), 200, 100);

        var draw = draws.Should().ContainSingle("the first command reaches no pixel").Subject;
        draw.Scissor.X.Should().Be(0);
        Bottom(draw.Scissor).Should().Be(100, "cut to the surface, which Metal's scissor must lie inside");
    }

    [Fact]
    public void ACommandThatReachesTheWholeSurface_StaysWhole()
    {
        var draws = Drawn(Frame(b => b.FillRRect(new RRect(new Rect(0, 0, 200, 100)), Ink)), 200, 100);

        draws.Should().ContainSingle().Which.Scissor.Should().Be(RhiScissor.Surface(200, 100));
    }

    [Fact]
    public void ACommandWhoseReachIsNotANumber_IsDrawnOverTheWholeSurface()
    {
        // A clip baked in device space can bring a NaN into one axis: nothing says where that command stops.
        var frame = Frame(b => b.FillRRect(new RRect(new Rect(20, 20, 10, 10)), Ink));
        var commands = frame.Commands.ToArray();
        commands[1] = commands[1] with { Clip = new RRect(new Rect(float.NaN, 0, 50, 50)) };

        var draws = Drawn(new DisplayList(commands), 200, 100);

        draws.Should().ContainSingle().Which.Scissor.Should().Be(RhiScissor.Surface(200, 100));
    }

    [Fact]
    public void AShadow_IsDrawnInAScissorThatHoldsItsBlur()
    {
        var box = new RRect(new Rect(100, 100, 60, 40), new CornerRadii(8));
        var draws = Drawn(Frame(b => b.ShadowRRect(box, 0, 0, 16, 0, Color.FromRgba(0, 0, 0, 80))), 400, 300);

        var scissor = draws.Should().ContainSingle().Which.Scissor;
        scissor.X.Should().BeLessThanOrEqualTo(100 - 16);
        scissor.Y.Should().BeLessThanOrEqualTo(100 - 16);
        Right(scissor).Should().BeGreaterThanOrEqualTo(160 + 16);
        Bottom(scissor).Should().BeGreaterThanOrEqualTo(140 + 16);
        scissor.Width.Should().BeLessThan(400, "a shadow of a box is not the surface");
    }

    /// <summary>A shadow offset on both axes paints away from its box, where the scissor follows it (#2482).</summary>
    [Fact]
    public void AnOffsetShadow_IsDrawnInAScissorThatHoldsItWhereItFalls()
    {
        var box = new RRect(new Rect(200, 100, 60, 40), new CornerRadii(8));
        var draws = Drawn(Frame(b => b.ShadowRRect(box, -120, 90, 8, 4, Color.FromRgba(0, 0, 0, 80))), 400, 300);

        var scissor = draws.Should().ContainSingle().Which.Scissor;
        scissor.X.Should().BeLessThanOrEqualTo(200 - 120 - 4 - 12);
        Bottom(scissor).Should().BeGreaterThanOrEqualTo(140 + 90 + 4 + 12);
        scissor.Width.Should().BeLessThan(200, "the shape and its blur alone, not the box beside them");
    }

    [Fact]
    public void AGroupLayer_CompositesOverTheWholeLayer_AndItsChildrenAreEachBounded()
    {
        var draws = Drawn(Frame(b =>
        {
            b.PushLayer(0.5f);
            b.FillRRect(new RRect(new Rect(10, 10, 20, 20)), Ink);
            b.PopLayer();
        }), 200, 100);

        draws.Single(d => d.Pipeline == RhiPipelineKind.Sdf).Scissor.Width.Should().BeLessThan(40);
        draws.Single(d => d.Pipeline == RhiPipelineKind.LayerComposite).Scissor.Should().Be(RhiScissor.Surface(200, 100),
            "the composite of a layer reads the whole layer target");
    }

    /// <summary>One command per case, on a surface of 160 by 120: what each kind of command can paint.</summary>
    public static TheoryData<string> Commands => new()
    {
        "a rounded fill", "a fill on a half pixel", "a stroke", "a thick stroke", "a shadow", "a shadow offset and spread",
        "an inner shadow",
        "a rotated fill", "a scaled fill", "a fill stretched along one axis", "a skewed fill", "a clipped fill", "a ring", "a glyph run", "a rotated glyph run",
        "a radial gradient", "a circle",
    };

    private static readonly TextureData Run = new(16, 8, Enumerable.Repeat((byte)255, 16 * 8).ToArray());

    private static void Compose(DisplayListBuilder b, string command)
    {
        switch (command)
        {
            case "a rounded fill": b.FillRRect(new RRect(new Rect(20, 20, 40, 30), new CornerRadii(8)), Ink); break;
            case "a fill on a half pixel": b.FillRRect(new RRect(new Rect(20.5f, 20.5f, 40.25f, 30.75f), new CornerRadii(3)), Ink); break;
            case "a stroke": b.StrokeRRect(new RRect(new Rect(30, 30, 60, 40), new CornerRadii(10)), 2, Ink); break;
            case "a thick stroke": b.StrokeRRect(new RRect(new Rect(30, 30, 60, 40), new CornerRadii(10)), 12, Ink); break;
            case "a shadow": b.ShadowRRect(new RRect(new Rect(60, 40, 50, 30), new CornerRadii(8)), 0, 0, 16, 0, Color.FromRgba(0, 0, 0, 200)); break;
            case "a shadow offset and spread": b.ShadowRRect(new RRect(new Rect(60, 40, 50, 30), new CornerRadii(8)), -25, 19, 6, 5, Color.FromRgba(0, 0, 0, 200)); break;
            case "an inner shadow": b.ShadowRRect(new RRect(new Rect(30, 30, 60, 40), new CornerRadii(10)), 6, 8, 6, -3, Color.FromRgba(0, 0, 0, 200), inner: true); break;
            case "a rotated fill":
                b.PushTransform(Matrix2D.Translation(80, 60)); b.PushTransform(Matrix2D.Rotation(0.6f));
                b.FillRRect(new RRect(new Rect(-30, -10, 60, 20), new CornerRadii(4)), Ink); b.Pop(); b.Pop(); break;
            case "a scaled fill":
                b.PushTransform(Matrix2D.Scale(2.5f, 1.5f)); b.FillRRect(new RRect(new Rect(10, 10, 20, 12), new CornerRadii(3)), Ink); b.Pop(); break;
            // The anti-aliasing ramps at the transform's average scale, 2 here, so along the axis stretched by 8 it paints
            // two device pixels past the edge: further than the one pixel every reach is widened by.
            case "a fill stretched along one axis":
                b.PushTransform(Matrix2D.Scale(8, 0.5f)); b.FillRRect(new RRect(new Rect(5, 40, 8, 60)), Ink); b.Pop(); break;
            case "a skewed fill":
                b.PushTransform(Matrix2D.Translation(40, 20)); b.PushTransform(Matrix2D.SkewX(0.5f));
                b.FillRRect(new RRect(new Rect(0, 0, 40, 30)), Ink); b.Pop(); b.Pop(); break;
            case "a clipped fill":
                b.PushClip(new RRect(new Rect(40, 40, 30, 30), new CornerRadii(6))); b.FillRRect(new RRect(new Rect(0, 0, 160, 120)), Ink); b.PopClip(); break;
            case "a ring": b.FillAnnularSector(new Point(80, 60), 20, 40, 0.3f, 4.0f, Ink, 4); break;
            case "a glyph run": b.Glyphs(new Rect(20, 20, 16, 8), Color.Black, Run); break;
            case "a rotated glyph run":
                b.PushTransform(Matrix2D.Translation(80, 60)); b.PushTransform(Matrix2D.Rotation(0.8f));
                b.Glyphs(new Rect(-8, -4, 16, 8), Color.Black, Run); b.Pop(); b.Pop(); break;
            case "a radial gradient":
                b.FillRRect(new RRect(new Rect(20, 20, 80, 60), new CornerRadii(12)),
                    Paint.Radial(new Point(60, 50), 40, 30, Color.Black, Color.White, GradientInterpolation.Straight)); break;
            case "a circle": b.FillCircle(new Point(100, 70), 17.5f, Ink); break;
            default: throw new ArgumentOutOfRangeException(nameof(command), command, null);
        }
    }

    private static byte[] Pixels(DisplayList frame, int width, int height)
    {
        using var backend = new ReferenceBackend();
        using var surface = backend.CreateSurface(width, height);
        backend.Render(frame, surface);
        var pixels = new byte[width * height * 4];
        surface.ReadPixelsSrgb(pixels);
        return pixels;
    }

    /// <summary>
    /// The scissor must not be too small: a pixel the Reference backend changes, which is what a command paints by
    /// definition, lies inside the rectangle the renderer draws the command in. Not only the cases where bounding
    /// helps: a shadow whose scissor left out the tail of its blur would pass every test above.
    /// </summary>
    [Theory]
    [MemberData(nameof(Commands))]
    public void EveryPixelACommandPaints_LiesInsideItsScissor(string command)
    {
        const int width = 160, height = 120;
        var frame = Frame(b => Compose(b, command));
        var blank = Pixels(Frame(_ => { }), width, height);
        var painted = Pixels(frame, width, height);

        var draw = Drawn(frame, width, height).Should().ContainSingle(command).Subject;

        var changed = 0;
        for (var y = 0; y < height; y++)
            for (var x = 0; x < width; x++)
            {
                var at = (y * width + x) * 4;
                if (blank.AsSpan(at, 4).SequenceEqual(painted.AsSpan(at, 4))) continue;
                changed++;
                Holds(draw.Scissor, x, y).Should().BeTrue($"({x}, {y}) is painted by {command} and lies outside {draw.Scissor}");
            }

        changed.Should().BeGreaterThan(0, "the command paints something, or the case proves nothing");
        (draw.Scissor.Width * draw.Scissor.Height).Should().BeLessThan(width * height, "the scissor bounds the command");
    }
}
