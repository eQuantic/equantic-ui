using eQuantic.UI.Primitives;

namespace eQuantic.Samples;

/// <summary>
/// Cura's azulejo (#1938), written in the vocabulary: a 58 dp tile of two rules and five circles, repeated behind a
/// surface and faded along a gradient, reaching past the surface it sits on. The hero's field is pale green behind a
/// profile; the three slabs carry the same tile in white, faint, fading out from one corner.
/// <para>
/// One file, compiled into both samples: the dashboard transpiles it for the browser and PhotonDesktop links it
/// (<c>&lt;Compile Include … Link&gt;</c>), so the web's <c>/azulejo</c> and the Studio's screen draw the same tree, and
/// the native tests draw it through the Studio's assembly into the goldens both targets are compared with
/// (<c>scripts/check-cross-target-goldens.cs</c>): the fade's probe, the hero and the three slabs, whose faint white
/// over a dark ground both targets blend in the same space (#1953).
/// </para>
/// <para>
/// The tile is CSS's seven gradient layers as shapes. A <c>circle</c> gradient with no size is <c>farthest-corner</c>,
/// so Cura's corner circles ramp from 32% to 33% of 58√2 and its centre circle from 12% to 13% of 29√2: a circle at the
/// ramp's middle, 26.658 and 5.1265, has its antialiased half-coverage contour where the ramp is at half opacity. A
/// circle past the tile is cut by the tile on both targets.
/// </para>
/// </summary>
public static class Azulejo
{
    /// <summary>The tile's side, in dp.</summary>
    public const float TileSize = 58;

    /// <summary>Cura's page, and the hero's rules.</summary>
    public static readonly Color Cream = Color.FromRgb(0xFA, 0xF7, 0xF2);

    /// <summary>The hero's field.</summary>
    public static readonly Color Field = Color.FromRgb(0xE6, 0xEF, 0xEA);

    /// <summary>The dark slabs: the caregivers' quote and the pre-registration.</summary>
    public static readonly Color Bark = Color.FromRgb(0x3E, 0x27, 0x23);

    /// <summary>The final call's green, the brand's main colour.</summary>
    public static readonly Color Forest = Color.FromRgb(0x1B, 0x5E, 0x4B);

    /// <summary>The hero's tile: cream rules, a sage centre and paler corners, over the field.</summary>
    public static readonly VectorDrawing HeroTile =
        Tile(Cream, Color.FromRgb(0xC5, 0xDD, 0xD3), Color.FromRgb(0xD3, 0xE5, 0xDD));

    /// <summary>The quote's tile: bark rules over white circles at 10% and 7%.</summary>
    public static readonly VectorDrawing QuoteTile = Tile(Bark, Color.White.WithOpacity(0.10f), Color.White.WithOpacity(0.07f));

    /// <summary>The pre-registration's tile: bark rules over white circles at 8% and 5.5%.</summary>
    public static readonly VectorDrawing PreRegistrationTile =
        Tile(Bark, Color.White.WithOpacity(0.08f), Color.White.WithOpacity(0.055f));

    /// <summary>The final call's tile: green rules over white circles at 12% and 8%.</summary>
    public static readonly VectorDrawing GetStartedTile =
        Tile(Forest, Color.White.WithOpacity(0.12f), Color.White.WithOpacity(0.08f));

    /// <summary>
    /// The hero's mask, Cura's <c>radial-gradient(ellipse 70% 70% at 70% 35%, #000 35%, transparent 76%)</c>: solid
    /// around the profile's top end, gone toward the start and the bottom.
    /// </summary>
    public static readonly OpacityGradient HeroMask =
        new RadialOpacityGradient(new(0.7f, 0.35f), RadialExtent.Fraction(0.7f, 0.7f), [new(0.35f, 1), new(0.76f, 0)]);

    /// <summary>A slab's mask, <c>radial-gradient(closest-side, #000, transparent)</c>: a disc fading from its centre.</summary>
    public static readonly OpacityGradient SlabMask =
        new RadialOpacityGradient(new(0.5f, 0.5f), RadialExtent.ClosestSide, [new(0, 1), new(1, 0)]);

    /// <summary>
    /// The hero: the field behind <paramref name="profile"/>, 64 dp above its top and 80 dp past its end, 92% of its
    /// width and 96% of its height, fading toward the start and the bottom. The field is the stack's first child, so
    /// it paints behind the profile and takes no part in the stack's size.
    /// </summary>
    public static VisualNode Hero(VisualNode profile) =>
        Stack(width: SizeValue.Fill, children:
        [
            // width: 92% with right: -80px leaves the start edge 8% + 80 from the start; height: 96% with top: -64px
            // leaves the bottom edge 4% + 64 from the bottom.
            Positioned(OpacityMask(HeroMask, Box(new BoxStyle
            {
                Width = SizeValue.Fill,
                Height = SizeValue.Fill,
                CornerRadius = new CornerRadii(28),
                Background = new ColorToken(Field),
                Patterns = [new DrawingPattern(HeroTile, TileSize)],
            })), top: -64, end: -80, bottom: 64, start: 80, bottomFraction: 0.04f, startFraction: 0.08f),
            profile,
        ]);

