using Android.Graphics;
using Android.Views;
using eQuantic.UI.Native.Components;

namespace eQuantic.UI.Native.Shell.Android;

/// <summary>
/// The menu of the text a finger selected, which is Android's own floating bar (#3432): Cut, Copy, Paste and Select all in the
/// words of the phone, as over any text field. Photon draws its fields, so there is no <c>TextView</c> to open the bar, and it
/// is opened here over what the host says (<see cref="PhotonHost.TextMenu"/>).
/// </summary>
internal sealed class PhotonTextMenu : ActionMode.Callback2
{
    /// <summary>What each command is on Android: the id its own menus give it, which is also what a service that reads the
    /// screen looks for, and the system's word for it, in the order its fields have them.</summary>
    private static readonly (TextCommands Command, int Id, int Title)[] Items =
    [
        (TextCommands.Cut, global::Android.Resource.Id.Cut, global::Android.Resource.String.Cut),
        (TextCommands.Copy, global::Android.Resource.Id.Copy, global::Android.Resource.String.Copy),
        (TextCommands.Paste, global::Android.Resource.Id.Paste, global::Android.Resource.String.Paste),
        (TextCommands.SelectAll, global::Android.Resource.Id.SelectAll, global::Android.Resource.String.SelectAll),
    ];

    private readonly PhotonSurfaceView _view;
    private readonly PhotonHost _host;
    private readonly Action _edited;

    /// <summary>What is on the screen, and the bar that shows it, or null for none.</summary>
    private TextMenu? _shown;
    private ActionMode? _bar;

    /// <param name="view">The view the app is drawn in.</param>
    /// <param name="host">What is edited in it.</param>
    /// <param name="edited">Tells the keyboard, whose text is a copy of the field's, what a command did to it.</param>
    internal PhotonTextMenu(PhotonSurfaceView view, PhotonHost host, Action edited) =>
        (_view, _host, _edited) = (view, host, edited);

    /// <summary>Shows what the host says after a frame.</summary>
    internal void Sync()
    {
        if (_host.TextMenu == _shown) return;
        var stood = _shown;
        _shown = _host.TextMenu;
        if (_shown is not { } menu)
        {
            Close();
            return;
        }
        if (_bar is null)
        {
            _bar = _view.StartActionMode(this, ActionModeType.Floating);
            return;
        }
        if (stood?.Commands != menu.Commands) _bar.Invalidate();
        _bar.InvalidateContentRect();
    }

    private void Close()
    {
        var bar = _bar;
        _bar = null;
        bar?.Finish();
    }

    public override bool OnCreateActionMode(ActionMode? mode, IMenu? menu) => Fill(menu);

    public override bool OnPrepareActionMode(ActionMode? mode, IMenu? menu) => Fill(menu);

    private bool Fill(IMenu? menu)
    {
        if (menu is null || _shown is not { } shown) return false;
        menu.Clear();
        foreach (var (command, id, title) in Items)
            if ((shown.Commands & command) != 0)
                menu.Add(0, id, (int)command, title)!.SetShowAsAction(ShowAsAction.Always);
        return true;
    }

    public override bool OnActionItemClicked(ActionMode? mode, IMenuItem? item)
    {
        foreach (var (command, id, _) in Items)
        {
            if (id != item?.ItemId) continue;
            if (_host.RunTextCommand(command)) _edited();
            return true;
        }
        return false;
    }

    /// <summary>Where what is selected is, in the view's own pixels: Android stands the bar over it, or under it where there is
    /// no room.</summary>
    public override void OnGetContentRect(ActionMode? mode, View? view, Rect? outRect)
    {
        if (_shown is not { } shown) return;
        // Read each time: the person may change the size of the display, or unfold the phone, with the app open.
        var (over, scale) = (shown.Over, _view.Resources!.DisplayMetrics!.Density);
        outRect?.Set((int)(over.Left * scale), (int)(over.Top * scale), (int)(over.Right * scale), (int)(over.Bottom * scale));
    }

    /// <summary>The bar is gone. When this did not ask it to, Android did, and the host's menu is over too.</summary>
    public override void OnDestroyActionMode(ActionMode? mode)
    {
        if (_bar is null || mode is null || !mode.Equals(_bar)) return;
        (_bar, _shown) = (null, null);
        _host.CloseTextMenu();
    }
}
