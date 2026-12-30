using eQuantic.UI.Primitives;

namespace eQuantic.UI.Code;

/// <summary>
/// What makes one text another: the lines between the first that differs and the last, and the lines in their place. Two texts an edit
/// apart share the lines it left alone, so finding them compares references.
/// </summary>
/// <param name="From">The first line that goes.</param>
/// <param name="Removed">How many go. One at least, as one at least is put there, so the break between two lines is never half of a
/// change.</param>
/// <param name="Lines">What is there in their place.</param>
internal sealed record CodeLinesChange(int From, int Removed, IReadOnlyList<string> Lines)
{
    /// <summary>The change from <paramref name="before"/> to <paramref name="after"/>.</summary>
    internal static CodeLinesChange Between(CodeDocument before, CodeDocument after)
    {
        var was = before.Lines;
        var now = after.Lines;
        var most = Math.Min(was.Count, now.Count) - 1;
        var first = 0;
        while (first < most && was[first] == now[first]) first++;
        var last = 0;
        while (last < most - first && was[was.Count - 1 - last] == now[now.Count - 1 - last]) last++;
        return new CodeLinesChange(first, was.Count - first - last, now.Skip(first).Take(now.Count - first - last).ToList());
    }

    /// <summary><paramref name="before"/> with the change made, or null when it is no change of that text: what says it came from
    /// elsewhere.</summary>
    [ServerOnly]
    internal CodeDocument? On(CodeDocument before)
    {
        if (From < 0 || Removed < 0 || From > before.LineCount || Removed > before.LineCount - From) return null;
        var lines = new List<string>(before.LineCount - Removed + Lines.Count);
        lines.AddRange(before.Lines.Take(From));
        lines.AddRange(Lines);
        lines.AddRange(before.Lines.Skip(From + Removed));
        return CodeDocument.FromLines(lines);
    }
}
