using System.Globalization;
using System.Text;

namespace eQuantic.UI.Masking;

/// <summary>
/// A mask in .NET's <c>MaskedTextProvider</c> language and the text it holds, answering every operation as .NET's class
/// answers it, by its names (#1971): written once, run under .NET and, transpiled, in the browser, and held to a corpus
/// measured from the real class (<c>tests/eQuantic.UI.Conformance.Tests/Masks</c>). Transcribed from dotnet/runtime's
/// <c>src/libraries/System.ComponentModel.TypeConverter/src/System/ComponentModel/MaskedTextProvider.cs</c>.
/// <para>
/// The culture is the page's, read when the mask is parsed: <c>.</c>, <c>,</c>, <c>:</c>, <c>/</c> and <c>$</c> become
/// what <see cref="CultureInfo.CurrentCulture"/> writes for them, and a letter is cased in it. A neutral culture is read
/// as itself, where .NET looks for a specific culture under it.
/// </para>
/// <para>
/// .NET's overloads go by names of their own (<see cref="AddString"/>, <see cref="ReplaceRange"/>,
/// <see cref="ReplaceString"/>, <see cref="ReplaceStringRange"/>, <see cref="ToStringWith"/>, <see cref="ToStringRange"/>),
/// and <c>InsertAt(char, …)</c> is <see cref="InsertAt"/> of the character's text, as .NET writes it: a twin holds one
/// member per name (EQ1007), a gap of the compiler.
/// </para>
/// </summary>
internal sealed class MaskEngine
{
    public const int InvalidIndex = -1;
    private const char Space = ' ';

    private readonly char[] _text;
    private readonly List<MaskCharDescriptor> _descriptors;
    private readonly int _requiredEditChars;
    private readonly int _optionalEditChars;
    private int _requiredCharCount;

    /// <param name="mask">The mask, in <c>MaskedTextBox</c>'s syntax.</param>
    /// <param name="allowPromptAsInput">Whether the prompt character is taken as a character of the text.</param>
    /// <param name="promptChar">What stands for an empty edit position.</param>
    /// <param name="passwordChar">What stands for an assigned edit position where the text is obscured, or <c>'\0'</c>.</param>
    /// <param name="asciiOnly">Whether a letter or any character must be ASCII.</param>
    public MaskEngine(string mask, bool allowPromptAsInput = true, char promptChar = '_', char passwordChar = '\0',
        bool asciiOnly = false)
    {
        ArgumentException.ThrowIfNullOrEmpty(mask);
        foreach (var c in mask)
        {
            if (!IsPrintableChar(c)) throw new ArgumentException("The specified mask contains invalid characters.");
        }

        Mask = mask;
        AllowPromptAsInput = allowPromptAsInput;
        PromptChar = promptChar;
        PasswordChar = passwordChar;
        AsciiOnly = asciiOnly;

        var text = new StringBuilder();
        _descriptors = [];
        var caseConversion = MaskCaseConversion.None;
        var escapedChar = false;
        var charType = MaskCharType.Literal;
        var symbol = string.Empty;
        for (var maskPos = 0; maskPos < mask.Length; maskPos++)
        {
            var ch = mask[maskPos];
            if (!escapedChar)
            {
                switch (ch)
                {
                    case '.':
                        symbol = CultureInfo.CurrentCulture.NumberFormat.NumberDecimalSeparator;
                        charType = MaskCharType.Separator;
                        break;
                    case ',':
                        symbol = CultureInfo.CurrentCulture.NumberFormat.NumberGroupSeparator;
                        charType = MaskCharType.Separator;
                        break;
                    case ':':
                        symbol = CultureInfo.CurrentCulture.DateTimeFormat.TimeSeparator;
                        charType = MaskCharType.Separator;
                        break;
                    case '/':
                        symbol = CultureInfo.CurrentCulture.DateTimeFormat.DateSeparator;
                        charType = MaskCharType.Separator;
                        break;
                    case '$':
                        symbol = CultureInfo.CurrentCulture.NumberFormat.CurrencySymbol;
                        charType = MaskCharType.Separator;
                        break;
                    case '<':
                        caseConversion = MaskCaseConversion.ToLower;
                        continue;
                    case '>':
                        caseConversion = MaskCaseConversion.ToUpper;
                        continue;
                    case '|':
                        caseConversion = MaskCaseConversion.None;
                        continue;
                    case '\\':
                        escapedChar = true;
                        charType = MaskCharType.Literal;
                        continue;
                    case '0':
                    case 'L':
                    case '&':
                    case 'A':
                        _requiredEditChars++;
                        ch = promptChar;
                        charType = MaskCharType.EditRequired;
                        break;
                    case '?':
                    case '9':
                    case '#':
                    case 'C':
                    case 'a':
                        _optionalEditChars++;
                        ch = promptChar;
                        charType = MaskCharType.EditOptional;
                        break;
                    default:
                        charType = MaskCharType.Literal;
                        break;
                }
            }
            else
            {
                escapedChar = false;
            }

            var descriptor = new MaskCharDescriptor(maskPos, charType);
            if (descriptor.IsEditPosition) descriptor.CaseConversion = caseConversion;
            if (charType != MaskCharType.Separator) symbol = ch.ToString();
            foreach (var written in symbol)
            {
                text.Append(written);
                _descriptors.Add(descriptor);
            }
        }
        _text = text.ToString().ToCharArray();
    }

