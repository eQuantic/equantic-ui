using System.Text.RegularExpressions;
using BenchBoard.Data;

namespace BenchBoard.Harness.Editors;

/// <summary>
/// One of the documents the editors open, and the state each gesture has to leave it in, worked out here from the text: an
/// editor is compared with what the gesture means, not only with the other two.
/// </summary>
public sealed partial class EditorFile
{
    /// <summary>What a person types on the middle line. No document has a z.</summary>
    public const string Typed = "zq1 = value + total";

    /// <summary>What is typed at a hundred carets at once.</summary>
    public const string TypedAtEveryCaret = "zq2";

    private const int Carets = 100;

    private readonly string[] _lines;
    private readonly Dictionary<string, int> _times;

    public EditorFile(string name)
    {
        Name = name;
        _lines = new EditorDocuments().Of(name).Split('\n');
        _times = _lines.CountBy(line => line).ToDictionary();
    }

    public string Name { get; }

    public string First => _lines[0];

    /// <summary>Another line of the first view, which with the first one tells the element the lines are drawn in.</summary>
    public string SecondLandmark => _lines[4];

    public string Last => _lines[^1];

    private int Middle => _lines.Length / 2;

    /// <summary>A line drawn once the middle is in view: the nearest after it that the file has once.</summary>
    public string MiddleLandmark => _lines.Skip(Middle + 1).First(line => line.Length > 0 && _times[line] == 1);

    /// <summary>A line drawn once the last of the hundred carets is in view: the nearest before it that the file has once.</summary>
    public string CaretsLandmark => _lines.Take(Middle + Carets).Reverse().First(line => line.Length > 0 && _times[line] == 1);

    public EditorState Opened => EditorState.Of(_lines, 0, 0);

    public EditorState AtTheMiddle => EditorState.Of(_lines, Middle, _lines[Middle].Length);

    public EditorState WithTheText
    {
        get
        {
            var lines = _lines.ToArray();
            lines[Middle] += Typed;
            return EditorState.Of(lines, Middle, lines[Middle].Length);
        }
    }

    public EditorState AtTheEnd => EditorState.Of(_lines, _lines.Length - 1, Last.Length);

    public EditorState WithCarets => EditorState.Of(_lines, Middle + Carets - 1, 0, Carets);

    public EditorState WithCaretsTyped
    {
        get
        {
            var lines = _lines.ToArray();
            for (var i = 0; i < Carets; i++) lines[Middle + i] = TypedAtEveryCaret + lines[Middle + i];
            return EditorState.Of(lines, Middle + Carets - 1, TypedAtEveryCaret.Length, Carets);
        }
    }

    /// <summary>With every match replaced. Where the caret stands then is each editor's own choice.</summary>
    public EditorState Replaced => EditorState.Of(_lines.Select(line => Match().Replace(line, "amount")).ToArray(), 0, 0);

    /// <summary>The number, from 0, of the line a view starts on, by the lines it shows, or null when the file has no such run.</summary>
    public int? LineOf(IReadOnlyList<string> shown)
    {
        for (var at = 0; at + shown.Count <= _lines.Length; at++)
        {
            var i = 0;
            while (i < shown.Count && _lines[at + i].TrimEnd() == shown[i].TrimEnd()) i++;
            if (i == shown.Count) return at;
        }

        return null;
    }

    [GeneratedRegex(@"\bvalue\b")]
    private static partial Regex Match();
}
