using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.RegularExpressions;
using eQuantic.Samples;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Engine;
using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// The trail log (<c>samples/DefaultUIDashboard/Screens/TrailLog.cs</c>, #2067) read on Photon with its note closed and
/// open, at the offsets the browser reads it at, against the SAME table: <c>tests/e2e/fixtures/sliver-to-box-adapter.json</c>,
/// written once. The browser holds the web to it in <c>tests/e2e/tests/sliver-to-box-adapter.spec.ts</c>, in chromium and in
/// firefox, so a number that is right on one target and not on the other fails one side, and a number changed in the file
/// fails both.
/// </summary>
public class TheTrailLogTableTests
{
    private const float Height = 700f;

    /// <summary>The log's box has a border of one point on each side, which the scroller is inside of.</summary>
    private const float Border = 2f;

    private const float Tolerance = 0.05f;

    private static readonly Regex Label = new(@"^Sighting (\d+)$", RegexOptions.Compiled);

    private static readonly JsonElement Table = Load();

    private static JsonElement Load([CallerFilePath] string sourcePath = "")
    {
        var path = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(sourcePath)!, "..", "e2e", "fixtures",
            "sliver-to-box-adapter.json"));
        using var document = JsonDocument.Parse(File.ReadAllText(path));
        return document.RootElement.Clone();
    }

    private static float Number(JsonElement of, string name) => of.GetProperty(name).GetSingle();

    private static JsonElement NoteThatIs(bool open) =>
        Table.GetProperty("notes").EnumerateArray().Single(note => note.GetProperty("open").GetBoolean() == open);

    public static TheoryData<bool, float> OffsetsOfTheTable()
    {
        var data = new TheoryData<bool, float>();
        foreach (var note in Table.GetProperty("notes").EnumerateArray())
            foreach (var offset in note.GetProperty("offsets").EnumerateArray())
                data.Add(note.GetProperty("open").GetBoolean(), Number(offset, "offset"));
        return data;
    }

    // ---- the frame ------------------------------------------------------------------------------

    private static PhotonHost Open(bool open)
    {
        var host = new PhotonHost(new TrailLog(), PhotonTheme.Instance, TestSettings.Light, Number(Table, "width") + Border, Height)
        {
            // A wheel glides over many frames; direct offsets make each frame a pure function of the input.
            SmoothScroll = false,
        };
        Settle(host);
        if (open) Press(host);
        return host;
    }

    /// <summary>Opens the note or closes it, by its heading.</summary>
    private static void Press(PhotonHost host)
    {
        var heading = host.Semantics().Single(node => node.Expanded is not null).Bounds.Center;
        host.PressDown(heading.X, heading.Y);
        host.PressUp(heading.X, heading.Y);
        Settle(host);
    }

    private static void Settle(PhotonHost host)
    {
        for (var i = 0; i < 4; i++) host.RenderFrame(new DisplayListBuilder(), i * 16);
    }

    private static void ScrollTo(PhotonHost host, float offset)
    {
        var view = host.LastFrame!.ScrollRegions.Single().Bounds;
        host.ScrollBy(view.X + view.Width / 2, view.Y + view.Height / 2, 0, offset);
        Settle(host);
    }

    private static IEnumerable<LayoutNode> Descendants(LayoutNode node)
    {
        foreach (var child in node.Children)
        {
            yield return child;
            foreach (var below in Descendants(child)) yield return below;
        }
    }

    private static List<int> Sightings(PhotonHost host) =>
        Descendants(host.LastFrame!.Root).Select(node => node.Source).OfType<Text>()
            .Select(text => Label.Match(text.PlainContent)).Where(match => match.Success)
            .Select(match => int.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture)).ToList();

    // ---- the table, on Photon ----------------------------------------------------------------------

    [Fact]
    public void TheTable_SaysTheScreensOwnConstants()
    {
        Number(Table, "viewHeight").Should().Be(TrailLog.ViewHeight);
        Number(Table, "waypointsExtent").Should().Be(TrailLog.WaypointCount * TrailLog.WaypointExtent);
        Number(Table, "sightingCount").Should().Be(TrailLog.SightingCount);
        Number(Table, "sightingExtent").Should().Be(TrailLog.SightingExtent);
        Number(NoteThatIs(open: false), "noteExtent").Should().Be(TrailNote.ClosedExtent);
        Number(NoteThatIs(open: true), "noteExtent").Should()
            .Be(TrailNote.ClosedExtent + TrailNote.Lines.Count * TrailNote.LineExtent);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void OnPhoton_TheNoteIsMeasuredAsTheTableSays(bool open)
    {
        var host = Open(open);

        var note = Descendants(host.LastFrame!.Root).Single(node => node.Source is Measured);
        note.Bounds.Height.Should().BeApproximately(Number(NoteThatIs(open), "noteExtent"), Tolerance);
        host.LastFrame!.ScrollRegions.Single().Bounds.Width.Should().BeApproximately(Number(Table, "width"), Tolerance);
    }

    [Theory]
    [MemberData(nameof(OffsetsOfTheTable))]
    public void OnPhoton_TheSightingsBuiltAndTheContentsExtent_AreTheBrowsers(bool open, float offset)
    {
        var note = NoteThatIs(open);
        var expected = note.GetProperty("offsets").EnumerateArray().Single(at => Number(at, "offset") == offset);
        var host = Open(open);
        ScrollTo(host, offset);

        var first = expected.GetProperty("firstBuilt").GetInt32();
        Sightings(host).Should().Equal(Enumerable.Range(first, expected.GetProperty("lastBuilt").GetInt32() - first + 1),
            $"the sightings built at {offset}");
        var region = host.LastFrame!.ScrollRegions.Single();
        (region.MaxOffset + region.Bounds.Height).Should().BeApproximately(Number(note, "contentExtent"), 0.5f,
            "the waypoints, the note, every sighting and every row of photographs, built or not");
    }
}