    public string Mask { get; }
    public bool AllowPromptAsInput { get; }
    public bool AsciiOnly { get; }
    public char PromptChar { get; }
    public char PasswordChar { get; }
    public bool IsPassword => PasswordChar != '\0';

    /// <summary>Whether the prompt character empties the position it is set at. On, as in .NET.</summary>
    public bool ResetOnPrompt { get; set; } = true;

    /// <summary>Whether a space empties the position it is set at. On, as in .NET.</summary>
    public bool ResetOnSpace { get; set; } = true;

    /// <summary>Whether a literal set where it stands is stepped over rather than refused. On, as in .NET.</summary>
    public bool SkipLiterals { get; set; } = true;

    /// <summary>Whether <see cref="ToString()"/> writes the prompt. Off, as in .NET.</summary>
    public bool IncludePrompt { get; set; }

    /// <summary>Whether <see cref="ToString()"/> writes the literals. On, as in .NET.</summary>
    public bool IncludeLiterals { get; set; } = true;

    public int Length => _text.Length;
    public int AssignedEditPositionCount { get; private set; }
    public int EditPositionCount => _optionalEditChars + _requiredEditChars;
    public int AvailableEditPositionCount => EditPositionCount - AssignedEditPositionCount;
    public int LastAssignedPosition => FindAssignedEditPositionFrom(_text.Length - 1, false);
    public bool MaskCompleted => _requiredCharCount == _requiredEditChars;
    public bool MaskFull => AssignedEditPositionCount == EditPositionCount;

    /// <summary>A copy holding what this one holds, built as .NET's <c>Clone</c> builds it: the same mask and options,
    /// each assigned character set again where it stands.</summary>
    public MaskEngine Clone()
    {
        var clone = new MaskEngine(Mask, AllowPromptAsInput, PromptChar, PasswordChar, AsciiOnly)
        {
            ResetOnPrompt = false,
            ResetOnSpace = false,
            SkipLiterals = false,
        };
        for (var position = 0; position < _text.Length; position++)
        {
            var descriptor = _descriptors[position];
            if (descriptor.IsEditPosition && descriptor.IsAssigned) clone.Replace(_text[position], position, out _, out _);
        }
        clone.ResetOnPrompt = ResetOnPrompt;
        clone.ResetOnSpace = ResetOnSpace;
        clone.SkipLiterals = SkipLiterals;
        clone.IncludeLiterals = IncludeLiterals;
        clone.IncludePrompt = IncludePrompt;
        return clone;
    }

    // ---- adding and inserting ---------------------------------------------------------------------------------

    public bool Add(char input, out int testPosition, out MaskResultHint resultHint)
    {
        var lastAssignedPos = LastAssignedPosition;
        if (lastAssignedPos == _text.Length - 1)
        {
            testPosition = _text.Length;
            resultHint = MaskResultHint.UnavailableEditPosition;
            return false;
        }
        testPosition = FindEditPositionFrom(lastAssignedPos + 1, true);
        if (testPosition == InvalidIndex)
        {
            resultHint = MaskResultHint.UnavailableEditPosition;
            testPosition = _text.Length;
            return false;
        }
        return TestSetChar(input, testPosition, out resultHint);
    }

