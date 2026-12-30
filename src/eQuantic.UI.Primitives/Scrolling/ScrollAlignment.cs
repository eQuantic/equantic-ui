namespace eQuantic.UI.Primitives;

/// <summary>
/// Where a node brought into view stands in the room it is given, on one axis (<see cref="GlobalKey.EnsureVisible"/>,
/// #676). The start is the reading start on a horizontal axis: the right edge of a strip read from right to left.
/// Append-only, like every vocabulary enum: a target bakes the number into its own build.
/// </summary>
public enum ScrollAlignment : byte
{
    /// <summary>The least move that shows the node, and none when it is in view. A node larger than the room moves only
    /// while part of the room is left without it.</summary>
    Nearest = 0,

    /// <summary>The node's start at the start of the room.</summary>
    Start = 1,

    /// <summary>The node's middle in the middle of the room.</summary>
    Center = 2,

    /// <summary>The node's end at the end of the room.</summary>
    End = 3,
}
