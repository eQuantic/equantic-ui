using System.Runtime.InteropServices;

namespace eQuantic.UI.Native.Shell.Windows;

/// <summary>
/// COM by hand: a vtable is an array of function pointers, an interface pointer points at a pointer
/// to it, and a method is a slot. Calling through the slot with a typed <c>delegate* unmanaged</c>
/// is the Windows twin of <c>objc_msgSend</c> with a selector — no <c>ComImport</c>, no runtime
/// marshalling stubs, nothing the trimmer or the AOT compiler has to be talked into keeping.
/// <para>
/// The slot numbers are spelled beside each call in the wrappers (<c>DWrite</c>, <c>D2D</c>,
/// <c>Wic</c>, the dialogs), copied from the SDK headers in declaration order — IUnknown's three
/// first, then each base interface's, then the interface's own. A wrong slot is not an error the
/// compiler can see; it is a call into the wrong function, so the wrappers are the one place they
/// live and the tests exercise every one of them against the real system.
/// </para>
/// </summary>
internal static unsafe partial class Com
{
    private const string Ole32 = "ole32.dll";

    public const int S_OK = 0;

    /// <summary>HRESULT_FROM_WIN32(ERROR_CANCELLED): the person closed the dialog.</summary>
    public const int E_CANCELLED = unchecked((int)0x800704C7);

    /// <summary>The thread was already initialised in the other apartment model — not a failure
    /// for anything this shell does, which works under either.</summary>
    public const int RPC_E_CHANGED_MODE = unchecked((int)0x80010106);

    public const uint COINIT_APARTMENTTHREADED = 0x2;
    public const uint COINIT_DISABLE_OLE1DDE = 0x4;
    public const uint CLSCTX_INPROC_SERVER = 0x1;

    [LibraryImport(Ole32)]
    public static partial int CoInitializeEx(IntPtr reserved, uint flags);

    [LibraryImport(Ole32)]
    public static partial int CoCreateInstance(Guid* clsid, IntPtr outer, uint context, Guid* iid, void** instance);

    [LibraryImport(Ole32)]
    public static partial void CoTaskMemFree(IntPtr memory);

    [LibraryImport(Ole32)]
    private static partial int CoGetApartmentType(int* type, int* qualifier);

    /// <summary>
    /// Whether the calling thread is a single-threaded apartment (<c>APTTYPE_STA</c> or <c>APTTYPE_MAINSTA</c>):
    /// where COM calls an object it was handed on that one thread, between the thread's own messages. The UI
    /// Automation bridge needs it, since the host it reads is not thread-safe (#310).
    /// </summary>
    public static bool IsSingleThreadedApartment()
    {
        int type, qualifier;
        return CoGetApartmentType(&type, &qualifier) >= 0 && type is 0 or 3;
    }

    /// <summary>
    /// Joins the calling thread to COM as a single-threaded apartment — what the shell's dialogs
    /// and the imaging stack expect. Idempotent, and indifferent to a thread that already chose the
    /// other model: WIC and DirectWrite work in both, and the dialogs only ever run on the window's
    /// thread, which this shell initialises first.
    /// </summary>
    public static void EnsureInitialized()
    {
        var hr = CoInitializeEx(IntPtr.Zero, COINIT_APARTMENTTHREADED | COINIT_DISABLE_OLE1DDE);
        if (hr < 0 && hr != RPC_E_CHANGED_MODE) Check(hr, "COM initialisation");
    }

    public static void Check(int hr, string operation)
    {
        if (hr < 0)
            throw new InvalidOperationException($"{operation} failed: HRESULT 0x{hr:X8}.");
    }

    /// <summary>The function at <paramref name="slot"/> of <paramref name="instance"/>'s vtable.</summary>
    public static void* Method(void* instance, int slot) => (*(void***)instance)[slot];

    public static uint Release(void* instance) =>
        instance is null ? 0 : ((delegate* unmanaged<void*, uint>)Method(instance, 2))(instance);

    /// <summary>Releases and clears in one motion — the shape every <c>finally</c> here wants.</summary>
    public static void Release(ref void* instance)
    {
        if (instance is null) return;
        Release(instance);
        instance = null;
    }

