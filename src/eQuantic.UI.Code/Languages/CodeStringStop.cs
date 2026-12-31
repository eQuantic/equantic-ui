namespace eQuantic.UI.Code;

/// <summary>Where the text of a string stops on a line, as a <see cref="CurlyBraceLanguage"/> found it: the mark that starts at
/// <paramref name="At"/> and ends at <paramref name="Past"/> closes the string, or opens an expression in it when
/// <paramref name="Opens"/> says so.</summary>
public readonly record struct CodeStringStop(int At, int Past, bool Opens);
