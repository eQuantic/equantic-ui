using CoreFoundation;
using CoreGraphics;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Primitives;
using Foundation;
using ObjCRuntime;
using UIKit;

namespace eQuantic.UI.Native.Shell.iOS;

/// <summary>
/// The menu of the text a finger selected, which is UIKit's own (#3432): Cut, Copy, Paste and Select All in the words of the
/// phone, and the one Paste that takes another app's text without asking the person for leave. Photon draws its fields, so
/// UIKit has no text view to open it over, and it is opened here over what the host says (<see cref="PhotonHost.TextMenu"/>).
/// <para>
/// UIKit builds the menu itself: it asks the responders which of the standard actions they can perform
/// (<see cref="Performs"/>), names those, and sends the one that is chosen to them (<see cref="Perform"/>).
/// </para>
/// </summary>
internal sealed class PhotonTextMenu : UIEditMenuInteractionDelegate
{
    private readonly PhotonView _view;
    private readonly PhotonHost _host;
    private readonly UIEditMenuInteraction? _menu;

    /// <summary>What is on the screen, or null for none.</summary>
    private TextMenu? _shown;

    internal PhotonTextMenu(PhotonView view, PhotonHost host)
    {
        _view = view;
        _host = host;
        if (!OperatingSystem.IsIOSVersionAtLeast(16)) return;
        _menu = new UIEditMenuInteraction(this);
        view.AddInteraction(_menu);
    }

    /// <summary>Whether a finger is on the screen: a menu UIKit closes then is one it lands beside, and the host, which hears
    /// that finger too, says whether it comes back.</summary>
    internal Func<bool> Touched { get; init; } = () => false;

    /// <summary>What an action did to the field, told to the keyboard, whose text is a copy of it.</summary>
    internal Action Edited { get; init; } = () => { };

    /// <summary>Shows what the host says after a frame.</summary>
    internal void Sync()
    {
        if (_host.TextMenu is not { } menu)
        {
            if (_shown is null) return;
            _shown = null;
            Close();
            return;
        }
        if (menu == _shown) return;
        var stood = _shown;
        _shown = menu;
        if (stood is null) Open(menu);
        else Change(menu);
    }

    private void Open(TextMenu menu)
    {
        var over = Box(menu.Over);
        if (_menu is not null && OperatingSystem.IsIOSVersionAtLeast(16))
        {
            _menu.PresentEditMenu(UIEditMenuConfiguration.Create(null, new CGPoint(over.GetMidX(), over.GetMidY())));
            return;
        }
        // The menu of iOS 15 asks the first responder, which the keyboard's proxy is, of a field that is only read too.
        UIMenuController.SharedMenuController.ShowMenu(_view, over);
    }

    private void Change(TextMenu menu)
    {
        if (_menu is not null && OperatingSystem.IsIOSVersionAtLeast(16))
        {
            _menu.ReloadVisibleMenu();
            _menu.UpdateVisibleMenuPosition(animated: false);
            return;
        }
        UIMenuController.SharedMenuController.ShowMenu(_view, Box(menu.Over));
    }

    private void Close()
    {
        if (_menu is not null && OperatingSystem.IsIOSVersionAtLeast(16)) _menu.DismissMenu();
        else UIMenuController.SharedMenuController.HideMenu(_view);
    }

    /// <summary>What the menu stands over and points at.</summary>
    public override CGRect GetTargetRect(UIEditMenuInteraction interaction, UIEditMenuConfiguration configuration) =>
        _shown is { } menu ? Box(menu.Over) : CGRect.Empty;

    /// <summary>UIKit is putting the menu away. When nobody asked it to and no finger did, it is over: the app went to the
    /// background, say. A finger beside the menu closes it before the view hears that finger, so it is looked for after.</summary>
    public override void WillDismissMenu(UIEditMenuInteraction interaction, UIEditMenuConfiguration configuration,
        IUIEditMenuInteractionAnimating animator)
    {
        if (_shown is null) return;
        _shown = null;
        DispatchQueue.MainQueue.DispatchAsync(() =>
        {
            if (_shown is null && !Touched()) _host.CloseTextMenu();
        });
    }

    /// <summary>Whether the field can do <paramref name="action"/> now, with this menu open or not: the bar over an iPad's
    /// keyboard and the gestures of three fingers ask too. Null for an action that is none of the text's, and where no field is
    /// edited.</summary>
    internal bool? Performs(Selector action) =>
        _host.TextTarget is not null && CommandOf(action) is { } command ? _host.CanRunTextCommand(command) : null;

    /// <summary>Does what was chosen. Answers false where no field is edited, and UIKit does what it does.</summary>
    internal bool Perform(TextCommands command)
    {
        if (_host.TextTarget is null) return false;
        if (_host.RunTextCommand(command)) Edited();
        return true;
    }

    /// <summary>Whether <paramref name="action"/> is one of the text's four.</summary>
    internal static bool IsOfTheText(Selector action) => CommandOf(action) is not null;

    private static TextCommands? CommandOf(Selector action) => action.Name switch
    {
        "cut:" => TextCommands.Cut,
        "copy:" => TextCommands.Copy,
        "paste:" => TextCommands.Paste,
        "selectAll:" => TextCommands.SelectAll,
        _ => null,
    };

    private static CGRect Box(Rect box) => new(box.X, box.Y, box.Width, box.Height);
}
