using eQuantic.UI.Components;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Conformance.Tests.Hydration;

/// <summary>
/// A drawing in a page's state, a shape painted in each way there is, compared with one the browser made: one the prefetch
/// loaded, and one a Server Action answers (#2891).
/// </summary>
[Page("/crossing-drawing")]
public sealed class CrossingDrawingPage : StatefulComponent, IServerPrefetch
{
    private VectorDrawing? _drawing;

    [ServerOnly]
    public Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken)
    {
        _drawing = Drawn();
        return Task.CompletedTask;
    }

    [ServerAction]
    public Task<VectorDrawing> Redrawn() => Task.FromResult(Drawn());

    public async Task Redraw() => _drawing = await Redrawn();

    public override VisualNode Build(ComponentContext context)
    {
        var page = new Column();
        if (_drawing is not { } drawing) return page;
        var made = Drawn();
        // A gradient holds its stops in a list, which .NET compares by reference, so the flat paints are compared whole.
        page.Add(new Text($"same {drawing.Shapes.Take(3).SequenceEqual(made.Shapes.Take(3))}", TypeRole.BodyM));
        foreach (var shape in drawing.Shapes)
            page.Add(new Text($"{shape.Path} {shape.Fill.Paints} {shape.Fill.IsGradient} {shape.Fill.Alpha}", TypeRole.BodyM));
        return page;
    }

    private static VectorDrawing Drawn() => new(0, 0, 8, 4,
    [
        new VectorShape("none", VectorPaint.None),
        new VectorShape("inherit", new VectorPaint(VectorPaintKind.Inherit, new Color(0, 0, 0, 51))),
        new VectorShape("solid", VectorPaint.Solid(Color.Black)),
        new VectorShape("linear", VectorPaint.Gradients(VectorPaintKind.LinearGradient, Run())),
        new VectorShape("radial", VectorPaint.Gradients(VectorPaintKind.RadialGradient, Run())),
    ]);

    private static VectorGradient Run() =>
        new(0, 0, 1, 1, 0.5f, false, [new VectorStop(0, Color.Black), new VectorStop(1, Color.White)]);
}
