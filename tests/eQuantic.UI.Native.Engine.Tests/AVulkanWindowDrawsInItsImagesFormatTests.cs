using eQuantic.UI.Native.Engine.Vulkan;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;
using Xunit.Abstractions;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// A Vulkan window draws into its swapchain's images with the pipelines made for THEIR format (#1963). A swapchain
/// takes BGRA where its surface offers it first, and every pass bound the pipelines made for the offscreen RGBA,
/// which a render pass of another attachment format does not accept: the validation layer says so at every draw. Run
/// on a real device under the Khronos validation layer, whose reports the device keeps (<see cref="VulkanValidation"/>),
/// and which must report nothing.
/// </summary>
public class AVulkanWindowDrawsInItsImagesFormatTests(ITestOutputHelper output)
{
    private const int Side = 16;

    /// <summary>A window's frame into a BGRA image, as a swapchain that picked BGRA hands one over.</summary>
    [SkippableFact]
    public void ABgraImage_TakesThePipelinesMadeForIt()
    {
        Skip.IfNot(VulkanBackend.IsSupported, "No Vulkan loader/device on this host.");
        using var device = new VulkanDevice(validate: true);
        Skip.If(device.Validation is null, "No Khronos validation layer on this host.");
        using var renderer = new RhiRenderer(device);
        using var image = (VulkanRenderTarget)device.CreateRenderTarget(Side, Side, VulkanDevice.FormatB8G8R8A8Unorm);

        renderer.Render(RedOverWhite(), new SwapchainFrame(device, image, acquired: 0, rendered: 0));

        var pixels = new byte[Side * Side * 4];
        image.ReadPixelsSrgb(pixels);
        var centre = (Side / 2 * Side + Side / 2) * 4;
        // The image stores B, G, R, A.
        (pixels[centre], pixels[centre + 1], pixels[centre + 2]).Should().Be(((byte)0, (byte)0, (byte)255),
            "the red square is drawn into the BGRA image");
        Reported(device).Should().BeEmpty("every draw bound a pipeline the image's render pass accepts");
    }

    /// <summary>A swapchain on a surface with no window, which picks the format its surface offers: three frames
    /// presented, and the layer reports nothing.</summary>
    [SkippableFact]
    public void AHeadlessSwapchain_PresentsUnderTheValidationLayer()
    {
        Skip.IfNot(VulkanBackend.IsSupported, "No Vulkan loader/device on this host.");
        using var backend = new VulkanBackend(new VulkanDevice(validate: true));
        Skip.If(backend.Device.Validation is null, "No Khronos validation layer on this host.");
        using var swapchain = Headless(backend);

        for (var frame = 0; frame < 3; frame++)
            backend.Present(RedOverWhite(), swapchain).Should().BeTrue($"frame {frame} is presented");

        Reported(backend.Device).Should().BeEmpty("a window's frames draw and present as Vulkan asks");
    }

    /// <summary>A swapchain rebuilt right after it presented, as a window's resize does, then disposed: its old images
    /// and their semaphores go only once nothing uses them, and the layer reports nothing.</summary>
    [SkippableFact]
    public void ASwapchainRebuiltAfterItPresented_LetsGoOfItsImagesOnceTheyAreDone()
    {
        Skip.IfNot(VulkanBackend.IsSupported, "No Vulkan loader/device on this host.");
        using var backend = new VulkanBackend(new VulkanDevice(validate: true));
        Skip.If(backend.Device.Validation is null, "No Khronos validation layer on this host.");
        var swapchain = Headless(backend);

        backend.Present(RedOverWhite(), swapchain).Should().BeTrue();
        backend.Present(RedOverWhite(), swapchain).Should().BeTrue();
        swapchain.Resize(Side * 2, Side * 2);
        backend.Present(RedOverWhite(), swapchain).Should().BeTrue("the rebuilt swapchain presents");
        swapchain.Dispose();

        Reported(backend.Device).Should().BeEmpty("nothing in use was destroyed");
    }

    internal static VulkanSwapchain Headless(VulkanBackend backend)
    {
        try
        {
            return backend.CreateHeadlessSwapchain(Side, Side);
        }
        catch (PlatformNotSupportedException ex)
        {
            throw new SkipException($"No headless surface on this host: {ex.Message}");
        }
    }

    internal static DisplayList RedOverWhite()
    {
        var builder = new DisplayListBuilder();
        builder.Clear(Color.White);
        builder.FillRect(new Rect(4, 4, 8, 8), Paint.Solid(Color.FromRgb(255, 0, 0)));
        return builder.Build();
    }

    private IReadOnlyList<string> Reported(VulkanDevice device)
    {
        var messages = device.Validation!.Messages;
        foreach (var message in messages) output.WriteLine(message);
        return messages;
    }
}
