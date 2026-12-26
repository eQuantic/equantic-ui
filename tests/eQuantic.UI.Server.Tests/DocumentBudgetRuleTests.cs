namespace eQuantic.UI.Server.Tests;

/// <summary>
/// The rules of the documents' budget apart from a page (#2878), each over a repository of its own: what a change
/// writes, what a route is held to, and that two changes to what every page carries land in either order.
/// </summary>
public sealed class DocumentBudgetRuleTests : IDisposable
{
    private readonly string _root = Directory.CreateTempSubdirectory("eq-documents-").FullName;

    public DocumentBudgetRuleTests() =>
        Write(DocumentBudget.Load(_root), "the-base", Sizes(("/", 1_000), ("/sheet", 5_000), ("/table", 3_000)));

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
    public void ARoutesRecord_IsAFileOfItsOwn(string route, string file) => DocumentBudget.FileOf(route).Should().Be(file);

    /// <summary>A change to what every page carries says it once, names the page that moved by something else, and
    /// writes no record: that is the file two such changes met on.</summary>
    [Fact]
    public void AChangeThatGrowsEveryDocument_WritesOneFileOfItsOwn()
    {
        var records = Records();

        Write(DocumentBudget.Load(_root), "feat-a-shell", Sizes(("/", 1_040), ("/sheet", 5_065), ("/table", 3_040)));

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
        Write(DocumentBudget.Load(_root), "feat-a", Sizes(("/", 1_040), ("/sheet", 5_040), ("/table", 3_040)));
        Write(DocumentBudget.Load(_root), "fix-b", Sizes(("/", 1_040), ("/sheet", 5_140), ("/table", 3_040)));
        DocumentBudget.Load(_root).Deltas.Single(delta => delta.Change == "fix-b").Of("/sheet").Should().Be(100, "the other change's 40 are its own");

        Write(DocumentBudget.Load(_root), "feat-a", Sizes(("/", 1_010), ("/sheet", 5_110), ("/table", 3_010)));
        DocumentBudget.Load(_root).BytesOf("/sheet").Should().Be(5_110);
        DocumentBudget.Load(_root).Deltas.Should().HaveCount(2);

        Write(DocumentBudget.Load(_root), "feat-a", Sizes(("/", 1_000), ("/sheet", 5_100), ("/table", 3_000)));
        DocumentBudget.Load(_root).Deltas.Select(delta => delta.Change).Should().Equal(["fix-b"], "a change that moves nothing records nothing");
    }

    /// <summary>A document past its record and every delta fails, and so does one well under them, whose saving is
    /// recorded before the next change can spend it.</summary>
    [Fact]
    public void ADocumentPastItsRecordAndItsDeltas_Fails()
    {
        Write(DocumentBudget.Load(_root), "feat-a", Sizes(("/", 1_100), ("/sheet", 5_100), ("/table", 3_100)));
        var budget = DocumentBudget.Load(_root);

        budget.Faults(Sizes(("/", 1_105), ("/sheet", 5_140), ("/table", 3_100))).Should().BeEmpty("a page's noise is within 1% of its budget");
        budget.Faults(Sizes(("/", 1_120), ("/sheet", 5_100), ("/table", 3_100))).Should().ContainSingle()
            .Which.Should().StartWith("/ is 1,120 bytes, past its budget of 1,100, a record of 1,000");
        budget.Faults(Sizes(("/", 1_000), ("/sheet", 5_100), ("/table", 3_100))).Should().ContainSingle()
            .Which.Should().StartWith("/ is 1,000 bytes, well under its budget of 1,100");
    }

    /// <summary>A page is held from the day it is added: without a record it fails, and the one a change writes for
    /// it leaves out what every delta says of it, its own included.</summary>
    [Fact]
    public void APageAddedOrRemoved_FailsWithoutItsRecord()
    {
        Write(DocumentBudget.Load(_root), "feat-a-shell", Sizes(("/", 1_040), ("/sheet", 5_040), ("/table", 3_040)));
        var measured = Sizes(("/", 1_047), ("/new", 2_047), ("/sheet", 5_047));
        DocumentBudget.Load(_root).Faults(measured).Should().BeEquivalentTo(
        [
            $"/new has no record at {DocumentBudget.RecordFolder}/new.json: EQ_UPDATE_DOCUMENT_BUDGET=1 writes it",
            "/table is recorded, and the sample declares no such page any more",
        ]);

        Write(DocumentBudget.Load(_root), "feat-a-page", measured);

        var budget = DocumentBudget.Load(_root);
        budget.Faults(measured).Should().BeEmpty();
        budget.Records.Should().Equal(new Dictionary<string, long> { ["/"] = 1_000, ["/new"] = 2_000, ["/sheet"] = 5_000 });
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
            Write(DocumentBudget.Load(_root), branch, sizes);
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

    /// <summary>What a recording run does with documents of these sizes, for <paramref name="change"/>.</summary>
    private void Write(DocumentBudget budget, string change, SortedDictionary<string, long> measured) =>
        budget.Write(_root, budget.Moved(change, measured, $"what {change} bought"), measured);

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
