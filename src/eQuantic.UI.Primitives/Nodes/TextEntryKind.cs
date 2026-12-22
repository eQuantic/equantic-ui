namespace eQuantic.UI.Primitives;

/// <summary>
/// What a <see cref="TextEntry"/> takes. The field says what it holds, and each target derives the
/// rest from it: the keyboard a phone opens, the autofill a browser or a platform offers, and whether
/// the text is prose to spell-check and autocorrect. Flutter's <c>TextInputType</c>, named for what
/// the field takes rather than for a keyboard a desktop does not have.
/// </summary>
public enum TextEntryKind : byte
{
    /// <summary>Prose: the text keyboard, with spelling and autocorrection.</summary>
    Text = 0,

    /// <summary>An e-mail address: the keyboard with <c>@</c>, and the e-mail autofill.</summary>
    Email = 1,

    /// <summary>A telephone number: the telephone keypad, and the telephone autofill.</summary>
    Phone = 2,

    /// <summary>A web address: the keyboard with <c>/</c> and <c>.</c>, and the URL autofill.</summary>
    Url = 3,

    /// <summary>A whole number with no sign: the digits. A phone's digits pad has no minus; a field whose
    /// number may be below zero is a <see cref="SignedNumber"/>.</summary>
    Number = 4,

    /// <summary>A number with a fraction and no sign: the digits and the decimal separator. A phone's decimal
    /// pad has no minus; a field whose number may be below zero is a <see cref="SignedDecimal"/>.</summary>
    Decimal = 5,

    /// <summary>
    /// A whole number that may be below zero: a keyboard that has the minus. A phone's digits pad has
    /// none, so iOS opens its numbers and punctuation, Android adds the sign to its digits, and the web
    /// opens the text keyboard, whose numbers page has it. Flutter's
    /// <c>TextInputType.numberWithOptions(signed: true)</c>.
    /// </summary>
    SignedNumber = 6,

    /// <summary>
    /// A number with a fraction that may be below zero: a keyboard that has the minus and the decimal
    /// separator. A phone's decimal pad has no minus, so iOS opens its numbers and punctuation, Android adds
    /// the sign to its decimal digits, and the web opens the text keyboard, whose numbers page has both.
    /// Flutter's <c>TextInputType.numberWithOptions(signed: true, decimal: true)</c>.
    /// </summary>
    SignedDecimal = 7,
}
