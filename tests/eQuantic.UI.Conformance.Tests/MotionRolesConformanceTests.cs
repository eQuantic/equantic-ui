using eQuantic.UI.Conformance.Tests.Infrastructure;
using Xunit;

namespace eQuantic.UI.Conformance.Tests;

/// <summary>
/// The roles a theme states (<c>MotionRoles</c>, #1561), read, built and changed in browser code as in .NET: a record made
/// by an initializer, copied by <c>with</c>, compared by its members, and read from a theme an app wrote.
/// </summary>
public class MotionRolesConformanceTests
{
    /// <summary>The app's theme that states nothing, and the same one stating its flight in a member named as its type is.</summary>
    private static readonly string Prelude = SpaceVocabularyConformanceTests.Prelude + "\n"
        + SpaceVocabularyConformanceTests.Prelude.Replace("using eQuantic.UI.Primitives;", "").Replace("using System.Collections.Generic;", "")
            .Replace("class Unstated(IAppTheme inner) : IAppTheme\n{",
                "class Slow(IAppTheme inner) : IAppTheme\n{\n    public MotionRoles MotionRoles => new() { Flight = new MotionSpec(500, Curve.Standard) };");

    [SkippableTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void AThemeStatesItsRoles_AsAComponentReadsThem(bool typeAnnotations)
    {
        Skip.IfNot(JsExecutor.IsAvailable, "No JS engine available.");
        ModuleGraph.AssertSameAsDotNet(Prelude, typeAnnotations,
            ("a theme that states none", "IAppTheme theme = new Unstated(PhotonTheme.Instance); return theme.MotionRoles == MotionRoles.Default;"),
            ("a theme that states its flight", "IAppTheme theme = new Slow(PhotonTheme.Instance); return theme.MotionRoles.Flight.DurationMs;"),
            ("one role changed over it", "IAppTheme theme = new Slow(PhotonTheme.Instance); return theme.With(motion: theme.MotionRoles with { Flight = Motion.Exit }).MotionRoles.Flight.DurationMs;"),
            ("another family overridden over it", "IAppTheme theme = new Slow(PhotonTheme.Instance); return theme.With(button: new ButtonTheme { MinWidth = 88 }).MotionRoles.Flight.DurationMs;"),
            ("roles laid over a theme that states none", "return new Unstated(PhotonTheme.Instance).With(motion: new MotionRoles { Flight = Motion.Press }).MotionRoles.Flight.DurationMs;"),
            ("a With of nothing", "return PhotonTheme.Instance.With().MotionRoles == MotionRoles.Default;"));
    }

    [SkippableTheory]
    [InlineData("return MotionRoles.Default.Flight.DurationMs;")]
    [InlineData("return new MotionRoles().Flight == Motion.Flight;")]
    [InlineData("return new MotionRoles { Flight = new MotionSpec(500, Curve.Standard) }.Flight.DurationMs;")]
    [InlineData("return (MotionRoles.Default with { Flight = Motion.Press }).Flight.DurationMs;")]
    [InlineData("return new MotionRoles() == MotionRoles.Default;")]
    [InlineData("return new MotionRoles { Flight = new MotionSpec(300, new Curve(0.2f, 0f, 0f, 1f)) } == MotionRoles.Default;")]
    [InlineData("return new MotionRoles { Flight = Motion.Enter } == MotionRoles.Default;")]
    public void TheRolesAreARecord(string statements)
    {
        Skip.IfNot(JsExecutor.IsAvailable, "No JS engine available.");
        ConformanceRunner.AssertVocabularyStatementsSameAsDotNet(statements);
    }
}
