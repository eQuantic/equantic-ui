using System.Reflection;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Conformance.Tests.Infrastructure;

/// <summary>
/// The C# of a value of a vocabulary type, with every member a page can set set to something its default is not, so a
/// theory over the vocabulary reads what each type holds: built by its widest constructor, the members that constructor
/// takes no parameter for set by an initializer. A value's own members are filled too, down to <see cref="Depth"/>.
/// </summary>
internal static class VocabularySample
{
    /// <summary>How far a value within a value is filled: its own members, and theirs. Past it a member is left null, or
    /// its type's default, since a style holds the styles of its states.</summary>
    private const int Depth = 2;

    /// <summary>The types whose constructor refuses a value of the right type, or that no public one builds.</summary>
    private static readonly Dictionary<Type, string> Built = new()
    {
        [typeof(BoxConstraints)] = "new BoxConstraints(1.5f, 20.25f, 3, 4.5f)",
        [typeof(TileLength)] = "TileLength.Fraction(0.3f)",
        [typeof(RadialExtent)] = "RadialExtent.Dp(12.5f, 7.1f)",
        [typeof(WebContent)] = "WebContent.Document(\"<p>a</p>\")",
        [typeof(ThemeColor)] = "new ThemeColor(null, ColorRole.OnBase, Variant.Info, null, 0.08f)",
        // A shape takes one colour for each it paints with.
        [typeof(ThemeBrush)] = "new ThemeBrush(new LinearGradient(new GradientLine(), new GradientStop[] { new GradientStop(new ColorToken(Color.White), 0.25f), new GradientStop(new ColorToken(Color.White), null) }), "
            + "new ThemeColor[] { new ThemeColor(null, ColorRole.OnBase, Variant.Info, null, 0.08f), default(ThemeColor) }, 0.35f)",
        // Where a border sits, and whether it is drawn over its box, are stated of four sides alike.
        [typeof(Border)] = "new Border(1.5f, new ColorToken(Color.White), BorderLine.Dashed) { Align = BorderAlign.Center, Overlay = true }",
        [typeof(ThemeBorder)] = "new ThemeBorder(1.5f, new ThemeColor(null, ColorRole.OnBase, Variant.Info, null, 0.08f), BorderLine.Dashed) { Align = BorderAlign.Center, Overlay = true }",
        [typeof(TypeScaling)] = "TypeScaling.Linear(0.3f, 1.15f)",
        [typeof(TypeScale)] = "TypeScale.Proportional(1.3f)",
        [typeof(FontFile)] = "new FontFile(\"App\", \"fonts/a.ttf\", 100, 900, true)",
        [typeof(LinearOpacityGradient)] = "new LinearOpacityGradient(45.5f, new OpacityStop[] { new OpacityStop(0, 1), new OpacityStop(1, 0.2f) })",
        [typeof(DataPalette)] = $"new DataPalette(new ColorToken[] {{ {string.Join(", ", Enumerable.Repeat("new ColorToken(Color.White)", DataPalette.SeriesCeiling))} }}, "
            + "new ColorToken[] { new ColorToken(Color.White), new ColorToken(Color.White) }, DataPalette.Default.Diverging, new ColorToken(Color.White), DataPalette.Default.Status)",
        [typeof(RadialOpacityGradient)] = "new RadialOpacityGradient(new Point(0.5f, 0.25f), RadialExtent.ClosestSide, new OpacityStop[] { new OpacityStop(0, 1), new OpacityStop(1, 0.2f) })",
    };

    /// <summary>The members whose accessor refuses a value of the right type.</summary>
    private static readonly Dictionary<(Type Type, string Member), string> Set = new()
    {
        [(typeof(BoxStyle), nameof(BoxStyle.Collapsed))] = "new StyleDiff { Opacity = 0.5f }",
        [(typeof(ContentStyle), nameof(ContentStyle.IconSize))] = "20",
        // A tile is sized by a fit or by its lengths, and its constructor takes the lengths.
        [(typeof(DrawingPattern), nameof(DrawingPattern.Fit))] = "null",
        [(typeof(ImagePattern), nameof(ImagePattern.Fit))] = "null",
        [(typeof(VectorShape), nameof(VectorShape.Hover))] = "new StyleDiff { Opacity = 0.5f }",
    };

    /// <summary>A value of the type built from the arguments its constructor requires and nothing else.</summary>
    public static string Required(Type type)
    {
        if (Built.TryGetValue(type, out var built)) return built;
        var narrowest = type.GetConstructors().OrderBy(constructor => constructor.GetParameters().Count(parameter => !parameter.IsOptional)).FirstOrDefault();
        var arguments = (narrowest?.GetParameters() ?? []).Where(parameter => !parameter.IsOptional).Select((parameter, at) => Of(parameter.ParameterType, at, 1));
        var required = type.GetProperties().Where(property => property.IsDefined(typeof(System.Runtime.CompilerServices.RequiredMemberAttribute)))
            .Select((property, at) => $"{property.Name} = {Of(property.PropertyType, at, 1)}").ToList();
        return $"new {type.Name}({string.Join(", ", arguments)})" + (required.Count == 0 ? "" : $" {{ {string.Join(", ", required)} }}");
    }

