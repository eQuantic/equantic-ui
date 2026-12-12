using System.Text.RegularExpressions;

namespace eQuantic.UI.Server.Tests;

/// <summary>
/// What a served document links from <c>/_equantic/shell</c> rather than carries (#2283): the stylesheet every page
/// is drawn from and the data of a theme the runtime does not carry, read the way the browser reads them, through
/// the document's own links.
/// </summary>
internal static partial class LinkedShell
{
    [GeneratedRegex("<link rel=\"stylesheet\" href=\"(/_equantic/shell/[0-9a-f]{16}\\.css)\"")]
    private static partial Regex StylesheetLink();

    [GeneratedRegex("<script src=\"(/_equantic/shell/[0-9a-f]{16}\\.js)\"")]
    private static partial Regex ScriptLink();

    /// <summary>The address of the stylesheet <paramref name="document"/> links, or a failure when it links none.</summary>
    public static string StylesheetUrl(string document)
    {
        var link = StylesheetLink().Match(document);
        link.Success.Should().BeTrue("every page links the shell's stylesheet");
        return link.Groups[1].Value;
    }

    /// <summary>The address of the theme's data <paramref name="document"/> links, or null when it links none.</summary>
    public static string? ThemeDataUrl(string document) =>
        ScriptLink().Match(document) is { Success: true } link ? link.Groups[1].Value : null;

    /// <summary>The text of the stylesheet <paramref name="document"/> links, as <paramref name="client"/> is answered it.</summary>
    public static Task<string> StylesheetOf(HttpClient client, string document) =>
        client.GetStringAsync(StylesheetUrl(document));
}
