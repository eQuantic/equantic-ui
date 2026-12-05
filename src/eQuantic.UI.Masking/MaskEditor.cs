namespace eQuantic.UI.Masking;

/// <summary>
/// <c>MaskedTextBox</c>'s editing over a <see cref="MaskEngine"/> (#1972): a character typed in insert or overwrite
/// mode, Backspace and Delete, a paste and the text setter, each with the caret where winforms leaves it. Transcribed
/// from dotnet/winforms <c>src/System.Windows.Forms/System/Windows/Forms/Controls/TextBox/MaskedTextBox.cs</c> at
/// <c>3248f2c4b8839706952bb7d863a0b2b957b745f7</c> (<c>PlaceChar</c>, <c>OnKeyPress</c>, <c>Delete</c>,
/// <c>Replace</c>, <c>PasteInt</c> and the <c>Text</c> setter), with the field's defaults:
/// <c>RejectInputOnFirstFailure</c> off and the text written with its literals.
/// </summary>
internal sealed class MaskEditor(MaskEngine engine)
{
    /// <summary>The engine the field holds; a paste and the text setter replace it with the copy they edited.</summary>
    public MaskEngine Engine { get; private set; } = engine;

    public int SelectionStart { get; set; }
    public int SelectionLength { get; set; }

    /// <summary><c>MaskedTextBox._caretTestPos</c>: where the last operation left the caret it is about to place.</summary>
    private int _caretTestPos;

    private string TextOutput => Engine.ToString();

    /// <summary><c>PlaceChar(MaskedTextProvider, …)</c>: a character over a selection, or at the caret in insert or
    /// overwrite mode.</summary>
    private bool PlaceChar(MaskEngine target, char ch, int startPosition, int length, bool overwrite, out MaskResultHint hint)
    {
        _caretTestPos = startPosition;
        if (startPosition < Engine.Length)
        {
            if (length > 0) return target.ReplaceRange(ch, startPosition, startPosition + length - 1, out _caretTestPos, out hint);
            return overwrite
                ? target.Replace(ch, startPosition, out _caretTestPos, out hint)
                : target.InsertAt(ch.ToString(), startPosition, out _caretTestPos, out hint);
        }
        hint = MaskResultHint.UnavailableEditPosition;
        return false;
    }

    /// <summary><c>OnKeyPress</c>: <paramref name="input"/> typed over the selection, in overwrite mode when
    /// <paramref name="overwrite"/>. A refused character is told to <paramref name="rejected"/>.</summary>
    public void Type(char input, bool overwrite, Action<MaskResultHint>? rejected = null)
    {
        var selectionLength = SelectionLength;
        if (PlaceChar(Engine, input, SelectionStart, selectionLength, overwrite, out var hint)) SelectionStart = ++_caretTestPos;
        else rejected?.Invoke(hint);
        if (selectionLength > 0) SelectionLength = 0;
    }

    /// <summary><c>Delete(Keys, int, int)</c> over the selection: Delete when <paramref name="forward"/>, and
    /// Backspace otherwise.</summary>
    public void Delete(bool forward, Action<MaskResultHint>? rejected = null) =>
        DeleteRange(forward, SelectionStart, SelectionLength, rejected);

    private void DeleteRange(bool forward, int startPosition, int selectionLength, Action<MaskResultHint>? rejected)
    {
        _caretTestPos = startPosition;
        if (selectionLength == 0)
        {
            if (!forward)
            {
                if (startPosition == 0) return;
                startPosition--;
            }
            else if (startPosition == Engine.Length)
            {
                return;
            }
        }

        var endPosition = selectionLength > 0 ? startPosition + selectionLength - 1 : startPosition;
        var oldText = TextOutput;
        if (Engine.RemoveAt(startPosition, endPosition, out _, out var hint))
        {
            if (TextOutput != oldText || selectionLength > 0)
            {
                _caretTestPos = startPosition;
            }
            else if (hint == MaskResultHint.NoEffect)
            {
                // Nothing removed: Delete moves to the next edit position; Backspace to one past the edit position
                // before it when something follows to shift, or past the last assigned one when nothing does.
                if (forward)
                {
                    _caretTestPos = Engine.FindEditPositionFrom(startPosition, true);
                }
                else
                {
                    _caretTestPos = Engine.FindAssignedEditPositionFrom(startPosition, true) == MaskEngine.InvalidIndex
                        ? Engine.FindAssignedEditPositionFrom(startPosition, false)
                        : Engine.FindEditPositionFrom(startPosition, false);
                    if (_caretTestPos != MaskEngine.InvalidIndex) _caretTestPos++;
                }
                if (_caretTestPos == MaskEngine.InvalidIndex) _caretTestPos = startPosition;
            }
            else if (!forward)
            {
                _caretTestPos = startPosition;
            }
        }
        else
        {
            rejected?.Invoke(hint);
        }
        SelectionStart = _caretTestPos;
        SelectionLength = 0;
    }

    /// <summary><c>PasteInt</c>: <paramref name="text"/> over the selection, each character placed in turn and a refused
    /// one skipped; an empty text deletes the selection.</summary>
    public void Paste(string text, Action<MaskResultHint>? rejected = null)
    {
        if (string.IsNullOrEmpty(text)) DeleteRange(true, SelectionStart, SelectionLength, rejected);
        else Replace(text, SelectionStart, SelectionLength, rejected);
    }

    /// <summary>The <c>Text</c> setter: <paramref name="text"/> over the whole field, which takes the raw value and the
    /// formatted text alike; an empty one clears it.</summary>
    public void SetText(string text, Action<MaskResultHint>? rejected = null)
    {
        if (string.IsNullOrEmpty(text)) DeleteRange(true, 0, Engine.Length, rejected);
        else Replace(text, 0, Engine.Length, rejected);
    }

    /// <summary><c>Replace(string, int, int)</c>, with <c>RejectInputOnFirstFailure</c> off.</summary>
    private void Replace(string text, int startPosition, int selectionLength, Action<MaskResultHint>? rejected)
    {
        var clone = Engine.Clone();
        var currentCaretPos = _caretTestPos;
        var endPosition = startPosition + selectionLength - 1;

        foreach (var ch in text)
        {
            if (!Engine.VerifyEscapeChar(ch, startPosition))
            {
                var testPos = clone.FindEditPositionFrom(startPosition, true);
                if (testPos == MaskEngine.InvalidIndex)
                {
                    rejected?.Invoke(MaskResultHint.UnavailableEditPosition);
                    continue;
                }
                startPosition = testPos;
            }

            var length = endPosition >= startPosition ? 1 : 0;
            if (PlaceChar(clone, ch, startPosition, length, length > 0, out var hint)) startPosition = _caretTestPos + 1;
            else rejected?.Invoke(hint);
        }

        if (selectionLength > 0 && startPosition <= endPosition
            && !clone.RemoveAt(startPosition, endPosition, out _caretTestPos, out var removeHint))
            rejected?.Invoke(removeHint);

        var updateText = TextOutput != clone.ToString();
        // Always the copy: the text it writes may be the same while the positions it assigned differ.
        Engine = clone;
        if (updateText)
        {
            _caretTestPos = startPosition;
            SelectionStart = _caretTestPos;
            SelectionLength = 0;
        }
        else
        {
            _caretTestPos = currentCaretPos;
        }
    }
}
