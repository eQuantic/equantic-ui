using System.Runtime.InteropServices;

namespace eQuantic.UI.Native.Shell.Windows.Accessibility;

/// <summary>
/// The UI Automation core's functions a server-side provider calls (<c>UIAutomationCore.dll</c>, which every
/// Windows since 7 carries), and the two of OLE Automation's it needs for a runtime id. Each signature is the
/// Win32 metadata's (<c>Windows.Win32.winmd</c>), an interface pointer passed as a plain pointer.
/// </summary>
internal static unsafe partial class UiaCore
{
    private const string Core = "UIAutomationCore.dll";
    private const string OleAut32 = "oleaut32.dll";

    /// <summary><c>UiaRootObjectId</c>: the object id <c>WM_GETOBJECT</c> carries when UI Automation asks.</summary>
    public const int RootObjectId = -25;

    public const int StructureChangedEvent = 20002;       // UIA_StructureChangedEventId
    public const int AutomationFocusChangedEvent = 20005; // UIA_AutomationFocusChangedEventId
    public const int TextSelectionChangedEvent = 20014;   // UIA_Text_TextSelectionChangedEventId
    public const int TextChangedEvent = 20015;            // UIA_Text_TextChangedEventId

    /// <summary><c>StructureChangeType_ChildrenInvalidated</c>: the children were read again; a reader reads them
    /// again too.</summary>
    public const int ChildrenInvalidated = 2;

    [LibraryImport(Core)]
    public static partial nint UiaReturnRawElementProvider(IntPtr hwnd, nuint wParam, nint lParam, IntPtr provider);

    [LibraryImport(Core)]
    public static partial int UiaHostProviderFromHwnd(IntPtr hwnd, IntPtr* provider);

    [LibraryImport(Core)]
    public static partial int UiaRaiseAutomationEvent(IntPtr provider, int eventId);

    [LibraryImport(Core)]
    public static partial int UiaRaiseAutomationPropertyChangedEvent(IntPtr provider, int propertyId,
        UiaVariant oldValue, UiaVariant newValue);

    [LibraryImport(Core)]
    public static partial int UiaRaiseStructureChangedEvent(IntPtr provider, int changeType, int* runtimeId,
        int runtimeIdLength);

    /// <summary>Windows 10 1709 and later; the bridge asks for it only once a reader listens.</summary>
    [LibraryImport(Core)]
    public static partial int UiaRaiseNotificationEvent(IntPtr provider, int kind, int processing,
        IntPtr displayString, IntPtr activityId);

    [LibraryImport(Core)]
    public static partial int UiaClientsAreListening();

    /// <summary>The value an attribute UI Automation asks of a text range answers when it is not supported (#2180).
    /// A static object, which a variant holding it may release: the bridge adds the reference it hands on.</summary>
    [LibraryImport(Core)]
    public static partial int UiaGetReservedNotSupportedValue(IntPtr* notSupported);

    [LibraryImport(Core)]
    public static partial int UiaDisconnectProvider(IntPtr provider);

    [LibraryImport(OleAut32)]
    private static partial IntPtr SafeArrayCreateVector(ushort type, int lowerBound, uint count);

    [LibraryImport(OleAut32)]
    private static partial int SafeArrayAccessData(IntPtr array, void** data);

    [LibraryImport(OleAut32)]
    private static partial int SafeArrayUnaccessData(IntPtr array);

    /// <summary>
    /// A <c>SAFEARRAY</c> of <c>VT_UNKNOWN</c> holding <paramref name="pointers"/>, each a reference the array now owns,
    /// which the caller hands to UI Automation to free: the text pattern's ranges (#2180). Zero when it could not be made,
    /// and the references are then released here.
    /// </summary>
    public static IntPtr Unknowns(IntPtr[] pointers)
    {
        var array = SafeArrayCreateVector(13 /* VT_UNKNOWN */, 0, (uint)pointers.Length);
        void* data;
        if (array == IntPtr.Zero || SafeArrayAccessData(array, &data) < 0)
        {
            foreach (var pointer in pointers) if (pointer != IntPtr.Zero) Marshal.Release(pointer);
            return array;
        }
        for (var i = 0; i < pointers.Length; i++) ((IntPtr*)data)[i] = pointers[i];
        SafeArrayUnaccessData(array);
        return array;
    }

    /// <summary>An empty <c>SAFEARRAY</c> of <paramref name="type"/>: a range's rectangles and children, which the node
    /// does not know (#2180).</summary>
    public static IntPtr EmptyArray(ushort type) => SafeArrayCreateVector(type, 0, 0);

    /// <summary>A <c>SAFEARRAY</c> of <c>VT_I4</c> holding <paramref name="values"/>, which the caller hands
    /// to UI Automation to free; zero when it could not be made.</summary>
    public static IntPtr Integers(int[] values)
    {
        var array = SafeArrayCreateVector(3 /* VT_I4 */, 0, (uint)values.Length);
        if (array == IntPtr.Zero) return IntPtr.Zero;
        void* data;
        if (SafeArrayAccessData(array, &data) < 0) return array;
        for (var i = 0; i < values.Length; i++) ((int*)data)[i] = values[i];
        SafeArrayUnaccessData(array);
        return array;
    }
}
