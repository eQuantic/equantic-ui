using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Engine;

/// <summary>One side of a border as <see cref="DisplayListBuilder.Border"/> records it: its width in local units, its
/// colour and its line. A width of zero or less is no side.</summary>
public readonly record struct BorderEdge(float Width, Color Color, BorderLine Line = BorderLine.Solid);
