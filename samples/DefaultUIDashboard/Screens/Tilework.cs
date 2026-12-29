using eQuantic.UI.Components;
using eQuantic.UI.Primitives;

namespace eQuantic.Samples;

/// <summary>
/// A gallery of azulejo panels whose picture flies from the wall to the page of the one that was opened, and back
/// (#1561). Two <c>Hero</c>es that share a tag are all it takes: neither screen knows the other.
/// <para>
/// The wall's picture and the page's are both <c>piece-{id}</c>. The page's says how its flight is drawn: on an arc, one
/// picture fading into the other, with the joints of its tiles drawn where it will land. Back to the wall the flight is the
/// wall's, straight, and since the wall has no shuttle of its own it is drawn by the one it leaves. The name is a second
/// tag, <c>piece-name-{id}</c>, and says nothing: it flies as the theme says.
/// </para>
/// <para>
/// One file, compiled into both samples: the dashboard transpiles it for the browser, where a panel is a page of its own
/// (<c>/gallery/{id}</c>), and PhotonDesktop links it for the Studio, where opening one is a change of state. Each hands
/// <see cref="Wall"/> what opens a panel, and nothing here names a target.
/// </para>
/// </summary>
public static class Tilework
{
    /// <summary>The panels, as the wall hangs them.</summary>
    public static readonly IReadOnlyList<TilePiece> Pieces =
    [
        new(1, "Ribeira", "Porto", Rgb(0xE8F0F8), Rgb(0xFFFFFF), Rgb(0x1F4E8C), Rgb(0x7FA6D6)),
        new(2, "Alfama", "Lisbon", Rgb(0xFBF3E4), Rgb(0xE3C88F), Rgb(0xB5532D), Rgb(0xF0C36A)),
        new(3, "Mondego", "Coimbra", Rgb(0xE6EFEA), Rgb(0xFAF7F2), Rgb(0x1B5E4B), Rgb(0x9CC6B4)),
        new(4, "Caldas", "Caldas da Rainha", Rgb(0xEFF5DF), Rgb(0xFFFFFF), Rgb(0x6B8E23), Rgb(0xC5D98A)),
        new(5, "Moliceiro", "Aveiro", Rgb(0xE3F4F4), Rgb(0xFFFFFF), Rgb(0xC2452D), Rgb(0x5FB3B3)),
        new(6, "Giraldo", "Évora", Rgb(0xF6EDE6), Rgb(0xD9B99B), Rgb(0x3E2723), Rgb(0xD39C78)),
        new(7, "Bom Jesus", "Braga", Rgb(0xF0ECF7), Rgb(0xFFFFFF), Rgb(0x5B3E96), Rgb(0xB7A3DB)),
        new(8, "Ria", "Olhão", Rgb(0xFFF1EC), Rgb(0xFFFFFF), Rgb(0x0E7490), Rgb(0xF4A58A)),
    ];

    /// <summary>What a panel's picture shares with the one on its page, and its name with its name there.</summary>
    private static string PictureTag(TilePiece piece) => $"piece-{piece.Id}";

    private static string NameTag(TilePiece piece) => $"piece-name-{piece.Id}";

    /// <summary>The panel of <paramref name="id"/>, or null when the wall has none.</summary>
    public static TilePiece? Find(int id)
    {
        foreach (var piece in Pieces)
            if (piece.Id == id) return piece;
        return null;
    }

    /// <summary>The wall: every panel, as many to a row as the room holds, each inside what <paramref name="opens"/>
    /// makes of it.</summary>
    public static VisualNode Wall(IAppTheme theme, Func<TilePiece, VisualNode, VisualNode> opens)
    {
        var cards = new List<VisualNode>();
        foreach (var piece in Pieces) cards.Add(opens(piece, Card(theme, piece)));
        return Grid([GridTrack.AutoFill(180)], gap: Space.S4, children: [.. cards]);
    }

    /// <summary>One panel's screen: its picture as wide as the page reads, its name and where it is from.</summary>
    public static VisualNode Detail(IAppTheme theme, TilePiece piece) =>
        Box(new BoxStyle { Width = SizeValue.Fill, MaxWidth = 640 }, Column(gap: Space.S4, children: [
            Hero(PictureTag(piece), Picture(piece),
                path: FlightPath.Arc,
                shuttle: Crossfade,
                placeholder: _ => Joints(theme)),
            Column(gap: Space.S1, cross: CrossAlign.Start, children: [
                Hero(NameTag(piece), Text(piece.Name, TypeRole.Heading, theme.TextPrimary)),
                Text($"Tile panel, {piece.Place}", TypeRole.BodyM, theme.TextSecondary),
            ]),
        ]));

    /// <summary>One panel on the wall, as wide as its column: the width its picture fills.</summary>
    private static VisualNode Card(IAppTheme theme, TilePiece piece) =>
        Column(gap: Space.S2, width: SizeValue.Fill, children: [
            Hero(PictureTag(piece), Picture(piece)),
            Column(gap: 0, cross: CrossAlign.Start, children: [
                Hero(NameTag(piece), Text(piece.Name, TypeRole.Label, theme.TextPrimary)),
                Text(piece.Place, TypeRole.Caption, theme.TextSecondary),
            ]),
        ]);

    /// <summary>The panel: four tiles across and three down in whatever room it has, so the one on the wall and the one
    /// on its page are the same picture.</summary>
    private static VisualNode Picture(TilePiece piece) =>
        Box(new BoxStyle
        {
            Width = SizeValue.Fill,
            AspectRatio = 4f / 3,
            CornerRadius = new CornerRadii(Radius.Lg),
            Background = Brush.Layered(new ColorToken(piece.Ground),
                new DrawingPattern(piece.Tile, TileLength.Fraction(1f / 4), TileLength.Fraction(1f / 3))),
        });

    /// <summary>What flies to a panel's page: the picture that left, and over it the one that arrives, showing as the
    /// flight goes on.</summary>
    private static VisualNode Crossfade(HeroShuttle flight) =>
        Stack(width: SizeValue.Fill, height: SizeValue.Fill, children: [
            Positioned(flight.From, top: 0, end: 0, bottom: 0, start: 0),
            Positioned(Box(new BoxStyle
            {
                Width = SizeValue.Fill,
                Height = SizeValue.Fill,
                Opacity = (float)flight.Progress,
            }, flight.To), top: 0, end: 0, bottom: 0, start: 0),
        ]);

    /// <summary>The room a picture is about to land in: a pale panel, marked where its tiles will meet.</summary>
    private static VisualNode Joints(IAppTheme theme) =>
        Box(new BoxStyle
        {
            Width = SizeValue.Fill,
            Height = SizeValue.Fill,
            CornerRadius = new CornerRadii(Radius.Lg),
            Background = theme.SurfaceSubtle,
        }, Canvas(painter => DrawJoints(painter, theme.Border), width: SizeValue.Fill, height: SizeValue.Fill));

    private static void DrawJoints(ICanvasPainter painter, ColorToken joint)
    {
        var (width, height) = (painter.Size.Width, painter.Size.Height);
        for (var column = 1; column < 4; column++) painter.FillRect(new Rect(width * column / 4, 0, 1, height), joint);
        for (var row = 1; row < 3; row++) painter.FillRect(new Rect(0, height * row / 3, width, 1), joint);
    }

    private static Color Rgb(int hex) => Color.FromRgb((byte)(hex >> 16), (byte)(hex >> 8), (byte)hex);
}
