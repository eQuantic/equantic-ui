using eQuantic.UI.Primitives;

namespace eQuantic.UI.Tests;

/// <summary>
/// A value for each type the style vocabulary holds, that differs from the value the stage gives it (#2527). The
/// candidates come in order, and the stage takes the first its member accepts: a size refuses
/// a zero, and a tile's fit refuses a tile with lengths. A realizer is asked with each candidate in turn until one
/// draws differently, so a sample that happens to change nothing (a minimum under the size the box already has) cannot
/// report a member as undrawn.
/// <para>
/// A type with no sample fails naming the type and the member's path, which is the question to answer when the
/// vocabulary grows. The types here are the ones a member is set to WHOLE (a number, a colour, a size, a face); every
/// other value of the vocabulary is descended into by <see cref="StyleSurface"/>, member by member.
/// </para>
/// </summary>
internal static class StyleSample
{
    /// <summary>Two colours with distinct legs, so a sample differs in every mode and from every colour of the stage.</summary>
    private static readonly ColorToken[] Colors =
    [
        new(Color.FromRgb(0xE0, 0x20, 0x80), Color.FromRgb(0x20, 0xE0, 0x80)),
        new(Color.FromRgb(0x10, 0xA0, 0xF0), Color.FromRgb(0xF0, 0xA0, 0x10)),
    ];

    /// <summary>The colours a sample takes, for a census that states a colour of its own through another type (a
    /// <see cref="ThemeColor"/> that is a literal), so that one value of the suite names every colour it moves to.</summary>
    public static IReadOnlyList<ColorToken> Tokens => Colors;

    private static readonly VectorDrawing Mark = new(0, 0, 24, 24,
        [new VectorShape("M2 12 L12 2 L22 12 L12 22 Z", new VectorPaint(VectorPaintKind.Solid, Color.FromRgb(0x30, 0x90, 0x30)))]);

    private static readonly Type[] Whole =
    [
        typeof(bool), typeof(byte), typeof(int), typeof(long), typeof(float), typeof(double), typeof(string),
        typeof(ColorToken), typeof(Color), typeof(SizeValue), typeof(Space), typeof(TileLength), typeof(FontFamily), typeof(VectorDrawing),
        typeof(IconGlyph), typeof(ImageSource), typeof(GradientLine), typeof(RadialExtent), typeof(TypeScaling),
    ];

    /// <summary>A gradient's line in each of its forms: toward each side and corner, at an angle and between two
    /// points.</summary>
    private static readonly object[] Lines =
    [
        .. Enum.GetValues<GradientDirection>().Select(direction => (object)(GradientLine)direction),
        GradientLine.Angle(30),
        GradientLine.Between(new Point(0.1f, 0.2f), new Point(0.7f, 0.9f)),
    ];

    /// <summary>A radial gradient's size in each of its forms.</summary>
    private static readonly object[] Extents =
    [
        RadialExtent.ClosestSide, RadialExtent.FarthestSide, RadialExtent.ClosestCorner, RadialExtent.FarthestCorner,
        RadialExtent.ClosestSideCircle, RadialExtent.FarthestSideCircle, RadialExtent.ClosestCornerCircle,
        RadialExtent.FarthestCornerCircle, RadialExtent.Fraction(0.3f, 0.6f), RadialExtent.Dp(40, 70),
    ];

    /// <summary>The values a type is asked at, one path each: an enum's, and the forms of a value only its factories make.
    /// Null for a type asked once.</summary>
    public static IReadOnlyList<object>? Cases(Type type)
    {
        if (type.IsEnum) return Enum.GetValues(type).Cast<object>().ToList();
        if (type == typeof(GradientLine)) return Lines;
        return type == typeof(RadialExtent) ? Extents : null;
    }

    /// <summary>A case as a path names it.</summary>
    public static string Label(object value) => value switch
    {
        GradientLine { Kind: GradientLineKind.Angle } line => $"Angle{line.Degrees}",
        GradientLine { Kind: GradientLineKind.Between } => nameof(GradientLineKind.Between),
        GradientLine line => line.Direction.ToString(),
        RadialExtent extent => extent.Kind.ToString(),
        _ => value.ToString()!,
    };

    /// <summary>True for a type a member is set to whole: an enum, or a type with a sample here.</summary>
    public static bool IsWhole(Type type)
    {
        var core = Nullable.GetUnderlyingType(type) ?? type;
        return core.IsEnum || Whole.Contains(core);
    }

    /// <summary>
    /// The candidates for <paramref name="path"/>, each different from <paramref name="stage"/>, the value the stage
    /// gives it. A path asked at an enum's value has that value as its only candidate.
    /// </summary>
    /// <exception cref="InvalidOperationException">The path's type has no sample.</exception>
    public static IEnumerable<object?> For(StylePath path, object? stage)
    {
        if (path.Value is not null) return [path.Value];
        var candidates = Of(path.Last.Reached, stage, path).Where(candidate => !Equals(candidate, stage)).ToList();
        if (candidates.Count == 0)
            throw new InvalidOperationException(
                $"{path.Name}: a member of type {path.Leaf.Name} has no sample that differs from the stage's ({stage ?? "null"}).");
        return candidates;
    }

