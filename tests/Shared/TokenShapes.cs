using eQuantic.UI.Primitives;

namespace eQuantic.UI.Tests;

/// <summary>
/// The six shapes a <see cref="ColorToken"/> takes at the three contrast levels (#2480, design.md "Measured", 5), one
/// list for the tests of the three writers that cross a token: <c>EqJson</c>, the theme's JSON and the runtime's
/// generated design system. Each is written and read back equal, and only the last three carry a Medium pair of
/// their own, which is the rule the writers share: a More pair when the token differs from Standard at either level,
/// a Medium pair when that is not its More pair.
/// </summary>
public static class TokenShapes
{
    private static readonly Color A = Color.FromRgb(0x5F, 0x6B, 0x7A);
    private static readonly Color B = Color.FromRgb(0xAC, 0xB7, 0xC5);
    private static readonly Color C = Color.FromRgb(0x47, 0x52, 0x61);
    private static readonly Color D = Color.FromRgb(0xC5, 0xD1, 0xDF);
    private static readonly Color E = Color.FromRgb(0x2A, 0x30, 0x38);
    private static readonly Color F = Color.FromRgb(0xE8, 0xEE, 0xF4);

    /// <summary>A shape's name, its token, whether it is written with a More pair, and with a Medium pair.</summary>
    public readonly record struct Shape(string Name, ColorToken Token, bool WritesMore, bool WritesMedium)
    {
        public override string ToString() => Name;
    }

    public static IReadOnlyList<Shape> All { get; } =
    [
        new("flat", new ColorToken(A, B), false, false),
        new("states only More", new ColorToken(A, B).WithMore(E, F), true, false),
        new("states only Medium", new ColorToken(A, B).WithMedium(C, D), true, false),
        new("states both", new ColorToken(A, B).WithMedium(C, D).WithMore(E, F), true, true),
        new("steps up at More alone", new ColorToken(A, B).WithMedium(A, B).WithMore(E, F), true, true),
        new("has its More pair back at Standard", new ColorToken(A, B).WithMedium(C, D).WithMore(A, B), true, true),
    ];

    /// <summary>The shapes as xUnit theory rows.</summary>
    public static IEnumerable<object[]> Rows() => All.Select(shape => new object[] { shape });
}