    public static void* Create(Guid clsid, Guid iid)
    {
        void* instance;
        Check(CoCreateInstance(&clsid, IntPtr.Zero, CLSCTX_INPROC_SERVER, &iid, &instance), $"creating {clsid:B}");
        return instance;
    }

    /// <summary><c>IUnknown::QueryInterface</c>, slot 0: the HRESULT, and the interface with a reference the
    /// caller owns, or null.</summary>
    public static int QueryInterface(void* instance, Guid iid, out void* result)
    {
        void* answer = null;
        var hr = ((delegate* unmanaged<void*, Guid*, void**, int>)Method(instance, 0))(instance, &iid, &answer);
        result = hr < 0 ? null : answer;
        return hr;
    }

    // ---- WinRT ------------------------------------------------------------------------------------
    //
    // A Windows Runtime class is a COM object whose interfaces derive from IInspectable, so after
    // IUnknown's three slots come IInspectable's three (GetIids, GetRuntimeClassName, GetTrustLevel),
    // and an interface's own members start at slot 6. It is activated by its name, as an HSTRING.

    private const string Combase = "combase.dll";

    [LibraryImport(Combase, StringMarshalling = StringMarshalling.Utf16)]
    private static partial int WindowsCreateString(string source, uint length, IntPtr* hstring);

    [LibraryImport(Combase)]
    private static partial int WindowsDeleteString(IntPtr hstring);

    [LibraryImport(Combase)]
    private static partial int RoActivateInstance(IntPtr activatableClassId, void** instance);

    /// <summary>
    /// Activates the Windows Runtime class <paramref name="runtimeClass"/> with its default constructor and asks it for
    /// <paramref name="iid"/>: the HRESULT of the first step that failed, and the interface with a reference the
    /// caller owns, or null. The calling thread must have joined COM (<see cref="EnsureInitialized"/>).
    /// </summary>
    public static int Activate(string runtimeClass, Guid iid, out void* result)
    {
        result = null;
        IntPtr name;
        var hr = WindowsCreateString(runtimeClass, (uint)runtimeClass.Length, &name);
        if (hr < 0) return hr;
        void* inspectable = null;
        try
        {
            hr = RoActivateInstance(name, &inspectable);
            if (hr < 0) return hr;
            return QueryInterface(inspectable, iid, out result);
        }
        finally
        {
            Release(inspectable);
            WindowsDeleteString(name);
        }
    }

    /// <summary><c>Windows.UI.ViewManagement.IUISettings2</c> (windows.ui.viewmanagement.h).</summary>
    public static readonly Guid IID_IUISettings2 = new("BAD82401-2721-44F9-BB91-2BB228BE442F");

    /// <summary><c>IUISettings2::get_TextScaleFactor</c>, slot 6: the interface's first member. The factor the
    /// person's text size asks text to grow by, 1 to 2.25.</summary>
    public static int TextScaleFactor(void* settings2, out double factor)
    {
        double answer;
        var hr = ((delegate* unmanaged<void*, double*, int>)Method(settings2, 6))(settings2, &answer);
        factor = hr < 0 ? 0 : answer;
        return hr;
    }

    /// <summary><c>IUISettings2::add_TextScaleFactorChanged</c>, slot 7: hands the event a
    /// <c>TypedEventHandler&lt;UISettings, Object&gt;</c> and answers the registration's token
    /// (<c>EventRegistrationToken</c>, one 64-bit integer, passed as one).</summary>
    public static int AddTextScaleFactorChanged(void* settings2, IntPtr handler, out long token)
    {
        long answer;
        var hr = ((delegate* unmanaged<void*, IntPtr, long*, int>)Method(settings2, 7))(settings2, handler, &answer);
        token = hr < 0 ? 0 : answer;
        return hr;
    }

    /// <summary><c>IUISettings2::remove_TextScaleFactorChanged</c>, slot 8: takes back the registration
    /// <paramref name="token"/> names, and the event's reference to its handler with it.</summary>
    public static int RemoveTextScaleFactorChanged(void* settings2, long token) =>
        ((delegate* unmanaged<void*, long, int>)Method(settings2, 8))(settings2, token);
}
