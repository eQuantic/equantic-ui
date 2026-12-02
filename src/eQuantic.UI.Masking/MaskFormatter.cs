using System.Globalization;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Masking;

/// <summary>
/// A text entry's formatter that gives the field the shape of a mask written in .NET's own language, the one
/// <c>MaskedTextBox</c> takes (#1972): <c>000\.000\.000-00</c> for a CPF, <c>(99) 9999-9999</c> for a phone,
/// <c>&gt;LL-0000</c> for a plate. Each edit is answered as <c>MaskedTextBox</c> answers it (insert or overwrite,
/// Backspace and Delete, a paste fitted character by character), and the formatter keeps an undo history
/// <c>MaskedTextBox</c> does not have.
/// <para>
/// The mask is read in the page's culture, as <c>MaskedTextProvider</c> reads it: <c>.</c>, <c>,</c>, <c>:</c>,
/// <c>/</c> and <c>$</c> are its decimal and group separators, its time and date separators and its currency symbol,
/// so a literal dot is written <c>\.</c>.
/// </para>
/// <para>
/// The field's text IS the state: what it shows is the literals and what was entered, with no prompt, cut after the
/// last position entered and with a space for an empty one before it, so every edit rebuilds the engine from the text
/// position by position. What the formatter keeps beside the text is its history and its overwrite mode, which is why
/// a field keeps one formatter across its rebuilds.
/// </para>
/// </summary>
public sealed class MaskFormatter : ITextInputFormatter
{
    private readonly MaskHistory _history = new();
    private bool _overwriteToggled;

    /// <summary>The mask parsed for <see cref="IsLiteral"/>, which an obscured field asks of every character it draws,
    /// and the culture's symbols it was parsed with: a page that switches culture parses it again.</summary>
    private MaskEngine? _literals;
    private string? _literalsSymbols;

    /// <param name="mask">The mask, in <c>MaskedTextBox</c>'s syntax; an empty one is refused, as .NET refuses it.</param>
    /// <param name="asciiOnly">Whether a letter or any character must be ASCII (<c>MaskedTextBox.AsciiOnly</c>).</param>
    /// <param name="insertKeyMode">Whether typing inserts or types over what follows the caret.</param>
    public MaskFormatter(string mask, bool asciiOnly = false, InsertKeyMode insertKeyMode = InsertKeyMode.Default)
    {
        Mask = mask;
        AsciiOnly = asciiOnly;
        InsertKeyMode = insertKeyMode;
        // The mask is refused here rather than at the first edit.
        _ = NewEngine();
    }

    public string Mask { get; }
    public bool AsciiOnly { get; }
    public InsertKeyMode InsertKeyMode { get; }

    /// <summary>Whether a typed character replaces the one after the caret, by <c>MaskedTextBox</c>'s name.</summary>
    public bool IsOverwriteMode =>
        InsertKeyMode == InsertKeyMode.Overwrite || (InsertKeyMode == InsertKeyMode.Default && _overwriteToggled);

    /// <summary>A mask is no prose: no target spell-checks, autocorrects or capitalizes it.</summary>
    public bool Prose => false;

    public bool Overwriting => IsOverwriteMode;

    /// <summary>The values <paramref name="text"/> holds, read as the field's text is set: the raw value and the formatted
    /// text alike.</summary>
    public MaskedText Read(string text)
    {
        var editor = new MaskEditor(NewEngine());
        editor.SetText(text);
        return Values(editor.Engine);
    }

    /// <summary><paramref name="value"/> fitted to the mask, as <c>MaskedTextBox.Text</c> is set: the text the field
    /// shows for it, from the raw value or the formatted text alike.</summary>
    public string Fit(string value) => Read(value).Text;

    /// <summary>Whether the character at <paramref name="index"/> of a text this formatter wrote is one of the mask's
    /// literals.</summary>
    public bool IsLiteral(string text, int index)
    {
        var symbols = Symbols();
        if (_literals is null || _literalsSymbols != symbols)
        {
            _literals = NewEngine();
            _literalsSymbols = symbols;
        }
        return _literals.IsLiteralPosition(index);
    }

    /// <summary>What a mask's <c>.</c>, <c>,</c>, <c>:</c>, <c>/</c> and <c>$</c> stand for in the page's culture now.</summary>
    private static string Symbols()
    {
        var number = CultureInfo.CurrentCulture.NumberFormat;
        var date = CultureInfo.CurrentCulture.DateTimeFormat;
        return number.NumberDecimalSeparator + "\n" + number.NumberGroupSeparator + "\n" + date.TimeSeparator + "\n"
            + date.DateSeparator + "\n" + number.CurrencySymbol;
    }

