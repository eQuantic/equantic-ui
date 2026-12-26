namespace eQuantic.UI.Code;

/// <summary>One match and what replaces it, in the coordinates of the document it was found in.</summary>
internal readonly record struct CodeRewrite(CodeRange Range, string Text);
