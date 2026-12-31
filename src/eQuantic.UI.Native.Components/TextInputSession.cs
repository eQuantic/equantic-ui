using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Components;

/// <summary>
/// The conversation between a phone's keyboard and a host, kept in one place so the Android and iOS
/// shells only translate it: what the keyboard is editing, what it believes the field holds, and
/// what changed since it last heard. Flutter's <c>TextInputConnection</c>, platform-free.
/// <para>
/// A shell polls it after every frame and does what the answer says (open, start over, close, tell
/// the keyboard the new value), and hands it every edit the keyboard makes. It remembers the state the
/// keyboard HAS, so an edit is never echoed back to the keyboard that made it, and a change the app
/// made to the value always is.
/// </para>
/// </summary>
public sealed class TextInputSession
{
    private readonly PhotonHost _host;

    /// <summary>The id of what the keyboard was opened on, as of the last <see cref="Poll"/>.</summary>
    private int? _focus;

    /// <summary>Where that field is, or null when the keyboard was not opened on one.</summary>
    private Element? _at;

    /// <summary>Whether that field had several lines, whose Enter key writes one where a single line's submits.</summary>
    private bool _several;

    /// <summary>The keyboard's text as the last touch found it, once the caret left the field it is on. Null while the caret
    /// is there.</summary>
    private TextEditingValue? _left;

    /// <summary>What <see cref="Carry"/> typed since that touch, and where in the field that was pressed.</summary>
    private string _put = "";
    private int _from;

    /// <summary>Whether that text is still the first field's alone, with nothing in it that was typed in another.</summary>
    private bool _first;

    public TextInputSession(PhotonHost host) => _host = host;

    /// <summary>What the keyboard is editing, as of the last <see cref="Poll"/>.</summary>
    public TextInputTarget Target { get; private set; }

    /// <summary>
    /// The field's state as the keyboard has it: what it was last told, or what it last sent. Empty
    /// for <see cref="TextInputTarget.Keys"/>, whose text the keyboard never sees.
    /// </summary>
    public TextEditingValue Value { get; private set; } = TextEditingValue.Collapsed("", 0);

    /// <summary>The field hides what is typed: the keyboard must not suggest it, learn it or show it.</summary>
    public bool Obscure { get; private set; }

    /// <summary>
    /// What the field takes (<see cref="TextEntry.Kind"/>): the keyboard a shell opens, the autofill it
    /// offers, and whether it suggests and autocorrects. <see cref="TextEntryKind.Text"/> for a surface that
    /// takes keys, and for a multi-line field, which is prose whatever its kind.
    /// </summary>
    public TextEntryKind Kind { get; private set; }

    /// <summary>
    /// The autofill the field asks the system for, as of the last <see cref="Poll"/>: the one its
    /// <see cref="Kind"/> names, and <see cref="TextAutofill.None"/> for a field that hides what is typed
    /// (a saved address has no place in a password), for a kind with none, and for a surface that takes keys.
    /// </summary>
    public TextAutofill Autofill => Obscure ? TextAutofill.None : Kind switch
    {
        TextEntryKind.Email => TextAutofill.Email,
        TextEntryKind.Phone => TextAutofill.Phone,
        TextEntryKind.Url => TextAutofill.Url,
        _ => TextAutofill.None,
    };

