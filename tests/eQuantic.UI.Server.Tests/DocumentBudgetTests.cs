using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Xunit.Abstractions;

namespace eQuantic.UI.Server.Tests;

/// <summary>
/// The document a page is served in is a BUDGET, per route of the dashboard sample (#2283): recorded in the tree,
/// compared on every run, and moved only by a change that says it moved it.
/// <para>
/// A document is not compressed for a visitor whose request carries a credential, since it answers that visitor and may
/// hold their secret beside text they put there (#2333), so for them every byte of it crosses as it is. It had grown
/// to four to seven times Blazor's for the same page without anything noticing: the theme's stylesheet, the theme's
/// data and the template's comments rode in every document, and every button named seven classes for one reset. The
/// served runtime has its budget; this is the document's.
/// </para>
/// <para>
/// One file per route (<c>Budgets/documents/&lt;route&gt;.json</c>), so two changes to two pages never conflict on
/// one record. The routes are the ones the sample declares, never a list: a page added without a record fails, and
/// a record whose page is gone fails too. A run with <c>EQ_UPDATE_DOCUMENT_BUDGET=1</c> writes every route's bytes
/// as they are; read the diff, since it is the change's cost, page by page. The document is asked for in English,
/// which the sample supports, so the culture of the machine running the test does not decide its size.
/// </para>
/// <para>
/// The sample keeps the default, so every document carries the shell's stylesheet (#2298) and each record holds it. An app
/// that links it (<c>UseLinkedShellStylesheet</c>) is sent a later page's document without it, which <c>FirstPaintTests</c>
/// holds.
/// </para>
/// </summary>
public class DocumentBudgetTests(DashboardSite site, ITestOutputHelper output) : IClassFixture<DashboardSite>
{
    /// <summary>Where the records are, under the repository's root.</summary>
    public const string Folder = "tests/eQuantic.UI.Server.Tests/Budgets/documents";

    /// <summary>
    /// What a document may grow over its record before it fails: the noise of a page that writes the time or a
    /// quote, never an allowance, since a change that grows a page records it.
    /// </summary>
    private const double Growth = 0.01;

    /// <summary>What a document may lose before its record has to follow it down, so a saving is kept rather than
    /// left as headroom the next change spends without anyone deciding to.</summary>
    private const double Shrink = 0.05;

    private static bool Recording => Environment.GetEnvironmentVariable("EQ_UPDATE_DOCUMENT_BUDGET") == "1";

    [Fact]
    public async Task EveryDocument_StaysInsideItsRecord()
    {
        var folder = Path.Combine(Repository.Root(), Folder);
        var measured = new SortedDictionary<string, long>(StringComparer.Ordinal);
        foreach (var route in DashboardSite.Routes) measured[route] = await BytesOf(route);

        if (Recording)
        {
            Directory.CreateDirectory(folder);
            foreach (var stale in Directory.GetFiles(folder, "*.json")) File.Delete(stale);
            foreach (var (route, bytes) in measured) Write(Path.Combine(folder, FileOf(route)), route, bytes);
        }

        var recorded = Directory.Exists(folder)
            ? Directory.GetFiles(folder, "*.json").Select(Read).ToDictionary(entry => entry.Route, entry => entry.Bytes, StringComparer.Ordinal)
            : new Dictionary<string, long>(StringComparer.Ordinal);

        var faults = new List<string>();
        foreach (var (route, bytes) in measured)
        {
            output.WriteLine($"{route}: {Text(bytes)} bytes");
            if (!recorded.TryGetValue(route, out var record))
            {
                faults.Add($"{route} has no record at {Folder}/{FileOf(route)}");
                continue;
            }
            if (bytes > record * (1 + Growth))
                faults.Add($"{route} is {Text(bytes)} bytes, past its record of {Text(record)}: a change that grows a page's "
                    + "document records it (EQ_UPDATE_DOCUMENT_BUDGET=1), and says what the bytes bought");
            else if (bytes < record * (1 - Shrink))
                faults.Add($"{route} is {Text(bytes)} bytes, well under its record of {Text(record)}: record the saving "
                    + "(EQ_UPDATE_DOCUMENT_BUDGET=1) so the next change cannot spend it unseen");
        }
        faults.AddRange(recorded.Keys.Where(route => !measured.ContainsKey(route))
            .Select(route => $"{route} is recorded, and the sample declares no such page any more"));

        faults.Should().BeEmpty("every document the dashboard serves is held to its record");
    }

    /// <summary>The file a route's record is kept in: its path with each slash a dash, and <c>root</c> for <c>/</c>.</summary>
    [Theory]
    [InlineData("/", "root.json")]
    [InlineData("/table", "table.json")]
    [InlineData("/frames/inside", "frames-inside.json")]
    public void ARoutesRecord_IsAFileOfItsOwn(string route, string file) => FileOf(route).Should().Be(file);

    /// <summary>A record says the bytes of its route and nothing else, so reading it back cannot misplace one.</summary>
    [Fact]
    public void ARecord_ReadsBackAsItWasWritten()
    {
        var path = Path.Combine(Path.GetTempPath(), $"document-budget-{Guid.NewGuid():N}.json");
        try
        {
            Write(path, "/frames/inside", 12_345);
            Read(path).Should().Be(("/frames/inside", 12_345L));
        }
        finally
        {
            File.Delete(path);
        }
    }

    private async Task<long> BytesOf(string route)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, route);
        request.Headers.AcceptLanguage.ParseAdd("en");
        using var response = await site.CreateClient().SendAsync(request);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadAsByteArrayAsync()).LongLength;
    }

    private static string Text(long bytes) => bytes.ToString("N0", CultureInfo.InvariantCulture);

    internal static string FileOf(string route) =>
        (route == "/" ? "root" : route.Trim('/').Replace('/', '-')) + ".json";

    private static void Write(string path, string route, long bytes) =>
        File.WriteAllText(path, new JsonObject { ["route"] = route, ["bytes"] = bytes }
            .ToJsonString(new JsonSerializerOptions { WriteIndented = true }) + "\n", new UTF8Encoding(false));

    private static (string Route, long Bytes) Read(string path)
    {
        using var record = JsonDocument.Parse(File.ReadAllText(path));
        return (record.RootElement.GetProperty("route").GetString()!, record.RootElement.GetProperty("bytes").GetInt64());
    }
}
