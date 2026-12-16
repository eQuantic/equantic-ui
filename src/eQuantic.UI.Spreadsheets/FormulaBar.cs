using eQuantic.UI.Code;
using eQuantic.UI.Components;
using eQuantic.UI.Primitives;
using eQuantic.UI.Sheet;

namespace eQuantic.UI.Spreadsheets;

/// <summary>
/// Excel's formula bar, a component the app places beside its grid over the same controller: at rest the
/// active cell's value, and while a cell is edited the entry itself, the same document the cell's editor
/// shows, so the two agree after every keystroke, composition and undo. A press in it edits the active cell
/// from here, in Edit mode, with the caret where it landed; Enter, Tab and Escape do what they do in the
/// cell and hand the keyboard back to the grid. A line wider than the bar scrolls, and the caret is kept in
/// view as a code editor keeps its own.
/// </summary>
public sealed class FormulaBar : StatefulComponent
{
    /// <summary>What the bar keeps between its border and its text.</summary>
    public static EdgeInsets Padding => EdgeInsets.Symmetric(8, 5);

    private const TypeRole BarType = TypeRole.BodyM;

    private FormulaBar _config;

    /// <summary>What a refresh of the controller does here: build again, as one delegate.</summary>
    private readonly Action _rebuild;

    /// <summary>Listens to the controller while the bar is mounted, and builds again at every refresh.</summary>
    private readonly SheetSubscription _subscription;

    /// <summary>Draws the field the bar stands in.</summary>
    private readonly EntryDecorator _decorator;

    /// <summary>What the bar offers and explains while a formula is typed in it (#989): the code editor's own list and
    /// hint, with the list's state across builds.</summary>
    private readonly CodeOffers _offers = new CodeOffers();

    public FormulaBar(SheetController controller)
    {
        Controller = controller;
        _config = this;
        _rebuild = () => SetState(() => { });
        _subscription = new SheetSubscription(_rebuild);
        _decorator = new EntryDecorator(_rebuild, () => Offering);
    }

    public SheetController Controller { get; private set; }

    /// <summary>How wide the bar is; the room it is given by default.</summary>
    public SizeValue Width { get; init; } = SizeValue.Fill;

    public override void AdoptConfig(UiComponent next)
    {
        if (next is not FormulaBar fresh) return;
        _subscription.Follow(fresh.Controller);
        Controller = fresh.Controller;
        _config = fresh;
    }

    protected override void OnMount() => _subscription.Listen(Controller);

    protected override void OnUnmount() => _subscription.Listen(null);

    public override VisualNode Build(ComponentContext context)
    {
        var theme = context.Theme;
        var palette = SheetPalette.Of(theme);
        var type = theme.Type(BarType);
        var padding = Padding;
        Func<string, float> measure = text => context.MeasureText(text, type);
        var bar = Controller.FormulaBar;
        // THE geometry the entry is read on while the bar holds its caret, handed over as it builds.
        bar.Grid = new CodeGrid(new Point(padding.Start, padding.Top),
            new Size(Math.Max(measure(" "), 4f), type.LineHeight), Measure: measure);

        var editing = Controller.Editing;
        var lines = editing
            ? Lines(Controller.Entry.Document)
            : [.. Controller.Document.Entered(Controller.ActiveCell).Split('\n')];
        var widest = 0f;
        foreach (var line in lines) widest = Math.Max(widest, measure(line));
        var height = Math.Max(1, lines.Count) * type.LineHeight + padding.Top + padding.Bottom;

        VisualNode text = editing
            ? new EntryLines(Controller.Entry, bar.Grid, Point.Zero, BarType, palette, active: bar.HoldsTheCaret,
                references: Controller.EntryReferences)
            : AtRest(lines, padding, type, palette);
        // An entry the calculator refused stays open and is invalid, described by the words drawn under the bar, as the
        // name box says a Go To that named nothing (#989).
        var field = _decorator.Decorate(theme, Controller, bar, text, widest, height, padding, _config.Width,
            SdkStrings.FormulaBar, Words(Controller.EntryProblem));
        return Offered(context, field, height + 2);
    }

    /// <summary>Whether the bar offers or explains while it holds the caret: a list or a hint shows.</summary>
    private bool Offering =>
        Controller.FormulaBar.HoldsTheCaret && (Controller.Entry.Completion.IsOpen || Controller.Entry.SignatureHelp.IsOpen);