    /// <summary>
    /// What the keyboard has to do now. Reads the host after a frame: whether anything holds the
    /// caret, which field or surface, and whether the field's state is still the one the keyboard
    /// has. Each answer is given once; the keyboard is assumed to have done it.
    /// <para>
    /// The caret counts only where the frame has something to type into. A field the app took away
    /// or disabled while it was being edited leaves the host's caret naming its place, and the
    /// keyboard goes down rather than starting over on nothing.
    /// </para>
    /// </summary>
    public TextInputChange Poll()
    {
        _left = null;
        var editing = _host.EditingValue;
        var target = !_host.HasTextFocus ? TextInputTarget.None
            : editing is not null ? TextInputTarget.Text
            : TakesKeys() ? TextInputTarget.Keys
            : TextInputTarget.None;
        var focus = target == TextInputTarget.None ? null : _host.FocusedId;
        var field = target == TextInputTarget.Text ? _host.TextTarget : null;
        if (field is { ReadOnly: true })
        {
            // Nothing is typed into a field that is only read, so no keyboard opens over the page for it.
            (target, focus, field, editing) = (TextInputTarget.None, null, null, null);
        }
        // The keyboard waits for the finger that selects: it would lift the text from under it (#3432).
        if (Target == TextInputTarget.None && target != TextInputTarget.None && _host.FingerSelects) return TextInputChange.None;
        var obscure = field?.Obscure == true;
        var kind = field is { Lines: <= 1 } ? field.Kind : TextEntryKind.Text;
        var several = field is { Lines: > 1 };
        var value = editing ?? TextEditingValue.Collapsed("", 0);

        var was = Target;
        // A keyboard reads what it is describing when it opens, so a field of another kind, one that stopped or
        // started hiding its text, or one that grew from a line to several, starts it over as another field does.
        var samePlace = target == was && focus == _focus && obscure == Obscure && kind == Kind && several == _several;
        Target = target;
        _focus = focus;
        _at = field is null ? null : _host.TextPosition;
        Obscure = obscure;
        Kind = kind;
        _several = several;

        if (target == TextInputTarget.None)
        {
            Value = value;
            return was == TextInputTarget.None ? TextInputChange.None : TextInputChange.Ended;
        }
        if (!samePlace)
        {
            Value = value;
            return was == TextInputTarget.None ? TextInputChange.Began : TextInputChange.Retargeted;
        }
        if (value == Value) return TextInputChange.None;
        Value = value;
        return TextInputChange.ValueChanged;
    }

    /// <summary>
    /// The keyboard's edit, as the field's whole new state. The host applies it
    /// (<see cref="PhotonHost.UpdateEditingValue"/>); this remembers it as the state the keyboard
    /// has, whether the host took it or not, so a host that took it as it came reports nothing, and
    /// one that took it otherwise (a read-only or disabled field, a line break flattened, the app's
    /// own rewrite on the next frame) reports <see cref="TextInputChange.ValueChanged"/> at the next
    /// <see cref="Poll"/>. Answers false, and changes nothing, when the keyboard is not editing a
    /// field or the caret has left the one it was editing (a dictation that finished after another
    /// field was tapped): the next <see cref="Poll"/> starts the keyboard over on the new one.
    /// </summary>
    public bool Update(TextEditingValue value)
    {
        if (!OnItsField) return false;
        Value = value;
        return _host.UpdateEditingValue(value);
    }

    /// <summary>
    /// Whether the caret left the field the keyboard was opened on and the keyboard has not heard, which is until the
    /// next <see cref="Poll"/>.
    /// </summary>
    public bool HasLeft => _at is not null && _host.FocusedId != _focus;

    /// <summary>
    /// What the field the caret left holds in the end: a keyboard may still have letters that were typed before the
    /// other field was pressed, and they are the first one's (#3371). Answers false, and changes nothing, while the
    /// caret is still there, and when the field is gone or takes no edit.
    /// </summary>
    public bool Finish(string text) => HasLeft && _host.FinishEditing(_at!, text);

    /// <summary>
    /// Whether the edit a keyboard asks for only takes back words typed after the one it corrected: it would put
    /// <paramref name="replacement"/> over the <paramref name="length"/> characters from <paramref name="start"/> to the
    /// caret, and they already are that word, a space and more words. iOS asks for it at every space when a person typed
    /// as the keyboard opened: having corrected "One" to "one", it wants "one" over "one line", then over "one and", and
    /// each word goes as it is finished (#3371). A shell that is asked before an edit refuses this one, and the space
    /// that follows it is typed after the words. What a person selected is theirs to replace, with anything.
    /// </summary>
    /// <param name="held">What the keyboard's text holds before the edit.</param>
    /// <param name="start">Where the text to replace starts.</param>
    /// <param name="length">How many characters it has.</param>
    /// <param name="replacement">What the keyboard would put there.</param>
    public static bool TakesBackWords(TextEditingValue held, int start, int length, string replacement)
    {
        if (held.HasComposing || held.SelectionStart != held.SelectionEnd || start < 0
            || length <= replacement.Length || replacement.Length == 0
            || start + length != held.SelectionEnd || held.SelectionEnd > held.Text.Length) return false;
        var replaced = held.Text.AsSpan(start, length);
        return replaced.StartsWith(replacement, StringComparison.Ordinal)
            && char.IsWhiteSpace(replaced[replacement.Length])
            && !replaced[replacement.Length..].IsWhiteSpace();
    }

