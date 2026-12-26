namespace eQuantic.UI.Primitives;

/// <summary>
/// The whole text a code surface holds, where its selection stands in it, and which spans of it are drawn on no row
/// (#2262): <see cref="TextReading"/> with nothing left out, for a platform whose readers fetch the text themselves.
/// <para>
/// A line a fold hides is in the text, so an offset means the same place whatever is folded, and folding edits nothing.
/// But nobody sees it, and a caret steps over it: a reader that speaks what the caret moved over leaves it out.
/// </para>
/// </summary>
/// <param name="Text">The whole text.</param>
/// <param name="Anchor">Where the selection starts, in UTF-16 code units of <paramref name="Text"/>: the end that stays
/// when it is extended.</param>
/// <param name="Focus">Where the selection ends, in UTF-16 code units of <paramref name="Text"/>: the caret.</param>
/// <param name="Hidden">The spans of <paramref name="Text"/> the surface draws on no row, in their order and apart, or null
/// when it draws every line. The same list as long as they are the same, since a node is compared with the one before.</param>
[ServerOnly]
public readonly record struct WholeReading(string Text, int Anchor, int Focus, IReadOnlyList<Range>? Hidden = null)
{
    /// <summary>The whole of a surface whose <paramref name="reading"/> leaves nothing out.</summary>
    public static WholeReading Of(TextReading reading) => new(reading.Text, reading.Anchor, reading.Focus);
}
