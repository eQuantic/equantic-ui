namespace eQuantic.UI.Server.Tests;

/// <summary>
/// The rules of the documents' budget apart from a page (#2878), each over a repository of its own: what a change
/// writes, what a route is held to, and that two changes to what every page carries land in either order.
/// </summary>
public sealed class DocumentBudgetRuleTests : IDisposable
{
    private readonly string _root = Directory.CreateTempSubdirectory("eq-documents-").FullName;

    private static readonly SortedDictionary<string, long> Base = Sizes(("/", 1_000), ("/sheet", 5_000), ("/table", 3_000));

    public DocumentBudgetRuleTests() => Fold(Base);

    public void Dispose()
    {
        // Git writes its objects read-only, which Windows will not delete.
        foreach (var file in new DirectoryInfo(_root).EnumerateFiles("*", SearchOption.AllDirectories)) file.IsReadOnly = false;
        Directory.Delete(_root, recursive: true);
    }

    [Theory]
    [InlineData("/", "root.json")]
    [InlineData("/table", "table.json")]
    [InlineData("/frames/inside", "frames-inside.json")]
    public void ARoutesRecord_IsAFileOfItsOwn(string route, string file) => DocumentRecord.FileOf(route).Should().Be(file);

    /// <summary>A change to what every page carries says it once, names the page that moved by something else, and
    /// writes no record: that is the file two such changes met on.</summary>
    [Fact]
    public void AChangeThatGrowsEveryDocument_WritesOneFileOfItsOwn()
    {
        var records = Records();

        Write("feat-a-shell", Base, Sizes(("/", 1_040), ("/sheet", 5_065), ("/table", 3_040)));

        Records().Should().Equal(records, "a change never writes a record that exists");
        File.ReadAllText(Path.Combine(_root, DocumentBudget.DeltaFolder, "feat-a-shell.json")).ReplaceLineEndings("\n").Should().Be(
            """
            {
              "deltaBytes": 40,
              "routes": {
                "/sheet": 65
              },
              "bought": "what feat-a-shell bought"
            }

            """.ReplaceLineEndings("\n"));
    }

    /// <summary>Measured again, a change replaces its own delta, beside what the others say, and one that moves
    /// nothing any more loses its file.</summary>
    [Fact]
    public void AChangeMeasuredAgain_ReplacesItsOwnDelta()
    {
        Write("feat-a", Base, Sizes(("/", 1_040), ("/sheet", 5_040), ("/table", 3_040)));
        Write("fix-b", Sizes(("/", 1_040), ("/sheet", 5_040), ("/table", 3_040)), Sizes(("/", 1_040), ("/sheet", 5_140), ("/table", 3_040)));
        DocumentBudget.Load(_root).Deltas.Single(delta => delta.Change == "fix-b").Of("/sheet").Should().Be(100, "the other change's 40 are its own");

        Write("feat-a", Base, Sizes(("/", 1_010), ("/sheet", 5_010), ("/table", 3_010)));
        DocumentBudget.Load(_root).BytesOf("/sheet").Should().Be(5_110);
        DocumentBudget.Load(_root).Deltas.Should().HaveCount(2);

        Write("feat-a", Base, Base);
        DocumentBudget.Load(_root).Deltas.Select(delta => delta.Change).Should().Equal(["fix-b"], "a change that moves nothing records nothing");
    }

    /// <summary>A document past its record and every delta fails, and so does one well under them, whose saving is
    /// recorded before the next change can spend it.</summary>
    [Fact]
    public void ADocumentPastItsRecordAndItsDeltas_Fails()
    {
        Write("feat-a", Base, Sizes(("/", 1_100), ("/sheet", 5_100), ("/table", 3_100)));
        var budget = DocumentBudget.Load(_root);

        budget.Faults(Sizes(("/", 1_105), ("/sheet", 5_140), ("/table", 3_100))).Should().BeEmpty("a page's noise is within 1% of its budget");
        budget.Faults(Sizes(("/", 1_120), ("/sheet", 5_100), ("/table", 3_100))).Should().ContainSingle()
            .Which.Should().StartWith("/ is 1,120 bytes, past its budget of 1,100, a record of 1,000");
        budget.Faults(Sizes(("/", 1_000), ("/sheet", 5_100), ("/table", 3_100))).Should().ContainSingle()
            .Which.Should().StartWith("/ is 1,000 bytes, well under its budget of 1,100");
    }

