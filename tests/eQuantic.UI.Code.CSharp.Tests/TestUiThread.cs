using System.Collections.Concurrent;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Code.CSharp.Tests;

/// <summary>
/// The thread of a test as an app's UI thread: what an answer changes is posted to it, and runs when the test looks. The service
/// answers from the pool, so an editor driven without one would be changed under the test's feet.
/// </summary>
internal sealed class TestUiThread : IUiDispatcher, IDisposable
{
    /// <summary>How long a case waits before it fails. Nothing is decided by it.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromMinutes(1);

    private readonly BlockingCollection<Action> _posted = [];
    private readonly IUiDispatcher? _outer = UiDispatcher.Current;
    private readonly int _thread = Environment.CurrentManagedThreadId;

    public TestUiThread() => UiDispatcher.Current = this;

    public bool IsOnUiThread => Environment.CurrentManagedThreadId == _thread;

    public void Post(Action work) => _posted.Add(work);

    /// <summary>Runs what is posted until <paramref name="holds"/>. <paramref name="stood"/> says how things stood when nothing more
    /// came.</summary>
    public void Until(Func<bool> holds, string what, Func<string>? stood = null)
    {
        while (!holds())
        {
            if (!_posted.TryTake(out var work, Patience)) throw new TimeoutException($"Nothing was posted, and {what} did not hold. {stood?.Invoke()}");
            work();
        }
    }

    public void Dispose() => UiDispatcher.Current = _outer;
}
