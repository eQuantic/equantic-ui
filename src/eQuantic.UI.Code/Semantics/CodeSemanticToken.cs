using eQuantic.UI.Primitives;

namespace eQuantic.UI.Code;

/// <summary>
/// A stretch of a document and what a language service says it is (#1123), LSP's semantic token: a parameter, where the
/// grammar sees a name like any other. <see cref="CodeTokenKind.Plain"/> says that it is nothing the theme has a colour
/// for, over whatever the grammar took it for.
/// </summary>
public sealed record CodeSemanticToken(CodeRange Range, CodeTokenKind Kind);
