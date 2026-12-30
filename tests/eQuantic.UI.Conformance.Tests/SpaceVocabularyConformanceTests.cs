using eQuantic.UI.Conformance.Tests.Infrastructure;
using Xunit;

namespace eQuantic.UI.Conformance.Tests;

/// <summary>
/// What a client component does with the spacing vocabulary answers in the browser what it answers in .NET (#2448),
/// executed on both sides. The twin is not a plain value: a literal <c>Space</c> crosses as the bare number it is
/// (<c>[ConversionPassesThrough]</c>), a <c>SpaceScale</c> built by an initializer is built from a config bag, an
/// operator is a static, and a theme an app wrote answers its scale through the interface's default, which is a function of
/// the runtime that must read nothing of the theme. Each group below is a defect the first slice shipped past every
/// test of the twin alone, because none of them transpiled real C# that uses the types.
/// </summary>
public class SpaceVocabularyConformanceTests
{
    /// <summary>An app's theme that states no scale, as the dashboard's <c>SheetGoldenTheme</c> does: its twin asks the default.</summary>
    internal const string Prelude = """
        using System.Collections.Generic;
        using eQuantic.UI.Primitives;

        public sealed class Unstated(IAppTheme inner) : IAppTheme
        {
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
        """;

    /// <summary>The cases of an app's own theme, a CLASS, so they run through the module graph an app's build writes (the
    /// prelude's class is written as a module), which the vocabulary runner does not do.</summary>
    [SkippableTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void AThemeStatesItsScale_AsAComponentReadsIt(bool typeAnnotations)
    {
        Skip.IfNot(JsExecutor.IsAvailable, "No JS engine available.");
        ModuleGraph.AssertSameAsDotNet(Prelude, typeAnnotations,
            // a theme that states no scale answers the default, and asking it does not recurse
            ("an unstated theme's S4", "IAppTheme theme = new Unstated(PhotonTheme.Instance); return theme.Spacing.S4;"),
            ("an unstated theme's scale is the default", "IAppTheme theme = new Unstated(PhotonTheme.Instance); return theme.Spacing == SpaceScale.Default;"),
            ("an unstated theme resolves a step", "IAppTheme theme = new Unstated(PhotonTheme.Instance); return theme.Spacing.Resolve(Space.S4);"),
            // the theme the SDK ships carries its scale, which a component reads as context.Theme.Spacing
            ("Photon's scale is the default", "IAppTheme theme = PhotonTheme.Instance; return theme.Spacing == SpaceScale.Default;"),
            ("Photon resolves a step", "IAppTheme theme = PhotonTheme.Instance; return theme.Spacing.Resolve(Space.S4);"),
            ("a With of nothing keeps the scale", "return PhotonTheme.Instance.With().Spacing == SpaceScale.Default;"),
            ("a With of a grid of six", "return PhotonTheme.Instance.With(spacing: SpaceScale.OnGrid(6)).Spacing.S4;"),
            ("a With over a step", "IAppTheme theme = PhotonTheme.Instance.With(spacing: SpaceScale.OnGrid(6)); return theme.Spacing.Resolve(new Space(SpaceStep.S4, 1));"),
            ("a With over an unstated theme", "IAppTheme theme = new Unstated(PhotonTheme.Instance).With(spacing: SpaceScale.OnGrid(6)); return theme.Spacing.S16;"));
    }

    [SkippableTheory]
    // ---- a literal crosses as the number it is: resolved, held, and compared ----
    [InlineData("return SpaceScale.Default.Resolve(12);")]                                                                           // 12
    [InlineData("return SpaceScale.OnGrid(6).Resolve(Space.S4);")]                                                                   // 16: the const is a literal
    [InlineData("Space distance = 12; return SpaceScale.OnGrid(6).Resolve(distance);")]                                              // 12
    [InlineData("return SpaceScale.OnGrid(6).Resolve(new Space(SpaceStep.S4, 2));")]                                                 // 48
    [InlineData("return default(Space) == 0;")]                                                                                      // true
    [InlineData("Space distance = 12; return distance == 12;")]                                                                      // true
    [InlineData("return new Space(SpaceStep.S4, 1) == 16;")]                                                                         // false: a step is no literal
    [InlineData("return new Space(SpaceStep.S4, 1) == new Space(SpaceStep.S4, 1);")]                                                 // true
    [InlineData("return new Space(SpaceStep.None, 12).IsLiteral;")]                                                                  // true
    [InlineData("return new Space(SpaceStep.S2, 1).IsLiteral;")]                                                                     // false
    public void ALiteralDistance_IsTheNumberItIs(string statements)
    {
        Skip.IfNot(JsExecutor.IsAvailable, "No JS engine available.");
        ConformanceRunner.AssertVocabularyStatementsSameAsDotNet(statements);
    }

    [SkippableTheory]
    // ---- an initializer is a config bag, a with spreads the receiver into one ----
    [InlineData("var scale = new SpaceScale { S4 = 20 }; return scale.S1 + scale.S4;")]                                              // 24
    [InlineData("var scale = new SpaceScale { S1 = 6, S16 = 100 }; return scale.S1 + scale.S2 + scale.S16;")]                        // 114
    [InlineData("var scale = SpaceScale.OnGrid(6) with { S4 = 20 }; return scale.S1 + scale.S4;")]                                   // 26
    [InlineData("var scale = SpaceScale.Default with { S4 = 20 }; return scale == SpaceScale.Default;")]                             // false
    [InlineData("return new SpaceScale() == SpaceScale.Default;")]                                                                   // true
    [InlineData("return new SpaceScale { S4 = 20 }.Resolve(new Space(SpaceStep.S4, 1));")]                                           // 20
    [InlineData("return SpaceScale.OnGrid(6) == (SpaceScale.OnGrid(6) with { S16 = 96 });")]                                         // true
    public void AScaleIsBuiltFromItsInitializer(string statements)
    {
        Skip.IfNot(JsExecutor.IsAvailable, "No JS engine available.");
        ConformanceRunner.AssertVocabularyStatementsSameAsDotNet(statements);
    }

    [SkippableTheory]
    // ---- the operators are the twin's statics, never JavaScript's own, which gives NaN for an object ----
    [InlineData("return SpaceScale.OnGrid(6).Resolve(2 * new Space(SpaceStep.S2, 1));")]                                             // 24
    [InlineData("return SpaceScale.OnGrid(6).Resolve(new Space(SpaceStep.S2, 1) * 3);")]                                             // 36
    [InlineData("return SpaceScale.OnGrid(6).Resolve(-new Space(SpaceStep.S2, 1));")]                                                // -12
    [InlineData("Space distance = 12; return SpaceScale.Default.Resolve(distance * 2);")]                                            // 24
    [InlineData("Space distance = new Space(SpaceStep.S2, 1); distance *= 2; return SpaceScale.Default.Resolve(distance);")]         // 16
    [InlineData("return 2 * new Space(SpaceStep.S2, 1) == new Space(SpaceStep.S2, 2);")]                                             // true
    [InlineData("return -new Space(SpaceStep.S2, 1) == new Space(SpaceStep.S2, -1);")]                                               // true
    public void AnOperatorOfSpace_KeepsItsStep(string statements)
    {
        Skip.IfNot(JsExecutor.IsAvailable, "No JS engine available.");
        ConformanceRunner.AssertVocabularyStatementsSameAsDotNet(statements);
    }

    [SkippableTheory]
    // ---- a struct written with no arguments and an initializer: its twin takes the members by position, and the ones named land on them ----
    [InlineData("return new Space { Step = SpaceStep.S4, Value = 2 } == new Space(SpaceStep.S4, 2);")]                                 // true
    [InlineData("return SpaceScale.OnGrid(6).Resolve(new Space { Step = SpaceStep.S4, Value = 1 });")]                                // 24
    [InlineData("var insets = new ResolvedInsets { Top = 4, Bottom = 6 }; return insets.Start + insets.Vertical;")]                   // 10
    [InlineData("var insets = new EdgeInsets { Bottom = 4 }; return insets.Start + insets.Bottom;")]                                  // 4
    // ---- a with keeps what it does not name ----
    [InlineData("return (new Space(SpaceStep.S4, 1) with { Value = 3 }) == new Space(SpaceStep.S4, 3);")]                             // true
    [InlineData("var insets = new ResolvedInsets(1, 2, 3, 4) with { Top = 10 }; return insets.Horizontal + insets.Vertical;")]        // 18
    // ---- what a target knows, which has no parameters and is built from the config itself ----
    [InlineData("var at = new LayoutMetrics { WindowWidth = 640 }; return at.WindowWidth;")]                                          // 640
    [InlineData("return new LayoutMetrics().WindowWidth is null;")]                                                                   // true
    [InlineData("return SpaceScale.Default.Resolve(new Space(SpaceStep.S4, 1), new LayoutMetrics { WindowWidth = 640 });")]          // 16
    public void AStructOfTheVocabulary_IsBuiltFromTheMembersItsInitializerNames(string statements)
    {
        Skip.IfNot(JsExecutor.IsAvailable, "No JS engine available.");
        ConformanceRunner.AssertVocabularyStatementsSameAsDotNet(statements);
    }

    /// <summary>A step that is no rung throws what .NET throws, so a client's <c>catch</c> of it takes it.</summary>
    [SkippableTheory]
    [InlineData("try { SpaceScale.Default.Of(SpaceStep.None); return \"answered\"; } catch (ArgumentOutOfRangeException refused) { return refused.ParamName; }")]
    [InlineData("try { SpaceScale.Default.Of(SpaceStep.None); return \"answered\"; } catch (ArgumentOutOfRangeException refused) { return refused.Message; }")]
    public void AStepThatIsNoRung_ThrowsWhatDotNetThrows(string statements)
    {
        Skip.IfNot(JsExecutor.IsAvailable, "No JS engine available.");
        ConformanceRunner.AssertVocabularyStatementsSameAsDotNetExceptTheHostsNewline(
            statements, "an ArgumentOutOfRangeException writes its actual value after Environment.NewLine");
    }
}
