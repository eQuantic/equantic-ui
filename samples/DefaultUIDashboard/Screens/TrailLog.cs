using eQuantic.UI.Components;
using eQuantic.UI.Primitives;

namespace eQuantic.Samples;

/// <summary>
/// A trail log (#2067): one scroll view of four slivers. A short list of waypoints, a note that opens and closes, three
/// hundred sightings and a wall of photographs. The note is a box, not a list: <see cref="SliverToBoxAdapter"/> holds it
/// and nobody says how tall it is. The sightings after it are built from the height it was measured at, and opening the
/// note while it is above what is being read moves nothing on the screen.
/// <para>
/// One file, compiled into both samples: the dashboard transpiles it for the browser, where it is the page
/// <c>/trail-log</c>, and PhotonDesktop links it (<c>&lt;Compile Include … Link&gt;</c>) for the Studio's gallery, so the
/// two targets draw one tree and read one table, <c>tests/e2e/fixtures/sliver-to-box-adapter.json</c>.
/// </para>
/// </summary>
[Page("/trail-log", Title = "Trail log — eQuantic Console")]
public sealed class TrailLog : StatelessComponent
{
    /// <summary>The page's one level-1 heading.</summary>
    public const string Title = "Trail log";

    /// <summary>The height of the view the four slivers scroll in.</summary>
    public const float ViewHeight = 480;

    /// <summary>How many waypoints the first list holds.</summary>
    public const int WaypointCount = 6;

    /// <summary>One waypoint's row: the list is 336 points.</summary>
    public const float WaypointExtent = 56;

    /// <summary>How many sightings the second list holds.</summary>
    public const int SightingCount = 300;

    /// <summary>One sighting's row: the list is 12000 points.</summary>
    public const float SightingExtent = 40;

    /// <summary>How many photographs the wall at the end holds.</summary>
    public const int PhotoCount = 120;

    /// <summary>The widest a photograph may be.</summary>
    public const float MaxPhotoWidth = 150;

    /// <summary>The points between two photographs, across and down.</summary>
    public const float PhotoSpacing = 10;

    /// <summary>A photograph's width over its height.</summary>
    public const float PhotoAspectRatio = 4f / 3;

    private static readonly string[] Waypoints =
        ["Trailhead", "River crossing", "Pine shelter", "Ridge gate", "Summit cairn", "Lake camp"];

    private static readonly Variant[] Tints =
        [Variant.Primary, Variant.Secondary, Variant.Success, Variant.Info, Variant.Warning, Variant.Tertiary];

    /// <summary>The words a sighting carries, which the tests find it by: its index, from 0.</summary>
    public static string SightingLabel(int index) => $"Sighting {index}";

    public override VisualNode Build(ComponentContext context)
    {
        var theme = context.Theme;
        List<Sliver> slivers =
        [
            new SliverList(WaypointCount, row => Waypoint(theme, row), itemExtent: WaypointExtent),
            new SliverToBoxAdapter(new TrailNote()),
            new SliverList(SightingCount, row => Sighting(theme, row), itemExtent: SightingExtent),
            new SliverGrid(PhotoCount,
                new SliverGridDelegateWithMaxCrossAxisExtent(MaxPhotoWidth, mainAxisSpacing: PhotoSpacing,
                    crossAxisSpacing: PhotoSpacing, childAspectRatio: PhotoAspectRatio),
                index => Photo(theme, index)),
        ];

        return Column(gap: Space.S3, children: [
            Column(gap: 2, children: [
                Text(Title, TypeRole.Heading, theme.TextPrimary, maxLines: 1, headingLevel: 1),
                Text("Waypoints, a note as tall as what it says, the sightings after it, and the photographs.",
                    TypeRole.Caption, theme.TextSecondary),
            ]),
            Box(new BoxStyle
            {
                Width = SizeValue.Fill,
                Background = theme.Surface,
                BorderWidth = 1,
                BorderColor = theme.Border,
                CornerRadius = new CornerRadii(Radius.Lg),
                Clip = true,
            }, CustomScrollView(slivers, width: SizeValue.Fill, height: SizeValue.Fixed(ViewHeight))),
        ]);
    }

    /// <summary>A waypoint: a tinted mark beside its name.</summary>
    private static VisualNode Waypoint(IAppTheme theme, int row) =>
        Line(WaypointExtent, Row(gap: Space.S3, cross: CrossAlign.Center, width: SizeValue.Fill, height: SizeValue.Fill,
            children: [
                Box(new BoxStyle
                {
                    Width = 12,
                    Height = 12,
                    CornerRadius = new CornerRadii(6),
                    Background = theme.Colors(Tints[row % Tints.Length]).Base,
                }),
                Text(Waypoints[row], TypeRole.BodyM, theme.TextPrimary, maxLines: 1),
            ]));

    /// <summary>A sighting: its number, on a line of its own.</summary>
    private static VisualNode Sighting(IAppTheme theme, int row) =>
        Line(SightingExtent, Row(cross: CrossAlign.Center, width: SizeValue.Fill, height: SizeValue.Fill, children: [
            Text(SightingLabel(row), TypeRole.BodyM, theme.TextSecondary, maxLines: 1),
        ]));

    /// <summary>A photograph: a wash of its tint with its label in the corner.</summary>
    private static VisualNode Photo(IAppTheme theme, int index)
    {
        var tint = theme.Colors(Tints[index % Tints.Length]);
        return Box(new BoxStyle
        {
            Width = SizeValue.Fill,
            Height = SizeValue.Fill,
            Background = tint.Subtle,
            CornerRadius = new CornerRadii(Radius.Md),
            Padding = EdgeInsets.All(Space.S2),
        }, Text($"Photo {index}", TypeRole.Label, tint.OnSubtle, maxLines: 1));
    }

    /// <summary>A row of a list: across the view, <paramref name="extent"/> tall, its content in from both sides.</summary>
    private static VisualNode Line(float extent, VisualNode content) =>
        Box(new BoxStyle
        {
            Width = SizeValue.Fill,
            Height = SizeValue.Fixed(extent),
            Padding = EdgeInsets.Symmetric(Space.S4, 0),
        }, content);
}
