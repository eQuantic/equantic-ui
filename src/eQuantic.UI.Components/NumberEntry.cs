using System;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Components;

/// <summary>
/// A number being typed into a field of text: what the reader has typed and not settled yet, and what that
/// text is to the field around it. <see cref="MoneyInput"/> and <see cref="NumberInput"/> are both this, and
/// differ only in the number they take, so the rules live here once and each says what its number is: how a
/// text is read as one (<c>read</c>), how a number is written (<c>write</c>), what the field asks for when the
/// text is none (<c>expected</c>), and how a bound is named in a message (<c>name</c>).
/// <para>
/// A half-typed number is not a number, and rewriting the field under the caret is the thing every number
/// field gets wrong, so what is typed stays as it was typed (<see cref="Typing"/>) until the field is left on
/// a text it takes. The number is handed on the moment the text is one inside the bounds
/// (<see cref="Takes"/>), the text is judged against them when the field says what is wrong with it
/// (<see cref="Complaint"/>), and a parent that rebuilds on every keystroke keeps the text
/// unless the app moved the number somewhere the text does not say (<see cref="Adopt"/>).
/// </para>
/// </summary>
internal sealed class NumberEntry
{
    private readonly Func<string, long?> _read;
    private readonly Func<long, string> _write;
    private readonly Func<string> _expected;
    private readonly Func<long, string> _name;

    public NumberEntry(Func<string, long?> read, Func<long, string> write, Func<string> expected, Func<long, string> name,
        FocusNode? focusNode, bool autofocus)
    {
        _read = read;
        _write = write;
        _expected = expected;
        _name = name;
        FocusNode = focusNode;
        Autofocus = autofocus;
    }

    /// <summary>The node that holds the field's focus, or null for one kept at the field's place:
    /// <see cref="TextInput.FocusNode"/>.</summary>
    public FocusNode? FocusNode { get; private set; }

    /// <summary>Whether the field takes the keyboard when it first appears: <see cref="TextInput.Autofocus"/>.</summary>
    public bool Autofocus { get; private set; }

    /// <summary>What the reader has typed, while it has not been settled; null means the field shows the
    /// number instead.</summary>
    public string? Typing { get; set; }

    /// <summary>What the field shows: the text as it was typed, or the number as the field writes it.</summary>
    public string Shown(long? number) => Typing ?? (number is { } value ? _write(value) : "");

    /// <summary>The number the text is, when it is one the field takes: read, and inside the bounds. Null for a
    /// text that is none, or out of them, which is not handed on.</summary>
    public long? Takes(string text, long? min, long? max) =>
        _read(text) is { } number && InRange(number, min, max) ? number : null;

    public bool InRange(long number, long? min, long? max) =>
        (min is not { } least || number >= least) && (max is not { } most || number <= most);

    /// <summary>What the field says is wrong with what is typed, or null when nothing is typed or it is fine.</summary>
    public string? Complaint(long? min, long? max) => Typing is { } typed ? ComplaintAbout(typed, min, max) : null;

    /// <summary>What the field says is wrong with <paramref name="typed"/>, or null.</summary>
    private string? ComplaintAbout(string typed, long? min, long? max)
    {
        if (typed.Trim().Length == 0) return null;
        if (_read(typed) is not { } number) return _expected();
        if (InRange(number, min, max)) return null;
        if (min is { } least && max is { } most) return SdkStrings.ValueBetween(_name(least), _name(most));
        return min is { } floor ? SdkStrings.ValueAtLeast(_name(floor)) : SdkStrings.ValueAtMost(_name(max!.Value));
    }

    /// <summary>Whether leaving the field settles what is typed into the number's own text: it is a text the
    /// field takes, which a text it does not stays for the reader to correct.</summary>
    public bool Settles(long? min, long? max) => Typing is { } typed && ComplaintAbout(typed, min, max) is null;

    /// <summary>The field <paramref name="input"/> draws, which <paramref name="settle"/>s what was typed when the keyboard
    /// leaves it on a text it takes: the number's own text stands from then on.</summary>
    public Focus Settling(VisualNode input, long? min, long? max, Action settle) => new(input, onFocusChange: focused =>
    {
        if (!focused && Settles(min, max)) settle();
    });

    /// <summary>
    /// A parent drew the field again, handing <paramref name="incoming"/> where the field held
    /// <paramref name="current"/>. What the reader typed outlives that, or a parent that rebuilds on every
    /// keystroke would erase the number being written; it must not outlive the app moving the number
    /// elsewhere (a form reset). The test is whether the app MOVED it and the text does not say where it went:
    /// a number the field handed on comes straight back, and one that was never handed on (a half-typed or
    /// out-of-range text) leaves the number where it was. What holds the field's focus is the fresh field's,
    /// <paramref name="fresh"/>.
    /// </summary>
    public void Adopt(long? current, long? incoming, NumberEntry fresh)
    {
        FocusNode = fresh.FocusNode;
        Autofocus = fresh.Autofocus;
        if (Typing is { } buffer && incoming != current && !Says(buffer, incoming)) Typing = null;
    }

    /// <summary>Whether what was typed says <paramref name="number"/>: nothing for none, or that number. A
    /// text that is no number says nothing at all, not even none.</summary>
    private bool Says(string typed, long? number) =>
        typed.Trim().Length == 0 ? number is null : _read(typed) is { } read && read == number;
}
