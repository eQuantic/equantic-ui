using System.Text.RegularExpressions;
using eQuantic.UI.Components;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Primitives;
using eQuantic.UI.Testing;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// A scroll view nothing inside of which takes the keyboard is a Tab stop itself, on every target, and scrolls with the
/// keys a focused scroller takes (#2433): a person without a pointer could not scroll a page of text at all. axe found it
/// on the dashboard's <c>/desk</c>, <c>/i18n</c> and <c>/rows</c> (<c>scrollable-region-focusable</c>). One that holds a
/// control is reached through the control, and takes no stop of its own.
/// </summary>
public class AScrollViewWithNothingToFocusIsAStopTests
{
    private static readonly IAppTheme Theme = PhotonTheme.Instance;

    /// <summary>500dp of content in a 200dp viewport: 300dp to scroll.</summary>
    private static ScrollView Reading() =>
        new(new Box(new BoxStyle { Width = SizeValue.Fill, Height = 500 }, new Text("A page of words")))
        {
            Width = SizeValue.Fill,
            Height = 200,
        };

    private static ScrollView WithAControl() =>
        new(Stacked(new Text("A form"), new Button(new Text("Send"), onPressed: () => { })))
        {
            Width = SizeValue.Fill,
            Height = 200,
        };

    private static Column Stacked(params VisualNode[] children)
    {
        var column = new Column(gap: 0) { Width = SizeValue.Fill };
        foreach (var child in children) column.Add(child);
        return column;
    }

    private static int WebStops(VisualNode tree)
    {
        using var tester = new ComponentTester(Theme);
        tester.Pump(tree);
        return Regex.Matches(tester.Html, "tabindex=\"0\"").Count;
    }

    private static PhotonHost Host(VisualNode tree, float height = 200)
    {
        var host = new PhotonHost(tree, Theme, TestSettings.Light, 300, height) { SmoothScroll = false };
        host.RenderFrame(new DisplayListBuilder());
        return host;
    }

    /// <summary>Where the content stands in the viewport: 0 at the start, negative as it scrolls.</summary>
    private static float ContentAt(PhotonHost host) => host.RenderFrame(new DisplayListBuilder()).Root.Children[0].Bounds.Y;

    [Fact]
    public void AScrollViewOfWords_IsOneStop_OnTheWeb()
    {
        WebStops(Reading()).Should().Be(1, "the scroller is the stop a person reaches the words by");
    }

    [Fact]
    public void AScrollViewOfWords_IsOneStop_OnPhoton()
    {
        var host = Host(Reading());
        host.LastFrame!.FocusStops.Should().ContainSingle().Which.Scroller.Should().NotBeNull();
        host.FocusNext().Should().BeTrue();
        host.FocusedId.Should().Be(host.LastFrame.FocusStops[0].Id);
    }

    [Fact]
    public void AScrollViewHoldingAControl_TakesNoStopOfItsOwn_OnEitherTarget()
    {
        WebStops(WithAControl()).Should().Be(0, "a <button> is the one stop, as a <button> is without a tabindex");
        Host(WithAControl()).LastFrame!.FocusStops.Should().ContainSingle()
            .Which.Scroller.Should().BeNull("the button is the stop, and the scroll view is reached through it");
    }

    /// <summary>A disabled control takes no focus in a browser, so a scroll view holding only that has no way in but
    /// its own stop, on the web as on Photon.</summary>
    [Fact]
    public void AScrollViewHoldingOnlyADisabledControl_IsOneStop_OnEitherTarget()
    {
        static ScrollView Disabled() =>
            new(Stacked(new Text("A form"), new Button(new Text("Send"), onPressed: () => { }) { Disabled = true }))
            {
                Width = SizeValue.Fill,
                Height = 200,
            };

        WebStops(Disabled()).Should().Be(1, "a disabled <button> is no stop, so the scroller is the one");
        Host(Disabled()).LastFrame!.FocusStops.Should().ContainSingle()
            .Which.Scroller.Should().NotBeNull("Photon gives a disabled button no stop either, and the scroll view takes one");
    }

    /// <summary>
    /// The stop is decided from the tree, before layout, as the web decides it: the page is written before anything is
    /// measured, so whether the content overflows cannot be known there. Photon could know it, and decides the same, so a
    /// person meets the same stops on both targets: one for a few words that fit, and one for a view still empty.
    /// </summary>
    [Fact]
    public void AScrollViewThatDoesNotOverflow_IsStillAStop_OnBothTargetsAlike()
    {
        static ScrollView Short() => new(new Text("Fits")) { Width = SizeValue.Fill, Height = 200 };
        static ScrollView Empty() => new(new Column(gap: 0)) { Width = SizeValue.Fill, Height = 200 };

        foreach (var view in new Func<ScrollView>[] { Short, Empty })
        {
            WebStops(view()).Should().Be(1, "the web writes the stop before anything is measured");
            Host(view()).LastFrame!.FocusStops.Should().ContainSingle()
                .Which.Scroller.Should().NotBeNull("Photon decides the stop the way the web does");
        }
    }

    [Fact]
    public void TheFocusedScrollView_ScrollsByTheKeysAScrollerTakes()
    {
        var host = Host(Reading());
        host.FocusNext();

        host.KeyDown("ArrowDown").Should().BeTrue();
        ContentAt(host).Should().Be(-40, "an arrow scrolls a line");
        host.KeyDown("PageDown").Should().BeTrue();
        ContentAt(host).Should().Be(-(40 + 175), "a page is seven eighths of the viewport");
        host.KeyDown("ArrowUp").Should().BeTrue();
        ContentAt(host).Should().Be(-175);
        host.KeyDown("End").Should().BeTrue();
        ContentAt(host).Should().Be(-300, "the end is where the content stops");
        host.KeyDown("End").Should().BeFalse("already at the end, the key is left to the rest of the host");
        host.KeyDown(" ", KeyModifiers.Shift).Should().BeTrue();
        ContentAt(host).Should().Be(-125, "Shift and the space bar go back a page");
        host.KeyDown("Home").Should().BeTrue();
        ContentAt(host).Should().Be(0);
    }

    [Fact]
    public void Tab_StillLeavesTheFocusedScrollView()
    {
        var host = Host(Stacked(Reading(), new Button(new Text("After"), onPressed: () => { })), 300);
        host.FocusNext();
        var scroller = host.FocusedId;

        host.KeyDown("Tab").Should().BeTrue();
        host.FocusedId.Should().NotBe(scroller, "Tab is never a key a scroller takes");
    }
}
