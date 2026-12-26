using System;
using System.Threading;
using System.Threading.Tasks;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Conformance.Tests.Hydration;

/// <summary>
/// A page whose objects are given what arrived where each keeps it (#2922): in a slot of its own where a base has the name,
/// in the very object another was made over, over the value its constructor gave where the server's held a null, and after
/// a setter of another member marked it.
/// </summary>
[Page("/crossing-given")]
public sealed class CrossingGivenPage : StatefulComponent, IServerPrefetch
{
    private readonly CrossingEdition _edition = new("a");
    private readonly CrossingTea _tea = new();
    private readonly CrossingCounter _counter = new();
    private readonly CrossingDisplay _display;
    private readonly CrossingNote _note = new();
    private readonly CrossingLine _line = new();
    private readonly CrossingProfile _profile = new();
    private CrossingCounter? _made;

    public CrossingGivenPage() => _display = new CrossingDisplay(_counter);

    [ServerOnly]
    public Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken)
    {
        _edition.Title = "b";
        _tea.Name = "tea";
        _counter.Title = "shelf";
        _note.Text = null;
        _note.Count = 0;
        _note.Id = 5;
        _line.Quantity = 2;
        _profile.Load("ana");
        _made = new CrossingCounter { Title = "made" };
        return Task.CompletedTask;
    }

    public override VisualNode Build(ComponentContext context)
    {
        var page = new Column();
        page.Add(new Text($"edition {_edition.Said()}", TypeRole.BodyM));
        page.Add(new Text(((ICrossingDescribed)_tea).Describe(), TypeRole.BodyM));
        page.Add(new Text(_display.Said(), TypeRole.BodyM));
        page.Add(new Text($"note {_note.Said()}", TypeRole.BodyM));
        CrossingRates.Current = 3;
        var tripled = _line.Total;
        CrossingRates.Current = 1;
        page.Add(new Text($"line {_line.Total} {tripled}", TypeRole.BodyM));
        page.Add(new Text($"profile {_profile.Said()}", TypeRole.BodyM));
        page.Add(new Pressable(new Text(_made?.Said() ?? "none", TypeRole.BodyM)) { OnPressed = Click });
        return page;
    }

    private void Click() => SetState(() => _made?.Click());
}
