namespace eQuantic.UI.Primitives;

/// <summary>
/// A node a component asked to bring into view (<see cref="GlobalKey.EnsureVisible"/>, #676): kept on the key until its node
/// is in the tree and written, and then handed to the realizer (<see cref="BuildOwner.TakeReveals"/>).
/// </summary>
/// <param name="Key">The key the node carries.</param>
/// <param name="Vertical">Where the node lands from top to bottom.</param>
/// <param name="Horizontal">Where it lands along the line.</param>
/// <param name="Animated">Whether the move glides, for a person who did not ask for less motion.</param>
/// <param name="Order">Where it comes among every ask made, of any key: they are answered in this order.</param>
[TwinIsTranspiled]
public sealed record RevealRequest(GlobalKey Key, ScrollAlignment Vertical, ScrollAlignment Horizontal, bool Animated,
    int Order);
