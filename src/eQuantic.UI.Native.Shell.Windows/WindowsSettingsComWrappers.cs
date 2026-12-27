using System.Collections;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace eQuantic.UI.Native.Shell.Windows;

/// <summary>
/// Hands a <see cref="WindowsSettings"/> to <c>UISettings.TextScaleFactorChanged</c> as its
/// <c>TypedEventHandler&lt;UISettings, Object&gt;</c>, through .NET's own <see cref="ComWrappers"/>, as the file drop
/// hands its target (<c>FileDropComWrappers</c>): the runtime answers <c>IUnknown</c> and keeps the object alive while
/// the event holds it, and this supplies the one vtable, a delegate's: <c>IUnknown</c>'s three, then <c>Invoke</c>.
/// <para>
/// It answers <c>IAgileObject</c> too, which has no member of its own: the handler may be called on any thread,
/// since all it does is hand the call on, so the event has no reason to marshal it to the thread that registered.
/// An exception never crosses back into the system: <c>Invoke</c> answers <c>E_UNEXPECTED</c>.
/// </para>
/// </summary>
internal sealed unsafe class WindowsSettingsComWrappers : ComWrappers
{
    private const int E_UNEXPECTED = unchecked((int)0x8000FFFF);

    /// <summary><c>IAgileObject</c> (objidl.h).</summary>
    private static readonly Guid IID_IAgileObject = new("94EA2B94-E9CC-49E0-C0FF-EE64CA8F5B90");

    public static WindowsSettingsComWrappers Instance { get; } = new();

    private static readonly ComInterfaceEntry* Entries = Build();

    private static ComInterfaceEntry* Build()
    {
        GetIUnknownImpl(out var queryInterface, out var addRef, out var release);
        var vtable = (IntPtr*)RuntimeHelpers.AllocateTypeAssociatedMemory(typeof(WindowsSettingsComWrappers), sizeof(IntPtr) * 4);
        vtable[0] = queryInterface;
        vtable[1] = addRef;
        vtable[2] = release;
        vtable[3] = (IntPtr)(delegate* unmanaged<IntPtr, IntPtr, IntPtr, int>)&Invoke;

        var entries = (ComInterfaceEntry*)RuntimeHelpers.AllocateTypeAssociatedMemory(typeof(WindowsSettingsComWrappers),
            sizeof(ComInterfaceEntry) * 2);
        entries[0] = new ComInterfaceEntry { IID = WindowsSettings.IID_TextScaleFactorChangedHandler, Vtable = (IntPtr)vtable };
        // IAgileObject is IUnknown and nothing more, so any vtable that starts with IUnknown's three serves it.
        entries[1] = new ComInterfaceEntry { IID = IID_IAgileObject, Vtable = (IntPtr)vtable };
        return entries;
    }

    /// <summary><c>ITypedEventHandler::Invoke(sender, args)</c>: the sender is the <c>UISettings</c> and the args
    /// carry nothing, so neither is read.</summary>
    [UnmanagedCallersOnly]
    private static int Invoke(IntPtr self, IntPtr sender, IntPtr args)
    {
        try
        {
            ComInterfaceDispatch.GetInstance<WindowsSettings>((ComInterfaceDispatch*)self).TextScaleFactorChanged();
            return 0;
        }
        catch (Exception exception)
        {
            Console.Error.WriteLine($"[photon] following the system's text size failed: {exception.Message}");
            return E_UNEXPECTED;
        }
    }

    protected override ComInterfaceEntry* ComputeVtables(object obj, CreateComInterfaceFlags flags, out int count)
    {
        if (obj is WindowsSettings)
        {
            count = 2;
            return Entries;
        }
        count = 0;
        return null;
    }

    protected override object CreateObject(IntPtr externalComObject, CreateObjectFlags flags) =>
        throw new NotSupportedException("The settings' handler wraps no COM object.");

    protected override void ReleaseObjects(IEnumerable objects) =>
        throw new NotSupportedException("The settings' handler tracks no COM object.");
}