    /// <summary>
    /// The field with what the bar offers and explains while it holds the caret (#989, the design's decision 2): the
    /// completion list as the panel of an anchored listbox around the field, standing under the name being typed, and
    /// the hint of the call as the panel of a second anchored node, standing under the call it explains, under the
    /// field while no list shows and under the list while one does: a bar has no edge to tell it where the room above
    /// it ends, and above a bar at the top of the window is off the screen. Both are the code editor's own (<see cref="CodeOffers"/>),
    /// drawn in the code face, and both escape the field's clip, which is one line tall. Both stand where the text they
    /// follow stands in the field, the distance it has slid across taken off. The field's text control is the combobox
    /// that names the list, on the web and on Photon; a press on a row is the row's, and the bar keeps the keyboard.
    /// The two anchored nodes are always there, open or not, so the tree keeps its shape as they open and close.
    /// </summary>
    private VisualNode Offered(ComponentContext context, VisualNode field, float fieldHeight)
    {
        var bar = Controller.FormulaBar;
        VisualNode? list = null;
        VisualNode? hint = null;
        var highlighted = -1;
        var listAt = Point.Zero;
        var hintAt = Point.Zero;
        var entry = Controller.Entry;
        if (Offering)
        {
            // The caret's rectangles are read on the bar's grid while it holds the caret.
            entry.Grid = bar.Grid;
            // A line of the text stands in the field where it is drawn, the distance the text has slid taken off, and
            // as tall as the field, which is what the list and the hint stand beside. The view they are placed in is
            // the panels', as tall and as wide as they need: an anchored panel escapes the field.
            var slid = _decorator.Slid;
            var offers = _offers.Build(context, entry, CodeBlock.MetricsFor(context, SizeVariant.Small, false, 0),
                -100_000f, 100_000f, 0, 0, notesAbove: false, notesUnderList: true,
                around: line => new Rect(line.X - slid, 0, line.Width, fieldHeight),
                explained: Controller.EntryCallStart, index =>
                {
                    if (entry.Completion.Select(index)) entry.Completion.Accept();
                    Controller.Refresh();
                });
            list = offers.Options;
            highlighted = offers.HighlightedOption;
            // The list's labels stand under what was typed, and the hint's left under the call: never left of the field.
            listAt = new Point(MathF.Max(0, offers.OptionsOrigin.X), offers.OptionsOrigin.Y);
            if (offers.Notes.Count > 0)
            {
                var note = offers.Notes[offers.Notes.Count - 1];
                hint = note.Child;
                hintAt = new Point(MathF.Max(0, note.Start ?? 0), note.Top ?? fieldHeight);
            }
        }
        else _offers.Forget();
        var hinted = new Anchored(field, hint ?? new Box(), at: hintAt, gap: 0, open: hint is not null);
        // In the constructor's order, so the twin passes each argument straight through.
        return new Anchored(hinted, list ?? new Box(),
            at: listAt,
            gap: 0,
            open: list is not null,
            panelRole: AnchorPanelRole.Listbox,
            activeIndex: highlighted);
    }

    /// <summary>The page's words for why an entry was refused, or null while it was not.</summary>
    private static string? Words(SheetEntryProblem problem)
    {
        switch (problem)
        {
            case SheetEntryProblem.Parentheses: return SdkStrings.FormulaProblemParentheses;
            case SheetEntryProblem.Text: return SdkStrings.FormulaProblemText;
            case SheetEntryProblem.Size: return SdkStrings.FormulaProblemSize;
            case SheetEntryProblem.Misplaced: return SdkStrings.FormulaProblemMisplaced;
            default: return null;
        }
    }

    private static List<string> Lines(CodeDocument document)
    {
        var lines = new List<string>(document.LineCount);
        for (var line = 0; line < document.LineCount; line++) lines.Add(document.Line(line));
        return lines;
    }

    /// <summary>The active cell's value, a line under the other, where the entry's lines would stand.</summary>
    private static VisualNode AtRest(List<string> lines, EdgeInsets padding, TypeStyle type, SheetPalette palette)
    {
        var column = new Column(gap: 0);
        foreach (var line in lines)
        {
            column.Add(new Box(new BoxStyle { Height = SizeValue.Fixed(type.LineHeight) },
                line.Length == 0 ? null : new Text(line, BarType, palette.CellText, maxLines: 1)));
        }
        return new Box(new BoxStyle { Padding = padding }, column);
    }
}
