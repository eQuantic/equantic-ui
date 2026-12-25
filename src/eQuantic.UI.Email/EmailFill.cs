using System.Globalization;
using eQuantic.UI.Primitives;
using static eQuantic.UI.Email.EmailRealizer;

namespace eQuantic.UI.Email;

/// <summary>
/// What a box's brush writes on a message's cell (#2528): a colour, and over it a gradient's function, which a client
/// that cannot read it drops, keeping the colour. A gradient's colour is the mean of its stops, the colour CSS Images 3
/// gives a gradient too small to draw. A layered brush writes its lowest colour and its topmost gradient, and a pattern
/// writes nothing, a fence on #2556, as the areas a brush is laid in and clipped to are.
/// <para>
/// A message is written in the light appearance at standard contrast, as every colour of it is (<see cref="Literal"/>).
/// </para>
/// </summary>
internal sealed class EmailFill(IAppTheme theme) : IBrushVisitor<Nothing, (string? Color, string? Image)>
{
    public (string? Color, string? Image) Visit(SolidBrush brush, Nothing state) => (Literal(brush.Color, theme), null);

    public (string? Color, string? Image) Visit(LinearGradient gradient, Nothing state) =>
        (Literal(Mean(gradient), theme), $"linear-gradient({Toward(gradient.Line)}, {Stops(gradient, offset => AxisLine.Is(gradient.Line) ? AxisLine.At(gradient.Line, offset) : offset)})");

    public (string? Color, string? Image) Visit(RadialGradient gradient, Nothing state) =>
        (Literal(Mean(gradient), theme),
            $"radial-gradient({Extent(gradient.Extent)} at {Percent(gradient.Center.X)} {Percent(gradient.Center.Y)}, {Stops(gradient, offset => offset)})");

    public (string? Color, string? Image) Visit(GridPattern pattern, Nothing state) => (null, null);

    public (string? Color, string? Image) Visit(DrawingPattern pattern, Nothing state) => (null, null);

    public (string? Color, string? Image) Visit(ImagePattern pattern, Nothing state) => (null, null);

    public (string? Color, string? Image) Visit(LayeredBrush brush, Nothing state)
    {
        var layers = brush.Layers.Select(layer => layer.Accept(this, state)).ToList();
        return (layers.Select(layer => layer.Color).FirstOrDefault(color => color is not null),
            layers.Select(layer => layer.Image).LastOrDefault(image => image is not null));
    }

    /// <summary>The side, corner or angle of the line. A line between two points along one axis is stated whole, its
    /// stops moved along it (<see cref="AxisLine"/>). One on a diagonal names the corner it runs toward: the angle that
    /// joins its points depends on the cell's shape, which a message does not know.</summary>
    private static string Toward(GradientLine line) => line.Kind switch
    {
        GradientLineKind.Angle => string.Create(CultureInfo.InvariantCulture, $"{line.Degrees}deg"),
        GradientLineKind.Between => "to"
            + (line.End.Y > line.Start.Y ? " bottom" : line.End.Y < line.Start.Y ? " top" : "")
            + (line.End.X > line.Start.X ? " right" : line.End.X < line.Start.X ? " left" : ""),
        _ => line.Direction switch
        {
            GradientDirection.ToBottom => "to bottom",
            GradientDirection.ToBottomRight => "to bottom right",
            GradientDirection.ToBottomLeft => "to bottom left",
            GradientDirection.ToLeft => "to left",
            GradientDirection.ToTop => "to top",
            GradientDirection.ToTopRight => "to top right",
            GradientDirection.ToTopLeft => "to top left",
            _ => "to right",
        },
    };

    private static string Extent(RadialExtent extent) => extent.Kind switch
    {
        RadialExtentKind.Fraction => $"{Percent(extent.X)} {Percent(extent.Y)}",
        RadialExtentKind.Dp => $"{Px(extent.X)} {Px(extent.Y)}",
        RadialExtentKind.ClosestSide => "closest-side",
        RadialExtentKind.FarthestSide => "farthest-side",
        RadialExtentKind.ClosestCorner => "closest-corner",
        RadialExtentKind.ClosestSideCircle => "circle closest-side",
        RadialExtentKind.FarthestSideCircle => "circle farthest-side",
        RadialExtentKind.ClosestCornerCircle => "circle closest-corner",
        RadialExtentKind.FarthestCornerCircle => "circle farthest-corner",
        _ => "farthest-corner",
    };

    private static string Stops(Gradient gradient, Func<float, float> place)
    {
        var stops = gradient.Sampled(ThemeMode.Light, ContrastLevel.Standard)
            .Select(stop => $"{Css(stop.Color.Resolve(ThemeMode.Light, ContrastLevel.Standard))} {Percent(place(stop.Offset!.Value))}")
            .ToList();
        if (stops.Count == 1) stops.Add(stops[0]);
        return string.Join(", ", stops);
    }

    /// <summary>A translucent stop keeps its alpha: it lies over the cell's colour, as on the other targets.</summary>
    private static string Css(Color color) => color.A == 255
        ? Hex(color)
        : string.Create(CultureInfo.InvariantCulture, $"rgba({color.R}, {color.G}, {color.B}, {color.A / 255.0:0.####})");

    private static string Percent(float fraction) =>
        string.Create(CultureInfo.InvariantCulture, $"{fraction * 100:0.####}%");

    /// <summary>The mean colour of a gradient's stops, premultiplied, each span weighing by its length.</summary>
    private static ColorToken Mean(Gradient gradient)
    {
        var stops = gradient.Resolved;
        var length = stops[^1].Offset!.Value - stops[0].Offset!.Value;
        double red = 0, green = 0, blue = 0, alpha = 0;

        void Add(Color color, double weight)
        {
            var a = color.A / 255.0 * weight;
            red += color.R * a;
            green += color.G * a;
            blue += color.B * a;
            alpha += a;
        }

        Color At(int index) => stops[index].Color.Resolve(ThemeMode.Light, ContrastLevel.Standard);

        if (length <= 0)
            for (var i = 0; i < stops.Count; i++) Add(At(i), 1.0 / stops.Count);
        else
            for (var i = 0; i + 1 < stops.Count; i++)
            {
                var half = (stops[i + 1].Offset!.Value - stops[i].Offset!.Value) / length / 2.0;
                Add(At(i), half);
                Add(At(i + 1), half);
            }

        static byte Channel(double value) => (byte)Math.Clamp(Math.Floor(value + 0.5), 0, 255);
        var mean = alpha <= 0
            ? new Color(0, 0, 0, 0)
            : new Color(Channel(red / alpha), Channel(green / alpha), Channel(blue / alpha), Channel(alpha * 255));
        return new ColorToken(mean);
    }
}
