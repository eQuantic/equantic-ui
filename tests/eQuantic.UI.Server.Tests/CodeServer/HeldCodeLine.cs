using eQuantic.UI.Code;

namespace eQuantic.UI.Server.Tests.CodeServer;

/// <summary>A line whose answers the test gives, in the order it chooses: what an editor does while questions cross each other.</summary>
internal sealed class HeldCodeLine : ICodeServerLine
{
    private readonly List<TaskCompletionSource<CodeReply>> _asked = [];

    /// <summary>How many questions were asked.</summary>
    public int Asked
    {
        get
        {
            lock (_asked) return _asked.Count;
        }
    }

    public Task<CodeReply> AskAsync(CodeQuestion question, CancellationToken cancellation)
    {
        // Each question goes on by itself once it is answered, as on a server and as in no browser.
        var answer = new TaskCompletionSource<CodeReply>(TaskCreationOptions.RunContinuationsAsynchronously);
        lock (_asked) _asked.Add(answer);
        return answer.Task;
    }

    /// <summary>Answers the question asked <paramref name="nth"/>, from 0.</summary>
    public void Answer(int nth, CodeReplyKind kind)
    {
        lock (_asked) _asked[nth].SetResult(new CodeReply(kind));
    }
}
