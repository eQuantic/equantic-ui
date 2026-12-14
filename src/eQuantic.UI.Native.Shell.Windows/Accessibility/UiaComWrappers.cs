using System.Collections;
using System.Runtime.InteropServices;

namespace eQuantic.UI.Native.Shell.Windows.Accessibility;

/// <summary>
/// Hands a <see cref="UiaProvider"/> to COM, through .NET's own <see cref="ComWrappers"/>: the runtime keeps
/// the object alive while COM holds a reference, answers <c>QueryInterface</c>, <c>AddRef</c> and
/// <c>Release</c>, and is trimmable and AOT-compatible, and the shell supplies only the vtables
/// (<see cref="UiaVtables"/>). Writing an <c>IUnknown</c> by hand, with a <c>GCHandle</c> per object, would
/// be the mechanism .NET already has, done again.
/// <para>
/// Only this direction: the bridge never receives a COM object to wrap, so <see cref="CreateObject"/> is
/// refused.
/// </para>
/// </summary>
internal sealed unsafe class UiaComWrappers : ComWrappers
{
    public static UiaComWrappers Instance { get; } = new();

    /// <summary><c>IUnknown</c>'s three slots, as the runtime implements them, for the vtables.</summary>
    public static void IUnknownSlots(out IntPtr queryInterface, out IntPtr addRef, out IntPtr release) =>
        GetIUnknownImpl(out queryInterface, out addRef, out release);

    /// <summary>
    /// A pointer to <paramref name="provider"/>'s interface <paramref name="iid"/>, with a reference the receiver
    /// owns, or zero for no provider. An element handed to COM is remembered as such, so it is disconnected when
    /// its node leaves the tree.
    /// </summary>
    public static IntPtr Interface(object? provider, Guid iid)
    {
        if (provider is null) return IntPtr.Zero;
        if (provider is UiaElement element) element.Connected = true;
        var unknown = Instance.GetOrCreateComInterfaceForObject(provider, CreateComInterfaceFlags.None);
        try
        {
            var hr = Marshal.QueryInterface(unknown, in iid, out var wanted);
            return hr < 0 ? IntPtr.Zero : wanted;
        }
        finally
        {
            Marshal.Release(unknown);
        }
    }

    /// <summary>The provider a vtable's entry point was called on.</summary>
    public static T Of<T>(IntPtr self) where T : class =>
        ComInterfaceDispatch.GetInstance<T>((ComInterfaceDispatch*)self);

    protected override ComInterfaceEntry* ComputeVtables(object obj, CreateComInterfaceFlags flags, out int count)
    {
        if (obj is UiaProvider provider) return provider.ComEntries(out count);
        // A text range is no fragment: only its own interface (#2180).
        if (obj is UiaTextRange) return UiaVtables.RangeEntries(out count);
        count = 0;
        return null;
    }

    protected override object CreateObject(IntPtr externalComObject, CreateObjectFlags flags) =>
        throw new NotSupportedException("The UI Automation bridge wraps no COM object.");

    protected override void ReleaseObjects(IEnumerable objects) =>
        throw new NotSupportedException("The UI Automation bridge tracks no COM object.");
}
