using System;
using System.Collections.Generic;
using eQuantic.UI.Code;
using eQuantic.UI.Components;
using eQuantic.UI.Primitives;
using eQuantic.UI.Sheet;

namespace eQuantic.UI.Spreadsheets;

/// <summary>
/// An entry's lines, drawn in a proportional type on the grid the engine placed them on: the cell's
/// editor, the formula bar and the name box all draw their text with it. A line stands where its grid
/// says, relative to <c>corner</c>, the point of the grid's coordinates this component's top-left is at.
/// The view that holds the caret draws the selection's bands under the text and underlines a composition
/// in flight; the other draws the text alone, as Excel's inactive view does. The caret is the host's to
/// paint and blink.
/// <para>
/// A formula's references are drawn each in its tone (#989), in both views: the parts of a line they cover in the tone
/// of their tint, the rest in the cell's ink, so the text names the range the grid outlines in the same colour.
/// </para>
/// </summary>
internal sealed class EntryLines : StatelessComponent
{
    private readonly CodeEditorController _entry;
    private readonly CodeGrid _grid;
    private readonly Point _corner;
    private readonly TypeRole _role;
    private readonly SheetPalette _palette;
    private readonly bool _active;
    private readonly IReadOnlyList<SheetReferenceMark> _references;

    public EntryLines(CodeEditorController entry, CodeGrid grid, Point corner, TypeRole role, SheetPalette palette,
        bool active, IReadOnlyList<SheetReferenceMark> references)
    {
        _entry = entry;
        _grid = grid;
        _corner = corner;
        _role = role;
        _palette = palette;
        _active = active;
        _references = references;
    }

    public override VisualNode Build(ComponentContext context)
    {
        var document = _entry.Document;
        var lineHeight = _grid.Cell.Height;
        var layers = new Stack();
        // The stack takes its size from a box that draws nothing: the room it is given.
        layers.Add(new Box(new BoxStyle { Width = SizeValue.Fill, Height = SizeValue.Fill }));
        // The view that holds the caret reads the entry on its OWN grid: another view of the same entry
        // may have put its geometry on the engine since (the cell's editor builds beside the formula bar).
        if (_active) _entry.Grid = _grid;
        if (_active)
        {
            foreach (var band in _entry.SelectionBandsIn(0, document.LineCount - 1))
                layers.Add(Rectangle(band, _palette.EntrySelection));
        }
        for (var line = 0; line < document.LineCount; line++)
        {
            var text = document.Line(line);
            if (text.Length == 0) continue;
            var width = _grid.Measure is { } measure ? measure(text) : text.Length * _grid.Cell.Width;
            // As wide as its measure and a little more, so the line is never cut short and never wrapped:
            // the editor around it clips what goes past its edge.
            layers.Add(new Positioned(new Box(new BoxStyle
            {
                Width = SizeValue.Fixed(MathF.Ceiling(width) + 2),
                Height = SizeValue.Fixed(lineHeight),
            }, new Text(text, _role, _palette.CellText, maxLines: 1, spans: Toned(line, text))),
                top: _grid.Origin.Y - _corner.Y + line * lineHeight,
                start: _grid.Origin.X - _corner.X));
        }
        if (_active && _entry.Composition is { } composing && !composing.IsEmpty)
        {
            // The composition's text is IN the document, marked by a line under it, as every platform's
            // own field marks the text an input method is still building.
            var from = _entry.CaretRect(composing.Start);
            var to = _entry.CaretRect(composing.End);
            if (from.Y == to.Y && to.X > from.X)
                layers.Add(Rectangle(new Rect(from.X, from.Bottom - 1.5f, to.X - from.X, 1.5f), _palette.CellText));
        }
        // The engine placed the lines from the left of its grid: they read left to right in every
        // language, as the sheet's own surface does (#1568).
        return new Directionality(TextDirection.LeftToRight, layers);
    }

    /// <summary>
    /// The runs of <paramref name="text"/>, line <paramref name="line"/> of the entry, with each reference on it in the
    /// tone of its tint and the rest in the cell's ink; null when no reference stands on the line, which draws the text
    /// as one run.
    /// </summary>
    private List<TextRun>? Toned(int line, string text)
    {
        List<TextRun>? runs = null;
        var at = 0;
        foreach (var reference in _references)
        {
            var span = reference.Span;
            if (span.Start.Line > line || span.End.Line < line) continue;
            var from = span.Start.Line == line ? Math.Min(span.Start.Column, text.Length) : 0;
            var to = span.End.Line == line ? Math.Min(span.End.Column, text.Length) : text.Length;
            if (to <= from || from < at) continue;
            runs ??= new List<TextRun>();
            if (from > at) runs.Add(new TextRun(text.Substring(at, from - at), _palette.CellText));
            runs.Add(new TextRun(text.Substring(from, to - from), _palette.Reference(reference.Tint)));
            at = to;
        }
        if (runs is not null && at < text.Length) runs.Add(new TextRun(text.Substring(at), _palette.CellText));
        return runs;
    }

    private Positioned Rectangle(Rect rect, ColorToken colour) =>
        new(new Box(new BoxStyle
        {
            Width = SizeValue.Fixed(rect.Width),
            Height = SizeValue.Fixed(rect.Height),
            Background = colour,
        }), top: rect.Y - _corner.Y, start: rect.X - _corner.X);
}
