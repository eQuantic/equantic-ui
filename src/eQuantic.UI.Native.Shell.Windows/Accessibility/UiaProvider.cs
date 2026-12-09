using System.Runtime.InteropServices;

namespace eQuantic.UI.Native.Shell.Windows.Accessibility;

/// <summary>
/// What UI Automation asks of ANY provider, the window's root and each element alike: the two interfaces
/// every fragment implements (<c>IRawElementProviderSimple</c> and <c>IRawElementProviderFragment</c>), as
/// managed members. <see cref="UiaVtables"/> holds the one set of COM entry points that calls them, and
/// <see cref="UiaComWrappers"/> hands an instance to COM.
/// <para>
/// A member that cannot answer throws a <see cref="COMException"/> with UI Automation's own error
/// (<see cref="ElementNotAvailable"/>, <see cref="ElementNotEnabled"/>, <see cref="InvalidOperation"/>,
/// <see cref="NotSupported"/>), which the entry point returns as its HRESULT: nothing crosses into COM as an
/// exception.
/// </para>
/// </summary>
internal abstract unsafe class UiaProvider
{
    /// <summary><c>ProviderOptions_ServerSideProvider | ProviderOptions_UseComThreading</c>: UI Automation
    /// calls the provider on the window's own thread, the single-threaded apartment it joined, so the host,
    /// which is not thread-safe, is read only between two frames.</summary>
    public const int Options = 2 | 32;

    /// <summary><c>UIA_E_ELEMENTNOTAVAILABLE</c>: the element's node left the tree.</summary>
    public const int ElementNotAvailable = unchecked((int)0x80040201);

    /// <summary><c>UIA_E_ELEMENTNOTENABLED</c>: the node is disabled.</summary>
    public const int ElementNotEnabled = unchecked((int)0x80040200);

    /// <summary><c>UIA_E_NOTSUPPORTED</c>: what was asked is not offered.</summary>
    public const int NotSupported = unchecked((int)0x80040204);

    /// <summary><c>UIA_E_INVALIDOPERATION</c>: the node is there, and the action did nothing.</summary>
    public const int InvalidOperation = unchecked((int)0x80131509);

    // NavigateDirection's values.
    public const int Parent = 0;
    public const int NextSibling = 1;
    public const int PreviousSibling = 2;
    public const int FirstChild = 3;
    public const int LastChild = 4;

    /// <summary>The provider of <paramref name="pattern"/>, or null when it is not offered.</summary>
    public abstract UiaProvider? PatternProvider(UiaPattern pattern);

    /// <summary>The answer to <paramref name="property"/>; <see cref="UiaValue.Empty"/> for UI Automation's
    /// default.</summary>
    public abstract UiaValue PropertyValue(UiaProperty property);

    /// <summary>The HWND's own provider, for the root, which UI Automation merges with it; null (zero) for an
    /// element.</summary>
    public abstract IntPtr HostProvider();

    /// <summary>The provider in <paramref name="direction"/> (<c>NavigateDirection</c>: parent, next sibling,
    /// previous sibling, first child, last child), or null.</summary>
    public abstract UiaProvider? Navigate(int direction);

    /// <summary>The runtime id, or null for the root, whose id its host provider gives.</summary>
    public abstract int[]? RuntimeId { get; }

    /// <summary>Left, top, width and height on the screen, in physical pixels.</summary>
    public abstract (double Left, double Top, double Width, double Height) BoundingRectangle { get; }

    public abstract void SetFocus();

    public abstract UiaRoot FragmentRoot { get; }

    /// <summary>The COM interfaces an instance exposes, for <see cref="UiaComWrappers"/>.</summary>
    public abstract ComWrappers.ComInterfaceEntry* ComEntries(out int count);

    /// <summary>The error UI Automation reads for <paramref name="hresult"/>.</summary>
    public static COMException Error(int hresult) => new($"UI Automation error 0x{hresult:X8}", hresult);
}
