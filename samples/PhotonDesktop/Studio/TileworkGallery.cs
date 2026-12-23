using eQuantic.Samples;
using eQuantic.UI.Components;
using eQuantic.UI.Primitives;

namespace eQuantic.Studio;

/// <summary>The wall of <see cref="Tilework"/>, or the panel that is open (#1561).</summary>
public sealed class TileworkGallery : StatefulComponent
{
    private TilePiece? _open;

    public override VisualNode Build(ComponentContext context) => _open is null
        ? Tilework.Wall(context.Theme, (piece, card) => Pressable(card, onPressed: () => SetState(() => _open = piece)))
        : Column(gap: Space.S5, cross: CrossAlign.Start, children: [
            Button("Back to the gallery", onPressed: () => SetState(() => _open = null)),
            Tilework.Detail(context.Theme, _open),
        ]);
}
