using eQuantic.UI.Primitives;

namespace eQuantic.Console;

/// <summary>
/// Whose the lists of a component that loads on the server are: the one its page hands it is the page's, and the
/// one the server loads for it is its own (#2942, #2943).
/// </summary>
public sealed class PackingBench : StatefulComponent
{
    private readonly List<string> _packed = ["Bolts"];
    private bool _isPicking = true;

    public override VisualNode Build(ComponentContext context) =>
        Column(gap: Space.S2, children: [
            Text($"On the bench: {string.Join(", ", _packed)}", TypeRole.BodyM, context.Theme.TextPrimary),
            Crate(_packed, () => SetState(() => { })),
            Button(_isPicking ? "Put the pick list away" : "Take the pick list out",
                onPressed: () => SetState(() => _isPicking = !_isPicking)),
            .. _isPicking ? new VisualNode[] { PickList() } : [],
        ]);
}
