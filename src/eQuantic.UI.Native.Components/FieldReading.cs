using System.Text;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Components;

/// <summary>
/// A field's text as a platform's reader reads through it, and what happened to it between two frames (#2262).
/// <para>
/// <em>How does Flutter solve it?</em> Its field hands every platform the whole of its value, so an offset means the same
/// place before and after a move. A code surface's VALUE is the lines around its caret, which is what a reader says when it
/// lands there, and those are other lines after every move. So a reader that fetches the text itself is handed the whole
/// the node carries beside the value (<see cref="SemanticNode.Whole"/>).
/// </para>
/// </summary>
public static class FieldReading
{
    /// <summary>
    /// The most of a field's text one event hands a reader on Android, in UTF-16 code units. An event crosses to the system
    /// in the half of a process's binder buffer kept for calls nobody waits for, about 508 KB that every event on its way
    /// shares, and one that finds no room is dropped without a word. An edit's event carries the text before it in UTF-8 and
    /// the text after it in UTF-16, and the event of the caret that moved with it the text after once more: up to seven bytes
    /// for each code unit. At this length two keystrokes on their way fit, whatever the script.
    /// <para>
    /// Android's own field keeps to 100,000 (<c>TextUtils.trimToParcelableSize</c>), a bound on one text of one event, and
    /// hands over the start of a longer text whole, wherever its caret stands. Here a longer text turns pages
    /// (<see cref="PartOf(string, int, int)"/>), so a shorter page takes nothing from a reader.
    /// </para>
    /// </summary>
    public const int AndroidLimit = 32_000;

    /// <summary>The whole text of a field and where the selection stands in it: what its node carries beside its value, or
    /// the value when that is all there is.</summary>
    public static (string Text, TextSelection? Selection) Of(SemanticNode node) => node.Whole is { } whole
        ? (whole.Text, new TextSelection(whole.Anchor, whole.Focus))
        : (node.Value ?? "", node.Selection);

    /// <summary>Where the lines a field's value holds start in its whole text: the node's value and its whole count the same
    /// caret, one from each start.</summary>
    public static int ValueStart(SemanticNode node) =>
        node.Whole is { } whole && node.Selection is { } selection ? whole.Focus - selection.Focus : 0;

    /// <summary>
    /// The part of <paramref name="text"/> handed to a platform that takes at most <paramref name="limit"/> code units: all
    /// of it when it fits, and otherwise a page around <paramref name="caret"/> that stays where it is while the caret moves
    /// inside it. Pages start half a limit apart and the caret stands an eighth of the limit or more from both ends of its
    /// page, but where the text itself ends, so a caret that moves on to the next page finds there the place it came from.
    /// A page starts at a line where one starts near by, and neither end splits a surrogate pair.
    /// </summary>
    public static FieldPart PartOf(string text, int caret, int limit)
    {
        if (text.Length <= limit) return new FieldPart(text, 0);
        var quarter = limit / 4;
        var step = limit / 2;
        var page = Math.Max(0, Math.Clamp(caret, 0, text.Length) - quarter) / step * step;
        var end = Math.Min(text.Length, page + limit);
        if (end < text.Length && char.IsLowSurrogate(text[end])) end--;
        var start = page;
        if (page > 0)
        {
            var line = text.IndexOf('\n', page - 1, quarter / 2);
            if (line >= 0) start = line + 1;
            else if (char.IsLowSurrogate(text[page])) start++;
        }
        return new FieldPart(text[start..end], start);
    }

    /// <summary>A field's part and the selection counted in it, an end that stands outside the part at the part's own
    /// end: what the platform is told the field holds.</summary>
    public static (FieldPart Part, TextSelection? Selection) PartOf(SemanticNode node, int limit)
    {
        var (text, selection) = Of(node);
        var part = PartOf(text, selection?.Focus ?? 0, limit);
        return (part, selection is { } stands ? In(part, stands) : null);
    }

