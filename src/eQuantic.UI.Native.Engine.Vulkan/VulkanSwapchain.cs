using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Engine.Vulkan;

/// <summary>
/// The images a device shows on screen, and the handshake around them. A frame acquires one image
/// from the presentation engine, draws into it, and hands it back — with SEMAPHORES rather than
/// waits, because the two sides run on different clocks and neither can be told to stand still.
/// <para>
/// The render targets here wrap images the swapchain owns, in a pass whose final layout is
/// PRESENT_SRC. Everything above — the display list, the renderer, the layout — is the same code
/// that draws offscreen, and never learns which it was.
/// </para>
/// </summary>
public sealed unsafe class VulkanSwapchain : IDisposable
{
    private const uint ColorSpaceSrgbNonlinear = 0;

    /// <summary>FIFO — vsync, and the only mode a Vulkan implementation must support.</summary>
    private const uint PresentModeFifo = 2;

    private readonly VulkanDevice _device;
    private readonly ulong _surface;
    private readonly ulong _acquired;

    /// <summary>
    /// One semaphore a frame signals and the present waits on, PER IMAGE: the presentation engine may still be
    /// using the one an image's present waited on when another image's frame is drawn, and signalling it again then
    /// is forbidden (<c>VUID-vkQueueSubmit-pSignalSemaphores-00067</c>), which one semaphore for every image did.
    /// </summary>
    private ulong[] _rendered = [];
    private ulong _swapchain;
    private VulkanRenderTarget[] _targets = [];
    private bool _disposed;

    /// <summary>
    /// An image acquired by a frame that threw before its last pass was submitted (#1964): still acquired, and the
    /// acquire semaphore still signalled, because the pass that waits on it never went. The next frame draws into it
    /// instead of acquiring again. Acquiring with that semaphore signalled is forbidden
    /// (<c>VUID-vkAcquireNextImageKHR-semaphore-01286</c>), and each image left acquired would hold one of the few a
    /// swapchain lends at a time.
    /// </summary>
    private uint? _held;

    internal VulkanSwapchain(VulkanDevice device, ulong surface, int width, int height)
    {
        _device = device;
        _surface = surface;
        _acquired = device.CreateSemaphore();
        Create(width, height);
    }

    public int Width { get; private set; }

    public int Height { get; private set; }

    /// <summary>
    /// Draws one frame and shows it. Returns false when the presentation engine says the swapchain
    /// no longer matches the surface — a rotation, a resize — which is a fact about the WINDOW, not
    /// an error: the caller rebuilds and carries on. A swapchain that only matches it less than
    /// exactly still draws and shows (see <see cref="SwapchainStatus"/>).
    /// </summary>
    public bool Present(DisplayList displayList, RhiRenderer renderer)
    {
        // None made yet: the window has had no area since this was created.
        if (_swapchain == 0) return false;

        uint index;
        if (_held is { } held)
        {
            index = held;
            _held = null;
        }
        else
        {
            var acquire = VkSurface.vkAcquireNextImageKHR(_device.Device, _swapchain, ulong.MaxValue,
                _acquired, 0, &index);
            if (!SwapchainStatus.Usable(acquire, "swapchain acquire")) return false;
        }

        // The same phases an offscreen frame runs: the layers and the backdrops draw into the
        // renderer's own targets first, and only the last pass draws into the image (#1952).
        var frame = new SwapchainFrame(_device, _targets[index], _acquired, _rendered[index]);
        try
        {
            renderer.Render(displayList, frame);
        }
        catch
        {
            // Thrown before the last pass went: the image and its signalled semaphore wait for the next frame.
            if (!frame.Submitted) _held = index;
            throw;
        }

        var swapchain = _swapchain;
        var rendered = _rendered[index];
        var presentInfo = new VkPresentInfoKHR
        {
            SType = VkStructureType.PresentInfoKHR,
            WaitSemaphoreCount = 1,
            PWaitSemaphores = &rendered,
            SwapchainCount = 1,
            PSwapchains = &swapchain,
            PImageIndices = &index,
        };
        var present = VkSurface.vkQueuePresentKHR(_device.Queue, &presentInfo);
        return SwapchainStatus.Usable(present, "queue present");
    }

    /// <summary>Rebuilds for the surface's current size — a rotation, a resize, a keyboard.</summary>
    public void Resize(int width, int height) => Create(width, height);

