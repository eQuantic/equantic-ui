using System.Runtime.InteropServices;
using eQuantic.UI.Primitives;
using static eQuantic.UI.Native.Shell.Windows.OleDragDrop;

namespace eQuantic.UI.Native.Shell.Windows;

/// <summary>
/// The window's OLE drop target (#1216): files a person drags from the file manager over a Photon window reach the
/// host's <c>DropTarget</c>s. Only files count, as on the web: a drag that carries text or a link is refused here
/// and the cursor says so.
/// <para>
/// The window hands it where the files are in its own terms, dp from its client area, through
/// <paramref name="toWindow"/>; the host answers which target is under them, and whether it takes files, which is
/// the effect the cursor shows. The files a drop carries are opened by <paramref name="open"/>, the same opening
/// the file picker uses, so a dropped file and a chosen one are one kind of <c>PickedFile</c>.
/// </para>
/// <para>
/// OLE calls it on the window's own thread, between two of its messages, which a single-threaded apartment
/// guarantees, so the host is never entered while a frame is built: the window registers it only on one, as it
/// does its UI Automation bridge.
/// </para>
/// </summary>
internal sealed unsafe class WindowsFileDrop(
    Func<PointL, Point> toWindow,
    Func<Point, bool> over,
    Action left,
    Func<Point, IReadOnlyList<PickedFile>, bool> drop,
    Func<string, PickedFile?> open,
    Action changed)
{
    private bool _carriesFiles;
    private IntPtr _hwnd;
    private IntPtr _target;

    /// <summary>Registers this target with <paramref name="hwnd"/>. Answers whether OLE took it: a thread that is
    /// not a single-threaded apartment is refused, and the window then takes no files.</summary>
    public bool Register(IntPtr hwnd)
    {
        if (OleInitialize(IntPtr.Zero) < 0) return false;
        var target = Interface();
        if (RegisterDragDrop(hwnd, target) < 0)
        {
            Marshal.Release(target);
            return false;
        }
        (_hwnd, _target) = (hwnd, target);
        return true;
    }

    /// <summary>Takes the target back from the window, before the window goes.</summary>
    public void Revoke()
    {
        if (_hwnd == IntPtr.Zero) return;
        RevokeDragDrop(_hwnd);
        Marshal.Release(_target);
        (_hwnd, _target) = (IntPtr.Zero, IntPtr.Zero);
    }

    /// <summary>This target's <c>IDropTarget</c>, with a reference the caller owns.</summary>
    internal IntPtr Interface()
    {
        var unknown = FileDropComWrappers.Instance.GetOrCreateComInterfaceForObject(this, CreateComInterfaceFlags.None);
        try
        {
            Marshal.ThrowExceptionForHR(Marshal.QueryInterface(unknown, in IID_IDropTarget, out var target));
            return target;
        }
        finally
        {
            Marshal.Release(unknown);
        }
    }

    internal void Enter(IntPtr data, PointL point, uint* effect)
    {
        _carriesFiles = CarriesFiles(data);
        Over(point, effect);
    }

    internal void Over(PointL point, uint* effect)
    {
        var takes = _carriesFiles && over(toWindow(point));
        if (effect is not null) *effect = takes ? DROPEFFECT_COPY : DROPEFFECT_NONE;
        changed();
    }

    internal void Leave()
    {
        if (_carriesFiles) left();
        _carriesFiles = false;
        changed();
    }

    internal void Drop(IntPtr data, PointL point, uint* effect)
    {
        if (!_carriesFiles)
        {
            // A drag that carries no files was never over anything here, and is refused.
            if (effect is not null) *effect = DROPEFFECT_NONE;
            return;
        }
        _carriesFiles = false;
        var files = PathsIn(data).Select(open).OfType<PickedFile>().ToList();
        // A refused drop, or one whose paths no longer open, still ends every target's "over", which the host does
        // whatever it answers.
        var taken = drop(toWindow(point), files);
        if (effect is not null) *effect = taken ? DROPEFFECT_COPY : DROPEFFECT_NONE;
        changed();
    }
}
