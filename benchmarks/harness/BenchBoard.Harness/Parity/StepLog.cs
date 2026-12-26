using System.Collections.Concurrent;
using BenchBoard.Harness.Measurement;
using BenchBoard.Harness.Results;

namespace BenchBoard.Harness.Parity;

/// <summary>Collects what the browser says while one framework is driven, each line under the step it was said in.</summary>
internal sealed class StepLog
{
    private readonly ConcurrentQueue<ConsoleLine> _console = [];
    private readonly ConcurrentQueue<FailedRequest> _failed = [];

    /// <summary>The step being driven.</summary>
    public string Step { get; set; } = "";

    public void Listen(MeasuredPage measured, PageCalls calls)
    {
        measured.Page.Console += (_, message) => _console.Enqueue(new ConsoleLine(Step, message.Type, message.Text));
        measured.Page.PageError += (_, error) => _console.Enqueue(new ConsoleLine(Step, "uncaught", error));
        calls.Failed += call => _failed.Enqueue(new FailedRequest(Step, call.Call, call.Status, call.Error, call.IsRefused));
    }

    public BrowserLog ToResult() => new([.. _console], [.. _failed]);
}
