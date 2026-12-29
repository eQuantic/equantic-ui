using System;
using System.Collections.Generic;
using eQuantic.UI.Code;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Components;

/// <summary>
/// What an editor of the code engine offers and explains at its caret, built for the surface that owns the door: the
/// completion list while one shows, at the word it completes, and the notes over what they explain (the hover card,
/// what was said about nothing found, the panel of the call being written), each placed inside the room its surface has
/// (docs/CODE-EDITOR-PLAN.md, §7). The <see cref="CodeEditor"/> builds through it, and so does the spreadsheet
/// family over a cell's entry (#989): one drawing of the list and the hint, never a copy per surface.
/// <para>
/// It holds the list's state across builds, which is why it is an object its owner keeps: the page in view, and a
/// width that only grows while the list shows, so the list never narrows under the pointer as the word filters it.
/// Its answer is what a <see cref="CodeSurface"/> or a <see cref="SheetSurface"/> carries as its options and notes.
/// </para>
/// </summary>
internal sealed class CodeOffers
{
    // The completion list's first row in view, the most columns it has needed since it opened, and
    // the list of entries those columns were last measured over.
    private int _listTop;
    private int _listColumns;
    private IReadOnlyList<CodeCompletionMatch>? _measured;

    /// <summary>The room the surface last said it has (<see cref="CodeSurface.OnRoomChanged"/>), or null until it says
    /// one.</summary>
    internal SurfaceRoom? Room { get; private set; }

    /// <summary>Keeps the room the surface says it has, in a <paramref name="build"/> of its owner when it is another and
    /// something <paramref name="shows"/>. Kept with no build while nothing does, so what opens next is placed right in the
    /// first frame it is seen in.</summary>
    internal void Keep(SurfaceRoom room, bool shows, Action<Action> build)
    {
        if (Room is { } known && known == room) return;
        if (shows) build(() => Room = room);
        else Room = room;
    }

