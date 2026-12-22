using System.Runtime.InteropServices;

namespace eQuantic.UI.Native.Shell.Windows.Accessibility;

/// <summary>
/// The window to UI Automation (#310): the fragment root every element's parent is, which answers what is
/// under a point and what holds the keyboard. Its name, its control type and where it stands are the
/// window's own, which UI Automation reads from the HWND's provider (<see cref="HostProvider"/>) and merges
/// with this one, so the root answers none of them itself.
/// </summary>
internal sealed unsafe class UiaRoot : UiaProvider
{
    private readonly UiaTree _tree;

    public UiaRoot(UiaTree tree) => _tree = tree;

    /// <summary>The HWND's own provider, which the bridge asks <c>UiaHostProviderFromHwnd</c> for; null in a
    /// test, which has no window.</summary>
    public Func<IntPtr>? Host { get; set; }

    public override UiaProvider? PatternProvider(UiaPattern pattern) => null;

    public override UiaValue PropertyValue(UiaProperty property) => UiaValue.Empty;

    public override IntPtr HostProvider() => Host?.Invoke() ?? IntPtr.Zero;

    public override UiaProvider? Navigate(int direction)
    {
        _tree.Read();
        return direction switch
        {
            FirstChild => _tree.First,
            LastChild => _tree.Last,
            // The window's parent and siblings are the desktop's, which UI Automation knows from the HWND.
            _ => null,
        };
    }

    public override int[]? RuntimeId => null;

    /// <summary>Empty: the HWND's provider gives the window's.</summary>
    public override (double Left, double Top, double Width, double Height) BoundingRectangle => default;

    /// <summary>The window takes the keyboard through the HWND, which UI Automation focuses itself.</summary>
    public override void SetFocus()
    {
    }

    public override UiaRoot FragmentRoot => this;

    /// <summary>The element under a point on the screen, in physical pixels, or null for the window itself.</summary>
    public UiaElement? ElementAt(double x, double y)
    {
        _tree.Read();
        var (left, top) = _tree.Screen.ToClient(x, y);
        return _tree.At(left, top);
    }

    /// <summary>The element whose node holds the keyboard, or null for the window itself.</summary>
    public UiaElement? Focused
    {
        get
        {
            _tree.Read();
            return _tree.FocusedId is { } id ? _tree.Find(id) : null;
        }
    }

    public override ComWrappers.ComInterfaceEntry* ComEntries(out int count) => UiaVtables.RootEntries(out count);
}
