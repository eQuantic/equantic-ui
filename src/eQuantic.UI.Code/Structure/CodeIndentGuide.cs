namespace eQuantic.UI.Code;

/// <summary>
/// One indentation guide (#1125): the line drawn down the left of a block, at <paramref name="Level"/>, 1 for the
/// outermost, from <paramref name="FirstLine"/> to <paramref name="LastLine"/>.
/// </summary>
public readonly record struct CodeIndentGuide(int Level, int FirstLine, int LastLine);
