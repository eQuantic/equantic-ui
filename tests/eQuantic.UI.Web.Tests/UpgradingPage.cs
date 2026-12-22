using System.Text.RegularExpressions;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// What a merge of the wiki's Upgrading pages leaves behind that nobody wrote (#2401).
/// <para>
/// The pages merge with git's union driver (the wiki's <c>.gitattributes</c>), which never conflicts:
/// where two branches wrote at the same place it keeps both sides, one after the other. Two entries
/// appended under one release's heading come out whole that way, which is why the driver is there.
/// What it gets wrong it gets wrong in silence, and each shape of it is a rule here, measured on the
/// wiki's own history, where a merge conflicted on these pages 164 times, counting each page:
/// </para>
/// <list type="bullet">
/// <item>a release's heading twice, when two branches each added it;</item>
/// <item>a section's subsection heading twice in one release's section, or a bold line that opens a
/// paragraph ("What got simpler.") twice above its first subsection, where the release says what it
/// brought, when two branches each edited that line and both versions were kept. Inside an entry a
/// bold opening ("Nothing breaks.") is the entry's own, and two entries may each have one;</item>
/// <item>a heading with text right above it, when a merge in git's default conflict style shared the
/// blank line both entries ended with, and the second entry's heading met the first one's last line;</item>
/// <item>a list item with a line of text right above it, when the first two entries of a release just
/// opened, whose list of what got simpler is still empty, were merged as one block, and the second one's
/// bullet came out under the first one's last line. A list opens under a blank line, under its
/// introduction (a line ending in a colon, or a bold line alone such as "What got simpler." or
/// "Migration:"), or under another item, whose wrapped lines are indented.</item>
/// </list>
/// <para>
/// And the releases stand newest first, the order every reader reads them in. A fenced block is code
/// and is read as nothing here, indented under a list item or not.
/// </para>
/// </summary>
internal static partial class UpgradingPage
{
    /// <summary>A Markdown heading: one to six <c>#</c>, then a space. <c>#863).</c> at the start of a
    /// wrapped line is text.</summary>
    [GeneratedRegex(@"^#{1,6} ")]
    private static partial Regex Heading();

    /// <summary>A release's version at the end of its heading: <c>## To 0.3.0-preview.2</c>,
    /// <c>## Para 0.3.0-preview.2</c>.</summary>
    [GeneratedRegex(@"(\d+\.\d+\.\d+(?:-preview\.\d+)?)\s*$")]
    private static partial Regex Version();

    /// <summary>The bold words a paragraph opens with, up to their full stop: <c>**What got simpler.**</c>,
    /// whatever follows them on the line.</summary>
    [GeneratedRegex(@"^\*\*[^*]+\.\*\*")]
    private static partial Regex BoldLead();

    /// <summary>A bold line alone, the opening of a list: <c>**What got simpler.**</c>, <c>**Migration:**</c>.</summary>
    [GeneratedRegex(@"^\*\*[^*]+[.:]\*\*\s*$")]
    private static partial Regex BoldAlone();

    /// <summary>Whether <paramref name="above"/>, the line over a list item, is one no list opens under:
    /// text that neither introduces a list nor belongs to one.</summary>
    private static bool Strays(string above) =>
        above.Trim().Length > 0
        && !above.StartsWith("- ", StringComparison.Ordinal)
        && !above.StartsWith(' ')
        && !above.TrimEnd().EndsWith(':')
        && !BoldAlone().IsMatch(above);

    /// <summary>A line as an offence quotes it: its first sixty characters.</summary>
    private static string Clip(string line) => line.Length <= 60 ? line : line[..60] + "…";

    /// <summary>
    /// Each line of <paramref name="text"/> that breaks a rule, as <c>line N: what is wrong</c>, in the
    /// order of the page. Empty when the page is whole.
    /// </summary>
    public static IReadOnlyList<string> Offences(string text)
    {
        var lines = text.ReplaceLineEndings("\n").Split('\n');
        var offences = new List<string>();
        var releases = new Dictionary<string, int>(StringComparer.Ordinal);
        var section = new Dictionary<string, int>(StringComparer.Ordinal);
        (ReleaseNumber Number, string Heading, int Line)? newest = null;
        var fenced = false;
        var preamble = false;

        for (var index = 0; index < lines.Length; index++)
        {
            var line = lines[index];
            var number = index + 1;
            var trimmed = line.TrimStart();
            if (trimmed.StartsWith("```", StringComparison.Ordinal) || trimmed.StartsWith("~~~", StringComparison.Ordinal))
            {
                fenced = !fenced;
                continue;
            }
            if (fenced) continue;

            if (Heading().IsMatch(line) && index > 0 && lines[index - 1].Trim().Length > 0)
                offences.Add($"line {number}: `{line}` has text right above it, where a heading stands under a blank line");

            if (line.StartsWith("- ", StringComparison.Ordinal) && index > 0 && Strays(lines[index - 1]))
                offences.Add($"line {number}: `{Clip(line)}` stands right under `{Clip(lines[index - 1])}`, where a list opens under a blank line, its introduction or another item");

            if (line.StartsWith("## ", StringComparison.Ordinal))
            {
                section.Clear();
                preamble = true;
                // A heading twice is one fault, said once: its order is not a second one.
                if (releases.TryGetValue(line, out var first))
                {
                    offences.Add($"line {number}: `{line}` is the heading of line {first} again");
                    continue;
                }
                releases[line] = number;
                if (Version().Match(line) is { Success: true } version && ReleaseNumber.Parse(version.Groups[1].Value) is { } release)
                {
                    if (newest is { } above && !(release < above.Number))
                        offences.Add($"line {number}: `{line}` stands under `{above.Heading}` (line {above.Line}), and the releases go newest first");
                    newest = (release, line, number);
                }
                continue;
            }

            if (line.StartsWith("### ", StringComparison.Ordinal)) preamble = false;
            var key = line.StartsWith("### ", StringComparison.Ordinal) ? line
                : preamble && BoldLead().Match(line) is { Success: true } lead ? lead.Value
                : null;
            if (key is null) continue;
            if (section.TryGetValue(key, out var earlier))
                offences.Add($"line {number}: `{key}` is in this release's section already, at line {earlier}");
            else
                section[key] = number;
        }
        return offences;
    }
}
