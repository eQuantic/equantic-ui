using eQuantic.UI.Primitives;

namespace HydrationSite.Sections;

/// <summary>A week its page hands as a number and it keeps as the day it starts on, a time made from an argument of
/// another type (#2726). A page of a test holds it, and no page here.</summary>
public sealed class Week : StatelessComponent, IServerPrefetch
{
    private readonly DateOnly _start;
    private int _visits;

    /// <summary>The week <paramref name="offset"/> weeks after the first of December.</summary>
    public Week(int offset) => _start = new DateOnly(2026, 12, 1).AddDays(7 * offset);

    /// <inheritdoc />
    [ServerOnly]
    public Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken)
    {
        _visits = 100 + _start.Day;
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public override VisualNode Build(ComponentContext context) => Text($"{_start.Day}={_visits}");
}
