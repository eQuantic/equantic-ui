using eQuantic.UI.Primitives;

namespace eQuantic.UI.Code;

/// <summary>
/// What a page's editor asks its server with, opened by <see cref="ICodeServer.Open"/>. It is a provider like any other, handed to each
/// of the editor's parameters it can answer, and each question is answered by the object the app serves under that name.
/// <para>
/// Each question sends what changed in the text since the server last had it, and the next key ends the question before it on the
/// server too. What the object served does not answer is never asked for. When the server refuses, the first question says so
/// through the session's <c>Failed</c>, and the ones after it ask nothing.
/// </para>
/// </summary>
[NotAService]
public interface IServedCode : ICodeCompletionProvider, ICodeHoverProvider, ICodeSignatureProvider, ICodeDefinitionProvider,
    ICodeReferenceProvider, ICodeSymbolProvider, ICodeFoldProvider;
