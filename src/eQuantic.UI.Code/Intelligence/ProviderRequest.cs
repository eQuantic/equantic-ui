namespace eQuantic.UI.Code;

/// <summary>
/// How an editor's sessions make a request of a provider and end one. What a provider throws, in its answer or in a
/// callback cancelling runs, is its own failure, reported like any other and never the keystroke's, the move's or the
/// edit's that made the request or ended it.
/// </summary>
internal static class ProviderRequest
{
    /// <summary>
    /// Asks, and hands the answer to <paramref name="answered"/> where the editor lives: a provider ends on a thread of its
    /// own, and the document and the session are the UI thread's, which a Photon host has no synchronization context to
    /// bring an await back to. Null when the provider had nothing to say, or threw, which <paramref name="failed"/> hears
    /// first. Nothing is handed over once <paramref name="cancellation"/> cancelled the request.
    /// </summary>
    internal static async Task Answer<T>(Func<CancellationToken, Task<T?>> ask, CancellationToken cancellation,
        Action<Exception> failed, Action<T?> answered) where T : class
    {
        T? answer = null;
        try
        {
            answer = await ask(cancellation);
        }
        catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
        {
            return;
        }
        catch (Exception error)
        {
            UiThread.Run(() => failed(error));
        }
        UiThread.Run(() => answered(answer));
    }

    /// <summary>Cancels <paramref name="source"/>, when there is one. Cancelling runs at once, on this thread, every
    /// callback the provider registered on its token, and gathers what they threw into one <c>AggregateException</c>
    /// after running them all.</summary>
    internal static void Cancel(CancellationTokenSource? source, Action<Exception>? failed)
    {
        if (source is null) return;
        try
        {
            source.Cancel();
        }
        catch (Exception error)
        {
            failed?.Invoke(error);
        }
    }
}
