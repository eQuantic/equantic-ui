namespace eQuantic.UI.Server.Tests;

/// <summary>
/// The documents' budget as it is recorded (#2283, #2878): a RECORD per route, the bytes the last release folded, in
/// <c>Budgets/documents/&lt;route&gt;.json</c>, and a DELTA per change that moved a document, in
/// <c>Budgets/documents/changes/&lt;change&gt;.json</c>. What a route is held to is its record and every delta.
/// <para>
/// A record per route kept two changes to two pages apart, and a change to what every page carries, the shell, the
/// theme or the vocabulary's classes, wrote all of them: any two such changes conflicted in every record, so each had to
/// land, and the next one to merge, measure and run its CI again. A delta says the bytes every route moved by once,
/// and names only the routes that moved by something else. A page another change adds takes the first number too, which
/// is right for it: it carries the same shell.
/// </para>
/// </summary>
internal sealed class DocumentBudget
{
    public const string RecordFolder = "tests/eQuantic.UI.Server.Tests/Budgets/documents";
    public const string DeltaFolder = RecordFolder + "/changes";

    /// <summary>
    /// What a document may grow over its budget before it fails: the noise of a page that writes the time or a
    /// quote, never an allowance, since a change that grows a page records it.
    /// </summary>
    private const double Growth = 0.01;

    /// <summary>What a document may lose before its budget has to follow it down, so a saving is kept rather than
    /// left as headroom the next change spends without anyone deciding to.</summary>
    private const double Shrink = 0.05;

    private DocumentBudget(IReadOnlyDictionary<string, DocumentRecord> records, IReadOnlyList<ChangeDelta> deltas)
    {
        Records = records;
        Deltas = deltas;
    }

    /// <summary>The records the last release folded, by route, and those of the pages added since.</summary>
    public IReadOnlyDictionary<string, DocumentRecord> Records { get; }

    /// <summary>Each change's delta, by the change's name.</summary>
    public IReadOnlyList<ChangeDelta> Deltas { get; }

    /// <summary>What a recorded route is held to: its record and every delta the record does not hold.</summary>
    public long BytesOf(string route) => Records[route].Bytes + Over(Records[route]).Sum(delta => delta.Of(route));

    /// <summary>The budget recorded under <paramref name="root"/>.</summary>
    public static DocumentBudget Load(string root)
    {
        var folder = Path.Combine(root, RecordFolder);
        var records = Directory.Exists(folder) ? Directory.GetFiles(folder, "*.json").Select(DocumentRecord.Read) : [];
        return new DocumentBudget(
            records.ToDictionary(record => record.Route, StringComparer.Ordinal),
            ChangeDelta.ReadAll(Path.Combine(root, DeltaFolder)));
    }

    /// <summary>
    /// What is wrong with documents of these sizes. The routes are the ones the sample declares, so a page added
    /// without a record fails, and a record whose page is gone fails too. A delta that names a page that is gone
    /// says nothing about any other, so it is left for the fold to drop.
    /// </summary>
    public IEnumerable<string> Faults(IReadOnlyDictionary<string, long> measured)
    {
        foreach (var (route, bytes) in measured)
        {
            if (!Records.TryGetValue(route, out var record))
            {
                yield return $"{route} has no record at {RecordFolder}/{DocumentRecord.FileOf(route)}: EQ_UPDATE_DOCUMENT_BUDGET=1 writes it";
                continue;
            }

            var budget = BytesOf(route);
            var held = $"its budget of {RuntimeBudget.Text(budget)}, a record of {RuntimeBudget.Text(record.Bytes)} and what {Over(record).Count()} change(s) moved it by";
            if (bytes > budget * (1 + Growth))
                yield return $"{route} is {RuntimeBudget.Text(bytes)} bytes, past {held}: a change that grows a page's document records "
                    + "it (EQ_UPDATE_DOCUMENT_BUDGET=1), and says what the bytes bought (EQ_DOCUMENT_BOUGHT)";
            else if (bytes < budget * (1 - Shrink))
                yield return $"{route} is {RuntimeBudget.Text(bytes)} bytes, well under {held}: record the saving "
                    + "(EQ_UPDATE_DOCUMENT_BUDGET=1, with EQ_DOCUMENT_BOUGHT) so the next change cannot spend it unseen";
        }

        foreach (var route in Records.Keys.Where(route => !measured.ContainsKey(route)))
            yield return $"{route} is recorded, and the sample declares no such page any more";
    }

    /// <summary>
    /// The delta of <paramref name="change"/>: what each document measures over what it weighed in the commit the change is
    /// measured from (<paramref name="before"/>, <see cref="ServedDocuments.SizesAt"/>), so it holds the change's own bytes and
    /// none that <c>main</c> moved with no delta, which every open change would have counted again. The bytes most routes moved
    /// by are said once, and a route that moved by something else says its own. A page the change adds moved by nothing: its
    /// record is its whole size.
    /// </summary>
    public ChangeDelta Moved(string change, IReadOnlyDictionary<string, long> before, IReadOnlyDictionary<string, long> measured, string bought)
    {
        var moved = measured.Where(route => !Adds(route.Key, before))
            .ToDictionary(route => route.Key, route => route.Value - before[route.Key], StringComparer.Ordinal);
        var most = moved.Values.GroupBy(bytes => bytes).OrderByDescending(routes => routes.Count())
            .ThenBy(routes => Math.Abs(routes.Key)).Select(routes => routes.Key).FirstOrDefault();
        return new ChangeDelta(change, most, bought,
            moved.Where(route => route.Value != most).ToDictionary(StringComparer.Ordinal));
    }

    /// <summary>
    /// Writes <paramref name="own"/> under <paramref name="root"/>, and never a record another change wrote. A page the change
    /// adds gets the record it has not, its whole size and the deltas that size holds, and a page it removes loses its own:
    /// each is a file no other change writes.
    /// </summary>
    public void Write(string root, ChangeDelta own, IReadOnlyDictionary<string, long> before, IReadOnlyDictionary<string, long> measured)
    {
        var folder = Path.Combine(root, RecordFolder);
        Directory.CreateDirectory(folder);
        own.Write(Path.Combine(root, DeltaFolder));
        var holds = Deltas.Select(delta => delta.Change).Append(own.Change).Distinct().Order(StringComparer.Ordinal).ToList();
        foreach (var (route, bytes) in measured.Where(route => Adds(route.Key, before)))
            new DocumentRecord(route, bytes, holds).Write(folder);
        foreach (var gone in Records.Keys.Where(route => !measured.ContainsKey(route)))
            File.Delete(Path.Combine(folder, DocumentRecord.FileOf(gone)));
    }

    /// <summary>Whether the change adds the page: the commit it starts from does not serve it, so any record it has is the
    /// change's own, or it has none.</summary>
    private bool Adds(string route, IReadOnlyDictionary<string, long> before) => !before.ContainsKey(route) || !Records.ContainsKey(route);

    /// <summary>The deltas that move a page over its record: every one its bytes do not hold already.</summary>
    private IEnumerable<ChangeDelta> Over(DocumentRecord record) => Deltas.Where(delta => !record.Holds.Contains(delta.Change));
}
