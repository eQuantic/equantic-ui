using Android.OS;
using Android.Text;
using Android.Views;
using Android.Views.InputMethods;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Primitives;
using Java.Lang;

namespace eQuantic.UI.Native.Shell.Android;

/// <summary>
/// The phone keyboard's way into what is being edited. Android's keyboard does not type keys into a
/// field: it reads the text around the caret, commits a word, marks the word it is suggesting for,
/// deletes around the caret and moves the selection, often several of these inside one batch.
/// <para>
/// A FIELD is edited as a document. The connection keeps a mirror of the field's editing value and
/// lets Android's own <see cref="BaseInputConnection"/> apply each edit to it exactly as it does to a
/// <c>TextView</c>'s text: the composition's spans, the selection, the batch. When the outermost
/// batch closes, the mirror's state goes to the <see cref="TextInputSession"/>, and the keyboard is
/// told the selection it ended with, which Android requires after every change. That is Flutter's
/// <c>InputConnectionAdaptor</c>, over the same <see cref="TextEditingValue"/>.
/// </para>
/// <para>
/// A CODE SURFACE or a SHEET keeps its text to itself, so the keyboard is told there is no text
/// (<c>TYPE_NULL</c>) and its edits arrive as what they are: committed text, a composition, a
/// deletion, keys. That is the desktop's protocol, and the same host methods take it.
/// </para>
/// <para>
/// A connection serves the field it was made for. Android closes the one it replaces later, and
/// closing finishes its composition: by then another field may hold the caret, so an edit from a
/// connection that is no longer the view's, or no longer on its field, goes nowhere.
/// </para>
/// </summary>
internal sealed class PhotonInputConnection : BaseInputConnection
{
    private readonly PhotonSurfaceView _view;
    private readonly PhotonHost _host;
    private readonly TextInputSession _session;
    private readonly InputMethodManager _keyboard;
    private readonly bool _document;
    /// <summary>The id of what the keyboard was opened on: this connection serves it and no other.</summary>
    private readonly int? _focus;
    private readonly SpannableStringBuilder _mirror = new();
    private readonly bool _trace = PhotonInputTrace.On;
    private int _batch;
    private bool _edited;
    private bool _reportOwed;
    internal PhotonInputConnection(PhotonSurfaceView view, PhotonHost host, TextInputSession session,
        InputMethodManager keyboard)
        : base(view, session.Target == TextInputTarget.Text)
    {
        _view = view;
        _host = host;
        _session = session;
        _keyboard = keyboard;
        _document = session.Target == TextInputTarget.Text;
        _focus = host.FocusedId;
        if (_document) Show(session.Value);
        _reportOwed = false;
        if (_trace) PhotonInputTrace.Write($"connection {session.Target} {_focus} {Shown(Current())}");
    }

    /// <summary>What every edit of the base class applies to: the mirror. Empty for a surface that
    /// takes keys, whose text the keyboard never sees.</summary>
    public override IEditable? Editable => _mirror;

    /// <summary>
    /// What the keyboard is told about the field before its first edit: a text keyboard for a field,
    /// with the field's selection and the text around it, and no keyboard text at all for a surface
    /// that takes keys. Neither runs full screen in landscape: the field stays where it is, above it.
    /// </summary>
    internal void Describe(EditorInfo info)
    {
        info.ImeOptions = ImeFlags.NoExtractUi | ImeFlags.NoFullscreen;
        if (!_document)
        {
            info.InputType = InputTypes.Null;
            return;
        }

        var multiline = _host.TextTarget?.Lines > 1;
        // The field's kind picks the keyboard: the session says Text for a multi-line field.
        var type = Kind(_session.Kind);
        // A value (an address, a number) is not prose: the keyboard suggests and corrects nothing.
        if (_session.Kind != TextEntryKind.Text && (type & InputTypes.MaskClass) == InputTypes.ClassText)
            type |= InputTypes.TextFlagNoSuggestions;
        // A field that hides what is typed hides it from the keyboard too: no suggestions, nothing
        // shown in the strip above the keys, nothing learned. A hidden number stays on the digits.
        if (_session.Obscure)
        {
            // A variation belongs to its class, so a hidden field is a password of the text class, or of
            // the number class for a PIN; it replaces the variation the kind described. A number keeps its
            // flags, so a hidden signed number keeps its minus, as it does on iOS and on the web.
            type = (type & InputTypes.MaskClass) == InputTypes.ClassNumber
                ? (type & ~InputTypes.MaskVariation) | InputTypes.NumberVariationPassword
                : InputTypes.ClassText | InputTypes.TextVariationPassword;
            info.ImeOptions |= ImeFlags.NoPersonalizedLearning;
        }
        if (multiline) type |= InputTypes.TextFlagMultiLine;
        info.InputType = type;
        // A single line ends on the keyboard's own key, which submits it; a multi-line field's Enter
        // is a line break.
        info.ImeOptions |= multiline ? ImeFlags.NoEnterAction : (ImeFlags)ImeAction.Done;
        info.InitialSelStart = _session.Value.SelectionBase;
        info.InitialSelEnd = _session.Value.SelectionExtent;
        if (!_session.Obscure && OperatingSystem.IsAndroidVersionAtLeast(30))
            info.SetInitialSurroundingText(_mirror);
        if (_trace) PhotonInputTrace.Write($"describe type={info.InputType} options={info.ImeOptions}");
    }

