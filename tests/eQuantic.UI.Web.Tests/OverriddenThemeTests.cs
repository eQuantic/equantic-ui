using eQuantic.UI.Material;
using eQuantic.UI.Primitives;
using FluentAssertions;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// <see cref="AppThemeExtensions.With"/> lays a subtree's records over the theme's values (#2464): a record
/// replaces the one of its type and leaves every other, the theme's own values are forwarded when it is given
/// none, and an override of an override keeps both layers. The members the override declares are held by
/// <c>ThemeSlotsTests.With_DeclaresEveryMemberOfTheTheme</c>; these hold what <c>Values</c> answers.
/// </summary>
public class OverriddenThemeTests
{
    private sealed record Inks(ColorToken Paper);

    private sealed record Type(TypeStyle Lead);

    private sealed record Spacing(float Gutter);

    private static readonly Inks AppInks = new(new ColorToken(Color.White, Color.Black));
    private static readonly Type AppType = new(new TypeStyle(21, 30, FontWeight.Regular, 0, TypeScaling.Linear(1, 1.3f)));

    /// <summary>A theme with values of its own, as an app's theme declares them.</summary>
    private static IAppTheme App() => new ValuedTheme(MaterialTheme.Instance, ThemeValues.Of(AppInks, AppType));

    [Fact]
    public void AnOverrideGivenNoValues_ForwardsTheThemes()
    {
        var theme = App();

        var overridden = theme.With(button: new ButtonTheme { MinWidth = 88 });

        overridden.Values.All.Should().Equal([AppInks, AppType],
            "the override answers the wrapped theme's values, never the interface's empty default");
        overridden.Value<Inks>().Should().BeSameAs(AppInks);
    }

    [Fact]
    public void ARecordGiven_ReplacesTheOneOfItsType_AndLeavesEveryOther()
    {
        var section = AppInks with { Paper = new ColorToken(Color.FromRgb(0xF4, 0xEF, 0xE6)) };

        var overridden = App().With(values: [section]);

        overridden.Value<Inks>().Should().BeSameAs(section);
        overridden.Value<Type>().Should().BeSameAs(AppType, "a record the subtree does not give is the theme's");
        overridden.Values.All.Should().Equal([section, AppType], "the record stands where the one it replaced stood");
        App().Value<Inks>().Should().BeSameAs(AppInks, "the theme beside the subtree keeps its own");
    }

    [Fact]
    public void AThemeOverriddenTwice_KeepsBothLayers()
    {
        var section = AppInks with { Paper = new ColorToken(Color.FromRgb(1, 2, 3)) };
        var gutter = new Spacing(24);

        var inner = App().With(values: [section]);
        var outer = inner.With(values: [gutter]);

        outer.Value<Inks>().Should().BeSameAs(section, "the first layer's record survives the second");
        outer.Value<Spacing>().Should().BeSameAs(gutter);
        outer.Value<Type>().Should().BeSameAs(AppType);
    }

    [Fact]
    public void TheValuesOfAnOverride_AreBuiltOnce()
    {
        var overridden = App().With(values: [new Spacing(8)]);

        overridden.Values.Should().BeSameAs(overridden.Values);
    }

    /// <summary>Material's theme, with the values an app's theme would declare.</summary>
    private sealed class ValuedTheme(IAppTheme inner, ThemeValues values) : IAppTheme
    {
        public ThemeValues Values => values;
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
        public TypeStyle Type(TypeRole role) => inner.Type(role);
        public IReadOnlyList<ShadowSpec> Elevation(int level) => inner.Elevation(level);
        public float Shape(ShapeScale scale) => inner.Shape(scale);
    }
}