    public TextEditingValue Format(TextEditingValue current, TextEdit edit)
    {
        _history.Meet(current);
        // Nothing typed at a caret, as a cancelled composition commits, types nothing.
        if (edit.Kind == TextEditKind.Typed && edit.Text.Length == 0 && edit.Start == edit.End)
        {
            _history.Record(current, current, edit.Kind);
            return current;
        }
        var editor = new MaskEditor(Load(current.Text));
        switch (edit.Kind)
        {
            case TextEditKind.Typed when edit.Text.Length > 0:
                Select(editor, edit.Start, edit.End - edit.Start);
                foreach (var ch in edit.Text) editor.Type(ch, IsOverwriteMode);
                break;
            // Nothing typed over a range replaces it with nothing, as a paste of nothing does.
            case TextEditKind.Typed:
            case TextEditKind.Pasted:
                Select(editor, edit.Start, edit.End - edit.Start);
                editor.Paste(edit.Text);
                break;
            case TextEditKind.DeletedBackward:
                SelectDeleted(editor, current, edit, false);
                editor.Delete(false);
                break;
            default:
                SelectDeleted(editor, current, edit, true);
                editor.Delete(true);
                break;
        }

        var text = Drawn(editor.Engine);
        var start = Math.Min(editor.SelectionStart, text.Length);
        var end = Math.Min(editor.SelectionStart + editor.SelectionLength, text.Length);
        var answer = text == current.Text && start == current.SelectionStart && end == current.SelectionEnd
            ? current
            : new TextEditingValue(text, start, end);
        _history.Record(current, answer, edit.Kind);
        return answer;
    }

    /// <summary>
    /// Undo, redo and the overwrite toggle are the formatter's: one it refuses (an empty history, the toggle in the
    /// fixed <see cref="InsertKeyMode.Insert"/> and <see cref="InsertKeyMode.Overwrite"/> modes) answers the field as it
    /// is, so no host's own undo or overwrite bypasses the mask. Null is a command it does not handle at all.
    /// </summary>
    public TextEditingValue? Command(TextEditingValue current, TextCommand command)
    {
        switch (command)
        {
            case TextCommand.Undo:
                return _history.Undo(current) ?? current;
            case TextCommand.Redo:
                return _history.Redo(current) ?? current;
            case TextCommand.ToggleOverwrite:
                if (InsertKeyMode == InsertKeyMode.Default) _overwriteToggled = !_overwriteToggled;
                _history.Break();
                return current;
            default:
                return null;
        }
    }

    /// <summary>A Backspace or a Delete as <c>MaskedTextBox</c> is handed it: at the caret when the range is empty, or
    /// one position beside a caret, and over the range otherwise.</summary>
    private static void SelectDeleted(MaskEditor editor, TextEditingValue current, TextEdit edit, bool forward)
    {
        var length = edit.End - edit.Start;
        var atCaret = length == 0 || (length == 1 && current.SelectionStart == current.SelectionEnd);
        if (!atCaret) Select(editor, edit.Start, length);
        else Select(editor, length == 1 && !forward ? edit.End : edit.Start, 0);
    }

    private static void Select(MaskEditor editor, int start, int length)
    {
        editor.SelectionStart = start;
        editor.SelectionLength = length;
    }

    /// <summary>The engine holding <paramref name="text"/>, a text this formatter wrote: each character set at its own
    /// position, a space and a literal left as they are.</summary>
    private MaskEngine Load(string text)
    {
        var engine = NewEngine();
        for (var position = 0; position < text.Length && position < engine.Length; position++)
        {
            if (engine.IsEditPosition(position)) engine.Replace(text[position], position, out _, out _);
        }
        return engine;
    }

    /// <summary>What the field shows: the literals and what was entered, cut after the last position entered.</summary>
    private static string Drawn(MaskEngine engine)
    {
        var last = engine.LastAssignedPosition;
        return last == MaskEngine.InvalidIndex ? string.Empty : engine.ToStringRange(true, false, true, 0, last + 1);
    }

    private static MaskedText Values(MaskEngine engine) =>
        new(engine.ToStringWith(false, false), Drawn(engine), engine.MaskCompleted, engine.MaskFull);

    /// <summary>An empty engine of the mask, in the page's culture as it is now.</summary>
    private MaskEngine NewEngine() => new(Mask, asciiOnly: AsciiOnly);
}
