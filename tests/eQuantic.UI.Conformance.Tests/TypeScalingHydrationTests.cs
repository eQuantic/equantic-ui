using eQuantic.UI.Conformance.Tests.Infrastructure;
using eQuantic.UI.Primitives;
using eQuantic.UI.Web;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Conformance.Tests;

/// <summary>
/// A theme that states Apple's Body by stops crosses to the browser as data and the served runtime rebuilds it before
/// hydration (#343): the style the browser holds scales as the one the server built, at each of the twelve text sizes, in
/// the size and the line box, and its scaling is equal to the server's. A role stated by stops that hydrated as the
/// platform's curve would be set in one size by the server's markup and another by the first render.
/// </summary>
public class TypeScalingHydrationTests
{
    private static readonly float[] Factors = [14f / 17, 15f / 17, 16f / 17, 1f, 19f / 17, 21f / 17, 23f / 17, 28f / 17, 33f / 17, 40f / 17, 47f / 17, 53f / 17];

    private static TypeStyle Body()
    {
        float[] sizes = [14, 15, 16, 17, 19, 21, 23, 28, 33, 40, 47, 53];
        float[] lines = [19, 20, 21, 22, 24, 26, 29, 34, 40, 48, 56, 62];
        return new TypeStyle(17, 22, FontWeight.Regular, 0,
            TypeScaling.Stops(Factors.Select((factor, i) => new TypeStop(factor, sizes[i], lines[i])).ToArray()));
    }

    [SkippableFact]
    public void AppleBodyByStops_ScalesAfterHydrationAsItDidOnTheServer()
    {
        Skip.IfNot(JsExecutor.IsAvailable, "No JS engine available.");
        var theme = new Staged(PhotonTheme.Instance, Body());
        var js = $$"""
            const theme = materializeTheme({{ThemeBridge.SerializeJson(theme)}});
            const style = theme.type('bodyL');
            const factors = {{System.Text.Json.JsonSerializer.Serialize(Factors)}};
            const rows = factors.map((factor) => {
              const scale = TypeScale.proportional(factor);
              return style.scaledSize(scale) + '/' + style.scaledLineHeight(scale);
            });
            console.log(style.scaling.kind + '|' + style.scaling.table.length + '|' + rows.join(','));
            """;

        var answered = JsExecutor.Run(ConformanceRunner.ImportOfWhatItNames(js) + js).Trim();

        var body = theme.Type(TypeRole.BodyL);
        var expected = string.Join(',', Factors.Select(factor => FormattableString.Invariant(
            $"{body.ScaledSize(TypeScale.Proportional(factor))}/{body.ScaledLineHeight(TypeScale.Proportional(factor))}")));
        answered.Should().Be($"stops|12|{expected}");
    }

    /// <summary>Photon's theme with Apple's Body states for the body role.</summary>
    private sealed class Staged(IAppTheme inner, TypeStyle body) : IAppTheme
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
        public TypeStyle Type(TypeRole role) => role == TypeRole.BodyL ? body : inner.Type(role);
        public IReadOnlyList<ShadowSpec> Elevation(int level) => inner.Elevation(level);
        public float Shape(ShapeScale scale) => inner.Shape(scale);
    }
}