    /// <summary>The input type each kind is described as: its class, and its variation and flags within the
    /// class. A signed number asks the keyboard for the minus with <c>NumberFlagSigned</c>, as Flutter's
    /// Android embedder does for <c>numberWithOptions(signed: true)</c>.</summary>
    private static InputTypes Kind(TextEntryKind kind) => kind switch
    {
        TextEntryKind.Email => InputTypes.ClassText | InputTypes.TextVariationEmailAddress,
        TextEntryKind.Phone => InputTypes.ClassPhone,
        TextEntryKind.Url => InputTypes.ClassText | InputTypes.TextVariationUri,
        TextEntryKind.Number => InputTypes.ClassNumber,
        TextEntryKind.Decimal => InputTypes.ClassNumber | InputTypes.NumberFlagDecimal,
        TextEntryKind.SignedNumber => InputTypes.ClassNumber | InputTypes.NumberFlagSigned,
        TextEntryKind.SignedDecimal => InputTypes.ClassNumber | InputTypes.NumberFlagSigned | InputTypes.NumberFlagDecimal,
        _ => InputTypes.ClassText,
    };

    // ---- The host changed the field ------------------------------------------------------------

    /// <summary>
    /// The field changed under the keyboard: the app rewrote it, a key edited it, the caret moved.
    /// The mirror takes the new state and the keyboard is told. A keyboard that was composing a word
    /// the change ended is started over instead, as Flutter does: keyboards do not expect the editor
    /// to end their composition, and one told only the new selection goes on suggesting for a word
    /// that is gone.
    /// </summary>
    internal void Apply(TextEditingValue value)
    {
        if (!_document) return;
        var composing = (GetComposingSpanStart(_mirror), GetComposingSpanEnd(_mirror));
        var ended = composing.Item1 >= 0 && composing != (value.ComposingStart, value.ComposingEnd);
        if (_trace) PhotonInputTrace.Write($"apply {Shown(value)}{(ended ? ", restarting" : "")}");
        Show(value);
        if (ended)
        {
            _reportOwed = false;
            _keyboard.RestartInput(_view);
            return;
        }
        Settle();
    }

    /// <summary>
    /// A key the host just took (a key sent by the keyboard, or a keyboard attached to the phone)
    /// edited the field, or a touch moved its caret: the mirror takes it at once, because the keyboard's next edit reads the
    /// mirror and must not start from the text before the key. A key that ended the keyboard's
    /// composition starts it over, as any change of the host's does.
    /// </summary>
    internal void Refresh()
    {
        if (!_document || !Serving || _host.EditingValue is not { } value || value == Current()) return;
        if (_trace) PhotonInputTrace.Write("refresh");
        Apply(value);
    }

    // ---- The caret left -------------------------------------------------------------------------

    /// <summary>A touch took the caret out of the field this connection was made for, and the keyboard has not heard: what
    /// it types comes here all the same, and is the field's that was pressed (<see cref="TextInputSession.Leave"/>). Never of
    /// a connection the keyboard has moved on from.</summary>
    internal bool Leaving => _left && ReferenceEquals(_view.Connection, this);
    private bool _left;

    /// <summary>When the keyboard last typed for that field, in the clock of the system's events.</summary>
    internal long TypedAt { get; private set; }

    /// <summary>A touch was answered: whether the caret is out of this connection's field.</summary>
    internal bool Leaves()
    {
        _left = _session.Leave(Current());
        return Leaving;
    }

