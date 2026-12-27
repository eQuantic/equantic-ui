using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Engine;

/// <summary>
/// The border a <see cref="DrawCommandKind.Border"/> command paints (#712, <see cref="DrawCommand.Border"/>): the band
/// between <see cref="DrawCommand.Shape"/> and the shape inside it by <paramref name="Widths"/>, of which this command
/// paints <paramref name="Painted"/>'s sides in its paint and its <paramref name="Line"/>. The sides are physical:
/// <c>Start</c> is the left one and <c>End</c> the right one, as Photon lays out.
/// </summary>
/// <param name="Widths">The four sides' widths, which shape the band whether this command paints them or not.</param>
/// <param name="Painted">The sides this command paints.</param>
/// <param name="Line">How those sides are drawn.</param>
/// <param name="PaintedOver">The alpha, 0 to 1, of each side a LATER command paints over this one, 0 for every other
/// side: what <see cref="Sdf.Border"/> corrects its own coverage by, so two colours meet as a mix of the two.</param>
public readonly record struct BorderStroke(EdgeInsets Widths, BorderSides Painted, BorderLine Line, EdgeInsets PaintedOver)
{
    /// <summary>The interval the command leaves undrawn (#3011), or null where it draws its sides whole.</summary>
    public BorderCut? Cut { get; init; }
}