    /// <summary>The caregivers' quote: bark, its field 240 dp square, 60 dp past its top end corner.</summary>
    public static VisualNode QuoteSlab(VisualNode content) =>
        Slab(Bark, Positioned(SlabField(QuoteTile, 240), top: -60, end: -60), content);

    /// <summary>The pre-registration: bark, its field 640 dp square, 120 dp past its top start corner.</summary>
    public static VisualNode PreRegistrationSlab(VisualNode content) =>
        Slab(Bark, Positioned(SlabField(PreRegistrationTile, 640), top: -120, start: -120), content);

    /// <summary>The final call: green, its field 560 dp square, 100 dp past its top end corner.</summary>
    public static VisualNode GetStartedSlab(VisualNode content) =>
        Slab(Forest, Positioned(SlabField(GetStartedTile, 560), top: -100, end: -100), content);

    /// <summary>
    /// The scene <c>azulejo-hero</c>: the hero's field over Cura's cream, around a 500 × 400 dp profile that draws
    /// nothing, with the room the field reaches into. 580 × 464 dp. Both targets draw it and are compared with one PNG.
    /// </summary>
    public static VisualNode HeroScene() =>
        Box(new BoxStyle
        {
            Width = 580,
            Height = 464,
            Padding = new EdgeInsets(0, 64, 80, 0),
            Background = new ColorToken(Cream),
        }, Hero(Box(new BoxStyle { Width = 500, Height = 400 })));

    /// <summary>
    /// The scene <c>azulejo-quote</c>: the caregivers' quote, 520 × 220 dp, at (64, 64) on Cura's cream, its content a
    /// box that draws nothing, with the room its field would reach into. 648 × 348 dp. Both targets draw it and are
    /// compared with one PNG.
    /// </summary>
    public static VisualNode QuoteScene() => SlabScene(QuoteSlab(SlabContent(220)), 520, 220);

    /// <summary>The scene <c>azulejo-pre-registration</c>: the pre-registration, 640 × 360 dp, as the quote's. 768 × 488 dp.</summary>
    public static VisualNode PreRegistrationScene() => SlabScene(PreRegistrationSlab(SlabContent(360)), 640, 360);

    /// <summary>The scene <c>azulejo-get-started</c>: the final call, 640 × 360 dp, as the quote's. 768 × 488 dp.</summary>
    public static VisualNode GetStartedScene() => SlabScene(GetStartedSlab(SlabContent(360)), 640, 360);

    /// <summary>
    /// The masks of the scene <c>fade-probe</c>, one a cell: every extent of a radial mask, two linear angles,
    /// each of CSS's stop rules (out of order, repeated, outside 0..1, one stop, eight), and radial masks centred outside
    /// the box. Every step falls between two
    /// device pixels at a scale of 2, never on a pixel's centre, so both targets draw it exactly.
    /// </summary>
    public static readonly IReadOnlyList<OpacityGradient> ProbeMasks =
    [
        HeroMask,
        new RadialOpacityGradient(new(0.5f, 0.5f), RadialExtent.ClosestSide, [new(0, 1), new(1, 0)]),
        new RadialOpacityGradient(new(0.3f, 0.6f), RadialExtent.FarthestSide, [new(0, 1), new(1, 0)]),
        new RadialOpacityGradient(new(0.25f, 0.5f), RadialExtent.ClosestCorner, [new(0, 1), new(1, 0)]),
        new RadialOpacityGradient(new(0.2f, 0.8f), RadialExtent.FarthestCorner, [new(0, 1), new(1, 0.2f)]),
        new RadialOpacityGradient(new(0.5f, 0.5f), RadialExtent.Dp(50, 30), [new(0, 1), new(0.5f, 0.4f), new(1, 0)]),
        new LinearOpacityGradient(135, [new(0, 1), new(1, 0)]),
        new LinearOpacityGradient(200, [new(0, 1), new(0.5f, 0.25f), new(1, 0.8f)]),
        new LinearOpacityGradient(90, [new(0.5f, 1), new(0.5f, 0)]),
        new LinearOpacityGradient(90, [new(0.6f, 1), new(0.3f, 0)]),
        new LinearOpacityGradient(90, [new(0, 1), new(0.7f, 0.5f), new(0.4f, 0)]),
        new LinearOpacityGradient(90, [new(0.5f, 1), new(0.5f, 0.5f), new(0.5f, 0)]),
        new LinearOpacityGradient(90, [new(0, 1), new(0.5f, 0.5f), new(0.5f, 0.2f), new(1, 0)]),
        new LinearOpacityGradient(90, [new(-0.5f, 1), new(1.5f, 0)]),
        new LinearOpacityGradient(90, [new(0.3f, 0.5f)]),
        new LinearOpacityGradient(90,
        [
            new(0, 1), new(0.15f, 0), new(0.3f, 0.9f), new(0.45f, 0.1f), new(0.6f, 0.8f), new(0.75f, 0.2f),
            new(0.9f, 0.7f), new(1, 0.3f),
        ]),
        new LinearOpacityGradient(90, [new(1.2f, 1), new(1.5f, 0)]),
        new LinearOpacityGradient(90, [new(-0.5f, 1), new(-0.2f, 0.3f)]),
        // A centre outside the box: each size reaches the box's sides as far away as they are, as Chrome draws it. The
        // closest sizes only touch the box, so their ramps run three radii long to reach into it.
        new RadialOpacityGradient(new(-0.2f, 0.5f), RadialExtent.ClosestSide, [new(0, 1), new(3, 0)]),
        new RadialOpacityGradient(new(1.25f, -0.1f), RadialExtent.ClosestCorner, [new(0, 1), new(3, 0)]),
        new RadialOpacityGradient(new(1.3f, 1.2f), RadialExtent.ClosestSide, [new(0, 1), new(3, 0)]),
        new RadialOpacityGradient(new(-0.3f, -0.4f), RadialExtent.ClosestCorner, [new(0, 1), new(2, 0)]),
        new RadialOpacityGradient(new(-0.2f, 0.5f), RadialExtent.FarthestCorner, [new(0, 1), new(1, 0)]),
        new RadialOpacityGradient(new(0.5f, 1.4f), RadialExtent.FarthestSide, [new(0, 1), new(1, 0)]),
    ];