    private void Create(int width, int height)
    {
        VkSurfaceCapabilitiesKHR capabilities;
        Vk.Check(VkSurface.vkGetPhysicalDeviceSurfaceCapabilitiesKHR(
            _device.PhysicalDevice, _surface, &capabilities), "surface capabilities");

        // A window with no area (a minimised desktop window) has no swapchain to make: the one it
        // has stays, out of date, and the next present asks again.
        if (SwapchainShape.Extent(width, height,
                (capabilities.MinImageExtent.Width, capabilities.MinImageExtent.Height),
                (capabilities.MaxImageExtent.Width, capabilities.MaxImageExtent.Height))
            is not { } size)
            return;
        LetGoOfTheHeldImage();
        WaitForThePresents();
        DestroyTargets();

        var extent = new VkExtent2D { Width = size.Width, Height = size.Height };
        Width = (int)extent.Width;
        Height = (int)extent.Height;

        var format = PickFormat();
        // One more than the minimum: with exactly the minimum, acquiring blocks until the display
        // engine has finished with an image, which serialises the frame against the panel.
        var imageCount = capabilities.MinImageCount + 1;
        if (capabilities.MaxImageCount > 0 && imageCount > capabilities.MaxImageCount)
            imageCount = capabilities.MaxImageCount;

        var createInfo = new VkSwapchainCreateInfoKHR
        {
            SType = VkStructureType.SwapchainCreateInfoKHR,
            Surface = _surface,
            MinImageCount = imageCount,
            ImageFormat = format.Format,
            ImageColorSpace = format.ColorSpace,
            ImageExtent = extent,
            ImageArrayLayers = 1,
            ImageUsage = 0x10,          // COLOR_ATTACHMENT
            ImageSharingMode = 0,       // EXCLUSIVE — one queue family draws and presents
            PreTransform = SwapchainShape.PreTransform(capabilities.SupportedTransforms,
                capabilities.CurrentTransform),
            CompositeAlpha = 0x1,       // OPAQUE — the app owns every pixel of its window
            PresentMode = PresentModeFifo,
            Clipped = 1,
            OldSwapchain = _swapchain,
        };
        ulong swapchain;
        Vk.Check(VkSurface.vkCreateSwapchainKHR(_device.Device, &createInfo, IntPtr.Zero, &swapchain),
            "swapchain creation");

        if (_swapchain != 0) VkSurface.vkDestroySwapchainKHR(_device.Device, _swapchain, IntPtr.Zero);
        _swapchain = swapchain;
        DestroyRenderedSemaphores();

        uint count = 0;
        Vk.Check(VkSurface.vkGetSwapchainImagesKHR(_device.Device, _swapchain, &count, null),
            "swapchain images");
        var images = new ulong[count];
        fixed (ulong* imagePtr = images)
            Vk.Check(VkSurface.vkGetSwapchainImagesKHR(_device.Device, _swapchain, &count, imagePtr),
                "swapchain images");

        _targets = images
            .Select(image => _device.AdoptImage(image, format.Format, Width, Height))
            .ToArray();
        _rendered = images.Select(_ => _device.CreateSemaphore()).ToArray();
    }

    /// <summary>
    /// Waits for the queue, presents included, before anything of the swapchain goes: a resize or a dispose right after
    /// a present destroyed images, views and the swapchain the present was still using
    /// (<c>VUID-vkDestroySwapchainKHR-swapchain-01282</c>).
    /// </summary>
    private void WaitForThePresents()
    {
        if (_swapchain != 0) Vk.Check(Vk.vkQueueWaitIdle(_device.Queue), "queue wait");
    }

    /// <summary>The old images' semaphores, once their swapchain is gone and the queue has drawn every frame.</summary>
    private void DestroyRenderedSemaphores()
    {
        if (_rendered.Length == 0) return;
        Vk.Check(Vk.vkQueueWaitIdle(_device.Queue), "queue wait");
        foreach (var semaphore in _rendered) Vk.vkDestroySemaphore(_device.Device, semaphore, IntPtr.Zero);
        _rendered = [];
    }

    /// <summary>
    /// 8-bit UNORM in the sRGB colour space, in whichever channel order the surface offers: the encoded values the
    /// engine blends, shown as sRGB (#1953). Anything else would make the engine's output mean something different
    /// on screen than it does in a golden.
    /// </summary>
    private VkSurfaceFormatKHR PickFormat()
    {
        uint count = 0;
        Vk.Check(VkSurface.vkGetPhysicalDeviceSurfaceFormatsKHR(
            _device.PhysicalDevice, _surface, &count, null), "surface formats");
        var formats = new VkSurfaceFormatKHR[count];
        fixed (VkSurfaceFormatKHR* formatPtr = formats)
            Vk.Check(VkSurface.vkGetPhysicalDeviceSurfaceFormatsKHR(
                _device.PhysicalDevice, _surface, &count, formatPtr), "surface formats");

        // UNORM in the sRGB colour space, as the offscreen targets: the image stores the encoded values the engine
        // blends (#1953), so the shader's output lands exactly where the offscreen target's does. Only a format the
        // device made its pipelines for (#1963).
        foreach (var candidate in formats)
            if (candidate.ColorSpace == ColorSpaceSrgbNonlinear
                && VulkanDevice.TargetFormats.Contains(candidate.Format))
                return candidate;

        throw new PlatformNotSupportedException(
            "This surface offers no 8-bit UNORM format in the sRGB colour space. The engine stores and blends "
            + "sRGB-encoded values, as the web does, and any other surface would show them wrong.");
    }

    /// <summary>
    /// Waits on the acquire semaphore a frame that threw left signalled, with nothing to do, before the image it
    /// held goes with its swapchain: a semaphore is never left signalled for the next acquire (#1964).
    /// </summary>
    private void LetGoOfTheHeldImage()
    {
        if (_held is null) return;
        _held = null;
        _device.Consume(_acquired);
    }

    private void DestroyTargets()
    {
        foreach (var target in _targets) target.Dispose();
        _targets = [];
    }

    public void Dispose()
    {
        if (_disposed || _device.IsDisposed) return;
        _disposed = true;
        LetGoOfTheHeldImage();
        WaitForThePresents();
        DestroyTargets();
        if (_swapchain != 0) VkSurface.vkDestroySwapchainKHR(_device.Device, _swapchain, IntPtr.Zero);
        DestroyRenderedSemaphores();
        Vk.vkDestroySemaphore(_device.Device, _acquired, IntPtr.Zero);
        VkSurface.vkDestroySurfaceKHR(_device.Instance, _surface, IntPtr.Zero);
    }
}