    /// <summary>
    /// What <c>main</c> moved with no delta, 3% here and inside the margin a saving has, is in neither of two changes that
    /// each record their own few bytes. Measured against the records, each of them recorded it, and the second to land
    /// failed every page (found by the review).
    /// </summary>
    [Fact]
    public void WhatMainMovedWithNoDelta_IsInNoChangesOwn()
    {
        var main = Sizes(("/", 970), ("/sheet", 4_850), ("/table", 2_910));
        Write("feat-a", main, Sizes(("/", 972), ("/sheet", 4_852), ("/table", 2_912)));
        Write("feat-b", main, Sizes(("/", 973), ("/sheet", 4_853), ("/table", 2_913)));

        var budget = DocumentBudget.Load(_root);
        budget.Deltas.Select(delta => delta.Bytes).Should().Equal(2, 3);
        budget.Faults(Sizes(("/", 975), ("/sheet", 4_855), ("/table", 2_915))).Should().BeEmpty("both changes landed, and main was inside its budget");
    }

    /// <summary>A page is held from the day it is added: without a record it fails, and the one its change writes is its
    /// whole size, moved by a delta that lands beside it and by none it was measured with.</summary>
    [Fact]
    public void APageAddedOrRemoved_FailsWithoutItsRecord()
    {
        var main = Sizes(("/", 1_040), ("/sheet", 5_040), ("/table", 3_040));
        Write("feat-a-shell", Base, main);
        var measured = Sizes(("/", 1_047), ("/new", 2_047), ("/sheet", 5_047));
        DocumentBudget.Load(_root).Faults(measured).Should().BeEquivalentTo(
        [
            $"/new has no record at {DocumentBudget.RecordFolder}/new.json: EQ_UPDATE_DOCUMENT_BUDGET=1 writes it",
            "/table is recorded, and the sample declares no such page any more",
        ]);

        Write("feat-a-page", main, measured);
        Held().Should().Equal(measured);

        Write("feat-a-page", main, Sizes(("/", 1_047), ("/new", 2_100), ("/sheet", 5_047)));
        Held()["/new"].Should().Be(2_100, "the page is the change's own until it lands, so measuring it again writes it again");

        new ChangeDelta("feat-b-shell", 20, "a shell that grew beside it", ChangeDelta.NoRoutes).Write(Path.Combine(_root, DocumentBudget.DeltaFolder));
        Held()["/new"].Should().Be(2_120, "a shell that grows beside the page grows it too");
    }

    /// <summary>
    /// A release folds the deltas on <c>main</c> while the change that adds a page is open. The page's size holds them, folded
    /// or not, so its budget is still what it weighs: with a record less those deltas, the fold took them off it (found by the
    /// review).
    /// </summary>
    [Fact]
    public void APageOfAnOpenChange_StandsAcrossARelease()
    {
        var main = Sizes(("/", 1_040), ("/sheet", 5_040), ("/table", 3_040));
        Write("feat-a-shell", Base, main);
        var measured = Sizes(("/", 1_047), ("/new", 2_047), ("/sheet", 5_047), ("/table", 3_047));
        Write("feat-a-page", main, measured);

        Fold(main, "feat-a-shell");

        Held().Should().Equal(measured);
    }

    /// <summary>A page the commit it starts from does not serve is the change's own, whatever wrote its record: one from the
    /// recorder of before, which says nothing it holds, is written again (found by the review).</summary>
    [Fact]
    public void APageRecordedBefore_IsWrittenAgain()
    {
        new DocumentRecord("/new", 1_990, []).Write(Path.Combine(_root, DocumentBudget.RecordFolder));
        var measured = Sizes(("/", 1_007), ("/new", 2_007), ("/sheet", 5_007), ("/table", 3_007));

        Write("feat-a-page", Base, measured);

        Held().Should().Equal(measured);
    }

