using System;
using System.Globalization;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Components;

/// <summary>
/// A whole number, typed, with its unit beside it: a lead time in days, a duration in minutes, a weight in
/// grams. The unit is its suffix, part of the field's accessible name. The keyboard follows what the field
/// takes: a field whose <see cref="Min"/> is zero or more is a <see cref="TextInput"/> of kind
/// <see cref="TextEntryKind.Number"/>, so a phone opens the digits, and any other, a temperature or an offset,
/// takes a negative number and is of kind <see cref="TextEntryKind.SignedNumber"/>, so a phone opens a keyboard
/// that has the minus.
/// <para>
/// Where <see cref="Stepper"/> steps a small count with two buttons, this takes a number typed whole: 250 g
/// is one word here and fifty presses there. The number is written as the culture writes it, read in the
/// culture with no group separator, and handed on as soon as it is one
/// inside <see cref="Min"/> and <see cref="Max"/>; null when the field is emptied, and nothing when what is
/// typed is no whole number or is out of range, which the field says.
/// </para>
/// </summary>
public sealed class NumberInput : StatefulComponent
{
    /// <summary>What the reader has typed and the rules that judge it, shared with <see cref="MoneyInput"/>.</summary>
    private readonly NumberEntry _entry;

    public NumberInput(int? value, Action<int?>? onChanged, VisualNode? title, string unit = "",
        int? min = null, int? max = null, string? placeholder = null, VisualNode? helper = null,
        VisualNode? error = null, SizeVariant? size = null, InputTheme? style = null,
        string? semanticLabel = null, bool disabled = false, FocusNode? focusNode = null, bool autofocus = false)
    {
        Value = value;
        OnChanged = onChanged;
        Title = title;
        SemanticLabel = semanticLabel;
        Disabled = disabled;
        Unit = unit;
        Min = min;
        Max = max;
        Placeholder = placeholder;
        Helper = helper;
        Error = error;
        Size = TextInput.FieldSize(size);
        Style = style;
        _entry = new NumberEntry(Read, Write, Expected, WithUnit, focusNode, autofocus);
    }

    public int? Value { get; private set; }

    /// <summary>The number the reader typed, or null when they emptied the field.</summary>
    public Action<int?>? OnChanged { get; private set; }

    /// <summary>What is drawn above the field, naming it through its part: <see cref="TextInput.Title"/>.</summary>
    public VisualNode? Title { get; private set; }

    /// <summary>The field's name when it is not the title's words, never drawn: <see cref="TextInput.SemanticLabel"/>.</summary>
    public string? SemanticLabel { get; private set; }

    /// <summary>What the number counts, written after it and read beside it, or after the name the field's
    /// <see cref="SemanticLabel"/> gives it: <c>days</c>,
    /// <c>min</c>, <c>g</c>. The app's own word, in its own language.</summary>
    public string Unit { get; private set; }

    /// <summary>The node that holds the field's focus, or null for one kept at the field's place:
    /// <see cref="TextInput.FocusNode"/>.</summary>
    public FocusNode? FocusNode => _entry.FocusNode;

    /// <summary>Whether the field takes the keyboard when it first appears: <see cref="TextInput.Autofocus"/>.</summary>
    public bool Autofocus => _entry.Autofocus;

    /// <summary>The least number the field hands on. Zero or more, the field takes no sign and a phone opens the
    /// digits; below zero or none, the field takes a negative number (<see cref="TextEntryKind.SignedNumber"/>),
    /// and a phone opens a keyboard that has the minus.</summary>
    public int? Min { get; private set; }

    /// <summary>The greatest number the field hands on.</summary>
    public int? Max { get; private set; }
    public string? Placeholder { get; private set; }
    public VisualNode? Helper { get; private set; }

    /// <summary>The app's own error, shown instead of the field's.</summary>
    public VisualNode? Error { get; private set; }

    /// <summary>The field's size, or null for the theme's (<see cref="ControlsTheme.DefaultSize"/>), and
    /// <see cref="SizeVariant.Large"/> where no theme states one. A field has no rung under the medium (spec B9).</summary>
    public SizeVariant? Size { get; private set; }

    /// <summary>The field's own look, handed to the <see cref="TextInput"/> it draws, which lays it over the
    /// theme's <see cref="IAppTheme.Input"/> slot.</summary>
    public InputTheme? Style { get; private set; }

    /// <summary>A constructor argument (#2142): this instance is kept across the parent's rebuilds, and
    /// <see cref="AdoptConfig"/> carries it from the fresh one.</summary>
    public bool Disabled { get; private set; }

    public override void AdoptConfig(UiComponent next)
    {
        if (next is not NumberInput fresh) return;

        _entry.Adopt(Value, fresh.Value, fresh._entry);

        Value = fresh.Value;
        OnChanged = fresh.OnChanged;
        Title = fresh.Title;
        SemanticLabel = fresh.SemanticLabel;
        Unit = fresh.Unit;
        Min = fresh.Min;
        Max = fresh.Max;
        Placeholder = fresh.Placeholder;
        Helper = fresh.Helper;
        Error = fresh.Error;
        Size = fresh.Size;
        Style = fresh.Style;
        Disabled = fresh.Disabled;
    }

    public override VisualNode Build(ComponentContext context)
    {
        var shown = _entry.Shown(Value);
        // The app's error first: it knows what the field is for.
        var error = Error ?? (VisualNode?)_entry.Complaint(Min, Max);
        var input = new TextInput(shown, OnChanged is null ? null : Type, Title, Placeholder, Helper, error,
            size: Size, kind: Min is >= 0 ? TextEntryKind.Number : TextEntryKind.SignedNumber, suffix: Unit.Length > 0 ? Unit : null, style: Style, semanticLabel: SemanticLabel,
            disabled: Disabled, autofocus: _entry.Autofocus, focusNode: _entry.FocusNode);
        return _entry.Settling(input, Min, Max, () => SetState(() => _entry.Typing = null));
    }

    private void Type(string text)
    {
        if (text.Trim().Length == 0) OnChanged?.Invoke(null);
        else if (_entry.Takes(text, Min, Max) is { } number) OnChanged?.Invoke((int)number);
        SetState(() => _entry.Typing = text);
    }

    /// <summary>The number as the field writes it: the culture's, grouped.</summary>
    private static string Write(long number) => number.ToString("N0");

    /// <summary>What the field asks for when what was typed is no number: an example of one.</summary>
    private static string Expected() => SdkStrings.WholeNumberExpected(Write(12));

    /// <summary>A bound as a message names it: the number with its unit, in the language's order.</summary>
    private string WithUnit(long number) => Unit.Length > 0 ? SdkStrings.ValueWithUnit(Write(number), Unit) : Write(number);

    /// <summary>
    /// What was typed as a whole number in the culture, or null. No group separators: .NET reads them wherever
    /// they stand, which made English's <c>2,5</c> twenty-five, and a count is typed without them.
    /// </summary>
    private static long? Read(string typed) =>
        int.TryParse(typed.Trim(), NumberStyles.Integer, CultureInfo.CurrentCulture, out var number) ? number : null;
}
