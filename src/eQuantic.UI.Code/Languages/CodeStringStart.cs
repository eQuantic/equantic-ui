namespace eQuantic.UI.Code;

/// <summary>A string that opens on a line, as a <see cref="CurlyBraceLanguage"/> found it: the column its text starts at,
/// past the prefix and the quotes that open it, and the state of what is inside it, which says how it ends.</summary>
public readonly record struct CodeStringStart(int TextStart, int State);
