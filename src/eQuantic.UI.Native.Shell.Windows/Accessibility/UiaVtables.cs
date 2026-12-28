using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace eQuantic.UI.Native.Shell.Windows.Accessibility;

/// <summary>
/// The COM entry points of every interface the bridge implements (#310), and the vtables that hold them: one
/// static <c>[UnmanagedCallersOnly]</c> function per slot, in the slot order the Win32 metadata gives
/// (<c>Windows.Win32.winmd</c>; <c>IUnknown</c>'s three first, then the interface's own, in declaration
/// order). A wrong slot is a call into the wrong function, which no compiler sees: this file is the one place
/// they are written, and the Windows test calls every one through a real UI Automation client.
/// <para>
/// Each entry point finds its provider (<see cref="UiaComWrappers.Of{T}"/>), clears its out parameter,
/// asks the provider, and turns a thrown <see cref="COMException"/> into its HRESULT: no exception crosses
/// into COM.
/// </para>
/// </summary>
internal static unsafe partial class UiaVtables
{
    private const int Ok = 0;

    public static readonly Guid Simple = new("d6dd68d1-86fd-4332-8666-9abedea2d24c");
    public static readonly Guid Fragment = new("f7063da8-8359-439c-9297-bbc5299a7d87");
    public static readonly Guid FragmentRoot = new("620ce2a5-ab8f-40a9-86cb-de3c75599b58");
    public static readonly Guid Invoke = new("54fcb24b-e18e-47a2-b4d3-eccbe77599a2");
    public static readonly Guid Toggle = new("56d00bd0-c4f4-433c-a836-1a52a57e0892");
    public static readonly Guid Value = new("c7935180-6fb3-4201-b174-7df73adbf64a");
    public static readonly Guid RangeValue = new("36dc7aef-33e6-4691-afe1-2be7274b3d33");
    public static readonly Guid ExpandCollapse = new("d847d3a5-cab0-4a98-8c32-ecb45c59ad24");
    public static readonly Guid SelectionItem = new("2acad808-b2d4-452d-a407-91ff1ad167b2");
    public static readonly Guid Grid = new("b17d6187-0907-464b-a168-0ef17a1572b1");
    public static readonly Guid GridItem = new("d02541f1-fb81-4d64-ae32-f520f8a6dbd1");
    public static readonly Guid Transform2 = new("4758742f-7ac2-460c-bc48-09fc09308a93");
    // The text pattern's (#2180). HERE, before the tables: a partial class's static fields are set in the order its files
    // are compiled, and the element table read in a later file's field found it still empty, so UI Automation was handed
    // an interface with no id and reported the pattern absent.
    public static readonly Guid TextProvider = new("3589c92c-63f3-4367-99bb-ada653b77cf2");
    public static readonly Guid TextRangeProvider = new("5347ad7b-c355-46f8-aff5-909033582f63");

    private static readonly ComWrappers.ComInterfaceEntry* Elements = BuildElements();
    private static readonly ComWrappers.ComInterfaceEntry* Roots = BuildRoots();
    // A text range's (#2180), set here with the others, after the ids every table reads.
    private static readonly ComWrappers.ComInterfaceEntry* Ranges = BuildRanges();
    private const int ElementCount = 12;
    private const int RootCount = 3;

    /// <summary>What an element exposes: the fragment and every pattern. A pattern its node does not offer is
    /// never handed out (<see cref="UiaProvider.PatternProvider"/> answers null), and its members refuse.</summary>
    public static ComWrappers.ComInterfaceEntry* ElementEntries(out int count)
    {
        count = ElementCount;
        return Elements;
    }

    /// <summary>What the window's root exposes: the fragment and the fragment root.</summary>
    public static ComWrappers.ComInterfaceEntry* RootEntries(out int count)
    {
        count = RootCount;
        return Roots;
    }