    /// <summary>
    /// The scene <c>fade-probe</c>: a white 120 × 80 dp box under each of <see cref="ProbeMasks"/>, six to a row, on
    /// nothing at all. 776 × 360 dp. What is compared is the mask itself, the alpha, so how each target blends a
    /// translucent colour (#1953) never enters it.
    /// </summary>
    public static VisualNode FadeProbe()
    {
        var rows = new List<VisualNode>();
        for (var row = 0; row < ProbeMasks.Count / 6; row++)
        {
            var cells = new List<VisualNode>();
            for (var column = 0; column < 6; column++)
                cells.Add(OpacityMask(ProbeMasks[row * 6 + column], Box(new BoxStyle
                {
                    Width = 120,
                    Height = 80,
                    Background = new ColorToken(Color.White),
                })));
            rows.Add(Row(gap: 8, children: [.. cells]));
        }

        return Box(new BoxStyle { Width = 776, Height = 360, Padding = EdgeInsets.All(8) },
            Column(gap: 8, children: [.. rows]));
    }

    /// <summary>A slab: its ground, rounded and clipped, the field first in its stack and the content after it.</summary>
    private static VisualNode Slab(Color ground, Positioned field, VisualNode content) =>
        Box(new BoxStyle
        {
            Width = SizeValue.Fill,
            Background = new ColorToken(ground),
            CornerRadius = new CornerRadii(20),
            Clip = true,
        }, Stack(width: SizeValue.Fill, children: [field, content]));

    /// <summary>A slab's scene: the slab, <paramref name="width"/> wide, 64 dp in from every side of Cura's cream.</summary>
    private static VisualNode SlabScene(VisualNode slab, float width, float height) =>
        Box(new BoxStyle
        {
            Width = width + 128,
            Height = height + 128,
            Padding = EdgeInsets.All(64),
            Background = new ColorToken(Cream),
        }, slab);

    /// <summary>A slab's content in a scene: a box that draws nothing, <paramref name="height"/> dp tall.</summary>
    private static VisualNode SlabContent(float height) =>
        Box(new BoxStyle { Width = SizeValue.Fill, Height = height });

    /// <summary>A slab's field: <paramref name="size"/> dp square, tiled, fading from its centre.</summary>
    private static VisualNode SlabField(VectorDrawing tile, float size) =>
        OpacityMask(SlabMask, Box(new BoxStyle
        {
            Width = size,
            Height = size,
            Patterns = [new DrawingPattern(tile, TileSize)],
        }));

    /// <summary>
    /// The tile, bottom layer first, as CSS lists it top first: the four corner circles, the centre circle, the top
    /// rule and the start rule, each 2 dp.
    /// </summary>
    private static VectorDrawing Tile(Color rule, Color centre, Color corner) =>
        new(0, 0, TileSize, TileSize,
        [
            new VectorShape("M-26.658 0A26.658 26.658 0 1 0 26.658 0A26.658 26.658 0 1 0 -26.658 0Z", VectorPaint.Solid(corner)),
            new VectorShape("M31.342 0A26.658 26.658 0 1 0 84.658 0A26.658 26.658 0 1 0 31.342 0Z", VectorPaint.Solid(corner)),
            new VectorShape("M-26.658 58A26.658 26.658 0 1 0 26.658 58A26.658 26.658 0 1 0 -26.658 58Z", VectorPaint.Solid(corner)),
            new VectorShape("M31.342 58A26.658 26.658 0 1 0 84.658 58A26.658 26.658 0 1 0 31.342 58Z", VectorPaint.Solid(corner)),
            new VectorShape("M23.8735 29A5.1265 5.1265 0 1 0 34.1265 29A5.1265 5.1265 0 1 0 23.8735 29Z", VectorPaint.Solid(centre)),
            new VectorShape("M0 0H58V2H0Z", VectorPaint.Solid(rule)),
            new VectorShape("M0 0H2V58H0Z", VectorPaint.Solid(rule)),
        ]);
}
