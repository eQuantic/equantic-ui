using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace eQuantic.UI.Native.Engine.Vulkan;

/// <summary>
/// What the Khronos validation layer reports about a device, KEPT rather than printed (#1963, #1964): a messenger of
/// <c>VK_EXT_debug_utils</c> hands each warning and error to this log, so a test drives the device and then asserts
/// the log is empty, where the layer's default printed to a console no test reads. A device has one only when it is
/// built to be validated and the layer is installed.
/// </summary>
internal sealed unsafe class VulkanValidation : IDisposable
{
    internal const string Layer = "VK_LAYER_KHRONOS_validation";
    internal const string Extension = "VK_EXT_debug_utils";

    private const uint StructureTypeMessengerCreateInfo = 1000128004; // VK_STRUCTURE_TYPE_DEBUG_UTILS_MESSENGER_CREATE_INFO_EXT
    private const uint SeverityWarning = 0x100;
    private const uint SeverityError = 0x1000;
    private const uint TypeGeneral = 0x1;
    private const uint TypeValidation = 0x2;

    private readonly IntPtr _instance;
    private readonly ulong _messenger;
    private readonly GCHandle _self;
    private readonly ConcurrentQueue<string> _messages = new();

    private VulkanValidation(IntPtr instance)
    {
        _instance = instance;
        var create = (delegate* unmanaged<IntPtr, CreateInfo*, IntPtr, ulong*, int>)
            Vk.vkGetInstanceProcAddr(instance, "vkCreateDebugUtilsMessengerEXT");
        if (create == null)
            throw new PlatformNotSupportedException("The instance was created without VK_EXT_debug_utils.");

        _self = GCHandle.Alloc(this);
        var info = new CreateInfo
        {
            SType = StructureTypeMessengerCreateInfo,
            MessageSeverity = SeverityWarning | SeverityError,
            MessageType = TypeGeneral | TypeValidation,
            UserCallback = &OnMessage,
            UserData = GCHandle.ToIntPtr(_self),
        };
        ulong messenger;
        var result = create(instance, &info, IntPtr.Zero, &messenger);
        if (result != Vk.Success)
        {
            _self.Free();
            Vk.Check(result, "debug messenger creation");
        }
        _messenger = messenger;
    }

    /// <summary>A log of what the layer reports on <paramref name="instance"/>, created with the layer and the
    /// extension enabled.</summary>
    internal static VulkanValidation Attach(IntPtr instance) => new(instance);

    /// <summary>Every warning and error the layer reported, oldest first, each as its message id and text.</summary>
    internal IReadOnlyList<string> Messages => _messages.ToArray();

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static uint OnMessage(uint severity, uint types, CallbackData* data, IntPtr userData)
    {
        if (GCHandle.FromIntPtr(userData).Target is VulkanValidation log)
        {
            var id = Marshal.PtrToStringUTF8(data->MessageIdName) ?? string.Empty;
            var text = Marshal.PtrToStringUTF8(data->Message) ?? string.Empty;
            log._messages.Enqueue($"{id}: {text}");
        }
        return 0; // VK_FALSE: the call the layer reported on goes on
    }

    public void Dispose()
    {
        var destroy = (delegate* unmanaged<IntPtr, ulong, IntPtr, void>)
            Vk.vkGetInstanceProcAddr(_instance, "vkDestroyDebugUtilsMessengerEXT");
        if (destroy != null) destroy(_instance, _messenger, IntPtr.Zero);
        _self.Free();
    }

    /// <summary><c>VkDebugUtilsMessengerCreateInfoEXT</c>.</summary>
    [StructLayout(LayoutKind.Sequential)]
    private struct CreateInfo
    {
        public uint SType;
        public IntPtr PNext;
        public uint Flags;
        public uint MessageSeverity;
        public uint MessageType;
        public delegate* unmanaged[Cdecl]<uint, uint, CallbackData*, IntPtr, uint> UserCallback;
        public IntPtr UserData;
    }

    /// <summary>The head of <c>VkDebugUtilsMessengerCallbackDataEXT</c>, as far as the message.</summary>
    [StructLayout(LayoutKind.Sequential)]
    private struct CallbackData
    {
        public uint SType;
        public IntPtr PNext;
        public uint Flags;
        public IntPtr MessageIdName;
        public int MessageIdNumber;
        public IntPtr Message;
    }
}