    /// <summary>
    /// What a field's text and caret did from <paramref name="before"/> to <paramref name="now"/>, counted in the part of
    /// the text a platform that takes <paramref name="limit"/> code units is handed now; null when neither changed.
    /// </summary>
    public static FieldChange? Between(SemanticNode before, SemanticNode now, int limit)
    {
        var (textBefore, stood) = Of(before);
        var (text, stands) = Of(now);
        var part = PartOf(text, stands?.Focus ?? 0, limit);
        // Whether the place the reader remembers, counted in the part it had, is counted elsewhere in this one.
        var turned = stood is { } last && PartOf(textBefore, last.Focus, limit).Start != part.Start;
        var place = stood;
        if (FieldEdits.Between(textBefore, text) is (var from, var removed, var added))
        {
            // Both texts from the same place: what comes before an edit is the same in the two.
            var start = Math.Min(part.Start, textBefore.Length);
            var held = textBefore[start..Math.Min(textBefore.Length, start + limit)];
            int Within(int offset, int length) => Math.Clamp(offset - start, 0, length);
            var begins = Within(from, Math.Min(held.Length, part.Text.Length));
            var edit = new FieldEdit(held, begins, Within(from + removed, held.Length) - begins,
                Within(from + added, part.Text.Length) - begins);
            if (edit.Removed > 0 || edit.Added > 0)
                return new FieldChange(part.Text, edit, Carried: null,
                    stands is { } typed && (typed != stood || turned) ? In(part, typed) : null);
            // Edited out of what the reader is handed: nothing to say, and the place it remembers moved with the text.
            int Moved(int offset) => offset < from + removed ? Math.Min(offset, from) : offset + added - removed;
            if (stood is { } was) place = new TextSelection(Moved(was.Anchor), Moved(was.Focus));
        }
        TextSelection? carried = place is { } counted && (turned || place != stood) ? In(part, counted) : null;
        if (stands is not { } at || at == place)
            return carried is null ? null : new FieldChange(part.Text, Edit: null, carried, Selection: null);
        return (place is { } left && now.Whole is { } whole ? OverHidden(part, whole, left, at) : null)
            ?? new FieldChange(part.Text, Edit: null, carried, In(part, at));
    }

    /// <summary>
    /// A move over lines no row draws, as a caret's over a fold: null when it went over none. The reader speaks what lies
    /// between two places, so it is told the caret stood as far from where it stands as what is drawn between the two is
    /// long, and reads the move out of a text that holds just that there.
    /// </summary>
    private static FieldChange? OverHidden(FieldPart part, WholeReading whole, TextSelection left, TextSelection at)
    {
        if (whole.Hidden is not { } hidden) return null;
        var (from, to) = (Math.Min(left.Focus, at.Focus), Math.Max(left.Focus, at.Focus));
        var drawn = Drawn(whole.Text, hidden, from, to);
        if (drawn.Length == to - from) return null;
        var stands = In(part, at);
        // As much of it as the part has room for, from the caret on: a place is told inside the text.
        var down = at.Focus > left.Focus;
        var start = down ? Math.Max(0, stands.Focus - drawn.Length) : stands.Focus;
        var end = down ? stands.Focus : Math.Min(part.Text.Length, stands.Focus + drawn.Length);
        drawn = down ? drawn[^(end - start)..] : drawn[..(end - start)];
        var stood = down ? start : end;
        // A caret that went stood there whole, and the end of a selection that stays is where it was.
        var stays = left.Anchor != left.Focus || at.Anchor != at.Focus;
        return new FieldChange(part.Text, Edit: null, new TextSelection(stays ? In(part, left).Anchor : stood, stood), stands,
            string.Concat(part.Text.AsSpan(0, start), drawn, part.Text.AsSpan(end)));
    }

    /// <summary>What of <paramref name="text"/> between two offsets is outside every span of
    /// <paramref name="hidden"/>.</summary>
    private static string Drawn(string text, IReadOnlyList<Range> hidden, int from, int to)
    {
        var drawn = new StringBuilder();
        foreach (var span in hidden)
        {
            var (start, end) = (span.Start.GetOffset(text.Length), span.End.GetOffset(text.Length));
            if (end <= from) continue;
            if (start >= to) break;
            if (start > from) drawn.Append(text, from, start - from);
            from = Math.Min(end, to);
        }
        return drawn.Append(text, from, to - from).ToString();
    }

