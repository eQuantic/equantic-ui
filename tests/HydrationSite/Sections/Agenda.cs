using eQuantic.UI.Primitives;

namespace HydrationSite.Sections;

/// <summary>A day its page hands and its prefetch rounds down to midnight: handed and loaded (#2726). A page of a test
/// holds it, and no page here.</summary>
public sealed class Agenda : StatelessComponent, IServerPrefetch
{
    private int _events;

    /// <summary>The day.</summary>
    public DateTime Day { get; set; }

    /// <inheritdoc />
    [ServerOnly]
    public Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken)
    {
        Day = Day.Date;
        _events = 100 + Day.Day;
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public override VisualNode Build(ComponentContext context) => Text($"{Day.Day}@{Day.Hour}={_events}");
}
