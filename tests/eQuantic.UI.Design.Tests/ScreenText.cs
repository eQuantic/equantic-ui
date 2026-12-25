using FluentAssertions;
using Microsoft.CodeAnalysis.Text;

namespace eQuantic.UI.Design.Tests;

/// <summary>A screen's text as the editor holds it: where a fragment of it is, and what an edit makes of it.</summary>
internal static class ScreenText
{
    /// <summary>The origin of a fragment's first appearance, zero-based like the stamp and the editor.</summary>
    public static string Origin(string path, string source, string fragment)
    {
        var at = source.IndexOf(fragment, StringComparison.Ordinal);
        at.Should().BeGreaterThanOrEqualTo(0, $"the screen should contain '{fragment}'");
        var lines = SourceText.From(source).Lines;
        var (start, end) = (lines.GetLinePosition(at), lines.GetLinePosition(at + fragment.Length));
        return $"{path}|{start.Line}:{start.Character}|{end.Line}:{end.Character}";
    }

    public static string Apply(string source, EditResult edit)
    {
        var text = SourceText.From(source);
        return text.Replace(
            TextSpan.FromBounds(
                text.Lines[edit.StartLine].Start + edit.StartColumn,
                text.Lines[edit.EndLine].Start + edit.EndColumn),
            edit.NewText).ToString();
    }
}