    public bool AddString(string input, out int testPosition, out MaskResultHint resultHint)
    {
        ArgumentNullException.ThrowIfNull(input);
        testPosition = LastAssignedPosition + 1;
        if (input.Length == 0)
        {
            resultHint = MaskResultHint.NoEffect;
            return true;
        }
        return TestSetString(input, testPosition, out testPosition, out resultHint);
    }

    public bool InsertAt(string input, int position, out int testPosition, out MaskResultHint resultHint)
    {
        ArgumentNullException.ThrowIfNull(input);
        if (position < 0 || position >= _text.Length)
        {
            testPosition = position;
            resultHint = MaskResultHint.PositionOutOfRange;
            return false;
        }
        return InsertAtInt(input, position, out testPosition, out resultHint);
    }

    private bool InsertAtInt(string input, int position, out int testPosition, out MaskResultHint resultHint)
    {
        if (input.Length == 0)
        {
            testPosition = position;
            resultHint = MaskResultHint.NoEffect;
            return true;
        }
        if (!TestString(input, position, out testPosition, out resultHint)) return false;

        var srcPos = FindEditPositionFrom(position, true);
        var shiftNeeded = FindAssignedEditPositionInRange(srcPos, testPosition, true) != InvalidIndex;
        var lastAssignedPos = LastAssignedPosition;
        if (shiftNeeded && testPosition == _text.Length - 1)
        {
            resultHint = MaskResultHint.UnavailableEditPosition;
            testPosition = _text.Length;
            return false;
        }

        var dstPos = FindEditPositionFrom(testPosition + 1, true);
        if (shiftNeeded)
        {
            var tempHint = MaskResultHint.Unknown;
            while (true)
            {
                if (dstPos == InvalidIndex)
                {
                    resultHint = MaskResultHint.UnavailableEditPosition;
                    testPosition = _text.Length;
                    return false;
                }
                if (_descriptors[srcPos].IsAssigned && !TestChar(_text[srcPos], dstPos, out tempHint))
                {
                    resultHint = tempHint;
                    testPosition = dstPos;
                    return false;
                }
                if (srcPos == lastAssignedPos) break;
                srcPos = FindEditPositionFrom(srcPos + 1, true);
                dstPos = FindEditPositionFrom(dstPos + 1, true);
            }
            if (tempHint > resultHint) resultHint = tempHint;

            while (srcPos >= position)
            {
                if (_descriptors[srcPos].IsAssigned) SetChar(_text[srcPos], dstPos);
                else ResetChar(dstPos);
                dstPos = FindEditPositionFrom(dstPos - 1, false);
                srcPos = FindEditPositionFrom(srcPos - 1, false);
            }
        }
        SetString(input, position);
        return true;
    }

    // ---- replacing --------------------------------------------------------------------------------------------

    public bool Replace(char input, int position, out int testPosition, out MaskResultHint resultHint)
    {
        if (position < 0 || position >= _text.Length)
        {
            testPosition = position;
            resultHint = MaskResultHint.PositionOutOfRange;
            return false;
        }
        testPosition = position;
        if (!TestEscapeChar(input, testPosition)) testPosition = FindEditPositionFrom(testPosition, true);
        if (testPosition == InvalidIndex)
        {
            resultHint = MaskResultHint.UnavailableEditPosition;
            testPosition = position;
            return false;
        }
        return TestSetChar(input, testPosition, out resultHint);
    }

    public bool ReplaceRange(char input, int startPosition, int endPosition, out int testPosition, out MaskResultHint resultHint)
    {
        if (endPosition >= _text.Length)
        {
            testPosition = endPosition;
            resultHint = MaskResultHint.PositionOutOfRange;
            return false;
        }
        if (startPosition < 0 || startPosition > endPosition)
        {
            testPosition = startPosition;
            resultHint = MaskResultHint.PositionOutOfRange;
            return false;
        }
        if (startPosition == endPosition)
        {
            testPosition = startPosition;
            return TestSetChar(input, startPosition, out resultHint);
        }
        return ReplaceStringRange(input.ToString(), startPosition, endPosition, out testPosition, out resultHint);
    }

