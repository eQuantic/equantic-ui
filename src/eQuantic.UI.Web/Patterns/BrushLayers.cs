using System.Text;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Web;

/// <summary>
/// What each kind of <see cref="Brush"/> writes into a CSS background (#1937, #2528): its layers, as entries of
/// the seven <c>background-*</c> lists. A colour is an image of one colour, a gradient its CSS function (or, for a
/// line between two points on a diagonal, an SVG image), a grid two hard-stop gradients, a tile one image. The
/// state is the layer's number among the fill's layers that are not one colour, which names the custom properties
/// of an image that varies by mode or contrast. The runtime's twin is <c>brushLayers</c> in lowering/styles.ts.
/// </summary>
/// <param name="theme">The theme a drawing tile reads its ink from.</param>
/// <param name="variants">Where an image that varies puts one custom property per variant.</param>
/// <param name="prefix">The custom properties' letter: <c>p</c> for a box's own fill, <c>s</c> for a state's, whose
/// images must not read the fill's.</param>
/// <param name="bordered">Whether the box draws a border, under which CSS would start a gradient again unless it
/// is laid in the border box.</param>
internal sealed class BrushLayers(IAppTheme theme, Dictionary<string, string> variants, string prefix, bool bordered)
    : IBrushVisitor<int, IEnumerable<BackgroundLayer>>
{
    private static readonly (ThemeMode Mode, ContrastLevel Contrast)[] Legs =
    [
        (ThemeMode.Light, ContrastLevel.Standard), (ThemeMode.Light, ContrastLevel.More),
        (ThemeMode.Dark, ContrastLevel.Standard), (ThemeMode.Dark, ContrastLevel.More),
    ];

    public IEnumerable<BackgroundLayer> Visit(SolidBrush brush, int index)
    {
        yield return new BackgroundLayer(ColorImage(TokenCss.Value(brush.Color)), Clip: Area(brush.ClipTo));
    }

    /// <summary>A colour as an image, which is how a layer of one colour stacks above another.</summary>
    internal static string ColorImage(string color) => $"linear-gradient({color}, {color})";

    public IEnumerable<BackgroundLayer> Visit(LinearGradient gradient, int index)
    {
        var line = gradient.Line;
        if (line.Kind == GradientLineKind.Between && line.Start.X != line.End.X && line.Start.Y != line.End.Y)
            return [Gradient(gradient, Varying(index, (mode, contrast) => Picture(gradient, mode, contrast))) with { Size = "100% 100%" }];

        var written = line.Kind == GradientLineKind.Between ? AlongAxis(gradient) : Stops(gradient);
        return [Gradient(gradient, $"linear-gradient({Toward(line)}, {written})")];
    }

    public IEnumerable<BackgroundLayer> Visit(RadialGradient gradient, int index) =>
    [
        Gradient(gradient, $"radial-gradient({OpacityGradientCss.Extent(gradient.Extent)} at "
            + $"{Fraction(gradient.Center.X)} {Fraction(gradient.Center.Y)}, {Stops(gradient)})"),
    ];

    public IEnumerable<BackgroundLayer> Visit(GridPattern pattern, int index)
    {
        var color = TokenCss.Value(pattern.Color);
        var line = TokenCss.Px(pattern.LineWidth);
        var cell = TokenCss.Px(pattern.Cell);
        foreach (var direction in (string[])["to right", "to bottom"])
            yield return new BackgroundLayer(
                $"linear-gradient({direction}, {color} {line}, transparent {line})",
                Size: $"{cell} {cell}",
                Origin: Area(pattern.Area),
                Clip: Area(pattern.ClipTo),
                Attachment: Attachment(pattern.Attachment));
    }

    public IEnumerable<BackgroundLayer> Visit(DrawingPattern pattern, int index)
    {
        var tint = pattern.Tint ?? theme.TextPrimary;
        // One document per colour: artwork painted in its own colours states none, and is one image.
        var documents = new Dictionary<Color, string>();
        string Image(ThemeMode mode, ContrastLevel contrast)
        {
            var color = DrawingElements.Inherits(pattern.Artwork) ? tint.Resolve(mode, contrast) : default;
            if (!documents.TryGetValue(color, out var url))
                documents[color] = url = DataUrl.Css(DataUrl.Svg(SvgMarkup.Of(TileArtwork.Document(pattern, color))));
            return url;
        }
        yield return Tile(pattern, Varying(index, Image));
    }

    public IEnumerable<BackgroundLayer> Visit(ImagePattern pattern, int index) =>
        [Tile(pattern, Varying(index, (mode, _) =>
            DataUrl.Css(mode == ThemeMode.Dark && pattern.DarkSource is { } dark ? dark : pattern.Source)))];

    /// <summary>The layers of a layered brush, the last first: CSS paints the first image on top.</summary>
    public IEnumerable<BackgroundLayer> Visit(LayeredBrush brush, int index) =>
        brush.Layers.Reverse().SelectMany(layer => layer.Accept(this, index));

    /// <summary>A gradient's layer: its image, laid in its area and clipped to <see cref="Brush.ClipTo"/>.</summary>
    private BackgroundLayer Gradient(Gradient gradient, string image) => new(
        image,
        Origin: gradient.Area == BoxArea.Border ? bordered ? "border-box" : BackgroundLayer.DefaultOrigin : Area(gradient.Area),
        Clip: Area(gradient.ClipTo));

    /// <summary>The line of a linear gradient as CSS names it: a side or a corner, or an angle. A line between two
    /// points on one axis is the side it runs toward.</summary>
    private static string Toward(GradientLine line) => line.Kind switch
    {
        GradientLineKind.Angle => $"{TokenCss.Number(line.Degrees)}deg",
        GradientLineKind.Between => line.Start.Y == line.End.Y
            ? line.End.X > line.Start.X ? "to right" : "to left"
            : line.End.Y > line.Start.Y ? "to bottom" : "to top",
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

    /// <summary>A gradient's stops as written, each offset as a percentage: what CSS resolves as
    /// <see cref="Primitives.Gradient.Resolved"/> does. One stop is written twice, a form every browser draws.</summary>
    private static string Stops(Gradient gradient)
    {
        var stops = gradient.Stops.Select(stop => stop.Offset is { } offset
            ? $"{TokenCss.Value(stop.Color)} {Fraction(offset)}"
            : TokenCss.Value(stop.Color)).ToList();
        if (stops.Count == 1) stops.Add(stops[0]);
        return string.Join(", ", stops);
    }

    /// <summary>The stops of a line between two points on one axis, placed on the side the line runs toward: each
    /// resolved offset is moved onto the fraction of the box it stands at.</summary>
    private static string AlongAxis(LinearGradient gradient)
    {
        var line = gradient.Line;
        var horizontal = line.Start.Y == line.End.Y;
        var (start, end) = horizontal ? (line.Start.X, line.End.X) : (line.Start.Y, line.End.Y);
        // Toward the left or the top, CSS measures from the far edge.
        if (end < start) (start, end) = (1 - start, 1 - end);
        var stops = gradient.Resolved.Select(stop =>
            $"{TokenCss.Value(stop.Color)} {Fraction(start + stop.Offset!.Value * (end - start))}").ToList();
        if (stops.Count == 1) stops.Add(stops[0]);
        return string.Join(", ", stops);
    }

    /// <summary>
    /// A line between two points on a diagonal, which no CSS function states, as an SVG image with no size of its
    /// own: <c>userSpaceOnUse</c> with the points in percent resolves them against the box, so a colour is the same
    /// along each line perpendicular to the gradient's, in pixels. An SVG mixes its stops straight, so the stops are
    /// those a straight mix draws the premultiplied one with (<see cref="Straight"/>).
    /// </summary>
    private static string Picture(LinearGradient gradient, ThemeMode mode, ContrastLevel contrast)
    {
        var line = gradient.Line;
        var stops = gradient.Sampled(mode, contrast);
        // An SVG clamps offsets to 0..1: the line is drawn as far as the furthest stop, the offsets moved onto it.
        var first = Math.Min(0.0, stops[0].Offset!.Value);
        var last = Math.Max(1.0, stops[^1].Offset!.Value);
        var span = last - first;
        string At(float from, float to, double offset) => TokenCss.Number((float)((from + (to - from) * offset) * 100)) + "%";

        var svg = new StringBuilder("<svg xmlns=\"http://www.w3.org/2000/svg\"><linearGradient id=\"g\" gradientUnits=\"userSpaceOnUse\"")
            .Append(" x1=\"").Append(At(line.Start.X, line.End.X, first))
            .Append("\" y1=\"").Append(At(line.Start.Y, line.End.Y, first))
            .Append("\" x2=\"").Append(At(line.Start.X, line.End.X, last))
            .Append("\" y2=\"").Append(At(line.Start.Y, line.End.Y, last))
            .Append("\">");
        foreach (var (offset, color) in Straight(stops, mode, contrast))
        {
            svg.Append("<stop offset=\"").Append(TokenCss.Number((float)((offset - first) / span)))
                .Append("\" stop-color=\"").Append(TokenCss.Hex(color with { A = 255 })).Append('"');
            if (color.A != 255) svg.Append(" stop-opacity=\"").Append(TokenCss.Number((float)(color.A / 255.0))).Append('"');
            svg.Append("/>");
        }
        svg.Append("</linearGradient><rect width=\"100%\" height=\"100%\" fill=\"url(#g)\"/></svg>");
        return DataUrl.Css(DataUrl.Svg(svg.ToString()));
    }

    /// <summary>
    /// The points a straight mix draws the premultiplied one with, within half a level of 255: a fully transparent
    /// end takes the other end's colour, which is the premultiplied mix exactly, and a span between two colours of
    /// two alphas is halved until it is close enough.
    /// </summary>
    private static List<(double Offset, Color Color)> Straight(IReadOnlyList<GradientStop> stops, ThemeMode mode, ContrastLevel contrast)
    {
        var points = new List<(double, Color)>();
        for (var i = 0; i + 1 < stops.Count; i++)
        {
            var from = stops[i].Color.Resolve(mode, contrast);
            var to = stops[i + 1].Color.Resolve(mode, contrast);
            if (from.A == 0 && to.A > 0) from = to with { A = 0 };
            if (to.A == 0 && from.A > 0) to = from with { A = 0 };
            var (a, b) = ((double)stops[i].Offset!.Value, (double)stops[i + 1].Offset!.Value);
            if (points.Count == 0 || points[^1] != (a, from)) points.Add((a, from));
            if (from.A != to.A && from with { A = 0 } != to with { A = 0 })
                Halve(points, (a, b), (from, to), 0, 1, 6);
            points.Add((b, to));
        }
        if (points.Count == 0)
        {
            var only = stops[0].Color.Resolve(mode, contrast);
            points.Add((stops[0].Offset!.Value, only));
            points.Add((stops[0].Offset!.Value, only));
        }
        return points;
    }

    /// <summary>Adds the points inside the part of a span from <paramref name="t0"/> to <paramref name="t1"/> until a
    /// straight mix between neighbours is within half a level of the premultiplied one at the middle.</summary>
    private static void Halve(List<(double, Color)> points, (double From, double To) span, (Color From, Color To) ends,
        double t0, double t1, int depth)
    {
        var middle = (t0 + t1) / 2;
        var (low, high, exact) = (Premultiplied(ends, t0), Premultiplied(ends, t1), Premultiplied(ends, middle));
        if (depth == 0 || (Close(low.R, high.R, exact.R) && Close(low.G, high.G, exact.G) && Close(low.B, high.B, exact.B)))
            return;
        Halve(points, span, ends, t0, middle, depth - 1);
        points.Add((span.From + (span.To - span.From) * middle, exact));
        Halve(points, span, ends, middle, t1, depth - 1);
    }

    private static bool Close(byte low, byte high, byte exact) => Math.Abs((low + high) / 2.0 - exact) <= 0.5;

    private static Color Premultiplied((Color From, Color To) ends, double t)
    {
        var (from, to) = ends;
        var fromAlpha = from.A / 255.0;
        var toAlpha = to.A / 255.0;
        var alpha = fromAlpha + (toAlpha - fromAlpha) * t;
        var byteAlpha = (byte)Math.Floor(from.A + (to.A - from.A) * t + 0.5);
        if (alpha <= 0) return new Color(0, 0, 0, byteAlpha);
        byte Channel(byte a, byte b) =>
            (byte)Math.Clamp(Math.Floor((a * fromAlpha + (b * toAlpha - a * fromAlpha) * t) / alpha + 0.5), 0, 255);
        return new Color(Channel(from.R, to.R), Channel(from.G, to.G), Channel(from.B, to.B), byteAlpha);
    }

    /// <summary>A fraction as a CSS percentage, to the four decimals a gradient's numbers take.</summary>
    private static string Fraction(float fraction) => $"{TokenCss.Number(fraction * 100)}%";

    private static BackgroundLayer Tile(ArtworkPattern pattern, string image) => new(
        image,
        Size: pattern.Fit switch
        {
            ImageFit.Contain => "contain",
            ImageFit.Cover => "cover",
            ImageFit.Stretch => "100% 100%",
            _ => $"{Length(pattern.Width)} {Length(pattern.Height)}",
        },
        Repeat: pattern.HorizontalRepeat == pattern.VerticalRepeat
            ? Repeat(pattern.HorizontalRepeat)
            : $"{Repeat(pattern.HorizontalRepeat)} {Repeat(pattern.VerticalRepeat)}",
        Position: $"{Position(pattern.Anchor.X, pattern.Offset.X)} {Position(pattern.Anchor.Y, pattern.Offset.Y)}",
        Origin: Area(pattern.Area),
        Clip: Area(pattern.ClipTo),
        Attachment: Attachment(pattern.Attachment));

    /// <summary>
    /// The layer's image, written directly when it is the same in every mode and contrast. When it
    /// varies, each variant is a custom property of the element that is valid only while the theme's
    /// toggles on <c>:root</c> select it (<c>var(--eq-on-dark)</c> is empty in dark and
    /// guaranteed-invalid in light), and the layer reads them through nested fallbacks: the palette's
    /// own decision picks the artwork, live, with no render (<see cref="ThemeStylesheet"/>).
    /// </summary>
    private string Varying(int index, Func<ThemeMode, ContrastLevel, string> image)
    {
        var images = Legs.Select(leg => image(leg.Mode, leg.Contrast)).ToArray();
        var byMode = images[0] != images[2] || images[1] != images[3];
        var byContrast = images[0] != images[1] || images[2] != images[3];
        if (!byMode && !byContrast) return images[0];

        var names = new List<string>(4);
        for (var leg = 0; leg < Legs.Length; leg++)
        {
            var (mode, contrast) = Legs[leg];
            if ((!byMode && mode == ThemeMode.Dark) || (!byContrast && contrast == ContrastLevel.More)) continue;
            var light = mode == ThemeMode.Light;
            var standard = contrast == ContrastLevel.Standard;
            var name = $"--eq-{prefix}{index}-{(byMode ? light ? "l" : "d" : "")}{(byContrast ? standard ? "s" : "m" : "")}";
            var toggles = (byMode ? $"var(--eq-on-{(light ? "light" : "dark")}) " : "")
                + (byContrast ? $"var(--eq-on-{(standard ? "std" : "more")}) " : "");
            variants[name] = toggles + images[leg];
            names.Add(name);
        }
        var chain = $"var({names[^1]})";
        for (var i = names.Count - 2; i >= 0; i--) chain = $"var({names[i]}, {chain})";
        return chain;
    }

    private static string Length(TileLength length) =>
        length.IsAuto ? "auto" : length.IsFraction ? TokenCss.Percent(length.Value) : TokenCss.Px(length.Value);

    private static string Position(float anchor, float offset) => offset switch
    {
        0 => TokenCss.Percent(anchor),
        > 0 => $"calc({TokenCss.Percent(anchor)} + {TokenCss.Px(offset)})",
        _ => $"calc({TokenCss.Percent(anchor)} - {TokenCss.Px(-offset)})",
    };

    private static string Repeat(TileRepeat repeat) => repeat switch
    {
        TileRepeat.Once => "no-repeat",
        TileRepeat.Spaced => "space",
        TileRepeat.Fitted => "round",
        _ => "repeat",
    };

    internal static string Area(BoxArea area) => area switch
    {
        BoxArea.Border => "border-box",
        BoxArea.Content => "content-box",
        _ => "padding-box",
    };

    private static string Attachment(TileAttachment attachment) =>
        attachment == TileAttachment.Window ? "fixed" : "scroll";
}
