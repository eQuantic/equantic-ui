using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Engine;

/// <summary>
/// The interval a <see cref="DrawCommandKind.Border"/> command leaves out of its top side, its bottom side or both
/// (#3011), for the child that sits on the border: from <paramref name="From"/> to <paramref name="To"/> from the left
/// edge of the command's shape. A command holds each end as a 16-bit fixed number of 1/16 dp, so a gap ends within
/// 4095 dp of the edge.
/// </summary>
/// <param name="Sides">The sides left undrawn: <see cref="BorderSides.Top"/>, <see cref="BorderSides.Bottom"/> or both.</param>
/// <param name="From">Where the gap starts, from the shape's left edge.</param>
/// <param name="To">Where the gap ends, from the shape's left edge.</param>
public readonly record struct BorderCut(BorderSides Sides, float From, float To);
