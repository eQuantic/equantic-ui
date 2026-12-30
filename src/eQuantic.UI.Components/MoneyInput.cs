using System;
using System.Globalization;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Components;

/// <summary>
/// An amount of money, typed, holding an amount in the currency's minor units (cents for the euro). The keyboard
/// follows what the field takes: a field whose <see cref="Min"/> is zero or more, a price, is a
/// <see cref="TextInput"/> of kind <see cref="TextEntryKind.Decimal"/>, so a phone opens the decimal keypad, and
/// any other, an adjustment or a balance, takes a negative amount and is of kind
/// <see cref="TextEntryKind.SignedDecimal"/>, so a phone opens a keyboard that has the minus.
/// <para>
/// The field writes the amount as the culture writes a number with the currency's digits (<c>1 234,50</c>),
/// and what is typed stays as it was typed until the field is left: taking the focus rewrites nothing, since a
/// value written under a pointer's press moves the caret to the end. The currency's symbol is not part of the text, which the reader would have to type around:
/// it is the field's prefix or suffix, on the side the culture writes its own (<c>12,50 €</c> in pt-PT,
/// <c>€ 12.50</c> in English), and part of the field's accessible name.
/// </para>
/// <para>
/// What is typed is read in the culture with a decimal point and no group separator; then with the other of
/// <c>.</c> and <c>,</c> as the point, because a phone's decimal keypad shows the DEVICE's separator, which
/// need not be the page's; then with the culture's group separators, for a pasted <c>1 234,50</c>. A reading
/// with more fraction digits than the currency has is not one, so English reads <c>12,50</c> as twelve and a
/// half and <c>1,234</c> as a thousand and more. The amount is handed on as soon as what is typed is one
/// inside <see cref="Min"/> and <see cref="Max"/>, as <see cref="DatePicker"/> hands on a date, and null when
/// the field is emptied; anything else is not handed on, and the field says what it wants.
/// </para>
/// </summary>
public sealed class MoneyInput : StatefulComponent
{
    /// <summary>What the reader has TYPED and the rules that judge it, shared with <see cref="NumberInput"/>:
    /// a half-typed amount is not an amount, and reformatting under the caret is the thing every money field
    /// gets wrong.</summary>
    private readonly NumberEntry _entry;

    public MoneyInput(long? amount, Action<long?>? onChanged, VisualNode? title, Currency currency,
        long? min = null, long? max = null, string? placeholder = null, VisualNode? helper = null,
        VisualNode? error = null, SizeVariant? size = null, InputTheme? style = null,
        string? semanticLabel = null, bool disabled = false, FocusNode? focusNode = null, bool autofocus = false)
    {
        Amount = amount;
        OnChanged = onChanged;
        Title = title;
        SemanticLabel = semanticLabel;
        Disabled = disabled;
        Currency = currency;
        Min = min;
        Max = max;
        Placeholder = placeholder;
        Helper = helper;
        Error = error;
        Size = TextInput.FieldSize(size);
        Style = style;
        _entry = new NumberEntry(Read, Write, Expected, Name, focusNode, autofocus);
    }

    /// <summary>The amount in the currency's minor units, or null for none.</summary>
    public long? Amount { get; private set; }

    /// <summary>The amount the reader typed, in minor units, or null when they emptied the field.</summary>
    public Action<long?>? OnChanged { get; private set; }

    /// <summary>What is drawn above the field, naming it through its part: <see cref="TextInput.Title"/>.</summary>
    public VisualNode? Title { get; private set; }

    /// <summary>The field's name when it is not the title's words, never drawn: <see cref="TextInput.SemanticLabel"/>.</summary>
    public string? SemanticLabel { get; private set; }
    public Currency Currency { get; private set; }

    /// <summary>The node that holds the field's focus, or null for one kept at the field's place:
    /// <see cref="TextInput.FocusNode"/>.</summary>
    public FocusNode? FocusNode => _entry.FocusNode;

    /// <summary>Whether the field takes the keyboard when it first appears: <see cref="TextInput.Autofocus"/>.</summary>
    public bool Autofocus => _entry.Autofocus;

