using eQuantic.Samples;
using eQuantic.UI.Primitives;

namespace eQuantic.Console;

/// <summary>
/// A mask and a pattern held in a component's STATE (#1938): the server sets them before the page exists, and they
/// reach the browser in the hydration payload, on a reload and on a navigation inside the app alike. The field is
/// declared by the abstract base, as C# would write it, so the payload carries what kind each one is, and the browser
/// rebuilds that kind: a <see cref="LinearOpacityGradient"/>, a <see cref="RadialOpacityGradient"/> and a
/// <see cref="GridPattern"/>.
/// <para>
/// The linear mask hides the right half of a pressable completely, and a press there still reaches it: a mask changes
/// no hit test. The count says how many presses arrived.
/// </para>
/// </summary>
public sealed class KeptMask : StatefulComponent, IServerPrefetch
{
    private OpacityGradient? _hidesTheRightHalf;
    private OpacityGradient? _fadesFromTheCentre;
    private Pattern? _grid;
    private int _presses;

    [ServerOnly]
    public Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken)
    {
        _hidesTheRightHalf = new LinearOpacityGradient(90, [new(0, 1), new(0.5f, 1), new(0.5f, 0)]);
        _fadesFromTheCentre = new RadialOpacityGradient(new(0.5f, 0.5f), RadialExtent.ClosestSide, [new(0, 1), new(1, 0)]);
        _grid = new GridPattern(12, new ColorToken(Azulejo.Bark));
        return Task.CompletedTask;
    }

    public override VisualNode Build(ComponentContext context)
    {
        if (_hidesTheRightHalf is null || _fadesFromTheCentre is null || _grid is null)
            return Text("The mask did not reach the browser.", TypeRole.BodyM, context.Theme.TextSecondary);

        return Row(gap: Space.S4, children: [
            new Box(new BoxStyle(), OpacityMask(_hidesTheRightHalf, Pressable(Box(new BoxStyle
            {
                Width = 320,
                Height = 80,
                Padding = EdgeInsets.All(Space.S4),
                Background = new ColorToken(Azulejo.Cream),
                Patterns = [_grid],
            }, Text($"Pressed {_presses}", TypeRole.Title, new ColorToken(Azulejo.Bark))),
                () => SetState(() => _presses++), label: "Press the hidden half")))
            {
                Bookmark = "kept-mask",
            },
            new Box(new BoxStyle(), OpacityMask(_fadesFromTheCentre, Box(new BoxStyle
            {
                Width = 120,
                Height = 80,
                Background = new ColorToken(Azulejo.Forest),
            })))
            {
                Bookmark = "kept-field",
            },
        ]);
    }
}
