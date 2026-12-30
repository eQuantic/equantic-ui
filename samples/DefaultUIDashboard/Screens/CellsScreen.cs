using eQuantic.UI.Components;
using eQuantic.UI.Primitives;
using static eQuantic.UI.Components.UI;

namespace eQuantic.Console;

/// <summary>
/// What a <c>Grid</c> gives the items it holds (#2829): a cell as wide as the columns it spans and as tall as its row, which
/// an item without a size of its own fills on both axes, and the room a grid of a known size has left, shared by its
/// automatic columns and by its rows. Each case is a frame of 240 by 160, and what is measured in it is its painted boxes,
/// the ones filled with <see cref="IAppTheme.TextPrimary"/>. Their places are written once, in
/// <c>tests/e2e/fixtures/grid-cells.json</c>: the browser reads them over this page (<c>grid-cells.spec.ts</c>) and Photon
/// over the same file compiled into its suite (<c>AGridsItemFillsItsCellTests</c>).
/// </summary>
[Page("/cells", Title = "Cells — eQuantic Console")]
public sealed class CellsScreen : StatelessComponent
{
    public const float FrameWidth = 240;
    public const float FrameHeight = 160;

    /// <summary>The cases, by the name each frame is labelled with.</summary>
    public static readonly string[] Cases =
    [
        "cell: a box", "cell: a fixed box", "cell: a box of a width", "cell: a box of a height",
        "cell: a box with a greatest width", "cell: a box with a greatest height", "cell: a box with an aspect",
        "cell: a box of an aspect alone", "cell: a box that fills", "cell: a column of a box that fills its width", "cell: a column of shares",
        "cell: a row", "cell: a stack at the centre", "cell: a grid", "cell: a scroller",
        "cell: a component", "cell: a box over two columns", "cell: a bar as tall as the tallest item",
        "own row: a pressable", "own row: a link", "own row: a pressable around a fixed box",
        "own row: a pressable around a card", "own row: a link around a card", "own row: a hoverable",
        "centred: a box", "centred: a box that fills", "centred: a row of a bar that fills", "centred: a stack", "centred: a pressable",
        "rows: each as tall as its tallest", "rows: a height", "rows: a height to fill", "rows: a height and unequal rows",
        "rows: a height they do not fit", "rows: a height from the content", "rows: in a scroller",
        "columns: automatic", "columns: automatic in a grid that hugs", "columns: automatic beside a fixed one",
        "columns: automatic beside a flexible one", "columns: fixed", "columns: automatic in a width they do not fit",
        "columns: automatic in a width from the content", "columns: automatic in a scroller",
    ];

    public override VisualNode Build(ComponentContext context) => Column(gap: Space.S4, children:
    [
        .. Cases.Select(name => Column(gap: Space.S1, cross: CrossAlign.Start, children:
        [
            Text(name, TypeRole.Label),
            Frame(context, name),
        ])),
    ]);

    /// <summary>The frame of one case.</summary>
    public static VisualNode Frame(ComponentContext context, string name) => Box(new BoxStyle
    {
        Width = FrameWidth,
        Height = FrameHeight,
        Background = context.Theme.SurfaceSubtle,
    }, Case(context, name));

    private static VisualNode Case(ComponentContext context, string name)
    {
        var separator = name.IndexOf(": ", StringComparison.Ordinal);
        var what = name[(separator + 2)..];
        return name[..separator] switch
        {
            // Beside an item 100 tall, which decides the row's height.
            "cell" => what switch
            {
                "a box over two columns" => Cells(3, Head(context, 100), WithSpan(context)),
                // The item is the tallest of its row, so nothing but the row can tell the bar how tall that is.
                "a bar as tall as the tallest item" => Cells(2, Head(context, 40), Row(cross: CrossAlign.Start, children:
                [
                    Box(new BoxStyle { Width = 8, Height = SizeValue.Fill, Background = context.Theme.TextPrimary }),
                    Head(context, 100),
                ])),
                _ => Cells(2, Head(context, 100), Item(context, what)),
            },
            // Beside an item 24 tall, so the row is as tall as what is measured.
            "own row" => Cells(2, Head(context, 24), Item(context, what)),
            // Beside an item 100 tall, in a grid that puts a shorter one in the middle of its row (#3172).
            "centred" => Grid(GridTrack.Repeat(2, GridTrack.Flex()), cross: CrossAlign.Center, width: SizeValue.Fill,
                children: [Head(context, 100), Item(context, what)]),
            "rows" => Rows(context, what),
            _ => Columns(context, what),
        };
    }

