using CoreGraphics;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Primitives;
using Foundation;
using UIKit;
using ObjC = eQuantic.UI.Native.Shell.Apple.ObjC;

namespace eQuantic.UI.Native.Shell.iOS;

/// <summary>
/// The phone's keyboard on iOS. It opens when the host's edit begins, starts over when the edit
/// moves, closes when it ends, and keeps the proxy it types into (<see cref="PhotonTextProxy"/>) and
/// the host's field in step through a <see cref="TextInputSession"/>, read after each frame.
/// <para>
/// A FIELD is a document: the proxy holds its editing value, UIKit edits it (a word autocorrected,
/// a suggestion picked, dictation, a composition, which UIKit keeps IN the text as the host does),
/// and every change goes to the host as the field's whole new state. A change the host makes goes
/// back into the proxy. A CODE SURFACE or a SHEET keeps its text to itself: the proxy stays empty,
/// and what is typed reaches the host as text and keys, as on a desktop.
/// </para>
/// <para>
/// The keyboard's frame becomes the host's <see cref="PhotonHost.ViewInsets"/>, so the tree lays
/// out above it and the field being edited is scrolled into what is left.
/// </para>
/// </summary>
internal sealed class PhotonKeyboard : IDisposable
{
    private readonly UIView _view;
    private readonly PhotonHost _host;
    private readonly TextInputSession _session;
    private readonly PhotonTextProxy _proxy = new();
    private readonly NSObject _moved;
    private readonly NSObject _hidden;
    private bool _applying;
    private bool _resigning;

    internal PhotonKeyboard(UIView view, PhotonHost host)
    {
        _view = view;
        _host = host;
        _session = new TextInputSession(host);
        _proxy.Changed += (_, _) => Edited();
        _proxy.SelectionChanged += (_, _) => Edited();
        // The person put the keyboard away (an iPad's hide key): the edit ends with it.
        _proxy.Ended += (_, _) =>
        {
            if (!_resigning) _host.EndEditing();
        };
        _proxy.ShouldChangeText = ShouldChange;
        _proxy.BackspaceTaken = Backspace;
        _proxy.KeyTaken = Key;
        view.AddSubview(_proxy);
        _moved = UIKeyboard.Notifications.ObserveWillChangeFrame((_, e) => Covered(e.FrameEnd));
        _hidden = UIKeyboard.Notifications.ObserveWillHide((_, _) => _host.ViewInsets = default);
    }

    /// <summary>
    /// Follows the caret a touch moved, without waiting for the frame: what is typed until then would
    /// be for the field the caret left, and go nowhere (#3371). A caret that left for no field waits
    /// for it, since the app may be putting it back (a send button that keeps the keyboard open).
    /// </summary>
    internal void Follow()
    {
        Finish();
        if (_host.HasTextFocus) Sync();
    }

    /// <summary>
    /// Gives the field the caret left what was typed in it before the finger lifted, or before the frame
    /// when that comes first (#3371): what the proxy took since the caret left, and the letters UIKit
    /// still holds, the app having been busy. Asked BEFORE the frame builds what the app did with the
    /// field, or a field it emptied would be given its old text again. UIKit
    /// types those when the proxy takes another text, and not when it takes its own or its selection
    /// again, so it is given one: the proxy is about to be another field's, or nobody's. A field the caret
    /// is still in is left alone, and with it the word being typed there. The proxy keeps what the field
    /// was given, so asking twice before the frame gives it the same.
    /// </summary>
    internal void Finish()
    {
        if (!_session.HasLeft) return;
        string finished;
        _applying = true;
        try
        {
            // The caret left, so the composition is over: UIKit would write the whole of it again in the other text.
            if (_proxy.MarkedTextRange is not null) _proxy.UnmarkText();
            var left = Held();
            var other = left.Text.Length == 0 ? " " : "";
            _proxy.Text = other;
            var holds = _proxy.Text ?? "";
            var typed = holds.StartsWith(other, StringComparison.Ordinal) ? holds[other.Length..] : "";
            finished = TextInputSession.WithTyped(left, left.Text + typed).Text;
            _proxy.Text = finished;
        }
        finally
        {
            _applying = false;
        }
        _session.Finish(finished);
    }

    /// <summary>The menu of the text asks the proxy too, the first responder, what it can do (#3432).</summary>
    internal PhotonTextMenu? Menu
    {
        set => _proxy.TextMenu = value;
    }

    /// <summary>Puts into the proxy what the menu did to the field, so UIKit's next edit starts from it.</summary>
    internal void Refresh()
    {
        if (_session.Target == TextInputTarget.Text && _host.EditingValue is { } value) Show(value);
    }

