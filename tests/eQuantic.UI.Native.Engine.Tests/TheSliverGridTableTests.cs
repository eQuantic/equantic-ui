using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.RegularExpressions;
using eQuantic.Samples;
using eQuantic.UI.Components;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Engine;
using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// The specimen wall (<c>samples/DefaultUIDashboard/Screens/SpecimenWall.cs</c>, #2066) read on Photon at the widths and the
/// offsets the browser reads it at, against the SAME table: <c>tests/e2e/fixtures/sliver-grid.json</c>, written once. The
/// browser holds the web to it in <c>tests/e2e/tests/sliver-grid.spec.ts</c>, in chromium and in firefox, so a number that is
/// right on one target and not on the other fails one side, and a number changed in the file fails both. Without it two
/// suites would each hold numbers written by someone who read the arithmetic, and agree by having read it the same way.
/// <para>
/// What is read is the render tree's own: the grid is the node of a <see cref="Grid"/>, each tile one of its children, and
/// a tile's index the number its label carries. The columns are the distinct places the tiles start at across the grid, the
/// content's extent the scroll view's furthest offset and its viewport, which is what the browser's scroll height is.
/// </para>
/// </summary>
public class TheSliverGridTableTests
{
    private const float Height = 800f;

    /// <summary>The wall's box has a border of one point on each side, which the scroller is inside of.</summary>
    private const float Border = 2f;

    private const float Tolerance = 0.05f;

    private static readonly Regex Label = new(@"^Plate (\d+)$", RegexOptions.Compiled);

    private static readonly JsonElement Table = Load();

