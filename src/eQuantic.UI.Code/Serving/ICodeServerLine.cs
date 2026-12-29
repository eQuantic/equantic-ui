using eQuantic.UI.Primitives;

namespace eQuantic.UI.Code;

/// <summary>The way to a server and back: a question sent, and its answer. It is all that is written for each place an editor runs in,
/// since what is asked and when is <see cref="ServedCode"/>'s.</summary>
[NotAService]
internal interface ICodeServerLine
{
    /// <summary>Sends <paramref name="question"/>. Cancelling ends it on the server too. It throws when there is no answer to be had:
    /// the network failed, or the server did.</summary>
    Task<CodeReply> AskAsync(CodeQuestion question, CancellationToken cancellation);
}
