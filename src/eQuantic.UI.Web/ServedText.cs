using System.Text;

namespace eQuantic.UI.Web;

/// <summary>
/// How a line ends in what a server sends: with one <c>\n</c>, whatever the server runs on (#3043).
/// <c>StringBuilder.AppendLine</c> ends one as its host does, so a page served from Windows carried a byte more for each
/// line of the theme's rules, and the stylesheet's file, named by the hash of its content, had one name on Windows and
/// another everywhere else.
/// </summary>
internal static class ServedText
{
    /// <summary>Appends <paramref name="line"/> and ends it.</summary>
    internal static StringBuilder Line(this StringBuilder text, string line) => text.Append(line).Append('\n');
}
