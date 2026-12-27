using eQuantic.UI.Native.Engine;
using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Components;

/// <summary>
/// Where a frame drew a node that carries a <see cref="GlobalKey"/>, on screen or not: what a component that asks the key
/// to bring its node into view is answered from (#676).
/// </summary>
/// <param name="Bounds">The box the node is drawn in, on screen.</param>
/// <param name="Key">The key the node carries.</param>
/// <param name="Node">The node as it was laid out, whose parents hold what is pinned over it.</param>
internal readonly record struct KeyedNode(Rect Bounds, GlobalKey Key, LayoutNode Node);
