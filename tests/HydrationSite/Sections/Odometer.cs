using eQuantic.UI.Primitives;

namespace HydrationSite.Sections;

/// <summary>A component with state that makes its button once, over itself (#2726). A page of a test holds it, and no page
/// here.</summary>
public sealed class Odometer : StatefulComponent, IServerPrefetch
{
    private readonly VisualNode _add;
    private string _unit = "none";
    private int _count;

    /// <summary>An odometer at zero.</summary>
    public Odometer() => _add = Button("Drive", onPressed: () => SetState(() => _count++));

    /// <inheritdoc />
    [ServerOnly]
    public Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken)
    {
        _unit = "km";
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public override VisualNode Build(ComponentContext context) => Column(children: [Text($"{_count}{_unit}"), _add]);
}