    /// <summary>Does what the session says after a frame: open, start over, close, or take the
    /// field's new state into the proxy. Then the proxy follows the caret.</summary>
    internal void Sync()
    {
        var change = _session.Poll();
        switch (change)
        {
            case TextInputChange.Began or TextInputChange.Retargeted:
                Configure();
                break;
            case TextInputChange.Ended:
                Resign();
                // Emptied, so the last field's text (a password, say) does not stay behind in it.
                Show(TextEditingValue.Collapsed("", 0));
                break;
            case TextInputChange.ValueChanged when _session.Target == TextInputTarget.Text:
                Show(_session.Value);
                break;
        }
        if (_session.Target == TextInputTarget.None && !Reads)
        {
            if (_proxy.InputView is null) return;
            Resign();
            _proxy.InputView = null;
            return;
        }
        // With a view of its own where the keyboard goes, UIKit brings none up.
        if (Reads) _proxy.InputView ??= new UIView();
        Place();
        // Taken whenever the window can give it: the first frame may come before the view is on
        // screen, and an autofocused field would otherwise never open the keyboard.
        if (!_proxy.IsFirstResponder && _view.Window?.IsKeyWindow == true) _proxy.BecomeFirstResponder();
    }

    /// <summary>Whether the caret is in a field that is only read. Nothing is typed there and no keyboard opens, but the keys of
    /// one attached to the device reach the app through the proxy, and so does the menu of iOS 15: it stays the first
    /// responder, and empty.</summary>
    private bool Reads => _session.Target == TextInputTarget.None && _host.TextTarget is { ReadOnly: true };

    /// <summary>
    /// Describes what is being edited to the keyboard: prose for a field, with autocorrection and
    /// suggestions; nothing of the kind for a field that hides what is typed, for a value (an e-mail
    /// address, a number: the field's kind), or for code. The kind picks the keyboard and the autofill
    /// offered. A keyboard already open takes the new description; one that has to become a secure
    /// keyboard, or another kind's, is closed and opened again, which is when iOS reads those.
    /// </summary>
    private void Configure()
    {
        var field = _session.Target == TextInputTarget.Text;
        var kind = field ? _session.Kind : TextEntryKind.Text;
        var prose = field && !_session.Obscure && kind == TextEntryKind.Text;
        var keyboard = Keyboard(kind);
        if (_proxy.IsFirstResponder && (_proxy.SecureTextEntry != _session.Obscure || _proxy.KeyboardType != keyboard))
            Resign();
        _proxy.InputView = null;
        _proxy.SecureTextEntry = _session.Obscure;
        _proxy.KeyboardType = keyboard;
        Autofill(_session.Autofill);
        _proxy.AutocorrectionType = prose ? UITextAutocorrectionType.Default : UITextAutocorrectionType.No;
        _proxy.SpellCheckingType = prose ? UITextSpellCheckingType.Default : UITextSpellCheckingType.No;
        _proxy.SmartQuotesType = prose ? UITextSmartQuotesType.Default : UITextSmartQuotesType.No;
        _proxy.SmartDashesType = prose ? UITextSmartDashesType.Default : UITextSmartDashesType.No;
        _proxy.SmartInsertDeleteType = prose ? UITextSmartInsertDeleteType.Default : UITextSmartInsertDeleteType.No;
        _proxy.AutocapitalizationType = UITextAutocapitalizationType.None;
        // A single line ends on the keyboard's own key, which submits it.
        _proxy.ReturnKeyType = field && _host.TextTarget?.Lines <= 1 ? UIReturnKeyType.Done : UIReturnKeyType.Default;
        Show(field ? _session.Value : TextEditingValue.Collapsed("", 0));
        if (_proxy.IsFirstResponder) _proxy.ReloadInputViews();
    }

    /// <summary>The keyboard each kind opens. Neither of iOS's number pads has a minus, so a signed number
    /// opens the numbers and punctuation, which has the digits, the minus and both decimal separators, as
    /// Flutter's iOS embedder does for <c>numberWithOptions(signed: true)</c>.</summary>
    private static UIKeyboardType Keyboard(TextEntryKind kind) => kind switch
    {
        TextEntryKind.Email => UIKeyboardType.EmailAddress,
        TextEntryKind.Phone => UIKeyboardType.PhonePad,
        TextEntryKind.Url => UIKeyboardType.Url,
        TextEntryKind.Number => UIKeyboardType.NumberPad,
        TextEntryKind.Decimal => UIKeyboardType.DecimalPad,
        TextEntryKind.SignedNumber or TextEntryKind.SignedDecimal => UIKeyboardType.NumbersAndPunctuation,
        _ => UIKeyboardType.Default,
    };

