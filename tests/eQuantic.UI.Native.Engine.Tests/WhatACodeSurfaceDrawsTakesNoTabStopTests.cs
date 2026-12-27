using eQuantic.UI.Components;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Primitives;
using eQuantic.UI.Testing;
using eQuantic.UI.Web;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// What a code surface draws is no Tab stop, on every target (#2434). The drawing is the field's own text, hidden from a
/// reader, who hears it as the field's value, so a fold's placeholder drawn in it ("23 unchanged lines") was a stop a
/// reader is told is not there: axe's <c>aria-hidden-focus</c> on the dashboard's <c>/diff</c>. A pointer still opens
/// the fold, and the keyboard reaches what it hides through the field, as the caret opens a fold it moves into.
/// </summary>
public class WhatACodeSurfaceDrawsTakesNoTabStopTests
{
    private static readonly IAppTheme Theme = PhotonTheme.Instance;

    /// <summary>Forty lines with one changed in the middle: a fold either side of it, on each side of the diff.</summary>
    private static CodeDiff Diff()
    {
        static string Lines(Func<int, string> line) => string.Join("\n", Enumerable.Range(0, 40).Select(line));
        return new CodeDiff(Lines(i => $"line {i}"), Lines(i => i == 20 ? "changed" : $"line {i}"), "plaintext");
    }

    private static bool TakesFocus(HtmlNode node) =>
        node.Attributes.TryGetValue("tabindex", out var index) && index is not null
            ? int.Parse(index) >= 0
            : node.Tag is "button" or "input" or "select" or "textarea" || (node.Tag == "a" && node.Attributes.ContainsKey("href"));

    /// <summary>Every element under an <c>aria-hidden</c> one that still takes the keyboard.</summary>
    private static List<HtmlNode> HiddenStops(HtmlNode node, bool hidden = false)
    {
        hidden |= node.Attributes.TryGetValue("aria-hidden", out var value) && value == "true";
        var found = new List<HtmlNode>();
        if (hidden && TakesFocus(node)) found.Add(node);
        foreach (var child in node.Children) found.AddRange(HiddenStops(child, hidden));
        return found;
    }

    [Fact]
    public void OnTheWeb_NothingTheReaderIsToldIsNotThere_TakesTheKeyboard()
    {
        using var tester = new ComponentTester(Theme);
        tester.Pump(Diff());

        tester.Html.Should().Contain("aria-hidden=\"true\"", "the drawing is hidden from a reader");
        HiddenStops(tester.Root).Should().BeEmpty();
    }

    [Fact]
    public void OnTheWeb_TheFoldsAreStillDrawnToBePressed()
    {
        using var tester = new ComponentTester(Theme);
        tester.Pump(Diff());

        tester.Html.Should().Contain("tabindex=\"-1\"", "a fold's placeholder keeps its press, out of the Tab order");
    }

    [Fact]
    public void OnPhoton_TheStopsAreTheTwoSidesAndTheirControls_NoFoldOfTheDrawing()
    {
        var host = new PhotonHost(Diff(), Theme, TestSettings.Light, 900, 700);
        host.RenderFrame(new DisplayListBuilder());
        var frame = host.RenderFrame(new DisplayListBuilder());

        var code = frame.FocusStops.Where(stop => stop.Code is not null).Select(stop => stop.Bounds).ToList();
        bool InTheText(Rect bounds) =>
            code.Any(side => side.Contains(new Point(bounds.X + bounds.Width / 2, bounds.Y + bounds.Height / 2)));

        code.Should().HaveCount(2, "each side of the diff is a field");
        frame.FocusStops.Where(stop => stop.Code is null && InTheText(stop.Bounds))
            .Should().BeEmpty("a stop drawn inside a field's text is one its reader is told is not there");
        frame.HitRegions.Where(region => InTheText(region.Bounds)).Should().NotBeEmpty(
            "the folds are still there for a pointer to open");
    }
}