    /// <summary>
    /// Types in the field that was pressed what the keyboard typed since. Asked before anything else that types or moves
    /// the caret, so each letter goes where the caret was when it was typed (#3374). Answers false when the keyboard
    /// did something that cannot be followed.
    /// </summary>
    internal bool Carry() => !Leaving || !_document || _session.Carry(Current());

    /// <summary>The keyboard's Enter, or its action key, while the caret is in the field that was pressed, whose key it is: a
    /// line break where there are several, typed as the letters around it are, and otherwise what submits the field.</summary>
    private bool Enter()
    {
        if (_host.TextTarget is { Lines: > 1 })
        {
            base.FinishComposingText();
            base.CommitText(new Java.Lang.String("\n"), 1);
            Edited();
            return true;
        }
        _view.Arrive?.Invoke();
        _view.Autofilling?.Sync();
        return _session.Submit();
    }

    /// <summary>Puts a state into the mirror without sending it anywhere.</summary>
    private void Show(TextEditingValue value)
    {
        if (_mirror.ToString() != value.Text)
            _mirror.Replace(0, _mirror.Length(), new Java.Lang.String(value.Text));
        Selection.SetSelection(_mirror, value.SelectionBase, value.SelectionExtent);
        RemoveComposingSpans(_mirror);
        // The base class marks a composition with a span only it can name, so it marks this one.
        // Inside a batch of our own, so it does not count as the keyboard's edit.
        _batch++;
        try
        {
            if (value.HasComposing) base.SetComposingRegion(value.ComposingStart, value.ComposingEnd);
        }
        finally
        {
            _batch--;
        }
        _reportOwed = true;
    }

    // ---- The keyboard edits --------------------------------------------------------------------

    public override bool BeginBatchEdit()
    {
        _batch++;
        if (_trace) PhotonInputTrace.Write($"beginBatchEdit -> {_batch}");
        return true;
    }

    public override bool EndBatchEdit()
    {
        if (_batch > 0) _batch--;
        if (_trace) PhotonInputTrace.Write($"endBatchEdit -> {_batch}");
        if (_batch == 0) Settle();
        return _batch > 0;
    }

    public override bool CommitText(ICharSequence? text, int newCursorPosition)
    {
        if (_trace) PhotonInputTrace.Write($"commitText {Shown(text)} {newCursorPosition}");
        if (!_document)
        {
            var typed = text?.ToString() ?? "";
            return Serving && (typed == "\n" ? _host.KeyDown("Enter") : _host.CommitText(typed));
        }
        if (Leaving && text?.ToString() == "\n") return Enter();
        var done = base.CommitText(text, newCursorPosition);
        Edited();
        return done;
    }

    public override bool SetComposingText(ICharSequence? text, int newCursorPosition)
    {
        if (_trace) PhotonInputTrace.Write($"setComposingText {Shown(text)} {newCursorPosition}");
        if (!_document) return Serving && _host.SetMarkedText(text?.ToString() ?? "");
        var done = base.SetComposingText(text, newCursorPosition);
        Edited();
        return done;
    }

    public override bool SetComposingRegion(int start, int end)
    {
        if (_trace) PhotonInputTrace.Write($"setComposingRegion {start} {end}");
        if (!_document) return false;
        var done = base.SetComposingRegion(start, end);
        Edited();
        return done;
    }

    public override bool FinishComposingText()
    {
        if (_trace) PhotonInputTrace.Write("finishComposingText");
        if (!_document)
            return !Serving || !_host.HasMarkedText || _host.CommitText(_host.MarkedText);
        var done = base.FinishComposingText();
        Edited();
        return done;
    }

    public override bool DeleteSurroundingText(int beforeLength, int afterLength)
    {
        if (_trace) PhotonInputTrace.Write($"deleteSurroundingText {beforeLength} {afterLength}");
        if (!_document) return Serving && Delete(beforeLength, afterLength);
        var done = base.DeleteSurroundingText(beforeLength, afterLength);
        Edited();
        return done;
    }

    public override bool DeleteSurroundingTextInCodePoints(int beforeLength, int afterLength)
    {
        if (_trace) PhotonInputTrace.Write($"deleteSurroundingTextInCodePoints {beforeLength} {afterLength}");
        if (!_document) return Serving && Delete(beforeLength, afterLength);
        var done = base.DeleteSurroundingTextInCodePoints(beforeLength, afterLength);
        Edited();
        return done;
    }