    private static IEnumerable<object?> Of(Type type, object? stage, StylePath path)
    {
        var core = Nullable.GetUnderlyingType(type) ?? type;
        if (core == typeof(bool)) return [!(stage is true)];
        if (core == typeof(int)) return Numbers(stage is int i ? i : 0).Select(n => (object?)(int)Math.Round(n)).Distinct();
        if (core == typeof(long)) return Numbers(stage is long l ? l : 0).Select(n => (object?)(long)Math.Round(n)).Distinct();
        if (core == typeof(byte)) return Numbers(stage is byte b ? b : 0).Where(n => n is >= 0 and <= 255).Select(n => (object?)(byte)n).Distinct();
        if (core == typeof(float)) return Numbers(stage is float f ? f : 0).Select(n => (object?)(float)n);
        if (core == typeof(double)) return Numbers(stage is double d ? d : 0).Select(n => (object?)n);
        // A word, and an absolute address, for a string a target takes only as one (a link in an email).
        if (core == typeof(string)) return [stage is string { Length: > 0 } s ? s + "-sample" : "sample", "https://sample.example/"];
        // How a style grows: a growth and a ceiling that no role of a theme states, then none at all. A table of stops
        // is no candidate here, since its stop at a factor of 1 is the style's own size and a sample is handed the style's.
        if (core == typeof(TypeScaling)) return [TypeScaling.Linear(0.5f, 1.5f), TypeScaling.Fixed, TypeScaling.Platform];
        if (core == typeof(ColorToken)) return Colors.Cast<object?>();
        if (core == typeof(Color)) return Colors.Select(token => (object?)token.Light);
        if (core == typeof(SizeValue))
        {
            var at = stage is SizeValue { Kind: SizeKind.Fixed } fixedSize ? fixedSize.Value : 0;
            return [.. Numbers(at).Where(n => n > 0).Select(n => (object?)SizeValue.Fixed((float)n)), SizeValue.Fill, SizeValue.Hug];
        }
        // A distance is one value however it is written: numbers around the stage's, then a step, which no scale of the
        // stage's draws at the same length.
        if (core == typeof(Space))
            return [.. Numbers(stage is Space { IsLiteral: true } literal ? literal.Value : 0).Select(n => (object?)(Space)(float)n),
                new Space(SpaceStep.S8, 1)];
        if (core == typeof(TileLength))
        {
            var at = stage is TileLength { IsAuto: false, IsFraction: false } length ? length.Value : 0;
            return [.. Numbers(at).Where(n => n > 0).Select(n => (object?)(TileLength)(float)n), TileLength.Fraction(0.5f)];
        }
        if (core == typeof(FontFamily)) return [new FontFamily("Sample Face"), new FontFamily("Other Face")];
        // A part's shadow (#2482): a literal colour of the sample's own, so the census names where it lands.
        if (core == typeof(ThemeShadow))
            return [new ThemeShadow(0, 4, 8, 0, Colors[0]), new ThemeShadow(2, 2, 4, 1, Colors[1])];
        if (core == typeof(VectorDrawing)) return [Mark];
        if (core == typeof(IconGlyph)) return [new IconGlyph("diamond", "M2 12 L12 2 L22 12 L12 22 Z")];
        // A picture is set whole: its address and the size it states go together (#682).
        if (core == typeof(ImageSource))
            return [new ImageSource("https://sample.example/photo.png", 64, 40), new ImageSource("https://sample.example/other.png", 32, 20)];
        if (StyleSurface.ElementOf(core) == typeof(Brush))
            // The layers of a layered brush: one of each other kind, which a layered brush takes apart.
            return
            [
                new Brush[]
                {
                    Brush.Solid(Colors[0]), Brush.Linear(GradientDirection.ToBottom, Colors[0], Colors[1]),
                    Brush.Radial(Colors[1], Colors[0]), new GridPattern(10, Colors[1]), new DrawingPattern(Mark, 13),
                    new ImagePattern("img/sample.png", 14, 14),
                },
            ];
        if (StyleSurface.ElementOf(core) is { } element)
        {
            // A list of whole values: the stage's, one longer.
            var held = stage is System.Collections.IEnumerable items ? items.Cast<object?>().ToList() : [];
            var more = Of(element, held.LastOrDefault(), path).First();
            var list = Array.CreateInstance(element, held.Count + 1);
            for (var i = 0; i < held.Count; i++) list.SetValue(held[i], i);
            list.SetValue(more, held.Count);
            return [list];
        }

        throw new InvalidOperationException(
            $"{path.Name}: a member of type {core.Name} has no sample here. Add one to StyleSample, or make the type a "
            + "value of the vocabulary with members the suite can descend into.");
    }

    /// <summary>Numbers around <paramref name="at"/>: doubled, halved, a step up, a long step up, and small constants.</summary>
    private static IEnumerable<double> Numbers(double at)
    {
        var all = new List<double>();
        if (at != 0) all.AddRange([at * 2, at / 2]);
        all.AddRange([at + 4, at + 48, at + 0.25, 16, 32, 1, 0.5, 2, 0]);
        return all.Distinct().Where(n => n != at);
    }
}
