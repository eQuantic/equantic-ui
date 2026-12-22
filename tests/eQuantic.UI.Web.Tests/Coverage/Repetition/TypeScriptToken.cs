namespace eQuantic.UI.Web.Tests.Coverage.Repetition;

/// <summary>A token of a TypeScript file, with the line it starts on.</summary>
public readonly record struct TypeScriptToken(string Text, int Line, TypeScriptTokenKind Kind);
