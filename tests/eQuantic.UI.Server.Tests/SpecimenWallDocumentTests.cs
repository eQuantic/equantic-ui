using System.Globalization;
using System.Text.RegularExpressions;
using eQuantic.Samples;

namespace eQuantic.UI.Server.Tests;

/// <summary>
/// The specimen wall's document holds the grid's FIRST window (#2066, decision 6 of the change): a page is served before
/// any browser has measured a viewport, so the scroll view builds against the height it states (#2690) and, since it fills
/// its width, a guess of 800 points across, and the page a visitor and a crawler are sent already holds the plates of the
/// rows those reach, as it holds the list's rows. The browser corrects the column count on its first frame, once the
/// viewport is reported.
/// <para>
/// The expected numbers are worked here from the delegate's arithmetic and the sample's constants, in this file's own
/// words, never read from a run: the columns the width of the guess gives, the plate's two extents, and the rows the
/// view's own height and the overscan reach from where the wall starts, below the list.
/// </para>
/// </summary>
public partial class SpecimenWallDocumentTests(DashboardSite site) : IClassFixture<DashboardSite>
{
    private const string Route = "/specimen-wall";

    /// <summary>The width the view builds against before its viewport is reported, since it states none.</summary>
    private const float WidthGuess = 800;

    /// <summary>How far past the viewport's edge the view keeps content built, its default.</summary>
    private const float Overscan = 250;

    /// <summary>A plate's label, which the document holds as the text of its tile.</summary>
    [GeneratedRegex(">Plate (\\d+)<")]
    private static partial Regex Plates();

    /// <summary>A grid's tracks as the document writes them: a run of equal flexible ones and nothing else, written <c>1fr</c>
    /// or <c>minmax(0, 1fr)</c> (#2554).</summary>
    [GeneratedRegex("grid-template-columns:\\s*((1fr|minmax\\(0, 1fr\\))(?:\\s+\\2)*)\\s*[;}\"]")]
    private static partial Regex Tracks();

    [Fact]
    public async Task TheServedWall_HoldsTheFirstWindow_BuiltAgainstTheHeightTheViewStates()
    {
        // The maximum-extent count: n tiles and n - 1 spacings fill the width, and the tile is no wider than the maximum
        // exactly when n is at least (W + s) / (M + s). Here (800 + 10) / (150 + 10) is 5.06: six columns of 125.
        var spacing = SpecimenWall.PlateSpacing;
        var columns = Math.Max(1, (int)MathF.Ceiling((WidthGuess + spacing) / (SpecimenWall.MaxPlateWidth + spacing)));
        var plateWidth = (WidthGuess - spacing * (columns - 1)) / columns;
        var plateHeight = plateWidth / SpecimenWall.PlateAspectRatio;
        var stride = plateHeight + spacing;
        var rows = (SpecimenWall.PlateCount - 1) / columns + 1;
        var gridExtent = rows * stride - spacing;

        // The wall starts below the list. The view states 560 points and the overscan reaches 250 beyond them, 810 from the
        // top, so from the wall's own start, past the list's 336, 474 points of it are in reach. A row is built when it
        // STARTS before the end of what is in reach, and the last built tile is the last of its row.
        var listExtent = SpecimenWall.RecentCount * SpecimenWall.RecentExtent;
        var reach = Math.Min(gridExtent, SpecimenWall.ViewHeight + Overscan - listExtent);
        var lastRow = (int)MathF.Ceiling(reach / stride) - 1;
        var lastTile = Math.Min(SpecimenWall.PlateCount - 1, (lastRow + 1) * columns - 1);

        columns.Should().Be(6, "the guess of 800 points is the one width the sample's own arithmetic counts six columns for");
        lastTile.Should().Be(29, "rows 0 to 4 of six, which 474 points of rows 103.75 apart reach");

        var html = await site.DocumentAsync(Route);

        var plates = Plates().Matches(html).Select(match => int.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture)).ToList();
        plates.Should().Equal(Enumerable.Range(0, lastTile + 1),
            "the wall's first window: every plate of the rows the view reaches, once each, and none past them");

        var tracks = Tracks().Matches(html).Select(match => match.Groups[1].Value.Split("1fr").Length - 1).ToList();
        tracks.Should().Contain(columns, "the grid is written with the columns the width of the guess gives");
    }

    [Fact]
    public async Task TheServedList_HoldsEveryFind_BesideTheWall()
    {
        var html = await site.DocumentAsync(Route);

        // The list is 336 points of the 810 the view reaches, so it is built whole: every find is in the document.
        SpecimenWall.Finds.Should().HaveCount(SpecimenWall.RecentCount);
        foreach (var find in SpecimenWall.Finds)
            html.Should().Contain(find);
    }
}
