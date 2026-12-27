using System.Collections.Concurrent;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>A UI thread that is never the caller's, as a Photon host's is to a provider or a timer: everything is posted, and runs when
/// drained. An answer's continuation may post from a thread of the pool while the test drains (#3177).</summary>
internal sealed class QueueDispatcher : IUiDispatcher
{
    private readonly ConcurrentQueue<Action> _queue = new();

    public bool IsOnUiThread => false;

    public void Post(Action work) => _queue.Enqueue(work);

    /// <summary>How much work waits, which a test reads before draining: an answer's continuation can run on a thread of the pool
    /// after the answer was given, and post its work then.</summary>
    public int Count => _queue.Count;

    public void Drain()
    {
        while (_queue.TryDequeue(out var work)) work();
    }
}