    /// <summary>
    /// Two branches that each grow what every page carries, one of them one page by more, merge with no conflict in either
    /// order, and the budget after both is the record and both deltas. With one record per route and no delta, each
    /// of the two merges conflicted in every record.
    /// </summary>
    [Fact]
    public void TwoChangesThatGrowEveryDocument_MergeInEitherOrder()
    {
        Git("init", "-q", "-b", "main");
        Commit("the base");
        foreach (var (branch, sizes) in new[]
        {
            ("feat-a", Sizes(("/", 1_743), ("/sheet", 5_743), ("/table", 3_743))),
            ("feat-b", Sizes(("/", 1_893), ("/sheet", 6_029), ("/table", 3_893))),
        })
        {
            Git("checkout", "-q", "-b", branch, "main");
            Write(branch, Base, sizes);
            Commit(branch);
        }

        string[][] orders = [["feat-a", "feat-b"], ["feat-b", "feat-a"]];
        foreach (var order in orders)
        {
            Git("checkout", "-q", "-B", "landed", "main");
            foreach (var branch in order) Git("merge", "-q", "--no-ff", "-m", $"merge {branch}", branch);
            var budget = DocumentBudget.Load(_root);
            budget.Records.Keys.Select(budget.BytesOf).Should().BeEquivalentTo([1_000L + 743 + 893, 5_000L + 743 + 1_029, 3_000L + 743 + 893],
                string.Join(" then ", order));
        }
    }

    private static SortedDictionary<string, long> Sizes(params (string Route, long Bytes)[] sizes) =>
        new(sizes.ToDictionary(size => size.Route, size => size.Bytes), StringComparer.Ordinal);

    /// <summary>What a recording run does for <paramref name="change"/>, where the commit it starts from serves documents of
    /// <paramref name="before"/> and it serves <paramref name="measured"/>.</summary>
    private void Write(string change, SortedDictionary<string, long> before, SortedDictionary<string, long> measured)
    {
        var budget = DocumentBudget.Load(_root);
        budget.Write(_root, budget.Moved(change, before, measured, $"what {change} bought"), before, measured);
    }

    /// <summary>What a release leaves: a record for each page <c>main</c> serves, and none of the deltas it folded.</summary>
    private void Fold(SortedDictionary<string, long> main, params string[] changes)
    {
        var folder = Directory.CreateDirectory(Path.Combine(_root, DocumentBudget.RecordFolder)).FullName;
        foreach (var (route, bytes) in main) new DocumentRecord(route, bytes, []).Write(folder);
        foreach (var change in changes) File.Delete(Path.Combine(_root, DocumentBudget.DeltaFolder, change + ".json"));
    }

    /// <summary>What each recorded page is held to.</summary>
    private SortedDictionary<string, long> Held()
    {
        var budget = DocumentBudget.Load(_root);
        return new(budget.Records.Keys.ToDictionary(route => route, budget.BytesOf), StringComparer.Ordinal);
    }

    private Dictionary<string, string> Records() =>
        Directory.GetFiles(Path.Combine(_root, DocumentBudget.RecordFolder), "*.json").ToDictionary(file => file, File.ReadAllText);

    private void Commit(string message)
    {
        Git("add", "-A");
        Git("commit", "-q", "-m", message);
    }

    private void Git(params string[] arguments)
    {
        var (code, output, error) = ChildProcess.Git(
            ["-C", _root, "-c", "user.name=probe", "-c", "user.email=probe@example.invalid", "-c", "commit.gpgsign=false", "-c", "core.autocrlf=false", .. arguments],
            TimeSpan.FromMinutes(1));
        code.Should().Be(0, $"git {string.Join(' ', arguments)}: {output}{error}");
    }
}