    private static JsonElement Load([CallerFilePath] string sourcePath = "")
    {
        var path = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(sourcePath)!, "..", "e2e", "fixtures", "sliver-grid.json"));
        using var document = JsonDocument.Parse(File.ReadAllText(path));
        return document.RootElement.Clone();
    }

    private static IEnumerable<JsonElement> Widths() => Table.GetProperty("widths").EnumerateArray();

    private static JsonElement WidthOf(float width) => Widths().Single(row => row.GetProperty("width").GetSingle() == width);

    public static TheoryData<float> WidthsOfTheTable() => [.. Widths().Select(row => row.GetProperty("width").GetSingle())];

    public static TheoryData<float, float> OffsetsOfTheTable()
    {
        var data = new TheoryData<float, float>();
        foreach (var row in Widths())
            foreach (var offset in row.GetProperty("offsets").EnumerateArray())
                data.Add(row.GetProperty("width").GetSingle(), offset.GetProperty("offset").GetSingle());
        return data;
    }

    // ---- the frame ------------------------------------------------------------------------------

    /// <summary>The wall in a host whose scroller is <paramref name="width"/> wide, drawn until the windows have built against
    /// the viewport the realized frame reported.</summary>
    private static PhotonHost Open(float width)
    {
        var host = new PhotonHost(new SpecimenWall(), PhotonTheme.Instance, TestSettings.Light, width + Border, Height)
        {
            // A wheel glides over many frames; direct offsets make each frame a pure function of the input.
            SmoothScroll = false,
        };
        host.RenderFrame(new DisplayListBuilder());
        host.RenderFrame(new DisplayListBuilder(), 16);
        host.RenderFrame(new DisplayListBuilder(), 32);
        return host;
    }

    private static void ScrollTo(PhotonHost host, float offset)
    {
        var view = host.LastFrame!.ScrollRegions.Single().Bounds;
        host.ScrollBy(view.X + view.Width / 2, view.Y + view.Height / 2, 0, offset);
        host.RenderFrame(new DisplayListBuilder(), 48);
        host.RenderFrame(new DisplayListBuilder(), 64);
    }

    private static IEnumerable<LayoutNode> Descendants(LayoutNode node)
    {
        foreach (var child in node.Children)
        {
            yield return child;
            foreach (var below in Descendants(child)) yield return below;
        }
    }

    /// <summary>What the grid built: each tile's index, from its label, and the tile itself, the grid's own child.</summary>
    private static List<(int Index, LayoutNode Tile)> Tiles(PhotonHost host)
    {
        var grid = Descendants(host.LastFrame!.Root).Single(node => node.Source is Grid);
        var tiles = new List<(int, LayoutNode)>();
        foreach (var tile in grid.Children)
        {
            var label = Descendants(tile).Select(below => below.Source).OfType<Text>()
                .Select(text => Label.Match(text.PlainContent)).Single(match => match.Success);
            tiles.Add((int.Parse(label.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture), tile));
        }

        return tiles;
    }

    // ---- the table, on Photon ----------------------------------------------------------------------

    [Fact]
    public void TheTable_SaysTheScreensOwnConstants()
    {
        Table.GetProperty("viewHeight").GetSingle().Should().Be(SpecimenWall.ViewHeight);
        Table.GetProperty("listExtent").GetSingle().Should().Be(SpecimenWall.RecentCount * SpecimenWall.RecentExtent);
        Table.GetProperty("plateCount").GetInt32().Should().Be(SpecimenWall.PlateCount);
    }

    [Theory]
    [MemberData(nameof(WidthsOfTheTable))]
    public void OnPhoton_TheScrollerIsTheWidthTheTableNames_AndTheColumnsAndPlatesAreTheBrowsers(float width)
    {
        var row = WidthOf(width);
        var host = Open(width);
        var region = host.LastFrame!.ScrollRegions.Single().Bounds;
        var tiles = Tiles(host);

        region.Width.Should().BeApproximately(width, Tolerance, "the room inside the scroller, which is what the table's width is");
        region.Height.Should().BeApproximately(Table.GetProperty("viewHeight").GetSingle(), Tolerance);
        tiles.Select(tile => MathF.Round(tile.Tile.Bounds.X, 1)).Distinct().Should().HaveCount(row.GetProperty("columns").GetInt32(), "the columns");
        foreach (var (index, tile) in tiles)
        {
            tile.Bounds.Width.Should().BeApproximately(row.GetProperty("plateWidth").GetSingle(), Tolerance, $"plate {index}'s width");
            tile.Bounds.Height.Should().BeApproximately(row.GetProperty("plateHeight").GetSingle(), Tolerance, $"plate {index}'s height");
        }

        var columns = row.GetProperty("columns").GetInt32();
        (tiles[columns].Tile.Bounds.Y - tiles[0].Tile.Bounds.Y).Should().BeApproximately(row.GetProperty("rowStride").GetSingle(), Tolerance,
            "a row starts a stride after the one before it");
        row.GetProperty("contentExtent").GetSingle().Should().Be(
            Table.GetProperty("listExtent").GetSingle() + row.GetProperty("gridExtent").GetSingle(), "the table's own sum");
    }

    [Theory]
    [MemberData(nameof(OffsetsOfTheTable))]
    public void OnPhoton_TheWindowAndTheContentsExtent_AreTheBrowsers(float width, float offset)
    {
        var row = WidthOf(width);
        var expected = row.GetProperty("offsets").EnumerateArray().Single(at => at.GetProperty("offset").GetSingle() == offset);
        var host = Open(width);
        ScrollTo(host, offset);

        var region = host.LastFrame!.ScrollRegions.Single();
        var tiles = Tiles(host);

        tiles.Select(tile => tile.Index).Should().Equal(
            Enumerable.Range(expected.GetProperty("firstBuilt").GetInt32(),
                expected.GetProperty("lastBuilt").GetInt32() - expected.GetProperty("firstBuilt").GetInt32() + 1),
            $"the plates built at {offset}, scrolled by a wheel");
        (region.MaxOffset + region.Bounds.Height).Should().BeApproximately(row.GetProperty("contentExtent").GetSingle(), 0.5f,
            "the content's extent: the list's, and every row of the wall's, built or not");
    }
}