    /// <summary>
    /// Tells UIKit the autofill the field asks for. None is UIKit's own default, a nil
    /// <c>textContentType</c>, which the proxy must go back to when the field before it asked for one
    /// (an e-mail field, then a plain one, must not offer the e-mail again). The property is nullable in
    /// UIKit, but the .NET binding declares it non-null and its setter refuses a null handle, so the
    /// binding's setter cannot say "none" (#2047): the Objective-C setter is sent nil itself.
    /// </summary>
    private void Autofill(TextAutofill autofill)
    {
        var type = autofill switch
        {
            TextAutofill.Email => UITextContentType.EmailAddress,
            TextAutofill.Phone => UITextContentType.TelephoneNumber,
            TextAutofill.Url => UITextContentType.Url,
            _ => null,
        };
        if (type is not null) _proxy.TextContentType = type;
        else ObjC.SendVoid(_proxy.Handle, ObjC.Sel("setTextContentType:"), IntPtr.Zero);
    }

    /// <summary>
    /// Puts a state into the proxy. Its notifications are then the shell's, not the keyboard's, and
    /// go nowhere. UIKit types the letters it held while the app was busy as it takes a new text, so
    /// what the proxy holds after it is read back: they are typed where the caret now is (#3371).
    /// </summary>
    private void Show(TextEditingValue value)
    {
        string holds;
        _applying = true;
        try
        {
            // The host ended the composition (the caret moved, the app rewrote the text): what is
            // marked becomes plain text, which is what the keyboard is then told.
            if (_proxy.MarkedTextRange is not null && !value.HasComposing) _proxy.UnmarkText();
            if (_proxy.Text != value.Text) _proxy.Text = value.Text;
            _proxy.SelectedRange = new NSRange(value.SelectionStart, value.SelectionEnd - value.SelectionStart);
            holds = _proxy.Text ?? "";
        }
        finally
        {
            _applying = false;
        }
        if (holds == value.Text) return;
        switch (_session.Target)
        {
            case TextInputTarget.Text:
                var typed = TextInputSession.WithTyped(value, holds);
                _session.Update(typed);
                Show(typed);
                break;
            case TextInputTarget.Keys:
                Composed();
                break;
            default:
                Show(value);
                break;
        }
    }

    private void Resign()
    {
        _resigning = true;
        try
        {
            _proxy.ResignFirstResponder();
        }
        finally
        {
            _resigning = false;
        }
    }

    /// <summary>The proxy stands at the caret, so what the system draws for it (a composition's
    /// candidates, dictation) appears at the field.</summary>
    private void Place()
    {
        if (_host.CaretRect() is not { } caret) return;
        var frame = new CGRect(caret.X, caret.Y, MathF.Max(caret.Width, 1), MathF.Max(caret.Height, 1));
        if (_proxy.Frame != frame) _proxy.Frame = frame;
    }

    // ---- The keyboard edits --------------------------------------------------------------------

    /// <summary>UIKit changed the proxy's text or selection.</summary>
    private void Edited()
    {
        if (_applying) return;
        switch (_session.Target)
        {
            case TextInputTarget.Text:
                var value = Held();
                if (value != _session.Value) _session.Update(value);
                break;
            case TextInputTarget.Keys:
                Composed();
                break;
        }
    }

    /// <summary>
    /// A composition for a surface that takes keys builds in the proxy, as UIKit composes it, and
    /// reaches the host as its marked text; once committed, what it made is typed and the proxy is
    /// emptied for the next.
    /// </summary>
    private void Composed()
    {
        if (_proxy.MarkedTextRange is { } marked)
        {
            _host.SetMarkedText(_proxy.TextInRange(marked) ?? "");
            return;
        }
        var text = _proxy.Text ?? "";
        if (text.Length > 0) _host.CommitText(text);
        else if (_host.HasMarkedText) _host.SetMarkedText("");
        Show(TextEditingValue.Collapsed("", 0));
    }

    /// <summary>The proxy's text, selection and composition, as a field's state.</summary>
    private TextEditingValue Held()
    {
        var selection = _proxy.SelectedRange;
        var (composingStart, composingEnd) = Marked();
        return new TextEditingValue(_proxy.Text ?? "", (int)selection.Location,
            (int)(selection.Location + selection.Length), composingStart, composingEnd);
    }