    public bool ReplaceString(string input, int position, out int testPosition, out MaskResultHint resultHint)
    {
        ArgumentNullException.ThrowIfNull(input);
        if (position < 0 || position >= _text.Length)
        {
            testPosition = position;
            resultHint = MaskResultHint.PositionOutOfRange;
            return false;
        }
        if (input.Length == 0) return RemoveAt(position, position, out testPosition, out resultHint);
        return TestSetString(input, position, out testPosition, out resultHint);
    }

    public bool ReplaceStringRange(string input, int startPosition, int endPosition, out int testPosition, out MaskResultHint resultHint)
    {
        ArgumentNullException.ThrowIfNull(input);
        if (endPosition >= _text.Length)
        {
            testPosition = endPosition;
            resultHint = MaskResultHint.PositionOutOfRange;
            return false;
        }
        if (startPosition < 0 || startPosition > endPosition)
        {
            testPosition = startPosition;
            resultHint = MaskResultHint.PositionOutOfRange;
            return false;
        }
        if (input.Length == 0) return RemoveAt(startPosition, endPosition, out testPosition, out resultHint);
        if (!TestString(input, startPosition, out testPosition, out resultHint)) return false;

        if (AssignedEditPositionCount > 0)
        {
            if (testPosition < endPosition)
            {
                // The input is shorter than the range: what it leaves of the range is removed.
                if (!RemoveAtInt(testPosition + 1, endPosition, out var removedAt, out var removeHint))
                {
                    testPosition = removedAt;
                    resultHint = removeHint;
                    return false;
                }
                if (removeHint == MaskResultHint.Success && resultHint != removeHint) resultHint = MaskResultHint.SideEffect;
            }
            else if (testPosition > endPosition)
            {
                // The input is longer than the range: what follows the range moves right.
                var lastAssignedPos = LastAssignedPosition;
                var dstPos = testPosition + 1;
                var srcPos = endPosition + 1;
                while (true)
                {
                    srcPos = FindEditPositionFrom(srcPos, true);
                    dstPos = FindEditPositionFrom(dstPos, true);
                    if (dstPos == InvalidIndex)
                    {
                        testPosition = _text.Length;
                        resultHint = MaskResultHint.UnavailableEditPosition;
                        return false;
                    }
                    if (!TestChar(_text[srcPos], dstPos, out var shiftHint))
                    {
                        testPosition = dstPos;
                        resultHint = shiftHint;
                        return false;
                    }
                    if (shiftHint == MaskResultHint.Success && resultHint != shiftHint) resultHint = MaskResultHint.Success;
                    if (srcPos == lastAssignedPos) break;
                    srcPos++;
                    dstPos++;
                }
                while (dstPos > testPosition)
                {
                    SetChar(_text[srcPos], dstPos);
                    srcPos = FindEditPositionFrom(srcPos - 1, false);
                    dstPos = FindEditPositionFrom(dstPos - 1, false);
                }
            }
        }
        SetString(input, startPosition);
        return true;
    }

    // ---- removing ---------------------------------------------------------------------------------------------

    public bool Remove(out int testPosition, out MaskResultHint resultHint)
    {
        var lastAssignedPos = LastAssignedPosition;
        if (lastAssignedPos == InvalidIndex)
        {
            testPosition = 0;
            resultHint = MaskResultHint.NoEffect;
            return true;
        }
        ResetChar(lastAssignedPos);
        testPosition = lastAssignedPos;
        resultHint = MaskResultHint.Success;
        return true;
    }

    public bool RemoveAt(int startPosition, int endPosition, out int testPosition, out MaskResultHint resultHint)
    {
        if (endPosition >= _text.Length)
        {
            testPosition = endPosition;
            resultHint = MaskResultHint.PositionOutOfRange;
            return false;
        }
        if (startPosition < 0 || startPosition > endPosition)
        {
            testPosition = startPosition;
            resultHint = MaskResultHint.PositionOutOfRange;
            return false;
        }
        return RemoveAtInt(startPosition, endPosition, out testPosition, out resultHint);
    }

