using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// A theme over part of a screen states its own spacing scale, and Photon's measure resolves a step against the NEAREST
/// one (#2448): the visitor reads the scale of the theme in effect where the node stands, puts the outer one back after a
/// section, and starts a root measured on its own from the theme where it stands. No member of the vocabulary takes a
/// <see cref="Space"/> yet, so each case places a custom layout whose delegate asks the visitor, in the pass, what a step
/// is where it stands: the same question every gap, padding and inset of a later slice asks.
/// </summary>
public class SubtreeThemeSpacingTests
{
    private static readonly IAppTheme App = PhotonTheme.Instance;
    private static readonly IAppTheme Six = App.With(spacing: SpaceScale.OnGrid(6));
    private static readonly IAppTheme Eight = App.With(spacing: SpaceScale.OnGrid(8));

    private static readonly Space S4 = new(SpaceStep.S4, 1);

    /// <summary>What a step is, and what a literal is, where the probe stands, read from the pass that measures it.</summary>
    private sealed record Seen(string Where, SpaceScale Scale, float Step, float Literal);

    /// <summary>A layout of no children that tells <paramref name="seen"/> what the measure resolves where it stands.</summary>
    private sealed class Probe(string where, LayoutContext context, List<Seen> seen) : MultiChildLayoutDelegate
    {
        public override Size Layout(BoxConstraints constraints)
        {
            var visitor = context.MeasurePass;
            seen.Add(new Seen(where, visitor.Spacing, visitor.Resolve(S4), visitor.Resolve(12)));
            return new Size(10, 10);
        }
    }

    /// <summary>
    /// What each probe saw, by where it stands. A flex pass may measure a child more than once, so a probe may speak more than
    /// once, and it must say the same each time: a name that saw two scales is the failure, not a quirk of the pass.
    /// </summary>
    private static Dictionary<string, Seen> Measure(IAppTheme host, Func<Func<string, VisualNode>, VisualNode> tree)
    {
        var seen = new List<Seen>();
        var context = new LayoutContext(host, ApproximateTextMeasurer.Instance);
        var root = tree(where => new CustomMultiChildLayout(new Probe(where, context, seen)));
        LayoutEngine.Layout(root, 400, 600, context);
        foreach (var group in seen.GroupBy(entry => entry.Where))
            group.Distinct().Should().ContainSingle($"{group.Key} is measured under one scale, however often");
        return seen.GroupBy(entry => entry.Where).ToDictionary(group => group.Key, group => group.First());
    }

    private static Column Column(params VisualNode[] children)
    {
        var column = new Column(gap: Space.S2);
        foreach (var child in children) column.Add(child);
        return column;
    }

    [Fact]
    public void AStep_IsTheHostThemesRung_WhereNoSectionStands_AndALiteralIsItself()
    {
        var seen = Measure(App, probe => Column(probe("root")));

        seen.Should().ContainSingle().Which.Value.Should().Be(new Seen("root", SpaceScale.Default, 16, 12));
    }

    [Fact]
    public void ASection_ResolvesAStepOnItsOwnGrid_AndItsSiblingOutsideKeepsTheHosts()
    {
        var seen = Measure(App, probe => Column(probe("before"), new Theme(Six, probe("inside")), probe("after")));

        seen.Values.Should().BeEquivalentTo(new[]
        {
            new Seen("before", SpaceScale.Default, 16, 12),
            new Seen("inside", SpaceScale.OnGrid(6), 24, 12),
            new Seen("after", SpaceScale.Default, 16, 12),
        });
    }

    /// <summary>
    /// The likeliest wrong fix: the host's theme, or a global, read for every node. A page on a 6-grid holding a section on
    /// the default grid resolves the section's step to 16 and the page's to 24.
    /// </summary>
    [Fact]
    public void ASectionOnTheDefaultGrid_InAHostOnAnother_ResolvesToTheDefault()
    {
        var seen = Measure(Six, probe => Column(probe("page"), new Theme(App, probe("section"))));

        seen.Values.Should().BeEquivalentTo(new[]
        {
            new Seen("page", SpaceScale.OnGrid(6), 24, 12),
            new Seen("section", SpaceScale.Default, 16, 12),
        });
    }

    [Fact]
    public void NestedSections_TakeTheNearest_AndTheOuterOneComesBackAfterEach()
    {
        var seen = Measure(App, probe => new Theme(Six, Column(
            probe("six"),
            new Theme(Eight, Column(probe("eight"), new Theme(App, probe("app")), probe("eight again"))),
            probe("six again"))));

        seen.ToDictionary(entry => entry.Key, entry => entry.Value.Step).Should().BeEquivalentTo(new Dictionary<string, float>
        {
            ["six"] = 24, ["eight"] = 32, ["app"] = 16, ["eight again"] = 32, ["six again"] = 24,
        });
    }

    /// <summary>A measure that throws leaves the scale where it was: the section is put back on the way out.</summary>
    [Fact]
    public void AThrowInsideASection_PutsTheOuterScaleBack()
    {
        var context = new LayoutContext(App, ApproximateTextMeasurer.Instance);
        var layout = new CustomMultiChildLayout(new Throwing());

        var measure = () => LayoutEngine.Layout(new Theme(Six, layout), 400, 600, context);

        measure.Should().Throw<InvalidOperationException>();
        context.MeasurePass.Spacing.Should().Be(SpaceScale.Default);
    }

    private sealed class Throwing : MultiChildLayoutDelegate
    {
        public override Size Layout(BoxConstraints constraints) => throw new InvalidOperationException("measured");
    }
}