    private (int Start, int End) Marked()
    {
        if (_proxy.MarkedTextRange is not { } marked) return (-1, -1);
        var start = _proxy.GetOffsetFromPosition(_proxy.BeginningOfDocument, marked.Start);
        var end = _proxy.GetOffsetFromPosition(_proxy.BeginningOfDocument, marked.End);
        return ((int)start, (int)end);
    }

    /// <summary>
    /// Before UIKit edits the proxy. A field's single line ends on the return key (Done), which
    /// submits it and ends the edit instead of breaking the line. A surface that takes keys is typed
    /// into directly, and the proxy stays empty, unless a composition is building in it. A correction
    /// that would take back the words typed after it is refused, whoever is editing the proxy
    /// (<see cref="TextInputSession.TakesBackWords"/>).
    /// </summary>
    private bool ShouldChange(UITextView view, NSRange range, string replacement)
    {
        if (range.Length > 0 && replacement.Length > 0
            && TextInputSession.TakesBackWords(Held(), (int)range.Location, (int)range.Length, replacement)) return false;
        if (_applying) return true;
        switch (_session.Target)
        {
            case TextInputTarget.Text:
                if (replacement != "\n" || _host.TextTarget?.Lines > 1) return true;
                _session.Submit();
                return false;
            case TextInputTarget.Keys:
                if (_proxy.MarkedTextRange is not null) return true;
                if (replacement == "\n") _host.KeyDown("Enter");
                else if (replacement.Length > 0) _host.TextInput(replacement);
                return false;
            default:
                return false;
        }
    }

    private bool Backspace()
    {
        if (_session.Target != TextInputTarget.Keys || _proxy.MarkedTextRange is not null) return false;
        _host.KeyDown("Backspace");
        return true;
    }

    /// <summary>
    /// A key from an attached keyboard. A field keeps the keys UIKit edits it with (arrows,
    /// Backspace, Return), and the host takes Tab, Escape and every ⌘ or ⌃ chord, the app's
    /// shortcuts among them, and the keys that walk the lines of a field of several, which UIKit
    /// would read in the proxy's one (with ⌥ they go by paragraph, and in a composition by candidate:
    /// those are UIKit's). A surface that takes keys takes every key that types nothing; what
    /// types goes through UIKit, so it can compose, once the surface left it: with ⌥ a key types a
    /// character of its own, and a code editor's ⇧⌥F formats (#1122). A field that is only read has nothing in the proxy
    /// for UIKit to move in, so its keys are the host's too. An edit the host makes to a field
    /// goes into the proxy at once, so UIKit's next edit starts from it.
    /// </summary>
    private bool Key(UIKey key)
    {
        if (_session.Target == TextInputTarget.None && !Reads) return false;
        var modifiers = IosKeys.Modifiers(key.ModifierFlags);
        var chord = (modifiers & (KeyModifiers.Command | KeyModifiers.Control)) != 0;
        var named = IosKeys.NameOf(key);
        var name = chord ? named ?? IosKeys.Typed(key, modifiers)
            : _session.Target == TextInputTarget.Keys || Reads || named is "Tab" or "Escape" ? named
            : _session.WalksLines(named) && (modifiers & KeyModifiers.Alt) == 0 && _proxy.MarkedTextRange is null ? named
            : null;
        var unmodified = named is null ? IosKeys.Unmodified(key, modifiers) : null;
        if (!chord && unmodified is not null)
            return _session.Target == TextInputTarget.Keys && _proxy.MarkedTextRange is null
                && _host.KeyBeforeText(IosKeys.Typed(key, modifiers), modifiers, unmodified);
        if (name is not { Length: > 0 } || !_host.KeyDown(name, modifiers, unmodified)) return false;
        Refresh();
        return true;
    }

    /// <summary>
    /// The keyboard's frame, in the screen's coordinates, taken into the view's: the view need not
    /// fill the screen. A keyboard that stops short of the view's bottom floats (an iPad's undocked
    /// or split keyboard) and takes no bottom from the layout.
    /// </summary>
    private void Covered(CGRect frame)
    {
        var local = _view.ConvertRectFromCoordinateSpace(frame, UIScreen.MainScreen.CoordinateSpace);
        var bounds = _view.Bounds;
        var overlap = local.Bottom >= bounds.Bottom - 1 ? MathF.Max(0, (float)(bounds.Bottom - local.Top)) : 0;
        _host.ViewInsets = new EdgeInsets(0, 0, 0, overlap);
    }

    public void Dispose()
    {
        _moved.Dispose();
        _hidden.Dispose();
        _proxy.RemoveFromSuperview();
        _proxy.Dispose();
    }
}