    private static ComWrappers.ComInterfaceEntry* BuildElements()
    {
        var entries = Entries(ElementCount);
        entries[0] = new() { IID = Simple, Vtable = SimpleTable() };
        entries[1] = new() { IID = Fragment, Vtable = FragmentTable() };
        entries[2] = new() { IID = Invoke, Vtable = InvokeTable() };
        entries[3] = new() { IID = Toggle, Vtable = ToggleTable() };
        entries[4] = new() { IID = Value, Vtable = ValueTable() };
        entries[5] = new() { IID = RangeValue, Vtable = RangeValueTable() };
        entries[6] = new() { IID = ExpandCollapse, Vtable = ExpandCollapseTable() };
        entries[7] = new() { IID = SelectionItem, Vtable = SelectionItemTable() };
        entries[8] = new() { IID = Grid, Vtable = GridTable() };
        entries[9] = new() { IID = GridItem, Vtable = GridItemTable() };
        entries[10] = new() { IID = TextProvider, Vtable = TextTable() };
        entries[11] = new() { IID = Transform2, Vtable = Transform2Table() };
        return entries;
    }

    private static ComWrappers.ComInterfaceEntry* BuildRoots()
    {
        var entries = Entries(RootCount);
        entries[0] = new() { IID = Simple, Vtable = SimpleTable() };
        entries[1] = new() { IID = Fragment, Vtable = FragmentTable() };
        entries[2] = new() { IID = FragmentRoot, Vtable = FragmentRootTable() };
        return entries;
    }

    private static ComWrappers.ComInterfaceEntry* Entries(int count) =>
        (ComWrappers.ComInterfaceEntry*)RuntimeHelpers.AllocateTypeAssociatedMemory(
            typeof(UiaVtables), sizeof(ComWrappers.ComInterfaceEntry) * count);

    /// <summary>A vtable of <paramref name="slots"/> slots, <c>IUnknown</c>'s three filled.</summary>
    private static IntPtr* Table(int slots)
    {
        var table = (IntPtr*)RuntimeHelpers.AllocateTypeAssociatedMemory(typeof(UiaVtables), sizeof(IntPtr) * slots);
        UiaComWrappers.IUnknownSlots(out table[0], out table[1], out table[2]);
        return table;
    }

    /// <summary>The HRESULT a failure answers: UI Automation's own error when the provider threw one.</summary>
    private static int Failed(Exception error) => error.HResult != 0 ? error.HResult : unchecked((int)0x80004005);

    private static UiaProvider Provider(IntPtr self) => UiaComWrappers.Of<UiaProvider>(self);

    // ---- IRawElementProviderSimple ----------------------------------------------------------------

    private static IntPtr SimpleTable()
    {
        var table = Table(7);
        table[3] = (IntPtr)(delegate* unmanaged<IntPtr, int*, int>)&GetProviderOptions;
        table[4] = (IntPtr)(delegate* unmanaged<IntPtr, int, IntPtr*, int>)&GetPatternProvider;
        table[5] = (IntPtr)(delegate* unmanaged<IntPtr, int, UiaVariant*, int>)&GetPropertyValue;
        table[6] = (IntPtr)(delegate* unmanaged<IntPtr, IntPtr*, int>)&GetHostRawElementProvider;
        return (IntPtr)table;
    }

    [UnmanagedCallersOnly]
    private static int GetProviderOptions(IntPtr self, int* result)
    {
        *result = UiaProvider.Options;
        return Ok;
    }

    /// <summary>The provider of a pattern, as an <c>IUnknown</c>: UI Automation asks it for the pattern's
    /// interface itself.</summary>
    [UnmanagedCallersOnly]
    private static int GetPatternProvider(IntPtr self, int pattern, IntPtr* result)
    {
        *result = IntPtr.Zero;
        try
        {
            if (Provider(self).PatternProvider((UiaPattern)pattern) is { } provider)
                *result = UiaComWrappers.Instance.GetOrCreateComInterfaceForObject(provider, CreateComInterfaceFlags.None);
            return Ok;
        }
        catch (Exception error)
        {
            return Failed(error);
        }
    }

    [UnmanagedCallersOnly]
    private static int GetPropertyValue(IntPtr self, int property, UiaVariant* result)
    {
        *result = default;
        try
        {
            UiaVariant.Write(Provider(self).PropertyValue((UiaProperty)property), result);
            return Ok;
        }
        catch (Exception error)
        {
            return Failed(error);
        }
    }

    [UnmanagedCallersOnly]
    private static int GetHostRawElementProvider(IntPtr self, IntPtr* result)
    {
        *result = IntPtr.Zero;
        try
        {
            *result = Provider(self).HostProvider();
            return Ok;
        }
        catch (Exception error)
        {
            return Failed(error);
        }
    }

    // ---- IRawElementProviderFragment --------------------------------------------------------------

