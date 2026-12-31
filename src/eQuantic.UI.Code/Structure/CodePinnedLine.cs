namespace eQuantic.UI.Code;

/// <summary>
/// One line pinned over the top of an editor's view (#1126): the line of the document it shows, and where its top stands,
/// down from the view's own. The innermost one goes up past the ones over it as the end of its scope comes, so it is drawn
/// under them.
/// </summary>
public readonly record struct CodePinnedLine(int Line, float Top);