    /// <summary>The least amount the field hands on, in minor units. Zero or more, the field takes no sign and a
    /// phone opens the decimal keypad; below zero or none, the field takes a negative amount
    /// (<see cref="TextEntryKind.SignedDecimal"/>), and a phone opens a keyboard that has the minus.</summary>
    public long? Min { get; private set; }

    /// <summary>The greatest amount the field hands on, in minor units.</summary>
    public long? Max { get; private set; }

    public string? Placeholder { get; private set; }
    public VisualNode? Helper { get; private set; }

    /// <summary>The app's own error (a required amount left empty), shown instead of the field's.</summary>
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
        if (next is not MoneyInput fresh) return;

        // The currency first: what is typed is read in the one the app hands.
        Currency = fresh.Currency;
        _entry.Adopt(Amount, fresh.Amount, fresh._entry);

        Amount = fresh.Amount;
        OnChanged = fresh.OnChanged;
        Title = fresh.Title;
        SemanticLabel = fresh.SemanticLabel;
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
        var shown = _entry.Shown(Amount);
        // The symbol goes where the culture writes its own: before the amount for $n and $ n, after it for
        // n$ and n $.
        var leads = NumberFormatInfo.CurrentInfo.CurrencyPositivePattern is 0 or 2;
        // The app's error first: it knows what the field is for.
        var error = Error ?? (VisualNode?)_entry.Complaint(Min, Max);
        var input = new TextInput(shown, OnChanged is null ? null : Type, Title, Placeholder, Helper, error,
            size: Size, kind: Min is >= 0 ? TextEntryKind.Decimal : TextEntryKind.SignedDecimal,
            prefix: leads ? Currency.Symbol : null, suffix: leads ? null : Currency.Symbol, style: Style, semanticLabel: SemanticLabel,
            disabled: Disabled, autofocus: _entry.Autofocus, focusNode: _entry.FocusNode);
        return _entry.Settling(input, Min, Max, () => SetState(() => _entry.Typing = null));
    }

    /// <summary>A keystroke: the amount is handed on the moment what is typed is one the field takes.</summary>
    private void Type(string text)
    {
        if (text.Trim().Length == 0) OnChanged?.Invoke(null);
        else if (_entry.Takes(text, Min, Max) is { } amount) OnChanged?.Invoke(amount);
        SetState(() => _entry.Typing = text);
    }

    /// <summary>The amount as the field writes it: the culture's number, grouped, with the currency's digits.</summary>
    private string Write(long amount) => Currency.ToMajor(amount).ToString("N" + Currency.MinorDigits);

    /// <summary>What the field asks for when what was typed is no amount: an example of one.</summary>
    private string Expected() => SdkStrings.AmountExpected(Write(1250));

    /// <summary>A bound as a message names it: the amount in the currency's own digits and symbol.</summary>
    private string Name(long amount) => Currency.Format(amount);

    /// <summary>
    /// What was typed, in minor units, or null when it is no amount of the currency: read in the culture
    /// with a decimal point, then with the other of <c>.</c> and <c>,</c> as that point, then with the
    /// culture's group separators, the first reading with no more fraction digits than the currency has.
    /// </summary>
    private long? Read(string typed)
    {
        var text = typed.Trim();
        const NumberStyles Plain = NumberStyles.AllowLeadingWhite | NumberStyles.AllowTrailingWhite
            | NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint;
        if (decimal.TryParse(text, Plain, CultureInfo.CurrentCulture, out var value) && Currency.ToMinor(value) is { } read)
            return read;

        var point = NumberFormatInfo.CurrentInfo.NumberDecimalSeparator;
        var other = point == "," ? "." : point == "." ? "," : null;
        if (other is not null && decimal.TryParse(text.Replace(other, point), Plain, CultureInfo.CurrentCulture, out var swapped)
            && Currency.ToMinor(swapped) is { } readSwapped)
            return readSwapped;

        return decimal.TryParse(text, NumberStyles.Number, CultureInfo.CurrentCulture, out var grouped)
            ? Currency.ToMinor(grouped)
            : null;
    }
}