    private bool RemoveAtInt(int startPosition, int endPosition, out int testPosition, out MaskResultHint resultHint)
    {
        var lastAssignedPos = LastAssignedPosition;
        var dstPos = FindEditPositionInRange(startPosition, endPosition, true);
        resultHint = MaskResultHint.NoEffect;
        testPosition = startPosition;
        if (dstPos == InvalidIndex || dstPos > lastAssignedPos) return true;

        var shiftNeeded = endPosition < lastAssignedPos;
        if (FindAssignedEditPositionInRange(startPosition, endPosition, true) != InvalidIndex)
            resultHint = MaskResultHint.Success;

        if (shiftNeeded)
        {
            var srcPos = FindEditPositionFrom(endPosition + 1, true);
            var shiftStart = srcPos;
            startPosition = dstPos;
            while (true)
            {
                var srcCh = _text[srcPos];
                if ((srcCh != PromptChar || _descriptors[srcPos].IsAssigned) && !TestChar(srcCh, dstPos, out var testHint))
                {
                    resultHint = testHint;
                    testPosition = dstPos;
                    return false;
                }
                if (srcPos == lastAssignedPos) break;
                srcPos = FindEditPositionFrom(srcPos + 1, true);
                dstPos = FindEditPositionFrom(dstPos + 1, true);
            }
            if (MaskResultHint.SideEffect > resultHint) resultHint = MaskResultHint.SideEffect;

            srcPos = shiftStart;
            dstPos = startPosition;
            while (true)
            {
                var srcCh = _text[srcPos];
                if (srcCh == PromptChar && !_descriptors[srcPos].IsAssigned)
                {
                    ResetChar(dstPos);
                }
                else
                {
                    SetChar(srcCh, dstPos);
                    ResetChar(srcPos);
                }
                if (srcPos == lastAssignedPos) break;
                srcPos = FindEditPositionFrom(srcPos + 1, true);
                dstPos = FindEditPositionFrom(dstPos + 1, true);
            }
            startPosition = dstPos + 1;
        }
        if (startPosition <= endPosition) ResetString(startPosition, endPosition);
        return true;
    }

    public bool Set(string input, out int testPosition, out MaskResultHint resultHint)
    {
        ArgumentNullException.ThrowIfNull(input);
        testPosition = 0;
        if (input.Length == 0)
        {
            Clear(out resultHint);
            return true;
        }
        if (!TestSetString(input, testPosition, out testPosition, out resultHint)) return false;
        var resetPos = FindAssignedEditPositionFrom(testPosition + 1, true);
        if (resetPos != InvalidIndex) ResetString(resetPos, _text.Length - 1);
        return true;
    }

    public void Clear(out MaskResultHint resultHint)
    {
        if (AssignedEditPositionCount == 0)
        {
            resultHint = MaskResultHint.NoEffect;
            return;
        }
        resultHint = MaskResultHint.Success;
        for (var position = 0; position < _text.Length; position++) ResetChar(position);
    }

    // ---- finding ----------------------------------------------------------------------------------------------

    public bool IsEditPosition(int position) =>
        position >= 0 && position < _text.Length && _descriptors[position].IsEditPosition;

    public bool IsAvailablePosition(int position) =>
        position >= 0 && position < _text.Length && _descriptors[position].IsEditPosition && !_descriptors[position].IsAssigned;

    /// <summary>Whether the character at <paramref name="position"/> is the mask's own: a literal or a separator.</summary>
    public bool IsLiteralPosition(int position) =>
        position >= 0 && position < _text.Length && _descriptors[position].IsLiteralPosition;

    public int FindEditPositionFrom(int position, bool direction) =>
        direction ? FindEditPositionInRange(position, _text.Length - 1, true) : FindEditPositionInRange(0, position, false);

    public int FindEditPositionInRange(int startPosition, int endPosition, bool direction) =>
        FindPositionInRange(startPosition, endPosition, direction, MaskCharType.EditOptional | MaskCharType.EditRequired);

    public int FindNonEditPositionInRange(int startPosition, int endPosition, bool direction) =>
        FindPositionInRange(startPosition, endPosition, direction, MaskCharType.Literal | MaskCharType.Separator);

    public int FindAssignedEditPositionFrom(int position, bool direction)
    {
        if (AssignedEditPositionCount == 0) return InvalidIndex;
        return direction
            ? FindAssignedEditPositionInRange(position, _text.Length - 1, true)
            : FindAssignedEditPositionInRange(0, position, false);
    }

