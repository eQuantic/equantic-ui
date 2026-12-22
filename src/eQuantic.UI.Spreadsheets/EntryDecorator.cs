using System;
using eQuantic.UI.Code;
using eQuantic.UI.Components;
using eQuantic.UI.Primitives;
using eQuantic.UI.Sheet;

namespace eQuantic.UI.Spreadsheets;

/// <summary>
/// The field the formula bar and the name box stand in, as Flutter's <c>InputDecorator</c> draws one around its
/// text: a bordered line of an entry's text that scrolls when it is wider than the field, holds the caret in view,
/// and says in words under it when the entry it shows was refused. It is the part of the two that is the same, so
/// the two cannot drift apart over what an invalid entry looks like or how a long one scrolls; what each shows
/// inside it, its text and the model its surface reads, is the bar's own.
/// <para>
/// An entry the sheet refused leaves the field open and invalid: its border turns the theme's destructive colour
/// and thickens, and the words are the surface's description, heard with the field, and a balloon under it, seen.
/// The balloon is an anchored panel, which every target draws above the page, since the field stands in a row the
/// grid paints after it. The panel is open always and holds a polite live region, which holds the balloon while the
/// entry is invalid and nothing otherwise: a region added to the page already holding its words is announced by
/// some readers and not by others, so it is there before them, as a text input's message line is (#1332). It is no
/// dialog, so nothing in it names the field: the field's own description carries the same words.
/// </para>
/// <para>
/// The bar holds one as a field. It keeps how wide the field's viewport turned out to be, handed back by its scroll
/// view, since the text is never narrower than the room you can click in, and asks the bar to build again when that
/// changes. It keeps how far the text has slid across too, which only what the bar stands beside the text reads (the
/// formula bar's list and hint, #989): a build again while one shows, and otherwise a number kept for when one opens,
/// as the code editor keeps its own.
/// </para>
/// </summary>
internal sealed class EntryDecorator
{
    private readonly Action _rebuild;

    /// <summary>Whether something the bar draws stands beside its text, and so moves as the text slides.</summary>
    private readonly Func<bool> _followed;

    /// <summary>How wide the field's viewport turned out to be, handed back by its scroll view.</summary>
    private float _viewportWidth;

    /// <param name="rebuild">What the bar does to build again, as one delegate.</param>
    /// <param name="followed">Whether something the bar draws stands beside its text now: the bar builds again as the
    /// text slides only while it does.</param>
    public EntryDecorator(Action rebuild, Func<bool> followed)
    {
        _rebuild = rebuild;
        _followed = followed;
    }

    /// <summary>How far the text has slid across in the field, from its start, handed back by its scroll view.</summary>
    public float Slid { get; private set; }

    /// <param name="theme">The theme the field is drawn in.</param>
    /// <param name="controller">The sheet the entry belongs to, told when the surface changes it.</param>
    /// <param name="model">What the code surface reads the entry on: the bar's own.</param>
    /// <param name="lines">The entry's lines, drawn.</param>
    /// <param name="textWidth">How wide the widest of them measures.</param>
    /// <param name="height">How tall they are with the padding around them.</param>
    /// <param name="padding">What the field keeps between its border and its text.</param>
    /// <param name="width">How wide the field is.</param>
    /// <param name="label">What the surface is called to a reader.</param>
    /// <param name="problem">Why the entry was refused, in the page's words, or null while it was not.</param>
    public VisualNode Decorate(IAppTheme theme, SheetController controller, ICodeSurfaceModel model, VisualNode lines,
        float textWidth, float height, EdgeInsets padding, SizeValue width, string label, string? problem)
    {
        var palette = SheetPalette.Of(theme);
        var invalid = problem is not null;
        var content = new Box(new BoxStyle
        {
            // As wide as the text and the room past it, so a long line scrolls, and never narrower than the
            // viewport, so a press anywhere in the field lands in it, an empty one's included.
            Width = SizeValue.Fixed(MathF.Max(_viewportWidth,
                MathF.Ceiling(textWidth) + padding.Resolve(theme.Spacing).Horizontal + CodeEditorController.CaretWidth)),
            Height = SizeValue.Fixed(height),
        }, lines);
        var surface = new CodeSurface(content, model)
        {
            OnChanged = () => controller.Refresh(),
            Label = label,
            CaretColor = palette.CellText,
            Invalid = invalid,
            Description = problem,
        };
        var destructive = theme.Colors(Variant.Destructive);
        var field = new Box(new BoxStyle
        {
            Width = width,
            Height = SizeValue.Fixed(height + 2),
            Background = palette.CellBackground,
            BorderColor = invalid ? destructive.Base : palette.Gridline,
            BorderWidth = invalid ? 2f : 1f,
            Clip = true,
        }, new ScrollView(surface, ScrollAxis.Horizontal)
        {
            Width = SizeValue.Fill,
            OnViewportChanged = Resized,
            OnScrolled = Scrolled,
        });

        VisualNode message = problem is { } words
            ? new Box(new BoxStyle
            {
                Background = destructive.Subtle,
                BorderColor = destructive.Base,
                BorderWidth = 1f,
                CornerRadius = new CornerRadii(theme.Shape(ShapeScale.Small)),
                Padding = EdgeInsets.Symmetric(Space.S2, Space.S1),
                Foreground = destructive.OnSubtle,
                Content = new ContentStyle { Role = TypeRole.Caption, MaxLines = 1 },
            }, new Text(words))
            : new Box();
        return new Anchored(field, new LiveRegion(message), open: true, placement: AnchorPlacement.BottomStart);
    }

    private void Scrolled(float offset)
    {
        if (MathF.Abs(offset - Slid) < 1) return;
        Slid = offset;
        if (_followed()) _rebuild();
    }

    private void Resized(Size viewport)
    {
        if (MathF.Abs(viewport.Width - _viewportWidth) < 1) return;
        _viewportWidth = viewport.Width;
        _rebuild();
    }
}
