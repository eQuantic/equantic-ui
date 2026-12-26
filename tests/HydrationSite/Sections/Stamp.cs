using eQuantic.UI.Primitives;

namespace HydrationSite.Sections;

/// <summary>
/// A row that says when it was loaded, over fields that start from the time of the build and from a number drawn anew:
/// the component's own, though its constructor takes an argument (#2726). A page of a test holds it, and no page here.
/// </summary>
public sealed class Stamp : StatelessComponent, IServerPrefetch
{
    private readonly string _symbol;
    private readonly string _id = Guid.NewGuid().ToString("N");
    private DateTime _opened = DateTime.UtcNow;

    /// <summary>The row of <paramref name="symbol"/>.</summary>
    public Stamp(string symbol) => _symbol = symbol;

    /// <summary>When its data was loaded.</summary>
    public DateTimeOffset LoadedAt { get; set; } = DateTimeOffset.UtcNow;

    /// <inheritdoc />
    [ServerOnly]
    public Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken)
    {
        _opened = new DateTime(2026, 12, _symbol.Length);
        LoadedAt = new DateTimeOffset(2027, 1, _symbol.Length, 0, 0, 0, TimeSpan.Zero);
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public override VisualNode Build(ComponentContext context) =>
        Text($"{_symbol}:{_opened.Month}/{_opened.Day}:{LoadedAt.Year}:{_id.Length}");
}
