using eQuantic.UI.Primitives;

namespace HydrationSite.Sections;

/// <summary>Buttons a component makes in its constructor, each running one of its own methods over what its page handed it
/// (#2726). A page of a test holds it, and no page here.</summary>
public sealed class Picks : StatelessComponent, IServerPrefetch
{
    private readonly IReadOnlyList<Pick> _picks;
    private readonly int _quantity;
    private readonly Action<int> _onPick;
    private string _unit = "none";

    /// <summary>The buttons for <paramref name="quantity"/>, which <paramref name="onPick"/> hears.</summary>
    public Picks(int quantity, Action<int> onPick)
    {
        _quantity = quantity;
        _onPick = onPick;
        _picks = [new("Take", Take), new("Take two", TakeTwo)];
    }

    private void Take() => _onPick(_quantity);

    private void TakeTwo() => _onPick(_quantity * 2);

    /// <inheritdoc />
    [ServerOnly]
    public Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken)
    {
        _unit = "kg";
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public override VisualNode Build(ComponentContext context) => Column(children:
    [
        Text($"{_quantity}{_unit}"),
        .. _picks.Select(pick => (VisualNode)Button(pick.Label, onPressed: pick.Run)),
    ]);
}
