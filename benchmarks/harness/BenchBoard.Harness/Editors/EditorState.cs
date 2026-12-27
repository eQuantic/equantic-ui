using System.Globalization;
using System.Text.RegularExpressions;

namespace BenchBoard.Harness.Editors;

/// <summary>What a page says of its editor, by its own <c>read</c> (benchmarks/editors/CONTRACT.md).</summary>
/// <param name="Hash">FNV-1a over the text's UTF-16 units, in eight hexadecimal digits.</param>
/// <param name="Line">The main caret's line, from 0.</param>
/// <param name="Column">The main caret's column in UTF-16 units, from 0.</param>
public sealed partial record EditorState(int Lines, int Length, string Hash, int Line, int Column, int Carets)
{
    /// <summary>The state of an editor that holds these lines.</summary>
    public static EditorState Of(IReadOnlyList<string> lines, int line, int column, int carets = 1)
    {
        var hash = 2166136261u;
        var length = 0;
        void Add(char unit)
        {
            hash = unchecked((hash ^ unit) * 16777619u);
            length++;
        }

        for (var i = 0; i < lines.Count; i++)
        {
            if (i > 0) Add('\n');
            foreach (var unit in lines[i]) Add(unit);
        }

        return new EditorState(lines.Count, length, hash.ToString("x8", CultureInfo.InvariantCulture), line, column, carets);
    }

    public static EditorState Parse(string text)
    {
        var read = Form().Match(text.Trim());
        if (!read.Success) throw new FormatException($"'{text}' is not what CONTRACT.md says `read` writes.");
        int Number(int group) => int.Parse(read.Groups[group].Value, CultureInfo.InvariantCulture);
        return new EditorState(Number(1), Number(2), read.Groups[3].Value, Number(4), Number(5), Number(6));
    }

    /// <summary>Whether the text is the same, wherever the carets are.</summary>
    public bool HasTheTextOf(EditorState other) => (Lines, Length, Hash) == (other.Lines, other.Length, other.Hash);

    public override string ToString() => $"lines={Lines} length={Length} hash={Hash} caret={Line}:{Column} carets={Carets}";

    [GeneratedRegex(@"^lines=(\d+) length=(\d+) hash=([0-9a-f]{8}) caret=(\d+):(\d+) carets=(\d+)$")]
    private static partial Regex Form();
}
