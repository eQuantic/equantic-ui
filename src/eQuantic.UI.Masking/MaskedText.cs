namespace eQuantic.UI.Masking;

/// <summary>
/// The values a masked field's text holds (#1972), by .NET's names: <see cref="Value"/> with no literals and no prompts
/// (<c>MaskedTextProvider.ToString(false, false)</c>), <see cref="Text"/> with the literals, what the person reads, and
/// whether the mask is completed and full.
/// </summary>
/// <param name="Value">What was entered, without the mask's literals; an empty position before the last one entered is
/// a space, so an optional gap survives being fitted again.</param>
/// <param name="Text">What the field shows: the literals, and no prompts, cut after the last position entered.</param>
/// <param name="MaskCompleted">Whether every required position holds a character.</param>
/// <param name="MaskFull">Whether every position, required and optional, holds one.</param>
public readonly record struct MaskedText(string Value, string Text, bool MaskCompleted, bool MaskFull);
