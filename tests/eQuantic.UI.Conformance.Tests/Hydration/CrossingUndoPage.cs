using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Conformance.Tests.Hydration;

/// <summary>A Server Action that takes a stack inside a record of the app's, pops it and answers what is left (#3183).</summary>
[Page("/crossing-undo")]
public sealed class CrossingUndoPage : StatefulComponent
{
    private CrossingUndo? _undo;

    [ServerAction]
    public Task<CrossingUndo> Undo(CrossingUndo undo)
    {
        undo.Taken.Add(new Stack<int>(new[] { undo.Steps.Pop().Length, undo.Taken[0].Pop() }));
        return Task.FromResult(undo);
    }

    public async Task Take()
    {
        var steps = new Stack<string>();
        steps.Push("a");
        steps.Push("bb");
        steps.Push("ccc");
        _undo = await Undo(new CrossingUndo(steps, [new Stack<int>(new[] { 7, 8, 9 })]));
    }

    public override VisualNode Build(ComponentContext context)
    {
        var page = new Column();
        if (_undo is not { } undo) return page;
        page.Add(new Text($"next {undo.Steps.Peek()} of {string.Join(",", undo.Steps)}", TypeRole.BodyM));
        page.Add(new Text($"taken {string.Join(";", undo.Taken.Select(one => string.Join(",", one)))}", TypeRole.BodyM));
        return page;
    }
}
