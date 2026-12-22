using System;
using System.Collections.Generic;
using eQuantic.UI.Code;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Components;

/// <summary>
/// The list ⌘. opens and the light bulb that says there is one (#1122), as a <see cref="CodeEditor"/> draws
/// <see cref="CodeActions"/>. The list is the completion's own (<see cref="CodeCompletionView"/>): its frame, its rows and
/// where it stands, so the code's input points a screen reader at the action the keyboard is on, as it does at an entry.
/// </summary>
internal static class CodeActionView
{
    /// <summary>The light bulb. Drawn here and not one of <see cref="Icons"/>, whose glyphs every page carries.</summary>
    private static IconGlyph Bulb => new("lightbulb", "M12 2a7 7 0 0 0-4 12.74V17a1 1 0 0 0 1 1h6a1 1 0 0 0 1-1v-2.26A7 7 "
        + "0 0 0 12 2zm2 11.58V16h-4v-2.42A5 5 0 1 1 14 13.58zM9 20h6v1a1 1 0 0 1-1 1h-4a1 1 0 0 1-1-1z");

    /// <summary>How much of a line's height the bulb is drawn at.</summary>
    private const float BulbShare = 0.75f;

    /// <summary>How many columns of code the widest of <paramref name="actions"/> takes, its title and why it cannot run
    /// with two columns between them, no fewer and no more than a completion's list.</summary>
    internal static int ColumnsOf(IReadOnlyList<CodeAction> actions)
    {
        var widest = CodeCompletionView.MinColumns;
        foreach (var action in actions)
            widest = Math.Max(widest, CodeCompletionView.EntryColumns(new CodeCompletionItem(action.Title) { Detail = action.DisabledReason }));
        return widest;
    }

    /// <summary>The page of <paramref name="rows"/> actions from <paramref name="top"/>, in a list
    /// <paramref name="width"/> wide. A press on one hands its index to <paramref name="pick"/>.</summary>
    internal static VisualNode List(IAppTheme theme, CodeActions actions, CodeBlock.CodeMetrics metrics, int top, int rows,
        float width, bool above, Action<int> pick)
    {
        var items = actions.Items;
        var columns = CodeCompletionView.ColumnsIn(metrics, width);
        return CodeCompletionView.Page(theme, metrics, top, rows, items.Count, width, above, documented: null, index =>
        {
            var action = items[index];
            return CodeCompletionView.Entry(theme, metrics, Mark(theme, metrics, action.Kind), action.Title, [],
                action.DisabledReason, index == actions.Selected, action.DisabledReason is not null, columns,
                () => pick(index));
        });
    }

    /// <summary>What stands before a title: the bulb before what fixes a problem, and its room before the rest, so the
    /// titles line up.</summary>
    private static VisualNode Mark(IAppTheme theme, CodeBlock.CodeMetrics metrics, CodeActionKind kind)
    {
        var cell = Cell(metrics);
        if (kind == CodeActionKind.QuickFix) cell.Add(Drawn(theme, metrics));
        return cell;
    }

    /// <summary>A square a line tall, what it holds in its middle.</summary>
    private static Row Cell(CodeBlock.CodeMetrics metrics) => new(main: MainAlign.Center)
    {
        Width = SizeValue.Fixed(metrics.LineHeight),
        Height = SizeValue.Fixed(metrics.LineHeight),
    };

    private static Vector Drawn(IAppTheme theme, CodeBlock.CodeMetrics metrics) =>
        new(Bulb, metrics.LineHeight * BulbShare, theme.Colors(Variant.Warning).Base);

    /// <summary>The bulb, a line tall and as wide. It never takes the keyboard from the code, where ⌘. does what a press
    /// on it does.</summary>
    internal static VisualNode Button(IAppTheme theme, CodeBlock.CodeMetrics metrics, Action pressed)
    {
        var cell = Cell(metrics);
        cell.Add(Drawn(theme, metrics));
        return new Pressable(new Box(new BoxStyle
        {
            CornerRadius = new CornerRadii(theme.Shape(ShapeScale.ExtraSmall)),
            Hover = new StyleDiff { Background = theme.SurfaceSubtle },
        }, cell), pressed)
        {
            CanRequestFocus = false,
            Label = SdkStrings.ShowCodeActions,
        };
    }

    /// <summary>
    /// Where the bulb stands for the caret's line, in the surface's coordinates, or null when no place for it is in
    /// <paramref name="view"/> (as wide as anything while nothing has measured it). Never over the code: in the line's
    /// indent, against its first character, when that has the room, else at the same place on the line over or under it
    /// when nothing is written there, else past the line's end, which a folded header's own mark takes.
    /// </summary>
    internal static Rect? BulbAt(CodeEditorController editor, CodeBlock.CodeMetrics metrics, Rect view)
    {
        var size = metrics.LineHeight;
        var line = editor.Caret.Line;
        var text = editor.Document.Lines[line];
        var written = Written(text);
        // By the cells the line takes, since what is said inside it is not to be covered either (#1124).
        var cells = editor.CellsOf(line);
        if (written < text.Length)
        {
            var code = editor.CaretRect(new CodePosition(line, written));
            var indent = metrics.ContentLeft + cells.EndOf(written) * metrics.ColumnWidth;
            if (indent - size >= metrics.ContentLeft && InView(new Rect(indent - size, code.Y, size, size), view) is { } indented)
                return indented;
            for (var near = line - 1; near <= line + 1; near += 2)
            {
                if (near < 0 || near >= editor.Document.LineCount) continue;
                if (Written(editor.Document.Lines[near]) < editor.Document.Lines[near].Length || editor.CellsOf(near).Hints.Count > 0) continue;
                // A line a fold hides stands where its header does.
                var top = editor.CaretRect(new CodePosition(near, 0)).Y;
                if (MathF.Abs(MathF.Abs(top - code.Y) - size) >= 1) continue;
                if (InView(new Rect(code.X, top, size, size), view) is { } free) return free;
            }
        }
        if (editor.Folding.IsFolded(line)) return null;
        return InView(new Rect(metrics.ContentLeft + (cells.Width + 1) * metrics.ColumnWidth, editor.CaretRect(editor.Caret).Y, size, size), view);
    }

    /// <summary>Where <paramref name="text"/>'s first character that is not a blank is, or its length when none
    /// is.</summary>
    private static int Written(string text)
    {
        var at = 0;
        while (at < text.Length && char.IsWhiteSpace(text[at])) at++;
        return at;
    }

    /// <summary><paramref name="spot"/> when all of it is in <paramref name="view"/>.</summary>
    private static Rect? InView(Rect spot, Rect view) =>
        spot.X >= view.X && spot.Y >= view.Y && spot.Y + spot.Height <= view.Y + view.Height
            && (view.Width <= 0 || spot.X + spot.Width <= view.X + view.Width)
            ? spot
            : null;
}