    private static IntPtr FragmentTable()
    {
        var table = Table(9);
        table[3] = (IntPtr)(delegate* unmanaged<IntPtr, int, IntPtr*, int>)&Navigate;
        table[4] = (IntPtr)(delegate* unmanaged<IntPtr, IntPtr*, int>)&GetRuntimeId;
        table[5] = (IntPtr)(delegate* unmanaged<IntPtr, double*, int>)&GetBoundingRectangle;
        table[6] = (IntPtr)(delegate* unmanaged<IntPtr, IntPtr*, int>)&GetEmbeddedFragmentRoots;
        table[7] = (IntPtr)(delegate* unmanaged<IntPtr, int>)&SetFocus;
        table[8] = (IntPtr)(delegate* unmanaged<IntPtr, IntPtr*, int>)&GetFragmentRoot;
        return (IntPtr)table;
    }

    [UnmanagedCallersOnly]
    private static int Navigate(IntPtr self, int direction, IntPtr* result)
    {
        *result = IntPtr.Zero;
        try
        {
            *result = UiaComWrappers.Interface(Provider(self).Navigate(direction), Fragment);
            return Ok;
        }
        catch (Exception error)
        {
            return Failed(error);
        }
    }

    [UnmanagedCallersOnly]
    private static int GetRuntimeId(IntPtr self, IntPtr* result)
    {
        *result = IntPtr.Zero;
        try
        {
            if (Provider(self).RuntimeId is { } id) *result = UiaCore.Integers(id);
            return Ok;
        }
        catch (Exception error)
        {
            return Failed(error);
        }
    }

    /// <summary><c>UiaRect</c>: left, top, width and height, four doubles.</summary>
    [UnmanagedCallersOnly]
    private static int GetBoundingRectangle(IntPtr self, double* result)
    {
        result[0] = result[1] = result[2] = result[3] = 0;
        try
        {
            var (left, top, width, height) = Provider(self).BoundingRectangle;
            result[0] = left;
            result[1] = top;
            result[2] = width;
            result[3] = height;
            return Ok;
        }
        catch (Exception error)
        {
            return Failed(error);
        }
    }

    /// <summary>No fragment roots are embedded: every node is the window's own.</summary>
    [UnmanagedCallersOnly]
    private static int GetEmbeddedFragmentRoots(IntPtr self, IntPtr* result)
    {
        *result = IntPtr.Zero;
        return Ok;
    }

    [UnmanagedCallersOnly]
    private static int SetFocus(IntPtr self)
    {
        try
        {
            Provider(self).SetFocus();
            return Ok;
        }
        catch (Exception error)
        {
            return Failed(error);
        }
    }

    [UnmanagedCallersOnly]
    private static int GetFragmentRoot(IntPtr self, IntPtr* result)
    {
        *result = IntPtr.Zero;
        try
        {
            *result = UiaComWrappers.Interface(Provider(self).FragmentRoot, FragmentRoot);
            return Ok;
        }
        catch (Exception error)
        {
            return Failed(error);
        }
    }

    // ---- IRawElementProviderFragmentRoot ----------------------------------------------------------

    private static IntPtr FragmentRootTable()
    {
        var table = Table(5);
        table[3] = (IntPtr)(delegate* unmanaged<IntPtr, double, double, IntPtr*, int>)&ElementProviderFromPoint;
        table[4] = (IntPtr)(delegate* unmanaged<IntPtr, IntPtr*, int>)&GetFocus;
        return (IntPtr)table;
    }

    /// <summary>The element under the point, or the root itself when the point is on the window and on no
    /// node, as the interface asks.</summary>
    [UnmanagedCallersOnly]
    private static int ElementProviderFromPoint(IntPtr self, double x, double y, IntPtr* result)
    {
        *result = IntPtr.Zero;
        try
        {
            var root = UiaComWrappers.Of<UiaRoot>(self);
            *result = UiaComWrappers.Interface((UiaProvider?)root.ElementAt(x, y) ?? root, Fragment);
            return Ok;
        }
        catch (Exception error)
        {
            return Failed(error);
        }
    }

    [UnmanagedCallersOnly]
    private static int GetFocus(IntPtr self, IntPtr* result)
    {
        *result = IntPtr.Zero;
        try
        {
            *result = UiaComWrappers.Interface(UiaComWrappers.Of<UiaRoot>(self).Focused, Fragment);
            return Ok;
        }
        catch (Exception error)
        {
            return Failed(error);
        }
    }
}
