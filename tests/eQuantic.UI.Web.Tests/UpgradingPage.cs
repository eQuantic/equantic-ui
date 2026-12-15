using System.Text.RegularExpressions;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// What a merge of the wiki's Upgrading pages leaves behind that nobody wrote (#2401).
/// <para>
/// The pages merge with git's union driver (the wiki's <c>.gitattributes</c>), which never conflicts:
/// where two branches wrote at the same place it keeps both sides, one after the other. Two entries
/// appended under one release's heading come out whole that way, which is why the driver is there.
/// What it gets wrong it gets wrong in silence, and each shape of it is a rule here, measured on the
/// wiki's own history, where 164 merges conflicted on these pages:
/// </para>
/// <list type="bullet">
/// <item>a release's heading twice, when two branches each added it;</item>
/// <item>a section's subsection heading twice in one release's section, or a bold line that opens a
/// paragraph ("What got simpler.") twice above its first subsection, where the release says what it
/// brought, when two branches each edited that line and both versions were kept. Inside an entry a
/// bold opening ("Nothing breaks.") is the entry's own, and two entries may each have one;</item>
/// <item>a heading with text right above it, when a merge in git's default conflict style shared the
/// blank line both entries ended with, and the second entry's heading met the first one's last line.</item>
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
