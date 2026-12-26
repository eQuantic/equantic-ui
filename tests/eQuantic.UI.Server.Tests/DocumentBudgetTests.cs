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
/// A route is held to its record and what each change since the last release moved it by (<see cref="DocumentBudget"/>,
/// #2878). A run with <c>EQ_UPDATE_DOCUMENT_BUDGET=1</c> writes the change's own delta, with <c>EQ_DOCUMENT_BOUGHT</c>
/// saying what the bytes bought, and no record that exists: it builds the commit the change starts from and serves its pages
/// too, which takes a few minutes. Read the diff, since it is the change's cost, page by page.
/// The routes are the ones the sample declares, never a list. The document is asked for in English, which the sample
/// supports, so the culture of the machine running the test does not decide its size.
/// </para>
/// <para>
/// The sample keeps the default, so every document carries the shell's stylesheet (#2298) and each record holds it. An app
/// that links it (<c>LinkedShellStylesheet</c>) is sent a later page's document without it, which <c>FirstPaintTests</c>
/// holds.
/// </para>
/// </summary>
public class DocumentBudgetTests(DashboardSite site, ITestOutputHelper output) : IClassFixture<DashboardSite>
{
    /// <summary>Names the commit a change is measured from, where it is not the branch's fork from <c>origin/main</c>.</summary>
    private const string BaseVariable = "EQ_DOCUMENT_BASE";

    private static bool Recording => Environment.GetEnvironmentVariable("EQ_UPDATE_DOCUMENT_BUDGET") == "1";

    [Fact]
    public async Task EveryDocument_StaysInsideItsBudget()
    {
        var root = Repository.Root();
        var measured = new SortedDictionary<string, long>(StringComparer.Ordinal);
        using var client = site.CreateClient();
        foreach (var route in DashboardSite.Routes)
        {
            measured[route] = await ServedDocuments.SizeOf(client, route)
                ?? throw new InvalidOperationException($"{route} is declared by the sample, and the site answers that it has no such page");
            output.WriteLine($"{route}: {RuntimeBudget.Text(measured[route])} bytes");
        }

        if (Recording) await Record(root, measured);

        DocumentBudget.Load(root).Faults(measured).Should().BeEmpty("every document the dashboard serves is held to its budget");
    }

    /// <summary>A delta is a decision, so it says what it bought, under a change's name.</summary>
    [Fact]
    public void EveryDelta_SaysWhatItsBytesBought()
    {
        var deltas = DocumentBudget.Load(Repository.Root()).Deltas;
        deltas.Where(delta => string.IsNullOrWhiteSpace(delta.Bought)).Select(delta => delta.Change)
            .Should().BeEmpty("a change that moves a document says what its bytes bought (`bought`)");
        deltas.Where(delta => delta.MovesNothing).Select(delta => delta.Change)
            .Should().BeEmpty("a delta of no bytes records nothing: delete it");
    }

    /// <summary>Writes what the change moved each document by since the commit it is measured from, whose own dashboard is built
    /// and served beside this one, saying what <c>EQ_DOCUMENT_BOUGHT</c> says it bought.</summary>
    private async Task Record(string root, IReadOnlyDictionary<string, long> measured)
    {
        var change = ChangeDelta.ChangeName(root);
        change.Should().NotBeNull("a delta is recorded for a change: run it on the change's branch, "
            + "or name the change with EQ_BUDGET_CHANGE");
        // Before the commit it starts from is built, which takes minutes.
        var bought = Environment.GetEnvironmentVariable("EQ_DOCUMENT_BOUGHT");
        bought.Should().NotBeNullOrWhiteSpace("a delta says what its bytes bought: set EQ_DOCUMENT_BOUGHT");
        var basis = ChangeGrowth.Base(root, BaseVariable);
        basis.Should().NotBeNull($"a change is measured against the commit it starts from: {BaseVariable}, or the branch's "
            + "fork from origin/main");
        var budget = DocumentBudget.Load(root);
        var before = await ServedDocuments.SizesAt(root, basis!, measured.Keys);
        var own = budget.Moved(change!, before, measured, bought!);
        output.WriteLine($"recording {RuntimeBudget.Text(own.Bytes)} bytes a document for {change}, and {own.Routes.Count} route(s) by their own, measured from {basis}");
        budget.Write(root, own, before, measured);
    }
}