    public override bool SetSelection(int start, int end)
    {
        if (_trace) PhotonInputTrace.Write($"setSelection {start} {end}");
        if (!_document) return false;
        var done = base.SetSelection(start, end);
        Edited();
        return done;
    }

    /// <summary>The keyboard's action key (Done on a single line): the field submits and the edit
    /// ends, as that key does on a phone. A surface that takes keys hears Enter.</summary>
    public override bool PerformEditorAction(ImeAction actionCode)
    {
        if (_trace) PhotonInputTrace.Write($"performEditorAction {actionCode}");
        if (Leaving && _document) return Enter();
        // What was typed since the last frame is told first: the form may be gone by the next one (#1762).
        if (Serving) _view.Autofilling?.Sync();
        return Serving && (_document ? _session.Submit() : _host.KeyDown("Enter"));
    }

    /// <summary>A key the keyboard sends as a key rather than as an edit, which the base class hands
    /// to the view, and the activity to the host.</summary>
    public override bool SendKeyEvent(KeyEvent? e)
    {
        if (_trace) PhotonInputTrace.Write($"sendKeyEvent {PhotonInputTrace.Key(e, Hidden)}");
        return base.SendKeyEvent(e);
    }

    /// <summary>A deletion around the caret of a surface that takes keys: that many Backspaces
    /// before it and Deletes after it, the keys its model already answers.</summary>
    private bool Delete(int before, int after)
    {
        for (var i = 0; i < before; i++) _host.KeyDown("Backspace");
        for (var i = 0; i < after; i++) _host.KeyDown("Delete");
        return true;
    }

    /// <summary>The keyboard changed the mirror: what it made goes to the host when its batch
    /// closes, or now if it opened none.</summary>
    private void Edited()
    {
        _edited = true;
        _reportOwed = true;
        if (_batch == 0) Settle();
    }

    /// <summary>
    /// Sends what is owed: the keyboard's edit to the host, then the selection to the keyboard.
    /// Android dedups a selection it was already told, so telling it after every change costs
    /// nothing when nothing moved.
    /// </summary>
    private void Settle()
    {
        if (_edited)
        {
            _edited = false;
            if (Leaving)
            {
                TypedAt = SystemClock.UptimeMillis();
                var followed = Carry();
                if (_trace) PhotonInputTrace.Write(followed ? "for the field pressed" : "not typing, starting over");
                if (!followed) _view.Arrive?.Invoke();
            }
            if (Serving && Current() is var value && value != _session.Value)
            {
                var taken = _session.Update(value);
                if (_trace) PhotonInputTrace.Write($"edited {Shown(value)}{(taken ? "" : ", refused")}");
            }
        }
        if (!_reportOwed) return;
        _reportOwed = false;
        // A keyboard whose text goes to the field that was pressed is still told where the caret is in the text it has.
        if (!Serving && !Leaving)
        {
            if (_trace) PhotonInputTrace.Write("not serving: the edit went nowhere");
            return;
        }
        var (start, end) = (Selection.GetSelectionStart(_mirror), Selection.GetSelectionEnd(_mirror));
        var (composingStart, composingEnd) = (GetComposingSpanStart(_mirror), GetComposingSpanEnd(_mirror));
        if (_trace) PhotonInputTrace.Write($"updateSelection {start} {end} {composingStart} {composingEnd}");
        _keyboard.UpdateSelection(_view, start, end, composingStart, composingEnd);
    }

    /// <summary>A state as the trace writes it: a field that hides what is typed shows none of it.</summary>
    private string Shown(TextEditingValue value) => PhotonInputTrace.Value(value, Hidden);

    /// <summary>Text the keyboard sent, as the trace writes it.</summary>
    private string Shown(ICharSequence? text) => PhotonInputTrace.Text(text?.ToString(), Hidden);

    /// <summary>Whether the trace keeps the text out: the field hides it, or the text is on its way to another field,
    /// which may.</summary>
    private bool Hidden => _session.Obscure || _left;

    /// <summary>The mirror as an editing value: Android's selection start is the end that stays and
    /// its end the end that moves, which is a value's base and extent.</summary>
    private TextEditingValue Current() => new(_mirror.ToString(),
        Selection.GetSelectionStart(_mirror), Selection.GetSelectionEnd(_mirror),
        GetComposingSpanStart(_mirror), GetComposingSpanEnd(_mirror));

    /// <summary>Whether this connection still serves the edit it was made for.</summary>
    private bool Serving => !_left && ReferenceEquals(_view.Connection, this) && _host.FocusedId == _focus;
}
