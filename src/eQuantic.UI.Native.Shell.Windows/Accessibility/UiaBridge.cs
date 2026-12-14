using System.Runtime.InteropServices;
using eQuantic.UI.Native.Components;

namespace eQuantic.UI.Native.Shell.Windows.Accessibility;

/// <summary>
/// ONE window's semantics tree to UI Automation (#310): what Narrator, NVDA and Inspect read, the Windows twin
/// of the AppKit, UIKit and Android bridges, from the same tree. The window hands it <c>WM_GETOBJECT</c>
/// (<see cref="Answer"/>) and each frame it drew (<see cref="FrameDrawn"/>), and tells it when it goes
/// (<see cref="Dispose"/>).
/// <para>
/// Events are raised only once an assistive app asked for the tree, and only while
/// <c>UiaClientsAreListening</c> says one listens, so a person with no assistive app pays nothing: not a read
/// of the tree, not a call into UI Automation.
/// </para>
/// </summary>
internal sealed unsafe class UiaBridge : IDisposable
{
    private readonly IntPtr _hwnd;
    private readonly UiaTree _tree;
    private bool _answered;
    private bool _disposed;

    /// <param name="hwnd">The window.</param>
    /// <param name="host">The host whose frames it draws.</param>
    /// <param name="screen">Where its client area stands on the screen now, and at what scale.</param>
    /// <param name="acted">Told after a reader acted on a node, so the window draws the frame that shows it.</param>
    public UiaBridge(IntPtr hwnd, PhotonHost host, Func<UiaScreen> screen, Action acted)
    {
        _hwnd = hwnd;
        _tree = new UiaTree(host, screen, acted);
        _tree.Root.Host = HostProvider;
    }

    /// <summary>The tree it answers from, for a test.</summary>
    internal UiaTree Tree => _tree;

    private IntPtr HostProvider()
    {
        IntPtr provider;
        return UiaCore.UiaHostProviderFromHwnd(_hwnd, &provider) < 0 ? IntPtr.Zero : provider;
    }

    /// <summary>
    /// Whether <c>WM_GETOBJECT</c>'s object id is UI Automation's own. Any other (an MSAA client's
    /// <c>OBJID_CLIENT</c>) is left to the default procedure, which serves it from this same provider through
    /// UI Automation's MSAA proxy. The id is a 32-bit value, read from the low half of the parameter.
    /// </summary>
    public static bool AsksForUia(nint lParam) => (int)lParam == UiaCore.RootObjectId;

    /// <summary>Answers <c>WM_GETOBJECT</c> with the window's root.</summary>
    public nint Answer(nuint wParam, nint lParam)
    {
        _answered = true;
        var root = UiaComWrappers.Interface(_tree.Root, UiaVtables.Simple);
        try
        {
            return UiaCore.UiaReturnRawElementProvider(_hwnd, wParam, lParam, root);
        }
        finally
        {
            if (root != IntPtr.Zero) Marshal.Release(root);
        }
    }

    /// <summary>
    /// A frame drew: the tree is read again on the next question, and a reader that listens is told what the
    /// frame changed: the elements that left (disconnected), that the children changed, each watched property's
    /// new answer, where the keyboard went, and what each live region said.
    /// </summary>
    public void FrameDrawn(IReadOnlyList<LiveAnnouncement> announcements)
    {
        _tree.FrameDrawn();
        if (_disposed || !_answered) return;

        // Only a reader that listens is worth reading the frame for. What the reads so far found gone is let go
        // all the same: a reader that only asks (Inspect, a test) would otherwise leave behind every element it
        // was handed whose node left.
        var listening = UiaCore.UiaClientsAreListening() != 0;
        if (listening) _tree.Read();
        foreach (var gone in _tree.TakeDeparted()) Disconnect(gone);
        if (!listening) return;

        if (_tree.TakeRestructured())
            Raise(_tree.Root, root => UiaCore.UiaRaiseStructureChangedEvent(root, UiaCore.ChildrenInvalidated, null, 0));

        foreach (var change in _tree.TakeChanges())
        {
            var element = UiaComWrappers.Interface(change.Element, UiaVtables.Simple);
            if (element == IntPtr.Zero) continue;
            var before = default(UiaVariant);
            var now = default(UiaVariant);
            try
            {
                UiaVariant.Write(change.Old, &before);
                UiaVariant.Write(change.New, &now);
                UiaCore.UiaRaiseAutomationPropertyChangedEvent(element, (int)change.Property, before, now);
            }
            finally
            {
                UiaVariant.Clear(&before);
                UiaVariant.Clear(&now);
                Marshal.Release(element);
            }
        }

        foreach (var (element, raised) in _tree.TakeTextEvents())
            Raise(element, provider => UiaCore.UiaRaiseAutomationEvent(provider, raised));

        if (_tree.TakeFocusMove() is { } focused)
            Raise(focused, element => UiaCore.UiaRaiseAutomationEvent(element, UiaCore.AutomationFocusChangedEvent));

        foreach (var announcement in announcements)
        {
            if (UiaAnnouncement.Of(announcement) is not { } said) continue;
            // On the region's element, or on the window when the region already left the tree.
            UiaProvider source = _tree.Find(announcement.Id) is { } region ? region : _tree.Root;
            var text = Marshal.StringToBSTR(said.Text);
            var activity = Marshal.StringToBSTR(UiaAnnouncement.Activity);
            try
            {
                Raise(source, provider =>
                    UiaCore.UiaRaiseNotificationEvent(provider, UiaAnnouncement.Kind, said.Processing, text, activity));
            }
            finally
            {
                Marshal.FreeBSTR(text);
                Marshal.FreeBSTR(activity);
            }
        }
    }

    /// <summary>Calls <paramref name="raise"/> with the provider's <c>IRawElementProviderSimple</c>. A failed
    /// HRESULT is not an error worth stopping a frame for: a reader that missed one event reads the element
    /// again on its next question.</summary>
    private static void Raise(UiaProvider provider, Func<IntPtr, int> raise)
    {
        var simple = UiaComWrappers.Interface(provider, UiaVtables.Simple);
        if (simple == IntPtr.Zero) return;
        try
        {
            raise(simple);
        }
        finally
        {
            Marshal.Release(simple);
        }
    }

    private static void Disconnect(UiaProvider provider) => Raise(provider, UiaCore.UiaDisconnectProvider);

    /// <summary>
    /// The window is going: UI Automation is told the window has no provider any more
    /// (<c>UiaReturnRawElementProvider</c> with none), and every provider it was handed is disconnected, so a
    /// reader holding one hears it is gone rather than calling into a window that is not there.
    /// </summary>
    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        if (!_answered) return;
        UiaCore.UiaReturnRawElementProvider(_hwnd, 0, 0, IntPtr.Zero);
        foreach (var element in _tree.Elements)
            if (element.Connected) Disconnect(element);
        foreach (var gone in _tree.TakeDeparted()) Disconnect(gone);
        Disconnect(_tree.Root);
    }
}
