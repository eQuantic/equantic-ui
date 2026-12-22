namespace eQuantic.UI.Web.Tests.Coverage.Repetition;

/// <summary>
/// One token of a code line, as the repetition measure compares it. <see cref="IsLocal"/> marks an
/// identifier the file itself declares as a local, a parameter or a catch binding: two windows that
/// differ only in what such a name is called are the same code, and the window's key names it by
/// where it first appears, never by its spelling.
/// </summary>
public readonly record struct CodeToken(string Text, bool IsLocal);