    public static string Of(Type type, int seed = 0, int depth = 0)
    {
        var real = Nullable.GetUnderlyingType(type);
        if (real is not null) return depth > Depth ? "null" : Of(real, seed, depth);
        if (type == typeof(float)) return Fraction(seed) + "f";
        if (type == typeof(double)) return Precise(seed);
        if (type == typeof(byte)) return $"(byte){seed * 53 % 256}";
        if (type == typeof(int)) return $"{Whole + seed}";
        if (type == typeof(bool)) return seed % 2 == 0 ? "true" : "false";
        if (type == typeof(string)) return $"\"s{seed}\"";
        if (type.IsEnum) return Member(type, seed);
        if (type == typeof(Action)) return "() => { }";
        if (type.IsArray) return Items(type.GetElementType()!, seed, depth);
        if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(IReadOnlyList<>))
            return Items(type.GetGenericArguments()[0], seed, depth);
        if (type.Assembly != typeof(VisualNode).Assembly)
            throw new InvalidOperationException($"{nameof(VocabularySample)} has no sample of a {type}. Add one, so the member is executed on both sides.");
        // A pattern refuses to be built with no drawing, and a box a tile with no size, however deep they are.
        if (depth > Depth && type == typeof(VectorDrawing)) return "new VectorDrawing(0, 0, 8, 8, new VectorShape[0])";
        if (depth > Depth && type == typeof(TileLength)) return Built[type];
        if (depth > Depth) return type.IsValueType ? $"default({type.Name})" : "null!";
        // A closed hierarchy's base is one of its kinds, the first by name.
        if (type.IsAbstract)
            type = type.Assembly.GetExportedTypes().Where(kind => !kind.IsAbstract && kind.IsSubclassOf(type)).OrderBy(kind => kind.Name, StringComparer.Ordinal).First();
        return Built.TryGetValue(type, out var built) ? built : Construction(type, seed, depth);
    }

    private static string Construction(Type type, int seed, int depth)
    {
        var parameters = type.GetConstructors().OrderByDescending(constructor => constructor.GetParameters().Length)
            .FirstOrDefault()?.GetParameters() ?? [];
        var arguments = parameters.Select((parameter, at) => Of(parameter.ParameterType, seed + at, depth + 1));
        var taken = parameters.Select(parameter => parameter.Name!).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var set = type.GetProperties(BindingFlags.Instance | BindingFlags.Public)
            .Where(property => property.SetMethod is { IsPublic: true } && property.GetIndexParameters().Length == 0 && !taken.Contains(property.Name))
            .Select((property, at) => $"{property.Name} = "
                + (Set.TryGetValue((type, property.Name), out var value) ? value : Of(property.PropertyType, seed + parameters.Length + at, depth + 1)))
            .ToList();
        return $"new {type.Name}({string.Join(", ", arguments)})" + (set.Count == 0 ? "" : $" {{ {string.Join(", ", set)} }}");
    }

    private static string Items(Type element, int seed, int depth) =>
        $"new {Keyword(element)}[] {{ {Of(element, seed, depth + 1)}, {Of(element, seed + 1, depth + 1)} }}";

    /// <summary>A member of an enum, never its first where it has another; of a <c>[Flags]</c> one, two of its flags.</summary>
    private static string Member(Type type, int seed)
    {
        var names = Enum.GetNames(type);
        if (!type.IsDefined(typeof(FlagsAttribute), inherit: false))
            return $"{type.Name}.{names[names.Length == 1 ? 0 : 1 + seed % (names.Length - 1)]}";
        var flags = names.Where(name => Convert.ToInt64(Enum.Parse(type, name)) is > 0 and var value && (value & (value - 1)) == 0).ToList();
        return $"{type.Name}.{flags[seed % flags.Count]} | {type.Name}.{flags[(seed + 1) % flags.Count]}";
    }

    /// <summary>The first whole number a single does not hold, so an <c>int</c> written as a single writes another.</summary>
    private const int Whole = (1 << 24) + 1;

    /// <summary>A fraction a single holds only nearly, so a <c>float</c> written as a double writes more digits.</summary>
    private static string Fraction(int seed) =>
        (seed % 9 / 10.0 + 0.05).ToString("0.00", System.Globalization.CultureInfo.InvariantCulture);

    /// <summary>A fraction with more digits than a single holds, so a <c>double</c> written as a single writes fewer.</summary>
    private static string Precise(int seed) => Fraction(seed) + "3456789012";

    private static string Keyword(Type type) => type == typeof(string) ? "string" : type == typeof(byte) ? "byte" : type.Name;
}