    /// <summary>
    /// The field's state once a keyboard was shown <paramref name="shown"/> and its text came to hold
    /// <paramref name="holds"/>: what a person typed while the app was busy goes in as the new text does, after it. The
    /// letters are the field's, typed at its caret, so a shell hands this state to <see cref="Update"/> and shows it. With
    /// nothing typed it is <paramref name="shown"/>, its selection included.
    /// </summary>
    /// <param name="shown">The state the shell put into the keyboard's text.</param>
    /// <param name="holds">What that text holds after it.</param>
    public static TextEditingValue WithTyped(TextEditingValue shown, string holds)
    {
        if (!holds.StartsWith(shown.Text, StringComparison.Ordinal))
            return TextEditingValue.Collapsed(holds, holds.Length);
        if (holds.Length == shown.Text.Length) return shown;
        var typed = holds[shown.Text.Length..];
        return TextEditingValue.Collapsed(
            string.Concat(shown.Text.AsSpan(0, shown.SelectionStart), typed, shown.Text.AsSpan(shown.SelectionEnd)),
            shown.SelectionStart + typed.Length);
    }

    /// <summary>
    /// A touch was answered: whether it took the caret out of the field the keyboard is on. A keyboard in another process
    /// hears of it later, and until then goes on editing the text it has, which is <paramref name="holds"/>: nothing it
    /// says is that field's any more, and what it types is for the field that was pressed (<see cref="Carry"/>), up to the
    /// next <see cref="Poll"/> (#3374). Asked after every touch, since each may press another field.
    /// </summary>
    /// <param name="holds">The keyboard's text now.</param>
    public bool Leave(TextEditingValue holds)
    {
        if (_left is not { } left)
        {
            if (_host.FocusedId == _focus) return false;
            (_left, _put, _first) = (holds, "", true);
        }
        else if (_put.Length > 0 || holds.Text != left.Text)
        {
            // What was typed up to this touch is where it was typed, and what comes now goes where the caret is.
            (_left, _put, _first) = (holds, "", false);
        }
        return true;
    }

    /// <summary>
    /// Types where the caret is now what the keyboard typed since the touch: what went in at the caret of its own text, put
    /// in place of what this typed before, so a letter taken back or a composition rewritten is followed too. A composition
    /// the touch cut may have been rewritten ("ｎ" became "な", and "か" followed it): the characters that stand where it
    /// stood are still the first field's, which takes them. Answers false when the keyboard did something else to the text
    /// it had (a word of it corrected, a letter of it taken back): it cannot be followed, and has to start over.
    /// </summary>
    /// <param name="holds">The keyboard's text now.</param>
    public bool Carry(TextEditingValue holds)
    {
        if (_left is not { } left || !_host.HasTextFocus) return true;
        if (Typed(left, holds) is not { } typed) return false;
        // A field of one line takes no line break, whatever keyboard sent it (PhotonHost.UpdateEditingValue).
        if (_host.TextTarget is { Lines: <= 1 }) typed = typed.ReplaceLineEndings(" ");
        var put = _put;
        // To the keyboard the two fields are one word, and it may put a space between them. Nobody typed it.
        if (put.Length > 0 && !char.IsWhiteSpace(put[0])) typed = typed.TrimStart();
        if (typed == put) return true;
        _put = typed;
        if (_host.EditingValue is { } field)
        {
            if (put.Length == 0) _from = field.SelectionStart;
            var end = put.Length == 0 ? field.SelectionEnd : _from + put.Length;
            var stands = put.Length == 0 || (field.SelectionStart == end && field.SelectionEnd == end
                && field.Text.AsSpan(_from, put.Length).SequenceEqual(put));
            if (stands)
            {
                _host.UpdateEditingValue(TextEditingValue.Collapsed(
                    string.Concat(field.Text.AsSpan(0, _from), typed, field.Text.AsSpan(end)), _from + typed.Length));
                return true;
            }
        }
        // A surface that takes keys, and a field that a key or its app changed since: what is new goes in at the caret.
        if (typed.StartsWith(put, StringComparison.Ordinal)) _host.CommitText(typed[put.Length..]);
        return true;
    }

