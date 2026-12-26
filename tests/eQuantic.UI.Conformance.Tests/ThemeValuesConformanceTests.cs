using eQuantic.UI.Conformance.Tests.Infrastructure;
using Xunit;

namespace eQuantic.UI.Conformance.Tests;

/// <summary>
/// A theme's own values read on both sides (#2464): a component reads two members of a record the theme carries,
/// a subtree reads the record a <c>With</c> laid over, and the set answers a record by its exact type, as eqc lowers
/// each read with the record's full name and its twin. The browser's theme here is built in the browser, so every
/// record is found by its class; the one the server writes into the page is revived by its name
/// (<see cref="ThemeValuesCrossingTests"/>).
/// </summary>
public class ThemeValuesConformanceTests
{
    private const string Source = """
        using eQuantic.UI.Primitives;

        public sealed record Inks
        {
            public ColorToken Forest { get; init; } = new(Color.FromRgb(0x1B, 0x5E, 0x4B), Color.FromRgb(0x9C, 0xCB, 0xAB));
            public ColorToken Paper { get; init; } = new ColorToken(Color.FromRgb(0xFF, 0xFF, 0xFF), Color.FromRgb(0x1C, 0x17, 0x15))
                .WithMore(Color.FromRgb(0xFA, 0xFA, 0xFA), Color.FromRgb(0x00, 0x00, 0x00));
            public float Gap { get; init; } = 12;
        }

        public sealed record Marks(string Label, int Weight);

        public record struct Tint(int Shade);

        public sealed record Derived : Base;

        public record Base
        {
            public string Name { get; init; } = "base";
        }

        public static class Palette
        {
            public sealed record Shade(string Name, float Alpha);
        }

        public sealed class Swatch : StatelessComponent
        {
            public static string Says(ComponentContext context)
            {
                var inks = context.Theme.Value<Inks>();
                return inks.Forest.Light.G + "|" + inks.Paper.Dark.R + "|" + inks.Paper.MoreLight.R + "|" + inks.Gap;
            }

            public override VisualNode Build(ComponentContext context) => new Text(Says(context), TypeRole.BodyM);
        }

        public static class Themes
        {
            public static IAppTheme Inked() => PhotonTheme.Instance.With(values: [new Inks(), new Marks("m", 3)]);

            public static string Read(IAppTheme theme) => Swatch.Says(new ComponentContext(theme));

            public static string Refusal(System.Func<ThemeValues> build)
            {
                try { return build().All.Count.ToString(); }
                catch (System.ArgumentException e) { return e.ParamName + "|" + e.Message; }
            }

            public static string Missing(IAppTheme theme)
            {
                try { return theme.Value<Inks>().Gap.ToString(); }
                catch (System.InvalidOperationException) { return "refused"; }
            }
        }
        """;

    private static readonly (string Name, string Statements)[] Cases =
    [
        ("a component reads two members of the record its theme carries", "return Themes.Read(Themes.Inked());"),
        ("a subtree reads the record a With laid over, and the theme beside it its own",
            "var theme = Themes.Inked(); var section = theme.With(values: [new Inks { Gap = 4, Paper = new ColorToken(Color.FromRgb(1, 2, 3)) }]);"
            + " return Themes.Read(section) + \"/\" + Themes.Read(theme);"),
        ("a record the subtree did not lay over is the same under both",
            "var theme = Themes.Inked(); var section = theme.With(values: [new Inks { Gap = 4 }]);"
            + " return ReferenceEquals(section.Value<Marks>(), theme.Value<Marks>()) + \"|\" + section.Value<Marks>().Label;"),
        ("a second read answers the same instance", "var theme = Themes.Inked(); return ReferenceEquals(theme.Value<Inks>(), theme.Value<Inks>());"),
        ("the extension called as the static it is", "return AppThemeExtensions.Value<Marks>(Themes.Inked()).Weight;"),
        ("a conditional read", "IAppTheme? theme = Themes.Inked(); return theme?.Value<Marks>().Label;"),
        ("a theme without the record refuses the read", "return Themes.Missing(PhotonTheme.Instance);"),
        ("the set answers null for a record it does not hold", "return ThemeValues.Of(new Marks(\"m\", 1)).Get<Inks>() == null;"),
        ("the set answers a record by its exact type, never by a base", "var values = ThemeValues.Of(new Derived()); return (values.Get<Base>() == null) + \"|\" + values.Get<Derived>()?.Name;"),
        ("a nested record", "return ThemeValues.Of(new Palette.Shade(\"s\", 0.5f)).Get<Palette.Shade>()?.Alpha;"),
        ("the set's With replaces the record of its type and keeps the rest",
            "var values = ThemeValues.Of(new Marks(\"a\", 1), new Inks()).With(new Marks(\"b\", 2));"
            + " return values.All.Count + \"|\" + values.Get<Marks>()?.Label + \"|\" + values.Get<Inks>()?.Gap;"),
        ("two records of one type are refused by the name C# gave it", "return Themes.Refusal(() => ThemeValues.Of(new Marks(\"a\", 1), new Marks(\"b\", 2)));"),
        ("a nested record given twice", "return Themes.Refusal(() => ThemeValues.None.With(new Palette.Shade(\"a\", 1), new Palette.Shade(\"b\", 2)));"),
        ("a struct is a value type", "return Themes.Refusal(() => ThemeValues.Of(new Tint(1)));"),
        ("a struct beside a record", "return Themes.Refusal(() => ThemeValues.None.With(new Marks(\"a\", 1), new Tint(1)));"),
    ];

    [SkippableTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void ARecordOfTheTheme_ReadsAsOnDotNet(bool typeAnnotations) =>
        ModuleGraph.AssertSameAsDotNet(Source, typeAnnotations, Cases);
}
