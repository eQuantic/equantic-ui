using eQuantic.Samples;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Engine;
using eQuantic.UI.Primitives;
using eQuantic.UI.Testing;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// What a reader meets in the field guide (#1558), the screen both samples draw from one file
/// (<c>samples/DefaultUIDashboard/Screens/FieldGuide.cs</c>): an app bar that collapses into a pinned toolbar over a
/// cover, and families that are sections, each a pinned header over its rows.
/// <para>
/// Each target is read the way its reader reads it. The web through <see cref="ComponentTester"/>, which computes what a
/// screen reader announces from the markup the realizer writes; Photon through <see cref="PhotonHost.Semantics"/>, whose
/// nodes carry the bounds a bridge hands VoiceOver. What follows the browser's scroll (a header that has left its
/// section, in a DOM that sticky never rearranges) is the runtime's <c>field-guide-semantics.spec.ts</c>, which scrolls
/// the transpiled twins as the browser scrolls them.
/// </para>
/// </summary>
public class FieldGuideSemanticsTests
{
    private const float Width = 900f;
    private const float Height = 700f;

    private static readonly IAppTheme Theme = PhotonTheme.Instance;

    /// <summary>The toolbar's height, which the bar reads from the theme's navigation slot as a bar does.</summary>
    private static readonly float Toolbar = Theme.Navigation?.AppBarHeight ?? 56;

    /// <summary>What one stop says, in the words both targets share.</summary>
    private readonly record struct Stop(SemanticRole Role, string Name, int HeadingLevel);

    // ---- the readings ------------------------------------------------------------------------------

    private static List<Stop> OnTheWeb()
    {
        using var tester = new ComponentTester(Theme, width: Width);
        tester.Pump(new FieldGuide());
        return tester.Semantics.Select(stop => new Stop(stop.Role, stop.Name, stop.HeadingLevel)).ToList();
    }

    private static PhotonHost Open(float offset = 0)
    {
        var host = new PhotonHost(new FieldGuide(), Theme, TestSettings.Light, Width, Height) { SmoothScroll = false };
        host.RenderFrame(new DisplayListBuilder());
        // The realized frame reports the true viewport, and the windows build against it.
        host.RenderFrame(new DisplayListBuilder(), 16);
        if (offset > 0)
        {
            host.ScrollBy(300, 200, 0, offset);
            host.RenderFrame(new DisplayListBuilder(), 32);
            host.RenderFrame(new DisplayListBuilder(), 48);
        }

        return host;
    }

    private static List<Stop> Read(PhotonHost host) =>
        host.Semantics().Select(stop => new Stop(stop.Role, stop.Label, stop.HeadingLevel)).ToList();

    private static List<string> Headings(IEnumerable<Stop> stops, int level) =>
        stops.Where(stop => stop.HeadingLevel == level).Select(stop => stop.Name).ToList();

    // ---- one title, at every stage of the collapse -------------------------------------------------

    [Fact]
    public void OnTheWeb_TheBarsTitleIsOneLevelOneHeading()
    {
        var stops = OnTheWeb();

        // The plausible wrong tree draws a toolbar title and a flexible title, each a heading, and has two.
        Headings(stops, 1).Should().Equal([FieldGuide.Title], "a screen has one level one, and the bar is what names it");
    }

    [Theory]
    [InlineData(0f)]
    [InlineData(72f)]
    [InlineData(144f)]
    [InlineData(2000f)]
    public void OnPhoton_TheBarsTitleIsOneLevelOneHeading_AtEveryFractionOfTheCollapse(float offset)
    {
        var stops = Read(Open(offset));

        // Fully expanded, half collapsed, fully collapsed, and long after: the same single heading.
        Headings(stops, 1).Should().Equal([FieldGuide.Title]);
    }

    // ---- the reading order -------------------------------------------------------------------------

    /// <summary>The bar, then each section's header before its rows: the names of <paramref name="stops"/> in the order
    /// they are read, with the headers at level two.</summary>
    private static void AssertReadingOrder(IReadOnlyList<Stop> stops, int sections)
    {
        var names = stops.Select(stop => stop.Name).ToList();
        int At(string name) => names.IndexOf(name);

        // The first section built: a far section builds nothing, so a view scrolled into the later ones has no first.
        var first = FieldGuide.Families.Select(At).First(at => at >= 0);
        foreach (var bar in new[] { FieldGuide.Title, FieldGuide.BackLabel, FieldGuide.SearchLabel })
            At(bar).Should().BeInRange(0, first - 1, $"the bar's {bar} is read before the first section's header");

        var built = 0;
        for (var family = 0; family < FieldGuide.Families.Count; family++)
        {
            var header = At(FieldGuide.Families[family]);
            if (header < 0) continue;
            built++;
            stops[header].HeadingLevel.Should().Be(2, "a section's header is a level two under the screen's level one");
            // The next section that is built ends this one; the last built one ends with the reading.
            var next = FieldGuide.Families.Skip(family + 1).Select(At).Where(at => at >= 0).DefaultIfEmpty(names.Count).First();
            for (var row = 0; row < FieldGuide.RowsIn(family); row++)
            {
                var at = At(FieldGuide.NameOf(family, row));
                if (at < 0) continue;
                at.Should().BeInRange(header + 1, next - 1,
                    $"{FieldGuide.NameOf(family, row)} is read after {FieldGuide.Families[family]}'s header and before the next section");
            }
        }

        built.Should().BeGreaterThanOrEqualTo(sections, "the view builds the sections its viewport and its overscan reach");
    }