    /// <summary>
    /// Whether the field that was pressed takes the keyboard that is open as it is: ordinary text, of the same kind. A
    /// shell may then let a person finish what they are typing before it starts the keyboard over. A field that hides
    /// what is typed never does: the keyboard has to be told not to suggest it or learn it.
    /// </summary>
    public bool KeepsKeyboard => Target == TextInputTarget.Text && !Obscure
        && _host.TextTarget is { Obscure: false } pressed && (pressed.Lines <= 1 ? pressed.Kind : TextEntryKind.Text) == Kind;

    /// <summary>What went in at the caret of <paramref name="left"/> to make <paramref name="holds"/>, or null when it is not
    /// that text with something typed.</summary>
    private string? Typed(TextEditingValue left, TextEditingValue holds)
    {
        // What is still selected is no text somebody typed: that leaves a caret after it (#3432).
        if (holds.Text == left.Text && holds.SelectionStart < holds.SelectionEnd) return "";
        if (Between(holds.Text, left.Text[..left.SelectionStart], left.Text[left.SelectionEnd..]) is { } typed) return typed;
        if (!left.HasComposing || left.SelectionStart != left.ComposingEnd) return null;
        var (before, after) = (left.Text[..left.ComposingStart], left.Text[left.ComposingEnd..]);
        var composed = left.ComposingEnd - left.ComposingStart;
        if (Between(holds.Text, before, after) is not { } put || put.Length < composed) return null;
        // Once some of it was typed in another field, the composition is not the first one's to take.
        if (_first) Finish(string.Concat(before, put.AsSpan(0, composed), after));
        return put[composed..];
    }

    /// <summary>What stands between the two in <paramref name="text"/>, or null when it does not start and end with them.</summary>
    private static string? Between(string text, string before, string after) =>
        text.Length >= before.Length + after.Length && text.StartsWith(before, StringComparison.Ordinal)
            && text.EndsWith(after, StringComparison.Ordinal) ? text[before.Length..^after.Length] : null;

    /// <summary>
    /// Whether <paramref name="key"/>, from a keyboard attached to the phone, is the host's and not the text view's a
    /// platform edits the field in: that one knows the text and not the lines Photon drew it on, so in a field of several
    /// the arrows between the lines, Home and End are the host's. A field that hides what is typed is drawn on one line,
    /// whatever its lines, so its keys stay the platform's.
    /// </summary>
    public bool WalksLines(string? key) =>
        key is "ArrowUp" or "ArrowDown" or "Home" or "End" && Target == TextInputTarget.Text && _several && !Obscure;

    /// <summary>
    /// The keyboard's action key on a single-line field (Done): the field submits, as Enter does on a
    /// desktop, and then the edit ends and the keyboard goes down, which is what that key does on a
    /// phone (Flutter's <c>TextInputAction.done</c> unfocuses the same way). A submit that moved the
    /// caret to another field keeps it there. A keyboard with an action key beside its Enter submits a field
    /// of several lines the same way, whose Enter is a line. Answers false when the keyboard is not editing a
    /// field, or the caret has left the one it was editing.
    /// </summary>
    public bool Submit()
    {
        if (!OnItsField) return false;
        _host.KeyDown("Enter", _host.TextTarget is { Lines: > 1 } ? KeyModifiers.Command : KeyModifiers.None);
        if (_host.FocusedId == _focus) _host.EndEditing();
        return true;
    }

    /// <summary>
    /// Whether the caret is in a code surface or a sheet the frame still has. Its focus stop names
    /// it wherever it is, so one the rising keyboard clips for a frame is still being edited, as a
    /// field is (<see cref="PhotonHost.TextTarget"/>).
    /// </summary>
    private bool TakesKeys()
    {
        if (_host.CodeTarget is not null || _host.SheetTarget is not null) return true;
        return _host.FocusedId is { } focus && _host.LastFrame?.HolderOf(focus) is { } stop
            && (stop.Code is not null || stop.Sheet is not null);
    }

    /// <summary>Whether the keyboard is editing a field and the caret is still in it: what the keyboard
    /// sends is for the field it was opened on, as of the last <see cref="Poll"/>.</summary>
    private bool OnItsField => Target == TextInputTarget.Text && _focus is not null && _host.FocusedId == _focus;
}
