using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Components;

/// <summary>
/// The words a merge reads once. A part that names or describes a control stands somewhere, and a merge around both reads
/// it there: the control the merge makes its stop then says those words no more, or a reader would hear them twice (#2856).
///
/// <para>The web keeps the same account in the ids an element lists (<c>MergedReading.Merge</c>): the ids of what the merge
/// read leave the control's list, and the ones left are of words read nowhere else. Here the walk keeps it by the stops it
/// announced and the parts it met.</para>
/// </summary>
internal sealed class MergedParts
{
    /// <summary>A stop parts name: where it is laid out, the name it has without them, and what is said for it, a part's
    /// words or, with no part, those an inner merge joined.</summary>
    internal sealed record Name(LayoutNode Nameable, string? Own, IReadOnlyList<NamedByParts.Said> Said);

    /// <summary>A stop parts describe: where it is laid out, the description it has without them, the parts, and the
    /// description they make.</summary>
    internal sealed record Description(LayoutNode Nameable, string? Own, IReadOnlyList<NamedByParts.Said> Parts, string? Whole);

    // Each part the walk met: the names of the controls in it, and whether it says anything else.
    private readonly Dictionary<LayoutNode, (string? Controls, bool Words)> _read = new(ReferenceEqualityComparer.Instance);

    /// <summary>The stops parts name, by the id each is announced with: one account for the frame, since a stop has one id
    /// in it, whatever walk announced it.</summary>
    internal Dictionary<int, Name> Named { get; private init; } = [];

    /// <summary>The stops parts describe, kept as <see cref="Named"/> is.</summary>
    internal Dictionary<int, Description> Described { get; private init; } = [];

    /// <summary>The stops announced after one that says their words already: the links that are runs of a text, and the
    /// headings a table's cell holds.</summary>
    internal HashSet<int> Runs { get; private init; } = [];

    /// <summary>The stops in a group its author named, which a part around that group does not say.</summary>
    internal HashSet<int> Apart { get; private init; } = [];

    /// <summary>The account of a walk inside this one: the same stops, and parts of its own until
    /// <see cref="Take"/>.</summary>
    internal MergedParts Inside() => new() { Named = Named, Described = Described, Runs = Runs, Apart = Apart };

    /// <summary>The walk met <paramref name="part"/> and read what it holds where it stands, but for
    /// <paramref name="controls"/>, the names of the controls in it, which are stops of their own: <paramref name="words"/>
    /// when there was anything else to read.</summary>
    internal void Read(LayoutNode part, string? controls, bool words) => _read[part] = (controls, words);

    /// <summary>What a walk inside this one read is read here too: its words are in this walk's.</summary>
    internal void Take(MergedParts inside)
    {
        foreach (var (part, read) in inside._read) _read[part] = read;
    }

    /// <summary>What <paramref name="stop"/> says where it stands in the merge laid out at <paramref name="merge"/>, or
    /// null: its name, but for the words of a part, or of the text or the cell announced before it, which the merge reads in
    /// their own place. A container a part names says nothing, since what it holds is read where it stands, unless the merge read
    /// nothing in its parts but controls, or nothing at all. With no part inside the merge a stop says its own name.</summary>
    internal string? Say(SemanticNode stop, LayoutNode merge)
    {
        if (!Named.TryGetValue(stop.Id, out var name)) return Runs.Contains(stop.Id) ? null : stop.Label;
        var inside = name.Said.Where(said => !Beside(said, merge)).ToList();
        return inside.Count == 0 ? name.Own
            : SemanticsVisitor.IsControl(stop.Role) ? Joined(inside.Select(said => Left(name.Nameable, said)))
            : inside.Any(said => said.Part is null || (_read.TryGetValue(said.Part, out var read) && read.Words)) ? null
            : name.Own;
    }

    /// <summary>The merge laid out at <paramref name="merge"/> made <paramref name="stop"/> its one stop, named
    /// <paramref name="label"/> and then what the parts outside the merge name it by, as the web lists them last. A merge
    /// around this one reads that name whole, and those parts where they stand. A merge with nothing to join to the stop, a
    /// null label and no part inside, leaves it as it was.</summary>
    internal SemanticNode Merge(SemanticNode stop, LayoutNode merge, string? label)
    {
        // A link's name is the merge's from now on, and no longer only its text's words.
        Runs.Remove(stop.Id);
        if (label is null)
        {
            if (!Named.TryGetValue(stop.Id, out var its) || its.Said.All(said => Beside(said, merge))) return stop;
            label = Say(stop, merge) ?? "";
        }
        var merged = stop with { Label = label };
        if (Named.TryGetValue(stop.Id, out var name))
        {
            var beside = name.Said.Where(said => Beside(said, merge)).ToList();
            Named[stop.Id] = name with { Said = [new(null, label), .. beside] };
            merged = stop with { Label = Joined([label, .. beside.Select(said => said.Words)]) ?? "" };
        }

        if (!Described.TryGetValue(stop.Id, out var described)) return merged;
        var parts = described.Parts
            .Select(said => said with { Words = Left(described.Nameable, said) ?? "" })
            .Where(said => said.Words.Length > 0)
            .ToList();
        var whole = Joined([described.Own, .. parts.Select(said => said.Words)]);
        Described[stop.Id] = described with { Parts = parts, Whole = whole };
        // What the walk said after the parts, a sortable item's instructions, still follows.
        var after = merged.Description?[(described.Whole?.Length ?? 0)..].TrimStart();
        return merged with { Description = Joined([whole, after]) };
    }

    private static bool Beside(NamedByParts.Said said, LayoutNode merge) =>
        said.Part is { } part && !NamedByParts.Holds(merge, part);

    /// <summary>What a part still says for the stop it reaches: all it holds when it stands inside the stop, or where no
    /// reader hears it, and otherwise only what was not read where it stands.</summary>
    private string? Left(LayoutNode nameable, NamedByParts.Said said) =>
        said.Part is { } part && !NamedByParts.Holds(nameable, part) && _read.TryGetValue(part, out var read)
            ? read.Controls
            : said.Words;

    /// <summary>The words that say something, joined, or null when none does.</summary>
    internal static string? Joined(IEnumerable<string?> words) =>
        string.Join(" ", words.Where(said => !string.IsNullOrWhiteSpace(said))) is { Length: > 0 } joined ? joined : null;
}
