using eQuantic.Samples;
using eQuantic.UI.Primitives;

namespace eQuantic.Console;

/// <summary>
/// One brush of each kind held in a component's STATE (#2528), each declared by the closed set's base, and one colour
/// declared as the solid it is, which is how <c>Brush.Solid</c> hands it: the server
/// sets them before the page exists, they reach the browser in the hydration payload by the kind each holds, and the
/// browser rebuilds that kind with every member. Each one is drawn, and the line under them compares each with one
/// built in the browser from the same arguments, which equality by content holds member by member. A press builds the
/// line again from the state the browser holds.
/// </summary>
public sealed class KeptBrushes : StatefulComponent, IServerPrefetch
{
    private SolidBrush? _flat;
    private Brush? _solid;
    private Brush? _linear;
    private Brush? _between;
    private Brush? _radial;
    private Brush? _grid;
    private Brush? _drawing;
    private Brush? _image;
    private Brush? _layers;
    private int _rebuilt;

    [ServerOnly]
    public Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken)
    {
        _flat = FlatFill();
        _solid = SolidFill();
        _linear = LinearFill();
        _between = BetweenFill();
        _radial = RadialFill();
        _grid = GridFill();
        _drawing = DrawingFill(Azulejo.HeroTile);
        _image = ImageFill();
        _layers = LayeredFill();
        return Task.CompletedTask;
    }

    public override VisualNode Build(ComponentContext context)
    {
        if (_flat is null || _solid is null || _linear is null || _between is null || _radial is null || _grid is null
            || _drawing is null || _image is null || _layers is null)
            return Text("The brushes did not reach the browser.", TypeRole.BodyM, context.Theme.TextSecondary);

        var changed = "";
        if (!_flat.Equals(FlatFill()) || !_flat.WithOpacity(0.5f).Equals(FlatFill().WithOpacity(0.5f))) changed += " flat";
        if (!_solid.Equals(SolidFill())) changed += " solid";
        if (!_linear.Equals(LinearFill())) changed += " linear";
        if (!_between.Equals(BetweenFill())) changed += " between";
        if (!_radial.Equals(RadialFill())) changed += " radial";
        if (!_grid.Equals(GridFill())) changed += " grid";
        if (_drawing is not DrawingPattern drawing || !drawing.Equals(DrawingFill(drawing.Artwork))
            || !SameArtwork(drawing.Artwork, Azulejo.HeroTile)) changed += " drawing";
        if (!_image.Equals(ImageFill())) changed += " image";
        if (!_layers.Equals(LayeredFill())) changed += " layers";

        return Column(gap: Space.S3, children: [
            Row(gap: Space.S3, children: [
                Swatch("kept-flat", _flat),
                Swatch("kept-solid", _solid),
                Swatch("kept-linear", _linear),
                Swatch("kept-between", _between),
                Swatch("kept-radial", _radial),
            ]),
            Row(gap: Space.S3, children: [
                Swatch("kept-grid", _grid),
                Swatch("kept-drawing", _drawing),
                Swatch("kept-image", _image),
                Swatch("kept-layers", _layers),
            ]),
            new Box(new BoxStyle(), Text(changed.Length == 0 ? $"Every brush kept, built {_rebuilt}" : "Changed on the way:" + changed,
                TypeRole.BodyM, context.Theme.TextPrimary))
            {
                Bookmark = "kept-brushes",
            },
            new Box(new BoxStyle(), Pressable(Text("Build again", TypeRole.BodyM, context.Theme.TextPrimary),
                () => SetState(() => _rebuilt++), label: "Build again"))
            {
                Bookmark = "kept-again",
            },
        ]);
    }

    private static VisualNode Swatch(string name, Brush fill) =>
        new Box(new BoxStyle { Width = 96, Height = 64, Background = fill })
        {
            Bookmark = name,
        };

    private static SolidBrush FlatFill() => Brush.Solid(new ColorToken(Azulejo.Forest));

    private static Brush SolidFill() =>
        new SolidBrush(new ColorToken(Azulejo.Forest)) { Area = BoxArea.Content, ClipTo = BoxArea.Padding };

    private static Brush LinearFill() => Brush.Linear(GradientLine.Angle(30), new ColorToken(Azulejo.Cream),
        new GradientStop(new ColorToken(Azulejo.Forest), 0.35f), new ColorToken(Azulejo.Bark));

    private static Brush BetweenFill() => Brush.Linear(GradientLine.Between(new Point(0.1f, 0), new Point(0.9f, 1)),
        new ColorToken(Azulejo.Cream), new ColorToken(Azulejo.Forest));

    private static Brush RadialFill() => Brush.Radial(new Point(0.7f, 0.35f), RadialExtent.Fraction(0.7f, 0.6f),
        new GradientStop(new ColorToken(Azulejo.Cream), 0.35f), new ColorToken(Azulejo.Bark));

    private static Brush GridFill() => new GridPattern(12, new ColorToken(Azulejo.Bark), 2);

    private static Brush DrawingFill(VectorDrawing artwork) =>
        new DrawingPattern(artwork, TileLength.Fraction(0.5f), TileLength.Fraction(0.75f))
        {
            Anchor = new Point(0.5f, 0.5f),
            Offset = new Point(3, -2),
            Attachment = TileAttachment.Window,
            Opacity = 0.7f,
        };

    /// <summary>A drawing's artwork is a record that holds a list, which equals only itself, so a drawing that crossed
    /// is compared shape by shape.</summary>
    private static bool SameArtwork(VectorDrawing held, VectorDrawing expected)
    {
        if (held.MinX != expected.MinX || held.MinY != expected.MinY || held.Width != expected.Width
            || held.Height != expected.Height || held.Shapes.Count != expected.Shapes.Count) return false;
        for (var i = 0; i < held.Shapes.Count; i++)
        {
            var (a, b) = (held.Shapes[i], expected.Shapes[i]);
            if (a.Path != b.Path || a.Fill.Kind != b.Fill.Kind || !a.Fill.Color.Equals(b.Fill.Color)
                || a.StrokeWidth != b.StrokeWidth || a.Opacity != b.Opacity || a.EvenOdd != b.EvenOdd) return false;
        }
        return true;
    }

    private static Brush ImageFill() =>
        new ImagePattern("data:image/svg+xml,%3Csvg xmlns='http://www.w3.org/2000/svg' width='8' height='8'%3E%3Crect width='4' height='4'/%3E%3C/svg%3E", 16, 16)
        {
            HorizontalRepeat = TileRepeat.Spaced,
            ClipTo = BoxArea.Content,
        };

    private static Brush LayeredFill() =>
        Brush.Layered(new ColorToken(Azulejo.Field), GridFill(), LinearFill());
}