    public int FindAssignedEditPositionInRange(int startPosition, int endPosition, bool direction) =>
        AssignedEditPositionCount == 0 ? InvalidIndex : FindEditPositionAssignedOrNot(startPosition, endPosition, direction, true);

    public int FindUnassignedEditPositionFrom(int position, bool direction) =>
        direction
            ? FindEditPositionAssignedOrNot(position, _text.Length - 1, true, false)
            : FindEditPositionAssignedOrNot(0, position, false, false);

    /// <summary>The first edit position of the range in <paramref name="direction"/> that is assigned or not, as
    /// <paramref name="assigned"/> asks.</summary>
    private int FindEditPositionAssignedOrNot(int startPosition, int endPosition, bool direction, bool assigned)
    {
        do
        {
            var testPosition = FindEditPositionInRange(startPosition, endPosition, direction);
            if (testPosition == InvalidIndex) break;
            if (_descriptors[testPosition].IsAssigned == assigned) return testPosition;
            if (direction) startPosition++;
            else endPosition--;
        }
        while (startPosition <= endPosition);
        return InvalidIndex;
    }

    private int FindPositionInRange(int startPosition, int endPosition, bool direction, MaskCharType charTypeFlags)
    {
        if (startPosition < 0) startPosition = 0;
        if (endPosition >= _text.Length) endPosition = _text.Length - 1;
        if (startPosition > endPosition) return InvalidIndex;
        while (startPosition <= endPosition)
        {
            var testPosition = direction ? startPosition++ : endPosition--;
            var charType = _descriptors[testPosition].CharType;
            if ((charType & charTypeFlags) == charType) return testPosition;
        }
        return InvalidIndex;
    }

    // ---- testing and setting ----------------------------------------------------------------------------------

    /// <summary>Whether <paramref name="input"/> set at <paramref name="position"/> is stepped over rather than placed:
    /// the literal that stands there, or a prompt or a space that empties the position.</summary>
    public bool VerifyEscapeChar(char input, int position) =>
        position >= 0 && position < _text.Length && TestEscapeChar(input, position);

    private bool TestEscapeChar(char input, int position)
    {
        var descriptor = _descriptors[position];
        if (descriptor.IsLiteralPosition) return SkipLiterals && input == _text[position];
        return (ResetOnPrompt && input == PromptChar) || (ResetOnSpace && input == Space);
    }

