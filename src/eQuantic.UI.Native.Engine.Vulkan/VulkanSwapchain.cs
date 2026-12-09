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
    /// <summary>UNORM in the sRGB colour space, as the offscreen targets: the image stores the encoded values the
    /// engine blends (#1953), so the shader's output lands exactly where the offscreen target's does.</summary>
    private const uint FormatR8G8B8A8Unorm = 37;
    private const uint FormatB8G8R8A8Unorm = 44;
    private const uint ColorSpaceSrgbNonlinear = 0;

    /// <summary>FIFO — vsync, and the only mode a Vulkan implementation must support.</summary>
    private const uint PresentModeFifo = 2;

    private readonly VulkanDevice _device;
    private readonly ulong _surface;
    private readonly ulong _acquired;
    private readonly ulong _rendered;
    private ulong _swapchain;
    private VulkanRenderTarget[] _targets = [];
    private bool _disposed;

    internal VulkanSwapchain(VulkanDevice device, ulong surface, int width, int height)
    {
        _device = device;
        _surface = surface;
        _acquired = device.CreateSemaphore();
        _rendered = device.CreateSemaphore();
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
        var acquire = VkSurface.vkAcquireNextImageKHR(_device.Device, _swapchain, ulong.MaxValue,
            _acquired, 0, &index);
        if (!SwapchainStatus.Usable(acquire, "swapchain acquire")) return false;

        // The same phases an offscreen frame runs: the layers and the backdrops draw into the
        // renderer's own targets first, and only the last pass draws into the image (#1952).
        renderer.Render(displayList, new SwapchainFrame(_device, _targets[index], _acquired, _rendered));

        var swapchain = _swapchain;
        var rendered = _rendered;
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

        foreach (var candidate in formats)
            if (candidate.ColorSpace == ColorSpaceSrgbNonlinear
                && candidate.Format is FormatR8G8B8A8Unorm or FormatB8G8R8A8Unorm)
                return candidate;

        throw new PlatformNotSupportedException(
            "This surface offers no 8-bit UNORM format in the sRGB colour space. The engine stores and blends "
            + "sRGB-encoded values, as the web does, and any other surface would show them wrong.");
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
        DestroyTargets();
        if (_swapchain != 0) VkSurface.vkDestroySwapchainKHR(_device.Device, _swapchain, IntPtr.Zero);
        Vk.vkDestroySemaphore(_device.Device, _acquired, IntPtr.Zero);
        Vk.vkDestroySemaphore(_device.Device, _rendered, IntPtr.Zero);
        VkSurface.vkDestroySurfaceKHR(_device.Instance, _surface, IntPtr.Zero);
    }
}
