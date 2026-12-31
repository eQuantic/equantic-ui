namespace eQuantic.UI.Code;

/// <summary>Where the text of a string stops on a line, as a <see cref="CurlyBraceLanguage"/> found it: the mark that starts at
/// <paramref name="At"/> and ends at <paramref name="Past"/> does what <paramref name="Kind"/> says.</summary>
public readonly record struct CodeStringStop(int At, int Past, CodeStringStopKind Kind);
