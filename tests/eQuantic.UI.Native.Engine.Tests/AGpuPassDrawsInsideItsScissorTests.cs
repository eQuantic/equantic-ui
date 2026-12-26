using eQuantic.UI.Native.Engine.Metal;
using eQuantic.UI.Native.Engine.Vulkan;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// A real GPU pass shades nothing outside the scissor its draw is handed (#2608). A bound that moves no pixel of a
/// frame is one a backend could ignore without a golden or a parity test noticing, and every draw would cost the whole
/// surface again. So here the bound is the only thing that decides: each draw paints the whole target, and what it
/// leaves outside its rectangle says the pass kept to it.
/// </summary>
public class AGpuPassDrawsInsideItsScissorTests
{
    private const int Side = 16;
    private static readonly RhiScissor First = new(2, 3, 5, 4);
    private static readonly RhiScissor Second = new(9, 8, 4, 6);

    [SkippableFact]
    public void OnMetal_EachDrawOfAPass_StaysInsideItsOwnScissor()
    {
        Skip.IfNot(MetalBackend.IsSupported, "No Metal device on this host.");
        using var device = new MetalDevice();
        AssertEachDrawStaysInside(device);
    }

    [SkippableFact]
    public void OnVulkan_EachDrawOfAPass_StaysInsideItsOwnScissor()
    {
        Skip.IfNot(VulkanBackend.IsSupported, "No Vulkan loader/device on this host.");
        using var device = new VulkanDevice();
        AssertEachDrawStaysInside(device);
    }

    /// <summary>Four fills of the whole target in one pass: blue in one rectangle, blue twice in another, then red back
    /// in the first, so a command list that sets its scissor once and never moves it fails too.</summary>
    private static void AssertEachDrawStaysInside(IRhiDevice device)
    {
        var red = Color.FromRgba(255, 0, 0, 255);
        var blue = Color.FromRgba(0, 0, 255, 255);
        using var target = device.CreateRenderTarget(Side, Side);
        using var texel = device.CreateTexture(new TextureData(1, 1, new byte[] { 255 }));
        using (var pass = device.Begin(target, Color.Transparent))
        {
            pass.SetPipeline(RhiPipelineKind.Sdf);
            pass.BindTexture(RhiRenderer.CoverageSlot, texel);
            pass.BindTexture(RhiRenderer.ColorSlot, texel);
            pass.Draw(WholeTarget(blue), First);
            pass.Draw(WholeTarget(blue), Second);
            pass.Draw(WholeTarget(blue), Second);
            pass.Draw(WholeTarget(red), First);
            pass.Submit(waitUntilCompleted: true);
        }

        var pixels = new byte[Side * Side * 4];
        target.ReadPixelsSrgb(pixels);
        for (var y = 0; y < Side; y++)
            for (var x = 0; x < Side; x++)
            {
                var expected = Holds(First, x, y) ? red : Holds(Second, x, y) ? blue : Color.Transparent;
                var at = (y * Side + x) * 4;
                var drawn = Color.FromRgba(pixels[at], pixels[at + 1], pixels[at + 2], pixels[at + 3]);
                drawn.Should().Be(expected, $"({x}, {y}) takes only the draws whose scissor holds it");
            }
    }

    private static DrawUniforms WholeTarget(Color color)
    {
        var builder = new DisplayListBuilder();
        builder.FillRRect(new RRect(new Rect(0, 0, Side, Side)), Paint.Solid(color));
        var command = builder.Build().Commands[0];
        DrawUniforms.TryBuild(in command, out var uniforms).Should().BeTrue();
        return uniforms;
    }

    private static bool Holds(RhiScissor scissor, int x, int y) =>
        x >= scissor.X && x < scissor.X + scissor.Width && y >= scissor.Y && y < scissor.Y + scissor.Height;
}
