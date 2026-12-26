using eQuantic.UI.Primitives;

namespace SharedLibrary.Web.Live;

/// <summary>A base of the app's own, beside the library's.</summary>
public abstract class LiveGreeting : StatelessComponent, IServerPrefetch
{
    private string _greeting = "";

    /// <summary>The greeting of the day.</summary>
    protected string Greeting => _greeting;

    [ServerOnly]
    public Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken)
    {
        _greeting = "Good morning";
        return Task.CompletedTask;
    }
}
