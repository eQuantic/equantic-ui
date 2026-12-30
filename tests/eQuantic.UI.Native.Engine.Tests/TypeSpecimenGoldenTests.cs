using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Engine;
using eQuantic.UI.Native.Engine.Reference;
using eQuantic.UI.Native.Engine.Tests.Golden;
using eQuantic.UI.Native.Testing;
using eQuantic.UI.Primitives;
using FluentAssertions;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// The catalog's type specimen (every role of the scale, one line each) at the person's text sizes (#343): a golden at a factor
/// of 1, 1.3 and 53/17 under Photon's theme, each looked at, and the same screen under a theme that states Apple's Body, Large
/// Title and Caption 2 by stops, each text measured at its table's size and line box. The web draws the same specimen in
/// <c>TypeScaleInTheBrowserTests</c>, whose Chrome measures each role's computed box against the same answer.
/// </summary>
public class TypeSpecimenGoldenTests
{
    private const float Width = 420;

    private static VisualNode Specimen(IAppTheme theme)
    {
        var column = new Column(gap: 4) { Padding = EdgeInsets.All(8), Width = SizeValue.Fill };
        foreach (var role in Enum.GetValues<TypeRole>())
            column.Add(new Text("Hamburgefonstiv", role, maxLines: 1, color: theme.TextPrimary));
        return column;
    }

    /// <summary>The height Photon lays the specimen out in, so the surface holds it whole.</summary>
    private static int HeightAt(IAppTheme theme, float factor)
    {
        using var tester = new PhotonTester(theme, width: Width, height: 2000, typeScale: factor);
        tester.Pump(Specimen(theme));
        return (int)Math.Ceiling(tester.Root.Bounds.Height);
    }

    private static void Render(IAppTheme theme, float factor, string golden)
    {
        var height = HeightAt(theme, factor);
        var settings = TestSettings.Light with { TypeScale = TypeScale.Proportional(factor) };
        using var backend = new ReferenceBackend();
        using var surface = backend.CreateSurface((int)Width, height);
        var host = new PhotonHost(Specimen(theme), theme, settings, Width, height);
        var builder = new DisplayListBuilder();
        host.RenderFrame(builder);
        backend.Render(builder.Build(), surface);

        GoldenImage.Match(surface, golden);
    }

    [Theory]
    [InlineData(1f, "type-specimen-photon-1")]
    [InlineData(1.3f, "type-specimen-photon-1-3")]
    [InlineData(53f / 17, "type-specimen-photon-ax5")]
    public void ThePhotonSpecimen_IsDrawnAtEachTextSize(float factor, string golden) => Render(PhotonTheme.Instance, factor, golden);

    [Fact]
    public void TheSpecimenGrows_WithTheTextSize()
    {
        HeightAt(PhotonTheme.Instance, 1.3f).Should().BeGreaterThan(HeightAt(PhotonTheme.Instance, 1f));
        HeightAt(PhotonTheme.Instance, 53f / 17).Should().BeGreaterThan(HeightAt(PhotonTheme.Instance, 1.3f));
    }

    private static readonly float[] AppleFactors = [14f / 17, 15f / 17, 16f / 17, 1f, 19f / 17, 21f / 17, 23f / 17, 28f / 17, 33f / 17, 40f / 17, 47f / 17, 53f / 17];

    private static TypeStyle Table(float size, float line, float[] sizes, float[] lines) => new(size, line, FontWeight.Regular, 0,
        TypeScaling.Stops(AppleFactors.Select((factor, i) => new TypeStop(factor, sizes[i], lines[i])).ToArray()));

    /// <summary>Photon's theme with Apple's three tables on three roles.</summary>
    private static IAppTheme Apple() => new Recut(PhotonTheme.Instance, new Dictionary<TypeRole, TypeStyle>
    {
        [TypeRole.BodyL] = Table(17, 22, [14, 15, 16, 17, 19, 21, 23, 28, 33, 40, 47, 53], [19, 20, 21, 22, 24, 26, 29, 34, 40, 48, 56, 62]),
        [TypeRole.Display] = Table(34, 41, [31, 32, 33, 34, 36, 38, 40, 44, 48, 52, 56, 60], [38, 39, 40, 41, 43, 46, 48, 52, 57, 61, 66, 70]),
        [TypeRole.Caption] = Table(11, 13, [11, 11, 11, 11, 13, 15, 17, 20, 24, 29, 34, 40], [13, 13, 13, 13, 18, 20, 22, 25, 30, 35, 41, 48]),
    });

    [Theory]
    [InlineData(TypeRole.BodyL, 62f)]
    [InlineData(TypeRole.Display, 70f)]
    [InlineData(TypeRole.Caption, 48f)]
    public void AppleTables_AreEachTextsLineBoxAtTheLargestTextSize(TypeRole role, float lineBox)
    {
        using var tester = new PhotonTester(Apple(), width: Width, typeScale: 53f / 17);
        tester.Pump(new Text("Hamburgefonstiv", role, maxLines: 1));

        tester.Root.Bounds.Height.Should().BeApproximately(lineBox, 0.001f, $"{role} by its table at AX5");
    }

    [Fact]
    public void TheAppleSpecimen_IsDrawnAtTheLargestTextSize() => Render(Apple(), 53f / 17, "type-specimen-apple-ax5");

    private sealed class Recut(IAppTheme inner, Dictionary<TypeRole, TypeStyle> roles) : IAppTheme
    {
        public FontFamily? TextFamily => inner.TextFamily;
        public FontFamily? MonoFamily => inner.MonoFamily;
        public ColorToken Background => inner.Background;
        public ColorToken Surface => inner.Surface;
        public ColorToken SurfaceSubtle => inner.SurfaceSubtle;
        public ColorToken SurfaceHighlight => inner.SurfaceHighlight;
        public ColorToken Border => inner.Border;
        public ColorToken BorderStrong => inner.BorderStrong;
        public ColorToken TextPrimary => inner.TextPrimary;
        public ColorToken TextSecondary => inner.TextSecondary;
        public ColorToken TextMuted => inner.TextMuted;
        public ColorToken TextInverse => inner.TextInverse;
        public ColorToken FocusRing => inner.FocusRing;
        public ColorToken LinkColor => inner.LinkColor;
        public ColorToken Scrim => inner.Scrim;
        public float DisabledOpacity => inner.DisabledOpacity;
        public VariantColors Colors(Variant variant) => inner.Colors(variant);
        public TypeStyle Type(TypeRole role) => roles.TryGetValue(role, out var style) ? style : inner.Type(role);
        public IReadOnlyList<ShadowSpec> Elevation(int level) => inner.Elevation(level);
        public float Shape(ShapeScale scale) => inner.Shape(scale);
    }
}