    /// <summary>
    /// The list and the notes for <paramref name="editor"/>, read on the grid it holds now and drawn with
    /// <paramref name="metrics"/>, kept inside the window <paramref name="room"/> says is around the surface, past the
    /// surface's own edges (#1024), and drawn only while the line each belongs to is in the part of the surface in sight.
    /// What is not drawn is said to its session, which then takes no key. A note stands on the side of its line the surface prefers
    /// (<paramref name="notesAbove"/>), and the panel of a call on the other side of a list showing, or under the list
    /// when <paramref name="notesUnderList"/> says the surface has no edge to fall back from. Each stands beside
    /// the box <paramref name="around"/> answers for the line it is placed by, the line itself when null: a sheet stands
    /// them beside the cell the entry is typed in, never over its padding. The panel of a call stands at
    /// <paramref name="explained"/>, where the call it explains starts, and at the caret when null, as the code editor
    /// stands it. A press on a row of the list hands <paramref name="pick"/> that entry's index. The list of actions
    /// (#1122) stands under <paramref name="bulb"/> when it was opened from the light bulb there, and under the caret
    /// otherwise.
    /// </summary>
    internal (VisualNode? Options, Point OptionsOrigin, int HighlightedOption, IReadOnlyList<Positioned> Notes) Build(
        ComponentContext context, CodeEditorController editor, CodeBlock.CodeMetrics metrics, SurfaceRoom room,
        bool notesAbove, bool notesUnderList, Func<Rect, Rect>? around,
        CodePosition? explained, Action<int> pick, Rect? bulb = null)
    {
        Rect Beside(Rect line) => around is null ? line : around(line);
        var widest = room.Window.Width;

        // The completion list, while one shows: drawn by the surface at the word it completes, in the
        // code's own coordinates, so it moves with the code (docs/CODE-EDITOR-PLAN.md, §7).
        var completion = editor.Completion;
        VisualNode? offered = null;
        var offeredAt = Point.Zero;
        var highlighted = -1;
        // Which side of its line the list stands on, while one shows: the panel of a call takes the other. And how tall the
        // list stands, its documentation included, which a panel under it stands past.
        bool? listAbove = null;
        var listHeight = 0f;
        if (completion.IsOpen && completion.Selected >= 0)
        {
            // While the word's line is out of sight the list keeps its page and its width, and shows as the line comes back.
            var word = Beside(editor.CaretRect(completion.Start));
            completion.IsDrawn = InSight(word, room);
            var items = completion.Items;
            // The list only widens while it shows, so it never narrows under the pointer as the
            // word filters it. Measured once for each list the completion holds (a keystroke's filter
            // makes a new one), and for the selected entry on every build, the one a resolve fills
            // in where it stands: a language service's thousands of entries were walked on every
            // arrow key (found by Copilot reviewing #653).
            if (!ReferenceEquals(items, _measured))
            {
                _measured = items;
                _listColumns = Math.Max(_listColumns, CodeCompletionView.ColumnsOf(items));
            }
            _listColumns = Math.Max(_listColumns, CodeCompletionView.EntryColumns(items[completion.Selected].Item));
            var width = CodeCompletionView.WidthOf(metrics, _listColumns);
            if (widest > 0) width = MathF.Min(width, widest);
            var documentation = items[completion.Selected].Item.Documentation;
            var documentationLines = documentation is { Length: > 0 }
                ? CodeCompletionView.DocumentationLinesOf(context, metrics, documentation, width)
                : 0;

            var (x, y, rows, above, documentationShown) = CodeCompletionView.Place(metrics, word, room,
                Math.Min(CodeCompletionView.PageRows, items.Count), width, documentationLines,
                CodeCompletionView.DocumentationLineOf(context, metrics));

            var selected = completion.Selected;
            Follow(selected, rows, items.Count);
            completion.PageSize = rows;

            if (completion.IsDrawn)
            {
                listHeight = CodeCompletionView.HeightOf(metrics, rows)
                    + CodeCompletionView.DocumentationHeightOf(CodeCompletionView.DocumentationLineOf(context, metrics), documentationShown);
                offered = CodeCompletionView.Build(context, completion, metrics, _listTop, rows, width, above,
                    documentation, documentationShown, pick);
                offeredAt = new Point(x, y);
                highlighted = selected - _listTop;
                listAbove = above;
            }
        }
        else if (editor.Actions.IsOpen)
        {
            // What can be done here (#1122), in the same list at the caret, or under the bulb it was opened from.
            var actions = editor.Actions;
            var count = actions.Items.Count;
            var width = CodeCompletionView.WidthOf(metrics, CodeActionView.ColumnsOf(actions.Items));
            if (widest > 0) width = MathF.Min(width, widest);
            var at = bulb ?? Beside(editor.CaretRect(editor.Caret));
            actions.IsDrawn = InSight(at, room);
            var (x, y, rows, above, _) = CodeCompletionView.Place(metrics, at, room,
                Math.Min(CodeCompletionView.PageRows, count), width, documentation: 0, metrics.LineHeight);
            Follow(actions.Selected, rows, count);
            if (actions.IsDrawn)
            {
                listHeight = CodeCompletionView.HeightOf(metrics, rows);
                offered = CodeActionView.List(context.Theme, actions, metrics, _listTop, rows, width, above, pick);
                offeredAt = new Point(x, y);
                // None that can run, and the keyboard is on none.
                highlighted = actions.Selected < 0 ? -1 : actions.Selected - _listTop;
                listAbove = above;
            }
        }
        else Forget();

        // The card, while one shows and no list does: drawn by the surface over what it explains, in the
        // code's own coordinates, so it moves with the code (docs/CODE-EDITOR-PLAN.md, §7), above the
        // line it explains and below it when the window has no room above, cut at the window's edge when neither side has
        // room for all of it: a person who sees a card can always close it.
        var notes = new List<Positioned>();
        var hover = editor.Hover;
        if (hover.IsOpen && offered is null)
        {
            var explains = Beside(editor.CaretRect(hover.Range.Start));
            var tallest = CodeNoteBuilder.Tallest(explains, room);
            hover.IsDrawn = false;
            if (InSight(explains, room) && tallest > 0)
            {
                var (card, cardWidth, cardHeight) = CodeHoverCard.Build(context, hover, metrics, widest, tallest);
                if (CodeNoteBuilder.Place(explains, room, cardWidth, cardHeight, aboveTaken: null, notesAbove) is { } at)
                {
                    hover.IsDrawn = true;
                    notes.Add(new Positioned(card, top: at.Y, start: at.X));
                }
            }
        }

        // What was said about nothing found, nothing renamed (#1121) or nothing to do (#1122), where the person asked, at
        // the caret where it was asked, while no card shows, as VS Code's message stands there (#1084).
        var nothing = editor.GoTo.NotFound;
        var refused = editor.Rename.Refusal;
        if ((nothing?.At ?? refused?.At ?? editor.Actions.NothingAt) is { } askedAt && !hover.IsOpen && offered is null)
        {
            var why = nothing is not null ? CodeGoToView.NotFoundText(nothing)
                : refused is null ? SdkStrings.NoCodeActions
                : refused.Reason is { Length: > 0 } reason ? reason : SdkStrings.CannotRename;
            var asked = Beside(editor.CaretRect(askedAt));
            var tallest = CodeNoteBuilder.Tallest(asked, room);
            var (said, saidWidth, saidHeight) = CodeHoverCard.Message(context, metrics, why, widest, tallest);
            if (InSight(asked, room) && CodeNoteBuilder.Place(asked, room, saidWidth, saidHeight, aboveTaken: null, notesAbove) is { } at)
                notes.Add(new Positioned(said, top: at.Y, start: at.X));
        }

        // The panel of the call being written, while one shows and no card does (the card is what the person
        // asked for last): over the caret's line, under it when the window has no room above, and on the other
        // side of a list showing, or nowhere when no side it may take has room for it whole, or under a list that stands
        // under the line when the surface has no edge to run out of; its left where the call starts when the surface says,
        // at the caret otherwise.
        var signatures = editor.SignatureHelp;
        if (signatures.IsOpen && signatures.Signature is not null && !hover.IsOpen)
        {
            var called = Beside(editor.CaretRect(explained ?? editor.Caret));
            var (panel, panelWidth, panelHeight) = CodeSignatureCard.Build(context, signatures, metrics, widest);
            // Under a list that stands under the line the panel stands under the list, past its rows and its
            // documentation: the other side is a place the bar's view has no top to bound, off the screen for a bar at the
            // window's top.
            var underList = notesUnderList && listAbove == false;
            signatures.IsDrawn = false;
            if (InSight(called, room) && CodeNoteBuilder.Place(called, room, panelWidth, panelHeight,
                    aboveTaken: underList ? null : listAbove, aboveFirst: underList ? false : notesAbove) is { } at)
            {
                signatures.IsDrawn = true;
                notes.Add(new Positioned(panel, top: underList ? MathF.Max(at.Y, offeredAt.Y + listHeight) : at.Y, start: at.X));
            }
        }

        return (offered, offeredAt, highlighted, notes);
    }

    /// <summary>
    /// Whether <paramref name="line"/> is in the part of the surface a person sees, some of it at least. Down alone: a line
    /// the code has slid sideways from is still there, and what belongs to it stays beside it, inside the editor.
    /// </summary>
    private static bool InSight(Rect line, SurfaceRoom room) =>
        room.Shown.Height > 0 && line.Bottom > room.Shown.Top && line.Top < room.Shown.Bottom;

    /// <summary>The page of <paramref name="rows"/> rows follows <paramref name="selected"/> past either end of it, in a
    /// list of <paramref name="count"/>, and PageUp and PageDown step by it.</summary>
    private void Follow(int selected, int rows, int count)
    {
        if (selected >= 0 && selected < _listTop) _listTop = selected;
        if (selected >= _listTop + rows) _listTop = selected - rows + 1;
        _listTop = Math.Max(0, Math.Min(_listTop, count - rows));
    }

    /// <summary>The list's state is forgotten: no list shows, and the next one opens at its top, as narrow as its
    /// entries.</summary>
    internal void Forget()
    {
        _listTop = 0;
        _listColumns = 0;
        _measured = null;
    }
}