    private bool TestChar(char input, int position, out MaskResultHint resultHint)
    {
        if (!IsPrintableChar(input))
        {
            resultHint = MaskResultHint.InvalidInput;
            return false;
        }

        var descriptor = _descriptors[position];
        if (descriptor.IsLiteralPosition)
        {
            if (SkipLiterals && input == _text[position])
            {
                resultHint = MaskResultHint.CharacterEscaped;
                return true;
            }
            resultHint = MaskResultHint.NonEditPosition;
            return false;
        }

        if (input == PromptChar)
        {
            if (ResetOnPrompt)
            {
                resultHint = descriptor.IsAssigned ? MaskResultHint.SideEffect : MaskResultHint.CharacterEscaped;
                return true;
            }
            if (!AllowPromptAsInput)
            {
                resultHint = MaskResultHint.PromptCharNotAllowed;
                return false;
            }
        }

        if (input == Space && ResetOnSpace)
        {
            resultHint = descriptor.IsAssigned ? MaskResultHint.SideEffect : MaskResultHint.CharacterEscaped;
            return true;
        }

        switch (Mask[descriptor.MaskPosition])
        {
            case '#':
                if (!char.IsDigit(input) && input != '-' && input != '+' && input != Space)
                {
                    resultHint = MaskResultHint.DigitExpected;
                    return false;
                }
                break;
            case '0':
                if (!char.IsDigit(input))
                {
                    resultHint = MaskResultHint.DigitExpected;
                    return false;
                }
                break;
            case '9':
                if (!char.IsDigit(input) && input != Space)
                {
                    resultHint = MaskResultHint.DigitExpected;
                    return false;
                }
                break;
            case 'L':
                if (!char.IsLetter(input))
                {
                    resultHint = MaskResultHint.LetterExpected;
                    return false;
                }
                if (!char.IsAsciiLetter(input) && AsciiOnly)
                {
                    resultHint = MaskResultHint.AsciiCharacterExpected;
                    return false;
                }
                break;
            case '?':
                if (!char.IsLetter(input) && input != Space)
                {
                    resultHint = MaskResultHint.LetterExpected;
                    return false;
                }
                if (!char.IsAsciiLetter(input) && AsciiOnly)
                {
                    resultHint = MaskResultHint.AsciiCharacterExpected;
                    return false;
                }
                break;
            case '&':
                if (!IsAscii(input) && AsciiOnly)
                {
                    resultHint = MaskResultHint.AsciiCharacterExpected;
                    return false;
                }
                break;
            case 'C':
                if (!IsAscii(input) && AsciiOnly && input != Space)
                {
                    resultHint = MaskResultHint.AsciiCharacterExpected;
                    return false;
                }
                break;
            case 'A':
                if (!char.IsLetterOrDigit(input))
                {
                    resultHint = MaskResultHint.AlphanumericCharacterExpected;
                    return false;
                }
                if (!char.IsAsciiLetterOrDigit(input) && AsciiOnly)
                {
                    resultHint = MaskResultHint.AsciiCharacterExpected;
                    return false;
                }
                break;
            case 'a':
                if (!char.IsLetterOrDigit(input) && input != Space)
                {
                    resultHint = MaskResultHint.AlphanumericCharacterExpected;
                    return false;
                }
                if (!char.IsAsciiLetterOrDigit(input) && AsciiOnly)
                {
                    resultHint = MaskResultHint.AsciiCharacterExpected;
                    return false;
                }
                break;
        }

        resultHint = input == _text[position] && descriptor.IsAssigned ? MaskResultHint.NoEffect : MaskResultHint.Success;
        return true;
    }

    private bool TestSetChar(char input, int position, out MaskResultHint resultHint)
    {
        if (!TestChar(input, position, out resultHint)) return false;
        // A character that is not stepped over is placed.
        if (resultHint == MaskResultHint.Success || resultHint == MaskResultHint.SideEffect) SetChar(input, position);
        return true;
    }

    private bool TestSetString(string input, int position, out int testPosition, out MaskResultHint resultHint)
    {
        if (!TestString(input, position, out testPosition, out resultHint)) return false;
        SetString(input, position);
        return true;
    }

    private bool TestString(string input, int position, out int testPosition, out MaskResultHint resultHint)
    {
        resultHint = MaskResultHint.Unknown;
        testPosition = position;
        if (input.Length == 0) return true;

        foreach (var ch in input)
        {
            if (testPosition >= _text.Length)
            {
                resultHint = MaskResultHint.UnavailableEditPosition;
                return false;
            }
            if (!TestEscapeChar(ch, testPosition))
            {
                testPosition = FindEditPositionFrom(testPosition, true);
                if (testPosition == InvalidIndex)
                {
                    testPosition = _text.Length;
                    resultHint = MaskResultHint.UnavailableEditPosition;
                    return false;
                }
            }
            if (!TestChar(ch, testPosition, out var tempHint))
            {
                resultHint = tempHint;
                return false;
            }
            if (tempHint > resultHint) resultHint = tempHint;
            testPosition++;
        }
        testPosition--;
        return true;
    }

    private void SetString(string input, int testPosition)
    {
        foreach (var ch in input)
        {
            if (!TestEscapeChar(ch, testPosition)) testPosition = FindEditPositionFrom(testPosition, true);
            SetChar(ch, testPosition);
            testPosition++;
        }
    }

    private void SetChar(char input, int position)
    {
        var descriptor = _descriptors[position];
        if (TestEscapeChar(input, position))
        {
            ResetChar(position);
            return;
        }

        if (char.IsLetter(input))
        {
            if (char.IsUpper(input))
            {
                if (descriptor.CaseConversion == MaskCaseConversion.ToLower) input = char.ToLower(input);
            }
            else if (descriptor.CaseConversion == MaskCaseConversion.ToUpper)
            {
                input = char.ToUpper(input);
            }
        }

        _text[position] = input;
        if (!descriptor.IsAssigned)
        {
            descriptor.IsAssigned = true;
            AssignedEditPositionCount++;
            if (descriptor.CharType == MaskCharType.EditRequired) _requiredCharCount++;
        }
    }

