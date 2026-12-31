using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Components;

/// <summary>
/// The menu of the text a finger selected (#3432). The host says what stands in it and over what (<see cref="TextMenu"/>), and a
/// shell shows the platform's own: it is in the language of the phone, it looks as that version of the system does, and on an
/// iPhone it is the one that pastes another app's text without asking for leave.
/// </summary>
public sealed partial class PhotonHost
{
    /// <summary>Whether the menu is open. It may not be shown yet, or not now: see <see cref="TextMenu"/>.</summary>
    private bool _menuOpen;

    /// <summary>What it stood over at the last frame, which it waits to find at rest.</summary>
    private Rect? _menuOver;

    /// <summary>Whether the clipboard had something to paste when the menu was last shown.</summary>
    private bool _pastes;

    /// <summary>
    /// The menu to show now, as of the last frame, or null for none. There is none while a finger is down, nor while what it
    /// stands over moves, under a scroll or a keyboard that rises, and it is back once that rests. A shell shows it after each frame as this
    /// says, tells the host what was chosen in it (<see cref="RunTextCommand"/>), and says when the platform closed it by itself
    /// (<see cref="CloseTextMenu"/>).
    /// </summary>
    public TextMenu? TextMenu { get; private set; }

    /// <summary>Whether the clipboard holds text, asked of the platform without reading it: reading it asks the person on an
    /// iPhone, and Android tells them. Null where a shell cannot say, and then a paste is offered.</summary>
    public Func<bool>? ClipboardHoldsText { get; set; }

    /// <summary>The platform closed the menu the host said (<see cref="TextMenu"/>): a tap beside it, which it heard before the
    /// host. One the host has not said yet is not closed: UIKit puts its menu away once a command of it ran, and what that command opened
    /// comes after.</summary>
    public void CloseTextMenu()
    {
        if (TextMenu is not null) EndTextMenu();
    }

    private void EndTextMenu()
    {
        _menuOpen = false;
        _menuOver = null;
        TextMenu = null;
    }

    /// <summary>
    /// Does <paramref name="command"/>, one of <see cref="TextCommands"/>, in the field being edited, as its chord does from a keyboard,
    /// and closes the menu. The one for the whole text leaves it open, with what can be done to all of it. On a phone that is not
    /// Apple's, a copy leaves the caret where the selection ended, as its own fields do. Answers false when the command has
    /// nothing to do there.
    /// </summary>
    public bool RunTextCommand(TextCommands command)
    {
        if (!CanRunTextCommand(command) || TextTarget is not { } entry) return false;
        EndTextMenu();
        switch (command)
        {
            case TextCommands.Cut:
                CutSelection(entry);
                break;
            case TextCommands.Copy:
                CopySelection(entry);
                if (KeyboardConvention != KeyboardConvention.Apple) MoveCaret(Selection.End, selecting: false);
                break;
            case TextCommands.Paste:
                PasteText();
                break;
            case TextCommands.SelectAll:
                SelectAllText();
                LeaveByFinger();
                OpenTextMenu();
                break;
        }
        NeedsRender = true;
        return true;
    }

    /// <summary>Whether <paramref name="command"/> has something to do in the field being edited now, with the menu open or not:
    /// a phone's keyboard may have buttons and gestures of its own for them.</summary>
    public bool CanRunTextCommand(TextCommands command)
    {
        if (TextTarget is not { Disabled: false } entry || EditedValue is null) return false;
        _pastes = HasSomethingToPaste();
        return (Offered(entry) & command) != 0;
    }

    private void OpenTextMenu()
    {
        _menuOpen = true;
        _menuOver = null;
        NeedsRender = true;
    }

    /// <summary>A touch on what the menu stands over opens it, or puts away the one that was there as the finger landed.</summary>
    private void ToggleTextMenu()
    {
        if (_press.MenuStood) EndTextMenu();
        else OpenTextMenu();
    }

    /// <summary>What has something to do in the field being edited, <paramref name="entry"/>.</summary>
    private TextCommands Offered(TextEntry entry)
    {
        var (start, end) = Selection;
        // One with no handler refuses every edit, as one that is only read does.
        var writes = entry is { ReadOnly: false, OnChanged: not null };
        var offered = TextCommands.None;
        if (end > start && !entry.Obscure && Clipboard is not null) offered |= writes ? TextCommands.Cut | TextCommands.Copy : TextCommands.Copy;
        if (writes && _pastes) offered |= TextCommands.Paste;
        if (end - start < EditedValue!.Length) offered |= TextCommands.SelectAll;
        return offered;
    }

