using eQuantic.UI.Native.Engine.Metal;
using eQuantic.UI.Native.Engine.Reference;
using eQuantic.UI.Native.Engine.Vulkan;
using eQuantic.UI.Primitives;
using Xunit;
using Xunit.Abstractions;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>Measurement (#1953): what each backend reads for a translucent paint over an opaque one.</summary>
public class ATranslucentPaintBlendsAsTheBrowserDoesTests(ITestOutputHelper output)
{
    public enum Target { Reference, Metal, Vulkan }

    [SkippableTheory]
    [InlineData(Target.Reference)]
    [InlineData(Target.Metal)]
    [InlineData(Target.Vulkan)]
    public void Measure(Target target)
    {
        Report(target, "white a=128 over black", list =>
        {
            list.Clear(Color.Black);
            list.FillRect(new Rect(0, 0, 8, 8), Paint.Solid(new Color(255, 255, 255, 128)));
        });
        Report(target, "white in a layer at 0.5 over black", list =>
        {
            list.Clear(Color.Black);
            list.PushLayer(0.5f);
            list.FillRect(new Rect(0, 0, 8, 8), Paint.Solid(Color.White));
            list.PopLayer();
        });
        Report(target, "white a=31 over #3E2723", list =>
        {
            list.Clear(new Color(0x3E, 0x27, 0x23, 255));
            list.FillRect(new Rect(0, 0, 8, 8), Paint.Solid(new Color(255, 255, 255, 31)));
        });
    }

    private void Report(Target target, string what, Action<DisplayListBuilder> draw)
    {
        switch (target)
        {
            case Target.Metal: Skip.IfNot(MetalBackend.IsSupported, "No Metal."); break;
            case Target.Vulkan: Skip.IfNot(VulkanBackend.IsSupported, "No Vulkan."); break;
        }
        var builder = new DisplayListBuilder();
        draw(builder);
        using IRenderBackend backend = target switch
        {
            Target.Metal => new MetalBackend(),
            Target.Vulkan => new VulkanBackend(),
            _ => new ReferenceBackend(),
        };
        using var surface = backend.CreateSurface(8, 8);
        backend.Render(builder.Build(), surface);
        var pixels = new byte[8 * 8 * 4];
        surface.ReadPixelsSrgb(pixels);
        var i = (4 * 8 + 4) * 4;
        output.WriteLine($"{target}: {what}: ({pixels[i]}, {pixels[i + 1]}, {pixels[i + 2]}, {pixels[i + 3]})");
    }
}
