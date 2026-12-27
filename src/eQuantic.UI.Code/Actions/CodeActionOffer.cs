namespace eQuantic.UI.Code;

/// <summary>An action offered, with who offered it: the provider that is asked to complete it (#1122).</summary>
internal sealed record CodeActionOffer(CodeAction Action, ICodeActionProvider Provider);
