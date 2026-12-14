using System.Collections;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using static eQuantic.UI.Native.Shell.Windows.OleDragDrop;

namespace eQuantic.UI.Native.Shell.Windows;

/// <summary>
/// Hands a <see cref="WindowsFileDrop"/> to OLE as an <c>IDropTarget</c>, through .NET's own
/// <see cref="ComWrappers"/>, as the UI Automation bridge hands its providers (<c>UiaComWrappers</c>): the runtime
/// answers <c>IUnknown</c> and keeps the target alive while OLE holds it, and this supplies the one vtable, in
/// <c>oleidl.h</c>'s order. An exception never crosses back into OLE: an entry point that fails answers
/// <c>E_UNEXPECTED</c> and refuses the files.
/// </summary>
internal sealed unsafe class FileDropComWrappers : ComWrappers
{
    private const int E_UNEXPECTED = unchecked((int)0x8000FFFF);

    public static FileDropComWrappers Instance { get; } = new();

    private static readonly ComInterfaceEntry* Entries = Build();

    private static ComInterfaceEntry* Build()
    {
        GetIUnknownImpl(out var queryInterface, out var addRef, out var release);
        var vtable = (IntPtr*)RuntimeHelpers.AllocateTypeAssociatedMemory(typeof(FileDropComWrappers), sizeof(IntPtr) * 7);
        vtable[0] = queryInterface;
        vtable[1] = addRef;
        vtable[2] = release;
        vtable[3] = (IntPtr)(delegate* unmanaged<IntPtr, IntPtr, uint, PointL, uint*, int>)&DragEnter;
        vtable[4] = (IntPtr)(delegate* unmanaged<IntPtr, uint, PointL, uint*, int>)&DragOver;
        vtable[5] = (IntPtr)(delegate* unmanaged<IntPtr, int>)&DragLeave;
        vtable[6] = (IntPtr)(delegate* unmanaged<IntPtr, IntPtr, uint, PointL, uint*, int>)&Drop;

        var entries = (ComInterfaceEntry*)RuntimeHelpers.AllocateTypeAssociatedMemory(typeof(FileDropComWrappers),
            sizeof(ComInterfaceEntry));
        entries[0] = new ComInterfaceEntry { IID = IID_IDropTarget, Vtable = (IntPtr)vtable };
        return entries;
    }

    private static WindowsFileDrop Of(IntPtr self) =>
        ComInterfaceDispatch.GetInstance<WindowsFileDrop>((ComInterfaceDispatch*)self);

    [UnmanagedCallersOnly]
    private static int DragEnter(IntPtr self, IntPtr data, uint keys, PointL point, uint* effect)
    {
        try { Of(self).Enter(data, point, effect); return 0; }
        catch (Exception exception) { return Failed(exception, effect); }
    }

    [UnmanagedCallersOnly]
    private static int DragOver(IntPtr self, uint keys, PointL point, uint* effect)
    {
        try { Of(self).Over(point, effect); return 0; }
        catch (Exception exception) { return Failed(exception, effect); }
    }

    [UnmanagedCallersOnly]
    private static int DragLeave(IntPtr self)
    {
        try { Of(self).Leave(); return 0; }
        catch (Exception exception) { return Failed(exception, null); }
    }

    [UnmanagedCallersOnly]
    private static int Drop(IntPtr self, IntPtr data, uint keys, PointL point, uint* effect)
    {
        try { Of(self).Drop(data, point, effect); return 0; }
        catch (Exception exception) { return Failed(exception, effect); }
    }

    /// <summary>What an entry point answers when the drop failed: the files refused, and the reason said.</summary>
    private static int Failed(Exception exception, uint* effect)
    {
        Console.Error.WriteLine($"[photon] a file drop failed: {exception.Message}");
        if (effect is not null) *effect = DROPEFFECT_NONE;
        return E_UNEXPECTED;
    }

    protected override ComInterfaceEntry* ComputeVtables(object obj, CreateComInterfaceFlags flags, out int count)
    {
        if (obj is WindowsFileDrop)
        {
            count = 1;
            return Entries;
        }
        count = 0;
        return null;
    }

    protected override object CreateObject(IntPtr externalComObject, CreateObjectFlags flags) =>
        throw new NotSupportedException("The drop target wraps no COM object.");

    protected override void ReleaseObjects(IEnumerable objects) =>
        throw new NotSupportedException("The drop target tracks no COM object.");
}
