using eQuantic.UI.Native.Engine.Metal;
using eQuantic.UI.Native.Engine.Vulkan;
using eQuantic.UI.Native.Shell.Apple;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;
using Xunit.Abstractions;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// A frame that throws in the middle of a pass leaves the device, and a window's swapchain, ready for the next frame.
/// The renderer disposes every pass, and a pass disposed unsubmitted is abandoned (<see cref="IRhiCommandList"/>).
/// <list type="bullet">
/// <item>On Vulkan, every pass after one that threw was refused as one already open, and the frame loop never drew
/// again (#1964).</item>
/// <item>On a window, the acquire semaphore of a frame that threw stayed signalled and the image stayed acquired; the
/// next frame acquired with it signalled, which Vulkan forbids (#1964). The swapchain now draws the next frame into
/// that image.</item>
/// <item>On Metal, the unended encoder aborted the process (#2139).</item>
/// </list>
/// Vulkan runs on a real device under the Khronos validation layer, which must report nothing.
/// </summary>
public class AFrameThatThrowsMidPassTests(ITestOutputHelper output)
{
    private const int Side = 16;

    /// <summary>A pass into a target whose format has no pipeline throws at its first pipeline, mid-pass; the next
    /// frame draws.</summary>
    [SkippableFact]
    public void OnVulkan_AFrameThatThrowsMidPass_LeavesTheDeviceForTheNext()
    {
        Skip.IfNot(VulkanBackend.IsSupported, "No Vulkan loader/device on this host.");
        using var device = new VulkanDevice(validate: true);
        Skip.If(device.Validation is null, "No Khronos validation layer on this host.");
        using var renderer = new RhiRenderer(device);
        using var unregistered = device.CreateRenderTarget(Side, Side, VulkanDevice.FormatR8G8B8A8Srgb);
        using var target = device.CreateRenderTarget(Side, Side);

        var thrown = () => renderer.Render(AVulkanWindowDrawsInItsImagesFormatTests.RedOverWhite(), unregistered);
        thrown.Should().Throw<InvalidOperationException>().WithMessage("*outside the fixed registry*");

        renderer.Render(AVulkanWindowDrawsInItsImagesFormatTests.RedOverWhite(), target);

        RedAtTheCentre(target).Should().BeTrue("the frame after the one that threw is drawn");
        Reported(device).Should().BeEmpty("the abandoned pass's command buffer was freed unsubmitted");
    }

    /// <summary>A window's frame whose last pass throws after the acquire, then two frames that draw: the next frame
    /// draws into the image the one that threw acquired, and nothing is left signalled.</summary>
    [SkippableFact]
    public void OnVulkan_AWindowFrameThatThrowsAfterTheAcquire_LeavesTheSwapchainForTheNext()
    {
        Skip.IfNot(VulkanBackend.IsSupported, "No Vulkan loader/device on this host.");
        using var backend = new VulkanBackend(new VulkanDevice(validate: true));
        Skip.If(backend.Device.Validation is null, "No Khronos validation layer on this host.");
        using var swapchain = AVulkanWindowDrawsInItsImagesFormatTests.Headless(backend);

        var thrown = () => backend.Present(MoreDrawsThanAPassHolds(), swapchain);
        thrown.Should().Throw<InvalidOperationException>().WithMessage("*Uniform ring exhausted*");

        backend.Present(AVulkanWindowDrawsInItsImagesFormatTests.RedOverWhite(), swapchain)
            .Should().BeTrue("the frame after the one that threw is presented");
        backend.Present(AVulkanWindowDrawsInItsImagesFormatTests.RedOverWhite(), swapchain)
            .Should().BeTrue("and so is the one after it");
        Reported(backend.Device).Should().BeEmpty("no image was acquired with its semaphore still signalled");
    }

    /// <summary>A swapchain rebuilt after a frame threw lets go of the image it held, its semaphore waited on.</summary>
    [SkippableFact]
    public void OnVulkan_ASwapchainRebuiltAfterAFrameThrew_LeavesNothingSignalled()
    {
        Skip.IfNot(VulkanBackend.IsSupported, "No Vulkan loader/device on this host.");
        using var backend = new VulkanBackend(new VulkanDevice(validate: true));
        Skip.If(backend.Device.Validation is null, "No Khronos validation layer on this host.");
        using var swapchain = AVulkanWindowDrawsInItsImagesFormatTests.Headless(backend);

        var thrown = () => backend.Present(MoreDrawsThanAPassHolds(), swapchain);
        thrown.Should().Throw<InvalidOperationException>();
        swapchain.Resize(Side * 2, Side * 2);

        backend.Present(AVulkanWindowDrawsInItsImagesFormatTests.RedOverWhite(), swapchain)
            .Should().BeTrue("the rebuilt swapchain presents");
        Reported(backend.Device).Should().BeEmpty("the held image's semaphore was waited on before it went");
    }

    /// <summary>On Metal, a drawable's frame that throws at its first pipeline, mid-pass, inside the autorelease pool
    /// a window drains after each frame, then a frame that draws. The pool released the unended encoder, and the
    /// process aborted.</summary>
    [SkippableFact]
    public void OnMetal_AFrameThatThrowsMidPass_EndsItsEncoder()
    {
        Skip.IfNot(MetalBackend.IsSupported, "No Metal device on this host.");
        using var backend = new MetalBackend();
        using var surface = backend.CreateSurface(Side, Side);
        var texture = ((MetalRenderTarget)((RhiSurface)surface).Target).Texture;

        using (AutoreleasePool.Push())
        {
            var thrown = () => backend.RenderToDrawable(AVulkanWindowDrawsInItsImagesFormatTests.RedOverWhite(), texture,
                MetalDevice.PixelFormatRgba8UnormSrgb, drawable: IntPtr.Zero);
            thrown.Should().Throw<InvalidOperationException>().WithMessage("*outside the fixed registry*");
        }

        backend.Render(AVulkanWindowDrawsInItsImagesFormatTests.RedOverWhite(), surface);
        var pixels = new byte[Side * Side * 4];
        surface.ReadPixelsSrgb(pixels);
        var centre = (Side / 2 * Side + Side / 2) * 4;
        (pixels[centre], pixels[centre + 1], pixels[centre + 2]).Should().Be(((byte)255, (byte)0, (byte)0),
            "the frame after the one that threw is drawn");
    }

    /// <summary>More draws than a Vulkan pass's uniform ring holds (4096): the last pass throws at the 4097th.</summary>
    private static DisplayList MoreDrawsThanAPassHolds()
    {
        var builder = new DisplayListBuilder();
        builder.Clear(Color.White);
        for (var i = 0; i < 4100; i++)
            builder.FillRect(new Rect(i % Side, 0, 1, 1), Paint.Solid(Color.FromRgb(255, 0, 0)));
        return builder.Build();
    }

    private static bool RedAtTheCentre(IRhiRenderTarget target)
    {
        var pixels = new byte[Side * Side * 4];
        target.ReadPixelsSrgb(pixels);
        var centre = (Side / 2 * Side + Side / 2) * 4;
        return (pixels[centre], pixels[centre + 1], pixels[centre + 2]) == ((byte)255, (byte)0, (byte)0);
    }

    private IReadOnlyList<string> Reported(VulkanDevice device)
    {
        var messages = device.Validation!.Messages;
        foreach (var message in messages) output.WriteLine(message);
        return messages;
    }
}
