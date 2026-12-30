using eQuantic.UI.Conformance.Tests.Infrastructure;
using Xunit;

namespace eQuantic.UI.Conformance.Tests;

/// <summary>
/// A box's geometry, its place and the correction it makes are decided once, in C#, and the browser runs the same
/// decisions (#2067). Each case drives a <c>CustomScrollView</c> as a realizer does (the viewport, the scroll and the
/// sizes of its boxes reported through the nodes the view builds) and prints what came of it, so the arithmetic of the
/// extents is single precision on both sides over heights no single holds exactly (100.1, 33.3).
/// </summary>
public class SliverToBoxAdapterConformanceTests
{
    private const string Prelude = ConformanceRunner.VocabularyPrelude + " using eQuantic.UI.Components;";

    [SkippableFact]
    public void TheGeometryOfAnUnmeasuredBox_IsTheSameInTheBrowser()
    {
        Skip.IfNot(JsExecutor.IsAvailable, "No JS engine available.");
        ConformanceRunner.AssertVocabularyStatementsSameAsDotNet(
            "var box = new SliverToBoxAdapter(new Spacer()); "
            + "var geometry = box.Layout(new SliverConstraints(100.1f, 0, 400, 650, 400, 250, 400), new SliverContext(null!)); "
            + "return (double)geometry.ScrollExtent + \"|\" + (double)geometry.PaintExtent + \"|\" + geometry.FirstBuilt"
            + " + \"|\" + geometry.LastBuilt;",
            prelude: Prelude);
    }

    /// <summary>A box between two lists, measured, scrolled and measured again: the correction of each report and the
    /// window of the list after the box, above, inside and below what is in view, with and without a pinned header over
    /// the view's start.</summary>
    [SkippableTheory]
    // Above what is read at both reports.
    [InlineData(0, "1000f", "1000f", "100.1f", "133.4f")]
    // At the box's start, and then inside it: nothing is corrected.
    [InlineData(0, "500f", "550f", "100.1f", "133.4f")]
    // The box ends where the view starts, and a fraction of a point before.
    [InlineData(0, "500f", "600.1f", "100.1f", "133.4f")]
    [InlineData(0, "500f", "600f", "100.1f", "133.4f")]
    // Under a pinned header of 40, which the view's start counts.
    [InlineData(40, "0f", "299f", "300f", "333.3f")]
    [InlineData(40, "0f", "300f", "300f", "333.3f")]
    public void TheCorrectionOfABox_IsTheSameInTheBrowser(int header, string first, string then, string height, string grown)
    {
        Skip.IfNot(JsExecutor.IsAvailable, "No JS engine available.");
        var leading = header > 0
            ? $"new SliverPersistentHeader(new Spacer(), {header}, null, true)"
            : "new SliverList(10, i => new Spacer(), 50)";
        ConformanceRunner.AssertVocabularyStatementsSameAsDotNet(
            "var view = new CustomScrollView(new Sliver[] { " + leading + ", new SliverToBoxAdapter(new Spacer()), "
            + "new SliverList(100, i => new Spacer(), 20) }) { Height = 400f }; "
            + "var context = new ComponentContext(null!); "
            + "var scroll = (ScrollView)view.Build(context); "
            + "scroll.OnViewportChanged!(new Size(400, 400)); "
            + $"scroll.OnScrolled!({first}); "
            + "scroll = (ScrollView)view.Build(context); "
            + "((Measured)((Column)scroll.Child).Children[1]).OnChanged(new Size(400, " + height + ")); "
            + "var after = (double)((ScrollView)view.Build(context)).OffsetCorrection; "
            + $"scroll.OnScrolled!({then}); "
            + "scroll = (ScrollView)view.Build(context); "
            + "((Measured)((Column)scroll.Child).Children[1]).OnChanged(new Size(400, " + grown + ")); "
            + "scroll = (ScrollView)view.Build(context); "
            + "var items = (Column)((Column)scroll.Child).Children[2]; "
            + "var before = items.Children[0] is Spacer gap ? (double)gap.FixedLength.Value : -1; "
            + "return after + \"|\" + (double)scroll.OffsetCorrection + \"|\" + before + \"|\" + items.Children.Count;",
            prelude: Prelude);
    }

    /// <summary>Boxes of a group, two of them of one key: each keeps its own number, and the group's spacer is their sum,
    /// added as singles, once the group is out of reach.</summary>
    [SkippableFact]
    public void ThePlacesOfBoxesInAGroup_AreTheSameInTheBrowser()
    {
        Skip.IfNot(JsExecutor.IsAvailable, "No JS engine available.");
        ConformanceRunner.AssertVocabularyStatementsSameAsDotNet(
            "var view = new CustomScrollView(new Sliver[] { new SliverMainAxisGroup(new Sliver[] { "
            + "new SliverToBoxAdapter(new Spacer { Key = \"a\" }), new SliverToBoxAdapter(new Spacer { Key = \"a\" }), "
            + "new SliverToBoxAdapter(new Spacer()) }), new SliverList(100, i => new Spacer(), 20) }) { Height = 400f }; "
            + "var context = new ComponentContext(null!); "
            + "var scroll = (ScrollView)view.Build(context); "
            + "var group = (Column)((Column)scroll.Child).Children[0]; "
            + "var keys = group.Children[0].Key + \",\" + group.Children[1].Key; "
            + "((Measured)group.Children[0]).OnChanged(new Size(400, 100.1f)); "
            + "((Measured)group.Children[1]).OnChanged(new Size(400, 33.3f)); "
            + "((Measured)group.Children[2]).OnChanged(new Size(400, 7.7f)); "
            + "scroll.OnScrolled!(1500f); "
            + "scroll = (ScrollView)view.Build(context); "
            + "var spacer = (Spacer)((Column)((Column)scroll.Child).Children[0]).Children[0]; "
            + "return keys + \"|\" + (double)spacer.FixedLength.Value + \"|\" + (double)scroll.OffsetCorrection;",
            prelude: Prelude);
    }
}
