using eQuantic.UI.Primitives;

namespace eQuantic.Samples;

/// <summary>A panel of azulejos in the gallery (<see cref="Tilework"/>): what it is called, where it is from and its
/// tile's inks over its ground.</summary>
public sealed record TilePiece(int Id, string Name, string Place, Color Ground, Color Rule, Color Centre, Color Corner)
{
    /// <summary>The tile the panel repeats.</summary>
    public VectorDrawing Tile => Azulejo.Tile(Rule, Centre, Corner);
}
