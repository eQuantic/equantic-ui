using System.Globalization;
using System.Text.RegularExpressions;
using eQuantic.Samples;

namespace eQuantic.UI.Server.Tests;

/// <summary>
/// The trail log's document holds the note whole and the sightings' FIRST window (#2067): a page is served before anything
/// is measured, so the note counts as 0 and the sightings after it are windowed as if it were not there. That builds more
/// of them than a browser will show, never fewer, and the browser corrects it once it has measured the note.
/// <para>
/// The expected numbers are worked here from the sample's constants and the view's guess, in this file's own words, never
/// read from a run.
/// </para>
/// </summary>
public partial class TrailLogDocumentTests(DashboardSite site) : IClassFixture<DashboardSite>
{
    private const string Route = "/trail-log";

    /// <summary>The viewport the view builds against before it is reported.</summary>
    private const float Guess = 800;

    /// <summary>How far past the viewport's edge the view keeps content built, its default.</summary>
    private const float Overscan = 250;

    /// <summary>A sighting's label, which the document holds as the text of its row.</summary>
    [GeneratedRegex(">Sighting (\\d+)<")]
    private static partial Regex Sightings();

    [Fact]
    public async Task TheServedNote_IsInTheDocument_Closed()
    {
        var html = await site.DocumentAsync(Route);

        html.Should().Contain(TrailNote.Heading).And.Contain(TrailNote.FieldLabel);
        html.Should().NotContain(TrailNote.Lines[0], "the note is served closed");
    }

    [Fact]
    public async Task TheServedSightings_AreTheFirstWindow_AsIfTheNoteWereNotThere()
    {
        // The list starts at the waypoints' 336 points, the note counting nothing, so 714 of the 1050 points in reach are
        // its own. A row is built when it STARTS before the end of what is in reach.
        var start = TrailLog.WaypointCount * TrailLog.WaypointExtent;
        var last = (int)MathF.Ceiling((Guess + Overscan - start) / TrailLog.SightingExtent) - 1;
        last.Should().Be(17, "rows 40 points apart, which 714 points reach");

        var html = await site.DocumentAsync(Route);

        Sightings().Matches(html).Select(match => int.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture))
            .Should().Equal(Enumerable.Range(0, last + 1));
    }
}
