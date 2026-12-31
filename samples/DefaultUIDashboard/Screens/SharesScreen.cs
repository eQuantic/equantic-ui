using eQuantic.UI.Components;
using eQuantic.UI.Primitives;
using static eQuantic.UI.Components.UI;

namespace eQuantic.Console;

/// <summary>
/// What a <c>Flexible</c> gives its child (#2590): a slot that a child without a size of its own fills on both axes, and
/// that a child with one leaves as it is. Each case is a frame of 240 by 160 holding a column or a row, and what is
/// measured in it is its painted boxes, the ones filled with <see cref="IAppTheme.TextPrimary"/>. Their places are
/// written once, in <c>tests/e2e/fixtures/flexible-shares.json</c>: the browser reads them over this page
/// (<c>flexible-shares.spec.ts</c>) and Photon over the same file compiled into its suite
/// (<c>AFlexiblesChildFillsItsShareTests</c>). The last ones hold no share: what fills the line and states its size across
/// it gives the line's room back (#3006), whatever it holds, and what is as long as the line does not.
/// </summary>
[Page("/shares", Title = "Shares — eQuantic Console")]
public sealed class SharesScreen : StatelessComponent
{
    public const float FrameWidth = 240;
    public const float FrameHeight = 160;

    /// <summary>The cases, by the name each frame is labelled with.</summary>
    public static readonly string[] Cases =
    [
        "column: a box", "column: a fixed box", "column: a pressable", "column: a pressable around a fixed box",
        "column: a hoverable", "column: a column of shares", "column: a scroller taller than its share", "column: at the start",
        "row: a box", "row: a fixed box", "row: a pressable", "row: a pressable around a fixed box",
        "row: a hoverable", "row: a column of shares", "row: a scroller taller than its share", "row: at the centre",
        "column: a pinned box", "row: a pinned box", "row: a pinned box and no share",
        "column: a pinned box in a scroller that fills",
        "column: an anchor", "row: an anchor", "row: an anchor around a fixed box",
        "row: a row", "row: a column at the start", "row: a stack at the centre",
        "row: a group", "row: a group around a fixed box", "row: a pressable around a hoverable",
        "column: a box, in a least height", "row: a box, in a least height", "row: a pressable, in a least height",
        "column: a fixed box, in a least height", "column: a box of a least height", "row: a box of a least height",
        "row: a pressable around a box of a least height",
        "row: a control", "row: a control around a fixed box", "row: a box whose press is larger",
        "row: a pressable around a box whose press is larger",
        "panes",
        "row: a filling box of a height", "row: a filling row of a height", "row: a filling column of a height",
        "row: a filling stack of a height", "row: a filling grid of a height",
        "row: a box as long as the line", "row: a cutting box of a height",
        "column: a filling box of a width", "column: a filling row of a width", "column: a filling column of a width",
        "column: a filling stack of a width", "column: a filling grid of a width",
        "column: a box as long as the line", "column: a cutting box of a width",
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

    private const string LeastHeight = ", in a least height";

    /// <summary>The column or the row of a case: a fixed head of 40, and a share holding what the case names.</summary>
    private static VisualNode Case(ComponentContext context, string name)
    {
        if (name == "panes") return Panes(context);
        // A box that states no height, and is 100 tall by its least one (#3108): the line that fills it shares those 100.
        if (name.EndsWith(LeastHeight, StringComparison.Ordinal))
            return Column(cross: CrossAlign.Stretch, children:
                [Box(new BoxStyle { MinHeight = 100 }, Case(context, name[..^LeastHeight.Length]))]);
        var separator = name.IndexOf(": ", StringComparison.Ordinal);
        var child = Child(context, name[(separator + 2)..]);
        var column = name[..separator] == "column";
        if (InTheLine(context, name[(separator + 2)..], column) is { } item) return Short(context, item, column);
        var head = Box(new BoxStyle { Width = 40, Height = 40, Background = context.Theme.Border });
        var share = name.EndsWith("and no share", StringComparison.Ordinal) ? child : Flexible(child);
        return column
            ? Column(cross: name == "column: at the start" ? CrossAlign.Start : CrossAlign.Stretch,
                width: SizeValue.Fill, height: SizeValue.Fill, children: [head, share])
            : Row(cross: name == "row: at the centre" ? CrossAlign.Center : CrossAlign.Stretch,
                width: SizeValue.Fill, height: SizeValue.Fill, children: [head, share]);
    }

    /// <summary>A line with no room for what it holds: a fixed head of 40, the item, and a painted tail of 20 whose place
    /// says how much of the line the item kept.</summary>
    private static VisualNode Short(ComponentContext context, VisualNode item, bool column)
    {
        VisualNode[] children = [Box(new BoxStyle { Width = 40, Height = 40, Background = context.Theme.Border }), item, Painted(context, 20, 20)];
        return column
            ? Column(cross: CrossAlign.Start, width: SizeValue.Fill, height: SizeValue.Fill, children: children)
            : Row(cross: CrossAlign.Start, width: SizeValue.Fill, height: SizeValue.Fill, children: children);
    }

    /// <summary>The item of a line that is short of room, 30 across it, holding a painted box longer than the line; null
    /// for a case about a share.</summary>
    private static VisualNode? InTheLine(ComponentContext context, string what, bool column)
    {
        var (width, height) = column ? ((SizeValue)30, SizeValue.Fill) : (SizeValue.Fill, (SizeValue)30);
        var held = column ? Painted(context, 10, 300) : Painted(context, 300, 10);
        return what switch
        {
            "a filling box of a height" or "a filling box of a width" => Box(new BoxStyle { Width = width, Height = height }, held),
            "a filling row of a height" or "a filling row of a width" => Row(cross: CrossAlign.Start, width: width, height: height, children: [held]),
            "a filling column of a height" or "a filling column of a width" => Column(cross: CrossAlign.Start, width: width, height: height, children: [held]),
            "a filling stack of a height" or "a filling stack of a width" => Stack(width: width, height: height, children: [held]),
            "a filling grid of a height" or "a filling grid of a width" => Grid([GridTrack.Flex(1)], width: width, height: height, children: [held]),
            "a box as long as the line" => column ? Painted(context, 30, FrameHeight) : Painted(context, FrameWidth, 30),
            "a cutting box of a height" => Box(new BoxStyle { Height = height, Clip = true }, held),
            "a cutting box of a width" => Box(new BoxStyle { Width = width, Clip = true }, held),
            _ => null,
        };
    }

    private static VisualNode Child(ComponentContext context, string what) => what switch
    {
        "a fixed box" => Painted(context, 60, 24),
        "a pressable" => Pressable(Painted(context), () => { }, label: "press"),
        "a pressable around a fixed box" => Pressable(Painted(context, 60, 24), () => { }, label: "press"),
        "a hoverable" => Hoverable(Painted(context), _ => { }),
        "a pressable around a hoverable" => Pressable(Hoverable(Painted(context), _ => { }), () => { }, label: "press"),
        "an anchor" => Anchored(Painted(context), Text("panel", TypeRole.Label)),
        "an anchor around a fixed box" => Anchored(Painted(context, 60, 24), Text("panel", TypeRole.Label)),
        "a row" => Row(children: [Painted(context)]),
        "a column at the start" => Column(cross: CrossAlign.Start, children: [Painted(context)]),
        "a stack at the centre" => Stack(Alignment.Center, children: [Painted(context)]),
        "a box of a least height" => Least(context),
        "a pressable around a box of a least height" => Pressable(Least(context), () => { }, label: "press"),
        "a control" => Control(Painted(context)),
        "a control around a fixed box" => Control(Painted(context, 60, 24)),
        "a box whose press is larger" => Larger(context),
        "a pressable around a box whose press is larger" => Pressable(Larger(context), () => { }, label: "press"),
        "a group" => Group(Painted(context), "group"),
        "a group around a fixed box" => Group(Painted(context, 60, 24), "group"),
        "a column of shares" => Column(children: [Flexible(Painted(context), 3), Flexible(Painted(context), 1)]),
        "a scroller taller than its share" => ScrollView(Painted(context, 60, 400)),
        "a pinned box" or "a pinned box and no share" => Pinned(Painted(context)),
        "a pinned box in a scroller that fills" => new ScrollView(Pinned(Box(new BoxStyle
        {
            Height = SizeValue.Fill,
            Background = context.Theme.TextPrimary,
        }, Box(new BoxStyle { Width = 60, Height = 24 })))) { FillViewport = true },
        _ => Painted(context),
    };

    /// <summary>The two panes of #2590: a row with no height of its own in a column's share, a column with none in the
    /// row's, and in it a box and an editor that fills the height, three parts to two.</summary>
    private static VisualNode Panes(ComponentContext context) => Column(width: SizeValue.Fill, height: SizeValue.Fill, children:
    [
        Box(new BoxStyle { Height = 30, Background = context.Theme.Border }),
        Flexible(Row(cross: CrossAlign.Stretch, width: SizeValue.Fill, children:
        [
            Flexible(Column(width: SizeValue.Fill, children:
            [
                Flexible(Painted(context), 3),
                Flexible(Box(new BoxStyle { Background = context.Theme.TextPrimary },
                    new CodeEditor("let a = 1;") { Height = SizeValue.Fill }), 2),
            ])),
        ])),
    ]);

    /// <summary>A box of a least height that its share is taller than, and a painted one that fills it.</summary>
    private static VisualNode Least(ComponentContext context) => Box(new BoxStyle { MinHeight = 60 },
        Box(new BoxStyle { Height = SizeValue.Fill, Background = context.Theme.TextPrimary }, Box(new BoxStyle { Width = 60, Height = 24 })));

    /// <summary>A painted box that a press makes larger, so at rest it stands in a place of its own size (#2569).</summary>
    private static VisualNode Larger(ComponentContext context) => Box(new BoxStyle
    {
        Width = 60,
        Height = 24,
        Background = context.Theme.TextPrimary,
        Pressed = new StyleDiff { Width = 70, Height = 30 },
    });

    /// <summary>A painted box, with the size a case states or none.</summary>
    private static VisualNode Painted(ComponentContext context, float? width = null, float? height = null) => Box(new BoxStyle
    {
        Width = width is { } w ? w : default(SizeValue),
        Height = height is { } h ? h : default(SizeValue),
        Background = context.Theme.TextPrimary,
    }, width is null ? Box(new BoxStyle { Width = 60, Height = 24 }) : null);
}
