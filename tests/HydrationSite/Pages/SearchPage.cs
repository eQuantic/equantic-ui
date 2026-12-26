using eQuantic.UI.Primitives;

namespace HydrationSite.Pages;

/// <summary>
/// A page that keeps focus nodes beside what its prefetch loads: one of a field, a list of one per result and the scope
/// they stand in (#2922). The server's arrived without what a node works with, and the browser threw as it attached the
/// first. Once mounted the page asks its field for the keyboard, then hands it to the first result, and says who has it.
/// </summary>
[Page("/search")]
public sealed class SearchPage : StatefulComponent, IServerPrefetch
{
    private readonly FocusNode _field = new();
    private readonly FocusScopeNode _scope = new();
    private readonly FocusNode[] _results = [new(), new() { SkipTraversal = true }];
    private string[] _cities = [];
    private string _query = "";
    private string _holder = "nothing";

    [ServerOnly]
    public Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken)
    {
        _cities = ["Lisbon", "Porto"];
        return Task.CompletedTask;
    }

    protected override void OnMount()
    {
        if (!_results[1].SkipTraversal) throw new InvalidOperationException("The second result is not the one the page made.");
        _field.RequestFocus();
    }

    private void Heard(string who, bool hasFocus)
    {
        if (!hasFocus) return;
        SetState(() => _holder = who);
        if (who == "the field") _results[0].RequestFocus();
    }

    public override VisualNode Build(ComponentContext context) => Column(children: [
        Text($"The keyboard is on {_holder}."),
        Focus(TextInput(_query, query => SetState(() => _query = query), "City"), _field, onFocusChange: has => Heard("the field", has)),
        FocusScope(Column(children: [.. _cities.Select((city, at) =>
            Focus(Button(city), _results[at], onFocusChange: has => Heard(city, has)))]), _scope),
    ]);
}
