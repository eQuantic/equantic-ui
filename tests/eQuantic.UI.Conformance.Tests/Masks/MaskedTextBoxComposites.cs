using System.ComponentModel;

namespace eQuantic.UI.Conformance.Tests.Masks;

/// <summary>
/// <c>MaskedTextBox</c>'s caret and editing composites, over the REAL <see cref="MaskedTextProvider"/>: the corpus's
/// oracle for editing. WinForms runs only on Windows, so its code is transcribed here, member for member, from
/// dotnet/winforms <c>src/System.Windows.Forms/System/Windows/Forms/Controls/TextBox/MaskedTextBox.cs</c> at
/// <c>3248f2c4b8839706952bb7d863a0b2b957b745f7</c>; every primitive under it is still .NET's own.
/// <para>
/// Transcribed with the field's defaults: <c>InsertKeyMode.Default</c> in insert, <c>RejectInputOnFirstFailure</c>
/// false, <c>TextMaskFormat</c> <c>IncludeLiterals</c> (so <c>TextOutput</c> is the provider's <c>ToString()</c>), and
/// no IME. What the control does with the window (<c>SetText</c>, <c>SelectInternal</c>) is the selection set here.
/// </para>
/// </summary>
public sealed class MaskedTextBoxComposites(MaskedTextProvider provider) : IMaskEditor
{
    public MaskedTextProvider Provider { get; private set; } = provider;

    public int SelectionStart { get; set; }
    public int SelectionLength { get; set; }
    public bool MaskCompleted => Provider.MaskCompleted;
    public bool MaskFull => Provider.MaskFull;
    public string ToString(bool includePrompt, bool includeLiterals) => Provider.ToString(includePrompt, includeLiterals);

    /// <summary><c>MaskedTextBox._caretTestPos</c>: where the last operation left the caret it is about to place.</summary>
    private int _caretTestPos;

    private string TextOutput => Provider.ToString();

    /// <summary><c>MaskedTextBox.PlaceChar(MaskedTextProvider, char, int, int, bool, out MaskedTextResultHint)</c>.</summary>
    private bool PlaceChar(MaskedTextProvider target, char ch, int startPosition, int length, bool overwrite,
        out MaskedTextResultHint hint)
    {
        _caretTestPos = startPosition;
        if (startPosition < Provider.Length)
        {
            if (length > 0)
            {
                var endPos = startPosition + length - 1;
                return target.Replace(ch, startPosition, endPos, out _caretTestPos, out hint);
            }
            return overwrite
                ? target.Replace(ch, startPosition, out _caretTestPos, out hint)
                : target.InsertAt(ch, startPosition, out _caretTestPos, out hint);
        }
        hint = MaskedTextResultHint.UnavailableEditPosition;
        return false;
    }

    /// <summary><c>MaskedTextBox.OnKeyPress</c>, for a character that reaches it (no IME), with
    /// <paramref name="overwrite"/> standing for <c>IsOverwriteMode</c>.</summary>
    public void Type(char input, bool overwrite, Action<string> rejected)
    {
        var selectionStart = SelectionStart;
        var selectionLen = SelectionLength;
        if (PlaceChar(Provider, input, selectionStart, selectionLen, overwrite, out var hint))
            SelectionStart = ++_caretTestPos;
        else
            rejected(hint.ToString());
        if (selectionLen > 0) SelectionLength = 0;
    }

    /// <summary><c>MaskedTextBox.Delete(Keys, int, int)</c>: <c>Keys.Delete</c> when <paramref name="forward"/>, and
    /// <c>Keys.Back</c> otherwise, over the selection.</summary>
    public void Delete(bool forward, Action<string> rejected) => Delete(forward, SelectionStart, SelectionLength, rejected);

    private void Delete(bool forward, int startPosition, int selectionLen, Action<string> rejected)
    {
        _caretTestPos = startPosition;
        if (selectionLen == 0)
        {
            if (!forward)
            {
                if (startPosition == 0) return;
                startPosition--;
            }
            else if (startPosition + selectionLen == Provider.Length)
            {
                return;
            }
        }

        var endPos = selectionLen > 0 ? startPosition + selectionLen - 1 : startPosition;
        var oldText = TextOutput;
        if (Provider.RemoveAt(startPosition, endPos, out var tempPos, out var hint))
        {
            if (TextOutput != oldText)
            {
                _caretTestPos = startPosition;
            }
            else if (selectionLen > 0)
            {
                _caretTestPos = startPosition;
            }
            else if (hint == MaskedTextResultHint.NoEffect)
            {
                if (forward)
                {
                    _caretTestPos = Provider.FindEditPositionFrom(startPosition, true);
                }
                else
                {
                    _caretTestPos = Provider.FindAssignedEditPositionFrom(startPosition, true) == MaskedTextProvider.InvalidIndex
                        ? Provider.FindAssignedEditPositionFrom(startPosition, false)
                        : Provider.FindEditPositionFrom(startPosition, false);
                    if (_caretTestPos != MaskedTextProvider.InvalidIndex) _caretTestPos++;
                }
                if (_caretTestPos == MaskedTextProvider.InvalidIndex) _caretTestPos = startPosition;
            }
            else if (!forward)
            {
                _caretTestPos = startPosition;
            }
        }
        else
        {
            _ = tempPos;
            rejected(hint.ToString());
        }
        SelectionStart = _caretTestPos;
        SelectionLength = 0;
    }

    /// <summary><c>MaskedTextBox.PasteInt</c>.</summary>
    public void Paste(string text, Action<string> rejected)
    {
        if (string.IsNullOrEmpty(text)) Delete(true, SelectionStart, SelectionLength, rejected);
        else Replace(text, SelectionStart, SelectionLength, rejected);
    }

    /// <summary>The <c>Text</c> setter, with <c>RejectInputOnFirstFailure</c> false.</summary>
    public void SetText(string text, Action<string> rejected)
    {
        if (string.IsNullOrEmpty(text)) Delete(true, 0, Provider.Length, rejected);
        else Replace(text, 0, Provider.Length, rejected);
    }

    /// <summary><c>MaskedTextBox.Replace(string, int, int)</c>, with <c>RejectInputOnFirstFailure</c> false.</summary>
    private void Replace(string text, int startPosition, int selectionLen, Action<string> rejected)
    {
        var clonedProvider = (MaskedTextProvider)Provider.Clone();
        var currentCaretPos = _caretTestPos;
        var endPos = startPosition + selectionLen - 1;

        foreach (var ch in text)
        {
            if (!Provider.VerifyEscapeChar(ch, startPosition))
            {
                var testPos = clonedProvider.FindEditPositionFrom(startPosition, true);
                if (testPos == MaskedTextProvider.InvalidIndex)
                {
                    rejected(nameof(MaskedTextResultHint.UnavailableEditPosition));
                    continue;
                }
                startPosition = testPos;
            }

            var length = endPos >= startPosition ? 1 : 0;
            var replace = length > 0;
            if (PlaceChar(clonedProvider, ch, startPosition, length, replace, out var tempHint))
                startPosition = _caretTestPos + 1;
            else
                rejected(tempHint.ToString());
        }

        if (selectionLen > 0 && startPosition <= endPos
            && !clonedProvider.RemoveAt(startPosition, endPos, out _caretTestPos, out var removeHint))
            rejected(removeHint.ToString());

        var updateText = TextOutput != clonedProvider.ToString();
        // Always the clone: the text it writes may be the same while the positions it assigned differ.
        Provider = clonedProvider;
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
