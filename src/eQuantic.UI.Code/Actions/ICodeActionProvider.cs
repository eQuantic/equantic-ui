using eQuantic.UI.Primitives;

namespace eQuantic.UI.Code;

/// <summary>
/// Says what can be done at a place in the code (#1122): LSP's <c>codeAction</c>, Roslyn's code fixes and refactorings.
/// Implemented by the APP over its language service, and handed to the editor as its <c>ActionProviders</c>, or to an
/// editor of its own through <see cref="CodeActions.Providers"/>.
/// </summary>
[NotAService]
public interface ICodeActionProvider
{
    /// <summary>
    /// What it offers for <paramref name="request"/>, and nothing when it has nothing. Asked each time the caret rests,
    /// so what is costly is left for <see cref="ResolveActionAsync"/>. <paramref name="cancellation"/> is cancelled once the
    /// answer can no longer be used, and an answer that arrives anyway is dropped.
    /// </summary>
    Task<IReadOnlyList<CodeAction>> ActionsAsync(CodeActionRequest request, CancellationToken cancellation);

    /// <summary>
    /// <paramref name="action"/>, which this provider answered and the person chose, with its edits filled in: LSP's
    /// <c>codeAction/resolve</c>. Asked only of an action with no edits and nothing to run. The default has nothing to
    /// add.
    /// </summary>
    Task<CodeAction> ResolveActionAsync(CodeAction action, CancellationToken cancellation) => Task.FromResult(action);
}
