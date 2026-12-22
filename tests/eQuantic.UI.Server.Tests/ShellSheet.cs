using System.Text.RegularExpressions;

namespace eQuantic.UI.Server.Tests;

/// <summary>
/// The shell's stylesheet as a served page is drawn from it, and the data of a theme the runtime does not carry (#2283):
/// read the way the browser reads them. By default the page carries the stylesheet in a style element of its head; under
/// <c>UseLinkedShellStylesheet</c> a later page links the file instead (#2298), and the theme's data is always linked.
/// </summary>
internal static partial class ShellSheet
{
    [GeneratedRegex("<link rel=\"stylesheet\" href=\"(/_equantic/shell/[0-9a-f]{16}\\.css)\"")]
    private static partial Regex StylesheetLink();

    /// <summary>The head's style element that holds the shell's stylesheet, which opens with the frame's rules.</summary>
    [GeneratedRegex("<style(?: nonce=\"[^\"]+\")?>(#app \\{.*?)</style>", RegexOptions.Singleline)]
    private static partial Regex StyleElement();

    [GeneratedRegex("<script src=\"(/_equantic/shell/[0-9a-f]{16}\\.js)\"")]
    private static partial Regex ScriptLink();

    [GeneratedRegex("<script src=\"(/_equantic/shell/culture\\.[A-Za-z0-9-]+\\.[0-9a-f]{16}\\.js)\"")]
    private static partial Regex CultureScriptLink();

    /// <summary>The address of the shell's stylesheet <paramref name="document"/> links, or null when it links none.</summary>
    public static string? LinkedUrl(string document) =>
        StylesheetLink().Match(document) is { Success: true } link ? link.Groups[1].Value : null;

    /// <summary>The text of the shell's stylesheet <paramref name="document"/> carries in its head, or null when it carries none.</summary>
    public static string? Carried(string document) =>
        StyleElement().Match(document) is { Success: true } style ? style.Groups[1].Value : null;

    /// <summary>The address of the format culture's data <paramref name="document"/> links (#2292), or null when it links none.</summary>
    public static string? CultureDataUrl(string document) =>
        CultureScriptLink().Match(document) is { Success: true } link ? link.Groups[1].Value : null;

    /// <summary>The address of the theme's data <paramref name="document"/> links, or null when it links none.</summary>
    public static string? ThemeDataUrl(string document) =>
        ScriptLink().Match(document) is { Success: true } link ? link.Groups[1].Value : null;

    /// <summary>
    /// The text of the shell's stylesheet <paramref name="document"/> is drawn from: the one its head carries, or the file
    /// it links, as <paramref name="client"/> is answered it. A failure when it has neither.
    /// </summary>
    public static async Task<string> Of(HttpClient client, string document)
    {
        if (Carried(document) is { } carried) return carried;
        var url = LinkedUrl(document);
        url.Should().NotBeNull("every page is drawn from the shell's stylesheet, carried or linked");
        return await client.GetStringAsync(url);
    }
}
