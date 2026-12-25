using eQuantic.UI.Primitives;

namespace eQuantic.Console;

/// <summary>
/// Whose the lists of a component that loads on the server are: the one its page hands it is the page's, and the
/// one the server loads for it is its own (#2942, #2943).
/// </summary>
public sealed class PackingBench : StatefulComponent
{
    private readonly List<string> _packed = ["Bolts"];
    private bool _isOut = true;

    public override VisualNode Build(ComponentContext context) =>
        Column(gap: Space.S2, children: [
            Text($"On the bench: {string.Join(", ", _packed)}", TypeRole.BodyM, context.Theme.TextPrimary),
            Button(_isOut ? "Put the crate and the pick list away" : "Take the crate and the pick list out",
                onPressed: () => SetState(() => _isOut = !_isOut)),
            .. _isOut ? new VisualNode[] { Crate(_packed, () => SetState(() => { })), PickList() } : [],
        ]);
}
