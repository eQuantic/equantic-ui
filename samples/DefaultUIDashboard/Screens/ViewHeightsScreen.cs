using eQuantic.UI.Components;
using eQuantic.UI.Primitives;
using static eQuantic.UI.Components.UI;

namespace eQuantic.Console;

/// <summary>
/// How tall a <c>ScrollView</c> that states no height is, by where it stands (#2697): the size its parent decides, where
/// the parent decides one, and otherwise its content's, never past the room it has. Each place holds the view over short
/// content, 20 tall, and over tall content, 300, in a frame of 200 by 160. Where each view is and how tall is written
/// once, in <c>tests/e2e/fixtures/view-heights.json</c>: the browser reads it over this page
/// (<c>view-heights.spec.ts</c>) and Photon over the same file compiled into its suite
/// (<c>AScrollViewsHeightIsItsParentsOrItsContentsTests</c>).
/// </summary>
[Page("/view-heights", Title = "View heights — eQuantic Console")]
public sealed class ViewHeightsScreen : StatelessComponent
{
    public const float FrameWidth = 200;
    public const float FrameHeight = 160;

    /// <summary>The rows of the long list, a thousand of which no screen has room for.</summary>
    public const int LongList = 1000;

    private static readonly string[] Places =
    [
        "column: a view", "column: a view between two boxes", "column: two views", "column: a view at the start",
        "column: a view in a share", "column: a view that fills its viewport", "column: a sideways view", "column: a list",
        "row: a view", "row: a view in a group", "row: a view at the centre", "row: a view in a share at the centre",
        "row: a view in a group in a share at the centre", "row: a sideways view at the centre",
        "stack: a view between two edges", "stack: a list between two edges", "stack: a view in a theme between two edges", "stack: a view", "stack: a view in a theme",
        "stack: a list", "box: a view", "view: a view in a column",
    ];

    /// <summary>The cases, by the name each frame is labelled with: every place, over short and over tall content.</summary>
    public static readonly string[] Cases =
        [.. Places.Select(place => place + ", short"), .. Places.Select(place => place + ", tall")];

    public override VisualNode Build(ComponentContext context) => Column(gap: Space.S4, children:
    [
        .. Cases.Select(name => Column(gap: Space.S1, cross: CrossAlign.Start, children:
        [
            Text(name, TypeRole.Label),
            Box(new BoxStyle
            {
                Width = FrameWidth,
                Height = FrameHeight,
                Background = context.Theme.SurfaceSubtle,
            }, Case(context, name)),
        ])),
    ]);

    private static VisualNode Case(ComponentContext context, string name)
    {
        var tall = name.EndsWith(", tall", StringComparison.Ordinal);
        var place = name[..name.IndexOf(", ", StringComparison.Ordinal)];
        var separator = place.IndexOf(": ", StringComparison.Ordinal);
        var what = place[(separator + 2)..];
        var foot = Painted(context, 20);
        return place[..separator] switch
        {
            "column" => Column(cross: what == "a view at the start" ? CrossAlign.Start : CrossAlign.Stretch,
                width: SizeValue.Fill, height: SizeValue.Fill, children: what switch
                {
                    "a view between two boxes" or "a view in a share" => [Painted(context, 40), Held(context, what, tall), foot],
                    "two views" => [View(context, tall), View(context, tall), foot],
                    _ => [Held(context, what, tall), foot],
                }),
            "row" => Row(cross: what is "a view" or "a view in a group" ? CrossAlign.Stretch : CrossAlign.Center,
                width: SizeValue.Fill, height: SizeValue.Fill, children: [Held(context, what, tall), foot]),
            "stack" => Stack(Alignment.CenterStart, SizeValue.Fill, SizeValue.Fill, children: [Held(context, what, tall)]),
            "view" => ScrollView(Column(children: [View(context, tall), foot])),
            _ => View(context, tall),
        };
    }

    /// <summary>What a place holds: the view, or what holds the view there.</summary>
    private static VisualNode Held(ComponentContext context, string what, bool tall) => what switch
    {
        "a view in a share" or "a view in a share at the centre" => Flexible(View(context, tall)),
        "a view in a group" => Group(View(context, tall), "group"),
        "a view in a group in a share at the centre" => Flexible(Group(View(context, tall), "group")),
        "a view that fills its viewport" => new ScrollView(Content(context, tall)) { FillViewport = true },
        "a sideways view" or "a sideways view at the centre" => ScrollView(Content(context, tall), ScrollAxis.Horizontal),
        "a view between two edges" => Positioned(View(context, tall), top: 12, bottom: 18, start: 0),
        "a list between two edges" => Positioned(List(tall), top: 12, bottom: 18, start: 0),
        "a view in a theme between two edges" =>
            Positioned(new Theme(context.Theme, View(context, tall)), top: 12, bottom: 18, start: 0),
        "a view in a theme" => new Theme(context.Theme, View(context, tall)),
        "a list" => List(tall),
        _ => View(context, tall),
    };

    private static VisualNode View(ComponentContext context, bool tall) => ScrollView(Content(context, tall));

    private static VisualNode Content(ComponentContext context, bool tall) => Painted(context, tall ? 300 : 20);

    /// <summary>A windowed list, of two rows of 40 or of a thousand.</summary>
    private static VisualNode List(bool tall) => ListView(tall ? LongList : 2, 40, index =>
        Box(new BoxStyle { Width = 60, Height = 40 }, Text($"Row {index + 1}", TypeRole.Label)));

    private static VisualNode Painted(ComponentContext context, float height) =>
        Box(new BoxStyle { Width = 60, Height = height, Background = context.Theme.Border });
}
