using eQuantic.UI.Primitives;

namespace eQuantic.UI.Code;

/// <summary>
/// A list as it crosses: the labels, and once each what the entries have beside one, their shapes. Hundreds of entries share a few of
/// them, a kind with the characters that accept it, and a list is sent while a person types.
/// </summary>
/// <param name="Labels">The entries' labels, in the list's order.</param>
/// <param name="Shape">For each entry, which of the shapes is its own.</param>
/// <param name="Shapes">The entries that differ in more than their label, without it.</param>
/// <param name="IsIncomplete">Whether the next letter asks again.</param>
internal sealed record CodeListing(IReadOnlyList<string> Labels, IReadOnlyList<int> Shape, IReadOnlyList<CodeListedEntry> Shapes,
    bool IsIncomplete)
{
    /// <summary>
    /// The entries of <paramref name="list"/> the word that ends at <paramref name="position"/> matches, in the list's order. Past
    /// <paramref name="most"/> only the best of them, by the editor's own order, and the list is incomplete. One the provider
    /// preselected goes with them wherever it stands, since the editor opens on it.
    /// <para>
    /// An entry this word does not match is one no longer word matches, so what is left out here is not missed.
    /// </para>
    /// </summary>
    [ServerOnly]
    internal static (IReadOnlyList<CodeCompletionItem> Items, bool IsIncomplete) Best(CodeCompletionList list, CodeDocument document,
        CodePosition position, int most)
    {
        var caret = document.Clamp(position);
        var start = document.WordStart(caret);
        var line = document.Line(caret.Line);
        var matched = new List<(int At, int Score, string Key)>();
        for (var i = 0; i < list.Items.Count; i++)
        {
            var item = list.Items[i];
            if (CodeFuzzyMatch.Of(CodeCompletionRank.TypedOver(line, start, caret, item.Replacing), item.FilterText ?? item.Label) is { } match)
                matched.Add((i, match.Score, CodeCompletionRank.KeyOf(item)));
        }
        var isCut = matched.Count > most;
        if (isCut)
        {
            matched.Sort((a, b) => Ranked(list, a, b));
            matched = [.. matched.Take(most), .. matched.Skip(most).Where(each => list.Items[each.At].Preselect)];
            matched.Sort((a, b) => a.At - b.At);
        }
        return (matched.Select(each => list.Items[each.At]).ToList(), list.IsIncomplete || isCut);
    }

    /// <summary>Which of two entries the editor shows first, and the provider's order between two it ranks alike.</summary>
    [ServerOnly]
    private static int Ranked(CodeCompletionList list, (int At, int Score, string Key) a, (int At, int Score, string Key) b)
    {
        var ranked = CodeCompletionRank.Compare(a.Score, a.Key, list.Items[a.At].Label, b.Score, b.Key, list.Items[b.At].Label);
        return ranked != 0 ? ranked : a.At - b.At;
    }

    /// <summary><paramref name="items"/> as they cross.</summary>
    [ServerOnly]
    internal static CodeListing Of(IReadOnlyList<CodeCompletionItem> items, bool isIncomplete)
    {
        var shapes = new List<CodeListedEntry>();
        var shape = new List<int>();
        // The characters are compared by what they are: a provider makes a list of them for each entry.
        var known = new Dictionary<(CodeListedEntry Entry, string? Accepting), int>();
        foreach (var item in items)
        {
            var bare = CodeListedEntry.Of(item with { Label = "", SortText = item.SortText == item.Label ? null : item.SortText });
            var key = (bare with { Item = bare.Item with { CommitCharacters = null } }, item.CommitCharacters is null ? null : string.Concat(item.CommitCharacters));
            if (!known.TryGetValue(key, out var at))
            {
                at = shapes.Count;
                known.Add(key, at);
                shapes.Add(bare);
            }
            shape.Add(at);
        }
        return new CodeListing(items.Select(item => item.Label).ToList(), shape, shapes, isIncomplete);
    }

    /// <summary>The list as its provider made it.</summary>
    internal CodeCompletionList Whole()
    {
        var items = new List<CodeCompletionItem>();
        for (var i = 0; i < Labels.Count; i++) items.Add(Shapes[Shape[i]].Whole() with { Label = Labels[i] });
        return new CodeCompletionList(items, IsIncomplete);
    }
}
