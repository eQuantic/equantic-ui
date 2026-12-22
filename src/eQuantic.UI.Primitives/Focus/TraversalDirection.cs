namespace eQuantic.UI.Primitives;

/// <summary>
/// The way a move by direction goes (#1898): Flutter's <c>TraversalDirection</c>, with its names and its order. Left
/// and right are the window's, whatever the text's direction: an arrow points where the person points, not along a
/// reading order. Append-only, like every vocabulary enum: a target bakes the number into its own build.
/// </summary>
public enum TraversalDirection : byte
{
    /// <summary>Towards the top of the window.</summary>
    Up = 0,

    /// <summary>Towards the right of the window.</summary>
    Right = 1,

    /// <summary>Towards the bottom of the window.</summary>
    Down = 2,

    /// <summary>Towards the left of the window.</summary>
    Left = 3,
}