    private bool HasSomethingToPaste() => Clipboard is not null && ClipboardHoldsText?.Invoke() != false;

    /// <summary>
    /// After a frame: what menu there is to show. It closes with the selection it was opened for, and what it stands over is
    /// compared with where that was a frame ago, since a menu of the platform's does not follow the page.
    /// </summary>
    private void SettleTextMenu()
    {
        var shown = TextMenu is not null;
        TextMenu = null;
        if (!_menuOpen) return;
        if (!ByFinger || TextTarget is not { Disabled: false } entry)
        {
            EndTextMenu();
            return;
        }
        if (FingerDown) return;
        var over = WhatItStandsOver();
        if (over != _menuOver)
        {
            _menuOver = over;
            NeedsRender |= over is not null;
            return;
        }
        if (over is not { } rest) return;
        // Asked as it comes up, and not at every frame it stays.
        if (!shown) _pastes = HasSomethingToPaste();
        if (Offered(entry) is not TextCommands.None and var offered) TextMenu = new TextMenu(rest, offered);
    }

    /// <summary>Whether a finger is on the screen.</summary>
    private bool FingerDown
    {
        get
        {
            foreach (var press in _presses)
                if (press is { Held: true, Kind: PointerKind.Touch }) return true;
            return false;
        }
    }

    /// <summary>What is selected, as far as the field shows it, with the handles at its ends, or the caret where nothing is, in window
    /// coordinates. Null when none of it is seen.</summary>
    private Rect? WhatItStandsOver()
    {
        if (FieldAt(_textAt) is not (>= 0 and var i)) return null;
        var fields = _lastFrame!.TextRegions;
        var text = TextOf(fields[i]);
        var room = RoomOf(i);
        var (start, end) = Selection;
        var first = PlaceIn(i, text, start, start == end && _caretUpstream);
        var last = start == end ? first : PlaceIn(i, text, end, true);
        // Over several lines it is as wide as the field.
        var (left, right) = first.Y == last.Y ? (first.X, last.Right) : (0, room.Width);
        (left, right) = (Math.Clamp(left, 0, room.Width), Math.Clamp(right, 0, room.Width));
        var (top, bottom) = (MathF.Max(0, first.Top), MathF.Min(room.Height, last.Bottom));
        if (bottom <= top || right <= left) return null;
        var box = ToScreen(fields, i, fields[i].Bounds, Rect.FromLTRB(left, top, right, bottom))
            .Intersect(fields[i].Visible ?? fields[i].Bounds);
        // As the handles, it is none of what a panel over the field covers.
        if (box.IsEmpty || UnderAPanel(fields, i, box.Center)) return null;
        foreach (var handle in Handles())
            box = Rect.FromLTRB(MathF.Min(box.Left, handle.Drawn.Left), MathF.Min(box.Top, handle.Drawn.Top),
                MathF.Max(box.Right, handle.Drawn.Right), MathF.Max(box.Bottom, handle.Drawn.Bottom));
        return box with { Y = box.Y - _lift };
    }

    // ---- The commands, which the keys run too ---------------------------------------------------

    private void SelectAllText()
    {
        _anchor = 0;
        Caret = EditedValue?.Length ?? 0;
        NeedsRender = true;
    }

    private void CopySelection(TextEntry entry)
    {
        var (start, end) = Selection;
        if (start != end && Copyable(entry, FieldText.Of(_textAt, entry), start, end) is { Length: > 0 } copied)
            Clipboard?.Write(copied);
    }

    private void CutSelection(TextEntry entry)
    {
        var (start, end) = Selection;
        if (start == end) return;
        // An obscured field cuts by DELETING only: writing its dots' secret out is not its call, and writing "" would
        // clear what the user already had there.
        CopySelection(entry);
        Commit(entry, FieldText.Of(_textAt, entry).Remove(start, end - start), start, clearAnchor: true);
    }

    private void PasteText()
    {
        if (Clipboard is { } clipboard) _ = PasteFromAsync(clipboard);
    }
}
