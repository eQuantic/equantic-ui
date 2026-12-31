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
    [InlineData("var insets = new EdgeInsets { Bottom = 4 }.Resolve(SpaceScale.Default); return insets.Start + insets.Bottom;")]      // 4
    [InlineData("return new EdgeInsets { Start = new Space(SpaceStep.S4, 1), Bottom = 4 } == new EdgeInsets(new Space(SpaceStep.S4, 1), 0, 0, 4);")] // true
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

    [SkippableTheory]
    // ---- insets resolve on the scale they are handed, each side on its own ----
    [InlineData("return EdgeInsets.All(Space.S4).Resolve(SpaceScale.OnGrid(6)).Horizontal;")]                                         // 32: the const is a literal
    [InlineData("return EdgeInsets.All(new Space(SpaceStep.S4, 1)).Resolve(SpaceScale.OnGrid(6)).Vertical;")]                         // 48
    [InlineData("return EdgeInsets.Symmetric(new Space(SpaceStep.S2, 2), 3).Resolve(SpaceScale.OnGrid(6)).Horizontal;")]             // 48
    [InlineData("var at = new EdgeInsets(1, new Space(SpaceStep.S1, 1), 2, 4).Resolve(SpaceScale.OnGrid(6)); return at.Start + \"|\" + at.Top + \"|\" + at.End + \"|\" + at.Bottom;")] // 1|6|2|4
    [InlineData("return EdgeInsets.Zero.Resolve(SpaceScale.OnGrid(6)) == new ResolvedInsets(0, 0, 0, 0);")]                          // true
    // ---- a side is the Space it was given, whatever way it was given ----
    [InlineData("return EdgeInsets.All(16) == new EdgeInsets(16, 16, 16, 16);")]                                                     // true
    [InlineData("return EdgeInsets.All(new Space(SpaceStep.S4, 1)) == EdgeInsets.All(16);")]                                         // false
    [InlineData("return EdgeInsets.All(16).Start == 16;")]                                                                           // true
    [InlineData("return EdgeInsets.All(16).Start.Value;")]                                                                           // 16
    [InlineData("var insets = EdgeInsets.All(16) with { Top = 4 }; return insets.Top == 4 && insets.Top.IsLiteral;")]                // true
    [InlineData("var insets = EdgeInsets.All(16) with { Top = new Space(SpaceStep.S2, 1) }; return insets.Resolve(SpaceScale.OnGrid(6)).Vertical;")] // 28
    public void Insets_ResolveOnTheScaleTheyAreHanded(string statements)
    {
        Skip.IfNot(JsExecutor.IsAvailable, "No JS engine available.");
        ConformanceRunner.AssertVocabularyStatementsSameAsDotNet(statements);
    }

    [SkippableTheory]
    // ---- a node's distance reads the same on both sides: a Space, whatever it was built from ----
    [InlineData("return new Row(gap: 8).Gap == 8;")]                                                                                 // true
    [InlineData("return new Row(gap: Space.S3).Gap.Value;")]                                                                         // 12
    [InlineData("return new Row(gap: new Space(SpaceStep.S4, 2)).Gap == new Space(SpaceStep.S4, 2);")]                               // true
    [InlineData("return new Column().Gap == default;")]                                                                              // true
    [InlineData("return new Column().RunGap is null;")]                                                                              // true
    [InlineData("return new Column(runGap: 6).RunGap == 6;")]                                                                        // true
    [InlineData("return new Row(padding: EdgeInsets.All(8)).Padding.Start == 8;")]                                                   // true
    [InlineData("return new Row(gap: 8) { Gap = 10 }.Gap == 10;")]                                                                   // true
    [InlineData("return Spacer.Fixed(24).FixedLength == 24;")]                                                                       // true
    [InlineData("return new Spacer().FixedLength == 0;")]                                                                            // true
    [InlineData("return new Spacer { FixedLength = 6 }.FixedLength.Value;")]                                                         // 6
    [InlineData("return new Grid([GridTrack.Flex(1)], gap: 8, rowGap: 4).RowGap == 4;")]                                             // true
    [InlineData("return new Grid([GridTrack.Flex(1)], gap: 8).RowGap is null;")]                                                     // true
    [InlineData("return new Positioned(new Column(), top: 4).Top == 4;")]                                                            // true
    [InlineData("return new Positioned(new Column(), top: 4).Start is null;")]                                                       // true
    [InlineData("return new Positioned(new Column()) { End = 5 }.End == 5;")]                                                        // true
    [InlineData("return new Pinned(new Column(), 40).Offset == 40;")]                                                                // true
    [InlineData("return new Pinned(new Column()).Offset.IsLiteral;")]                                                                // true
    [InlineData("return new Anchored(new Column(), new Column()).Gap == Space.S1;")]                                                 // true
    [InlineData("return new Anchored(new Column(), new Column(), gap: 9).Gap == 9;")]                                                // true
    [InlineData("return new SafeArea(new Column()) { Extra = EdgeInsets.All(6) }.Extra.Top == 6;")]                                  // true
    public void ADistanceOfANode_IsASpace_WhateverItWasBuiltFrom(string statements)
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