    /// <summary>
    /// What a reader is told of the fields a person types into, from one frame's semantics to the next's: a field is followed
    /// by its node's id, and one with no caret (<see cref="SemanticNode.Selection"/>) is edited by nobody and told nothing of,
    /// a sheet's surface among them, whose value is what it announces.
    /// <para>
    /// The field that holds the keyboard is told of whole, as Android's own field is told of only while it is focused. A code
    /// field without it can show what is typed elsewhere, as a formula bar does while a cell is typed into, and the text of
    /// another place once the person moves there. So its edit is told only when it moved its caret and ends there, which is
    /// how typing looks and another cell's text does not. Of any other edit the reader is told where the caret is counted now,
    /// with nothing to say of it.
    /// </para>
    /// </summary>
    /// <param name="before">The nodes of the frame before.</param>
    /// <param name="now">The nodes of this one.</param>
    /// <param name="focused">The id of the node that holds the keyboard, or null when none does.</param>
    /// <param name="limit">The most code units the platform takes.</param>
    public static IReadOnlyList<FieldTold> Told(IReadOnlyList<SemanticNode> before, IReadOnlyList<SemanticNode> now,
        int? focused, int limit)
    {
        if (before.Count == 0) return [];
        var was = new Dictionary<int, SemanticNode>(before.Count);
        foreach (var node in before) was[node.Id] = node;
        var told = new List<FieldTold>();
        for (var index = 0; index < now.Count; index++)
        {
            var node = now[index];
            if (!TypedInto(node) || node.Value is null || node.Selection is null) continue;
            if (!was.TryGetValue(node.Id, out var old) || Between(old, node, limit) is not { } change) continue;
            if (change.Edit is { } edit)
            {
                if (old.Value is null) change = change with { Edit = null };
                else if (node.Id != focused && change.Selection?.Focus != edit.From + edit.Added)
                {
                    // Nobody typed it, so neither the edit nor the move is anything to hear. The place the reader remembers
                    // is another one all the same, and it would read from the old one once the caret moves by hand.
                    if (change.Selection is not { } stands || Math.Max(stands.Focus, Remembered(old, limit)) <= Unheard) continue;
                    change = change with { Edit = null, Carried = stands, Selection = null };
                }
            }
            told.Add(new FieldTold(index, change));
        }
        return told;
    }

    /// <summary>How far into a text a place told over nothing to read can still be heard: a shell tells it over one space, which
    /// a reader would say between the first two places. A caret that went from one to the other stays told as it was.</summary>
    private const int Unheard = 1;

    /// <summary>The place a reader was told the caret stood at in <paramref name="node"/>, counted in the part it was
    /// handed.</summary>
    private static int Remembered(SemanticNode node, int limit) => PartOf(node, limit).Selection?.Focus ?? 0;

    /// <summary>A field a person types into: a text field, an editable combobox and a code field.</summary>
    public static bool TypedInto(SemanticNode node) =>
        node.Role is SemanticRole.TextField or SemanticRole.EditableComboBox or SemanticRole.CodeField;

    /// <summary>The placeholder <paramref name="node"/> shows now, that of a field that holds nothing (#3010), for the
    /// platforms that say a placeholder only while the field shows it.</summary>
    public static string? ShownPlaceholder(SemanticNode node) =>
        node is { Value: null or "", Placeholder: { Length: > 0 } placeholder } ? placeholder : null;

    /// <summary>A selection of the whole text counted in a part of it.</summary>
    private static TextSelection In(FieldPart part, TextSelection selection) => new(
        Math.Clamp(selection.Anchor - part.Start, 0, part.Text.Length),
        Math.Clamp(selection.Focus - part.Start, 0, part.Text.Length));
}
