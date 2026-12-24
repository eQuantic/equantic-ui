using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// The UI thread of a test, which runs what it is handed only when the test says so. A pause ends on another thread, and
/// on a busy machine a short one ends in the middle of what the test types. Here its end waits until the typing is over,
/// so a test says that nothing was asked yet, and how much was asked in all, whatever the clock did.
/// </summary>
internal sealed class HeldUiThread : IUiDispatcher
{
    private readonly Queue<Action> _waiting = new();

    /// <summary>Never the caller's, so everything is posted.</summary>
    public bool IsOnUiThread => false;

    public void Post(Action work)
    {
        lock (_waiting) _waiting.Enqueue(work);
    }

    /// <summary>Runs what comes until <paramref name="done"/> says so, or for 20 seconds at most.</summary>
    public async Task RunUntil(Func<bool> done)
    {
        for (var wait = 0; wait < 2000; wait++)
        {
            Run();
            if (done()) return;
            await Task.Delay(10);
        }
    }

    /// <summary>Runs what comes in <paramref name="time"/>: a question that should have been dropped is asked in it.</summary>
    public async Task RunFor(TimeSpan time)
    {
        await Task.Delay(time);
        Run();
    }

    private void Run()
    {
        while (true)
        {
            Action? work;
            lock (_waiting)
            {
                if (!_waiting.TryDequeue(out work)) return;
            }
            work();
        }
    }
}
