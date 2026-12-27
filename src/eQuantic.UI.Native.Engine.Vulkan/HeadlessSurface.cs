namespace eQuantic.UI.Native.Engine.Vulkan;

/// <summary>
/// A surface with no window behind it (<c>VK_EXT_headless_surface</c>): a swapchain presents to it as it presents to
/// a window's, with the same acquire, the same semaphores and the same images, so a test drives the frame loop of a
/// window on a host that has none (#1963, #1964). MoltenVK offers it on a Mac and lavapipe on Linux.
/// </summary>
internal static unsafe class HeadlessSurface
{
    internal const string Extension = "VK_EXT_headless_surface";

    private const uint StructureTypeCreateInfo = 1000256000; // VK_STRUCTURE_TYPE_HEADLESS_SURFACE_CREATE_INFO_EXT

    /// <summary>A headless surface on <paramref name="instance"/>, which was created with the extension.</summary>
    internal static ulong Create(IntPtr instance)
    {
        var create = (delegate* unmanaged<IntPtr, CreateInfo*, IntPtr, ulong*, int>)
            Vk.vkGetInstanceProcAddr(instance, "vkCreateHeadlessSurfaceEXT");
        if (create == null)
            throw new PlatformNotSupportedException("This Vulkan instance offers no headless surface.");
        var info = new CreateInfo { SType = StructureTypeCreateInfo };
        ulong surface;
        Vk.Check(create(instance, &info, IntPtr.Zero, &surface), "headless surface creation");
        return surface;
    }

    /// <summary><c>VkHeadlessSurfaceCreateInfoEXT</c>.</summary>
    private struct CreateInfo
    {
        public uint SType;
        public IntPtr PNext;
        public uint Flags;
    }
}