    private void ResetChar(int position)
    {
        var descriptor = _descriptors[position];
        if (!descriptor.IsEditPosition || !descriptor.IsAssigned) return;
        descriptor.IsAssigned = false;
        _text[position] = PromptChar;
        AssignedEditPositionCount--;
        if (descriptor.CharType == MaskCharType.EditRequired) _requiredCharCount--;
    }

    private void ResetString(int startPosition, int endPosition)
    {
        startPosition = FindAssignedEditPositionFrom(startPosition, true);
        if (startPosition == InvalidIndex) return;
        endPosition = FindAssignedEditPositionFrom(endPosition, false);
        while (startPosition <= endPosition)
        {
            startPosition = FindAssignedEditPositionFrom(startPosition, true);
            ResetChar(startPosition);
            startPosition++;
        }
    }

    // ---- writing ----------------------------------------------------------------------------------------------

    /// <summary>The text as the mask shows it: every literal and the prompt where a position is empty, and where it is
    /// obscured, the password character for every assigned position.</summary>
    public string ToDisplayString()
    {
        if (!IsPassword || AssignedEditPositionCount == 0) return new string(_text);
        var text = new StringBuilder(_text.Length);
        for (var position = 0; position < _text.Length; position++)
        {
            var descriptor = _descriptors[position];
            text.Append(descriptor.IsEditPosition && descriptor.IsAssigned ? PasswordChar : _text[position]);
        }
        return text.ToString();
    }

    /// <summary>The text by <see cref="IncludePrompt"/> and <see cref="IncludeLiterals"/>, the password character
    /// ignored.</summary>
    public override string ToString() => ToStringRange(true, IncludePrompt, IncludeLiterals, 0, _text.Length);

    /// <summary><c>ToString(bool includePrompt, bool includeLiterals)</c>, the password character ignored.</summary>
    public string ToStringWith(bool includePrompt, bool includeLiterals) => ToStringRange(true, includePrompt, includeLiterals, 0, _text.Length);

    /// <summary><c>ToString(bool ignorePasswordChar, bool includePrompt, bool includeLiterals, int startPosition, int length)</c>.</summary>
    public string ToStringRange(bool ignorePasswordChar, bool includePrompt, bool includeLiterals, int startPosition, int length)
    {
        if (length <= 0) return string.Empty;
        if (startPosition < 0) startPosition = 0;
        if (startPosition >= _text.Length) return string.Empty;
        var maxLength = _text.Length - startPosition;
        if (length > maxLength) length = maxLength;

        if ((!IsPassword || ignorePasswordChar) && includePrompt && includeLiterals)
            return new string(_text, startPosition, length);

        var text = new StringBuilder();
        var lastPosition = startPosition + length - 1;
        if (!includePrompt)
        {
            var lastLiteralPos = includeLiterals ? FindNonEditPositionInRange(startPosition, lastPosition, false) : InvalidIndex;
            var lastAssignedPos = FindAssignedEditPositionInRange(
                lastLiteralPos == InvalidIndex ? startPosition : lastLiteralPos, lastPosition, false);
            lastPosition = lastAssignedPos != InvalidIndex ? lastAssignedPos : lastLiteralPos;
            if (lastPosition == InvalidIndex) return string.Empty;
        }

        for (var index = startPosition; index <= lastPosition; index++)
        {
            var descriptor = _descriptors[index];
            if (descriptor.IsEditPosition)
            {
                if (descriptor.IsAssigned && IsPassword && !ignorePasswordChar) text.Append(PasswordChar);
                else if (!descriptor.IsAssigned && !includePrompt) text.Append(Space);
                else text.Append(_text[index]);
            }
            else if (includeLiterals)
            {
                text.Append(_text[index]);
            }
        }
        return text.ToString();
    }

    private static bool IsAscii(char c) => c >= '!' && c <= '~';

    private static bool IsPrintableChar(char c) =>
        char.IsLetterOrDigit(c) || char.IsPunctuation(c) || char.IsSymbol(c) || c == Space;
}
