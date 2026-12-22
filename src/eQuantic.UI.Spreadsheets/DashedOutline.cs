using System;
using eQuantic.UI.Components;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Spreadsheets;

/// <summary>
/// The outline Excel draws around the range a formula is pointing (#989): dashes in the reference's tone along the
/// edges of the part of the range the grid shows. The vocabulary has no dashed border, so the dashes are small boxes
/// laid along the edges of a box <c>width</c> by <c>height</c>, the part in view, and only along the edges that are
/// the range's own (<c>sides</c>): a range the view cuts shows no edge where it goes on, and a pointed <c>A:A</c>
/// costs the dashes of one screen, never of a million rows. Excel's dashes march; these stand still, as a page that
/// asked for reduced motion would stop them anyway.
/// </summary>
internal sealed class DashedOutline : StatelessComponent
{
    /// <summary>How long a dash is.</summary>
    internal const float Dash = 4f;

    /// <summary>The room between two dashes.</summary>
    internal const float Gap = 3f;

    /// <summary>How thick the outline is, as the solid outline of a reference is.</summary>
    internal const float Thickness = 2f;

    private readonly float _width;
    private readonly float _height;
    private readonly ColorToken _tone;
    private readonly BorderSides _sides;

    public DashedOutline(float width, float height, ColorToken tone, BorderSides sides)
    {
        _width = width;
        _height = height;
        _tone = tone;
        _sides = sides;
    }

    public override VisualNode Build(ComponentContext context)
    {
        var dashes = new Stack();
        // The stack takes its size from a box that draws nothing: the room the mark gives it.
        dashes.Add(new Box(new BoxStyle { Width = SizeValue.Fill, Height = SizeValue.Fill }));
        if ((_sides & BorderSides.Top) != 0) Across(dashes, 0);
        if ((_sides & BorderSides.Bottom) != 0) Across(dashes, _height - Thickness);
        if ((_sides & BorderSides.Start) != 0) Down(dashes, 0);
        if ((_sides & BorderSides.End) != 0) Down(dashes, _width - Thickness);
        return dashes;
    }

    /// <summary>The dashes of a horizontal edge, <paramref name="top"/> from the box's top.</summary>
    private void Across(Stack dashes, float top)
    {
        for (var x = 0f; x < _width; x += Dash + Gap)
            dashes.Add(Piece(MathF.Min(Dash, _width - x), Thickness, top, x));
    }

    /// <summary>The dashes of a vertical edge, <paramref name="start"/> from the box's start.</summary>
    private void Down(Stack dashes, float start)
    {
        for (var y = 0f; y < _height; y += Dash + Gap)
            dashes.Add(Piece(Thickness, MathF.Min(Dash, _height - y), y, start));
    }

    private Positioned Piece(float width, float height, float top, float start) =>
        new(new Box(new BoxStyle
        {
            Width = SizeValue.Fixed(width),
            Height = SizeValue.Fixed(height),
            Background = _tone,
        }), top: top, start: start);
}