    [Fact]
    public void OnTheWeb_TheReadingOrderIsTheBar_ThenEachSectionsHeaderBeforeItsRows() => AssertReadingOrder(OnTheWeb(), 2);

    [Theory]
    [InlineData(0f, 2)]
    [InlineData(1000f, 1)]
    public void OnPhoton_TheReadingOrderIsTheBar_ThenEachSectionsHeaderBeforeItsRows(float offset, int sections) =>
        AssertReadingOrder(Read(Open(offset)), sections);

    // ---- a header that has left its place ----------------------------------------------------------

    [Fact]
    public void OnPhoton_AHeaderPushedOffItsSection_ReportsTheBoundsItIsDrawnAt_NotItsPlaceInFlow()
    {
        // The first section ends at the bar and its rows; its header is pushed up by 24 points past the line it pins at
        // (under the toolbar) when the view has scrolled that far.
        var sectionEnd = FieldGuide.ExpandedHeight + FieldGuide.HeaderExtent + FieldGuide.RowsIn(0) * FieldGuide.RowExtent;
        const float pushed = 24;
        var offset = sectionEnd - Toolbar - FieldGuide.HeaderExtent + pushed;

        var host = Open(offset);
        var view = host.LastFrame!.ScrollRegions.Single().Bounds;
        var header = host.Semantics().Single(stop => stop.Label == FieldGuide.Families[0]);

        var drawnTop = view.Y + Toolbar - pushed;
        var inFlow = view.Y + FieldGuide.ExpandedHeight - offset;
        header.Bounds.Y.Should().BeGreaterThanOrEqualTo(drawnTop - 0.5f, "inside the header's box, drawn where its section lets it go");
        header.Bounds.Bottom.Should().BeLessThanOrEqualTo(drawnTop + FieldGuide.HeaderExtent + 0.5f);
        header.Bounds.Y.Should().BeGreaterThan(inFlow + FieldGuide.HeaderExtent, "not where the content would have put it, far above the view");
        header.Bounds.Y.Should().BeLessThan(view.Y + Toolbar, "above the line it pins at, as its section's end pushed it");

        // The next section's header is at its place in flow, under the one that left: it has not reached its line yet.
        var next = host.Semantics().Single(stop => stop.Label == FieldGuide.Families[1]);
        next.Bounds.Y.Should().BeGreaterThanOrEqualTo(drawnTop + FieldGuide.HeaderExtent - 0.5f);
    }

    [Fact]
    public void OnPhoton_ASectionsHeader_IsReportedAtTheLineItPinsAt_UnderTheToolbar()
    {
        // Mid-section: the first header has scrolled from its place in flow (below the bar) and pins under the toolbar.
        var host = Open(FieldGuide.ExpandedHeight + 2 * FieldGuide.RowExtent);
        var view = host.LastFrame!.ScrollRegions.Single().Bounds;
        var header = host.Semantics().Single(stop => stop.Label == FieldGuide.Families[0]);

        header.Bounds.Y.Should().BeGreaterThanOrEqualTo(view.Y + Toolbar - 0.5f);
        header.Bounds.Bottom.Should().BeLessThanOrEqualTo(view.Y + Toolbar + FieldGuide.HeaderExtent + 0.5f);
    }

    [Theory]
    [InlineData(0f)]
    [InlineData(72f)]
    [InlineData(144f)]
    [InlineData(2000f)]
    public void OnPhoton_TheBarsButtonsAreReadInTheToolbar_AtEveryOffset(float offset)
    {
        var host = Open(offset);
        var view = host.LastFrame!.ScrollRegions.Single().Bounds;

        foreach (var label in new[] { FieldGuide.BackLabel, FieldGuide.SearchLabel })
        {
            var button = host.Semantics().Single(stop => stop.Label == label);
            button.Bounds.Y.Should().BeGreaterThanOrEqualTo(view.Y - 0.5f, $"{label} is at the viewport's start");
            button.Bounds.Bottom.Should().BeLessThanOrEqualTo(view.Y + Toolbar + 0.5f, $"{label} is inside the toolbar's band");
        }
    }
}