    private static VisualNode Item(ComponentContext context, string what) => what switch
    {
        "a fixed box" => Painted(context, new BoxStyle { Width = 60, Height = 24 }),
        "a box of a width" => Painted(context, new BoxStyle { Width = 60 }),
        "a box of a height" => Painted(context, new BoxStyle { Height = 24 }),
        "a box with a greatest width" => Painted(context, new BoxStyle { MaxWidth = 80 }),
        "a box with a greatest height" => Painted(context, new BoxStyle { MaxHeight = 60 }),
        "a box with an aspect" => Painted(context, new BoxStyle { Width = SizeValue.Fill, AspectRatio = 2 }),
        "a box of an aspect alone" => Painted(context, new BoxStyle { AspectRatio = 2 }),
        "a box that fills" => Painted(context, new BoxStyle { Width = SizeValue.Fill, Height = SizeValue.Fill }),
        "a column of a box that fills its width" => Column(children:
            [Painted(context, new BoxStyle { Width = SizeValue.Fill, Height = 24 })]),
        "a column of shares" => Column(children: [Flexible(Filling(context), 3), Flexible(Filling(context), 1)]),
        "a row" => Row(children: [Painted(context)]),
        "a row of a bar that fills" => Row(children:
            [Box(new BoxStyle { Width = 8, Height = SizeValue.Fill, Background = context.Theme.TextPrimary })]),
        "a stack" => Stack(children: [Painted(context, new BoxStyle { Width = 60, Height = 24 })]),
        "a stack at the centre" => Stack(Alignment.Center, children: [Painted(context)]),
        "a grid" => Grid([GridTrack.Flex()], children: [Painted(context)]),
        "a scroller" => ScrollView(Painted(context, new BoxStyle { Width = 60, Height = 24 })),
        "a hoverable" => Hoverable(Painted(context), _ => { }),
        "a component" => new Swatch(),
        "a pressable" => Pressable(Painted(context), () => { }, label: "press"),
        "a link" => Link("/cells", Painted(context), label: "link"),
        "a pressable around a fixed box" => Pressable(Painted(context, new BoxStyle { Width = 60, Height = 24 }), () => { }, label: "press"),
        "a pressable around a card" => Pressable(Card(context), () => { }, label: "press"),
        "a link around a card" => Link("/cells", Card(context), label: "link"),
        _ => Painted(context),
    };

    /// <summary>A grid's rows, in a grid of one column whose items are 24 tall by their content.</summary>
    private static VisualNode Rows(ComponentContext context, string what) => what switch
    {
        "each as tall as its tallest" => Cells(2, Head(context, 40), Painted(context), Painted(context), Head(context, 60)),
        "a height" => Pile(gap: 10, height: 150, Painted(context), Painted(context)),
        "a height to fill" => Pile(gap: 10, height: SizeValue.Fill, Painted(context), Painted(context)),
        "a height and unequal rows" => Pile(gap: 0, height: SizeValue.Fill, Painted(context),
            Box(new BoxStyle { Background = context.Theme.TextPrimary }, Box(new BoxStyle { Width = 60, Height = 64 }))),
        "a height they do not fit" => Pile(gap: 0, height: 40, Painted(context), Painted(context)),
        "in a scroller" => ScrollView(Pile(gap: 0, height: default, Painted(context), Painted(context)),
            width: SizeValue.Fill, height: SizeValue.Fill),
        _ => Pile(gap: 0, height: default, Painted(context), Painted(context)),
    };

    /// <summary>A grid's columns, each around an item 60 wide by its content.</summary>
    private static VisualNode Columns(ComponentContext context, string what) => what switch
    {
        "automatic" => Line(context, [GridTrack.Auto, GridTrack.Auto], SizeValue.Fill),
        "automatic in a grid that hugs" => Line(context, [GridTrack.Auto, GridTrack.Auto], default),
        "automatic beside a fixed one" => Line(context, [GridTrack.Auto, GridTrack.Fixed(80), GridTrack.Auto], SizeValue.Fill),
        "automatic beside a flexible one" => Line(context, [GridTrack.Auto, GridTrack.Flex()], SizeValue.Fill),
        "fixed" => Line(context, [GridTrack.Fixed(80), GridTrack.Fixed(80)], SizeValue.Fill),
        "automatic in a width they do not fit" => Line(context, [GridTrack.Auto, GridTrack.Auto], 100),
        // The scroller's room has no end: five columns of 60 run past its 240, and none of them has more than its content.
        "automatic in a scroller" => ScrollView(Line(context, [.. GridTrack.Repeat(5, GridTrack.Auto)], default),
            ScrollAxis.Horizontal, width: SizeValue.Fill),
        _ => Column(cross: CrossAlign.Start, children: [Line(context, [GridTrack.Auto, GridTrack.Auto], default)]),
    };

    private static VisualNode Line(ComponentContext context, GridTrack[] columns, SizeValue width) =>
        Grid(columns, width: width, children: [.. columns.Select(_ => Painted(context))]);

    private static VisualNode Pile(float gap, SizeValue height, params VisualNode[] items) =>
        Grid([GridTrack.Flex()], gap: gap, width: SizeValue.Fill, height: height, children: items);

    private static VisualNode Cells(int columns, params VisualNode[] items) =>
        Grid(GridTrack.Repeat(columns, GridTrack.Flex()), width: SizeValue.Fill, children: items);

    /// <summary>The picture and the line of a gallery's card, the picture painted.</summary>
    private static VisualNode Card(ComponentContext context) => Column(children:
    [
        Painted(context, new BoxStyle { Width = SizeValue.Fill, AspectRatio = 2 }),
        Box(new BoxStyle { Width = 60, Height = 24 }),
    ]);

    private static VisualNode Head(ComponentContext context, float height) =>
        Box(new BoxStyle { Width = 40, Height = height, Background = context.Theme.Border });

    private static VisualNode WithSpan(ComponentContext context) => new Box(new BoxStyle
    {
        Background = context.Theme.TextPrimary,
    }, Content()) { GridSpan = 2 };

    /// <summary>A painted box, with the size a case states or none, around a content of 60 by 24.</summary>
    internal static VisualNode Painted(ComponentContext context, BoxStyle? style = null) =>
        Box((style ?? new BoxStyle()) with { Background = context.Theme.TextPrimary }, Content());

    private static VisualNode Filling(ComponentContext context) => Painted(context, new BoxStyle { Height = SizeValue.Fill });

    private static Box Content() => new(new BoxStyle { Width = 60, Height = 24 });

    /// <summary>A component whose root states no size.</summary>
    private sealed class Swatch : StatelessComponent
    {
        public override VisualNode Build(ComponentContext context) => Painted(context);
    }
}
