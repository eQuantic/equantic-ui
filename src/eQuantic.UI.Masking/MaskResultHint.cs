namespace eQuantic.UI.Masking;

/// <summary>
/// What an operation of <see cref="MaskEngine"/> met, by the names and values of .NET's
/// <c>System.ComponentModel.MaskedTextResultHint</c>: positive is a success, negative a refusal, and a larger success
/// outranks a smaller one when an operation folds several.
/// </summary>
internal enum MaskResultHint
{
    Unknown = 0,
    CharacterEscaped = 1,
    NoEffect = 2,
    SideEffect = 3,
    Success = 4,
    AsciiCharacterExpected = -1,
    AlphanumericCharacterExpected = -2,
    DigitExpected = -3,
    LetterExpected = -4,
    SignedDigitExpected = -5,
    InvalidInput = -51,
    PromptCharNotAllowed = -52,
    UnavailableEditPosition = -53,
    NonEditPosition = -54,
    PositionOutOfRange = -55,
}
