using eQuantic.UI.Code;
using eQuantic.UI.Components;
using eQuantic.UI.Primitives;
using eQuantic.UI.Sheet;

namespace eQuantic.UI.Spreadsheets;

/// <summary>
/// Excel's name box, a component the app places beside its grid over the same controller: the active cell's
/// address, or the size of the range a drag is drawing (<c>5R x 3C</c>, in the app's language), and a way to
/// go somewhere. A press takes the keyboard with the address selected; Enter goes to a cell, a range, rows
/// or columns and hands the keyboard back to the grid, or keeps a text that names nothing, marks the box
/// invalid and says so under it, seen and heard (#1078); Escape puts the address back. A reference wider than
/// the box scrolls, and the caret is kept in view. F5 and Ctrl+G (⌃G on a Mac) bring the keyboard here from the
/// grid while a name box is mounted.
/// </summary>
public sealed class NameBox : StatefulComponent
{
    /// <summary>What the box keeps between its border and its text.</summary>
    public static EdgeInsets Padding => EdgeInsets.Symmetric(8, 5);

    /// <summary>How wide the box is unless the app says otherwise: Excel's own.</summary>
    public const float DefaultWidth = 96f;

    private const TypeRole BoxType = TypeRole.BodyM;

    private NameBox _config;

    /// <summary>What a refresh of the controller does here: build again, as one delegate.</summary>
    private readonly Action _rebuild;

    /// <summary>Listens to the controller and counts this box on it, so its Go To keys come here.</summary>
    private readonly SheetSubscription _subscription;

    /// <summary>Draws the field the box stands in.</summary>
    private readonly EntryDecorator _decorator;

    public NameBox(SheetController controller)
    {
        Controller = controller;
        _config = this;
        _rebuild = () => SetState(() => { });
        _subscription = new SheetSubscription(_rebuild, Place, Leave);
        _decorator = new EntryDecorator(_rebuild, () => false);
    }

    public SheetController Controller { get; private set; }

    /// <summary>How wide the box is.</summary>
    public SizeValue Width { get; init; } = SizeValue.Fixed(DefaultWidth);

    public override void AdoptConfig(UiComponent next)
    {
        if (next is not NameBox fresh) return;
        _subscription.Follow(fresh.Controller);
        Controller = fresh.Controller;
        _config = fresh;
    }

    protected override void OnMount() => _subscription.Listen(Controller);

    protected override void OnUnmount() => _subscription.Listen(null);

    private static void Place(SheetController controller) => controller.NameBox.Placed();

    private static void Leave(SheetController controller) => controller.NameBox.Removed();

    public override VisualNode Build(ComponentContext context)
    {
        var theme = context.Theme;
        var palette = SheetPalette.Of(theme);
        var type = theme.Type(BoxType);
        var padding = Padding;
        var box = Controller.NameBox;
        Func<string, float> measure = text => context.MeasureText(text, type);
        box.Grid = new CodeGrid(new Point(padding.Start, padding.Top), new Size(4f, type.LineHeight), Measure: measure);

        var shown = box.Typing ? box.Entry.Document.Line(0) : Label();
        VisualNode text = box.Typing
            ? new EntryLines(box.Entry, box.Grid, Point.Zero, BoxType, palette, active: true, references: [])
            : new Box(new BoxStyle { Padding = padding },
                new Text(shown, BoxType, palette.CellText, maxLines: 1));
        var height = type.LineHeight + padding.Top + padding.Bottom;
        // A Go To that named nothing: the box is invalid, and described by the words drawn under it (#1078).
        return _decorator.Decorate(theme, Controller, box, text, measure(shown), height, padding, _config.Width,
            SdkStrings.NameBox, box.Invalid ? SdkStrings.InvalidReference : null);
    }

    /// <summary>What the box shows at rest: the size of the range a drag is drawing, or the active cell.</summary>
    private string Label()
    {
        var selection = Controller.Selection;
        return Controller.Selecting
            ? SdkStrings.RangeSize(selection.RowCount, selection.ColCount)
            : Controller.ActiveCell.ToA1();
    }
}
