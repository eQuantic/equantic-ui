using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace EditorBench.Web;

/// <summary>
/// The page one of the two editors opens in (benchmarks/editors/CONTRACT.md): the buttons, the editor's element and the file
/// as JSON. Its scripts are named in the head, each as a module the browser fetches at once, so none waits for another.
/// </summary>
public sealed class EditorDocumentPage(string title, PageAssets assets)
{
    private static readonly string[] Gestures = ["middle", "end", "carets", "replace", "undo", "close", "read"];

    // Only what could end the script element is escaped, so the file weighs in the page what it weighs.
    private static readonly JsonSerializerOptions Json = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    public string Render(string document)
    {
        var html = new StringBuilder("<!doctype html>\n<html lang=\"en\"");
        if (assets.Worker is { } worker) html.Append($" data-worker=\"{worker}\"");
        html.Append(">\n<head>\n<meta charset=\"utf-8\">\n<meta name=\"viewport\" content=\"width=device-width\">\n");
        html.Append($"<title>{title}</title>\n");
        foreach (var import in assets.Imports) html.Append($"<link rel=\"modulepreload\" href=\"{import}\">\n");
        if (assets.Style is { } style) html.Append($"<link rel=\"stylesheet\" href=\"{style}\">\n");
        html.Append("<style>body { margin: 0; font: 14px system-ui } #editor { width: 960px; height: 600px }</style>\n");
        html.Append($"<script type=\"module\" src=\"{assets.Script}\"></script>\n</head>\n<body>\n<div>");
        foreach (var gesture in Gestures) html.Append($"<button id=\"{gesture}\">{gesture}</button>");
        html.Append("</div>\n<div id=\"state\">&nbsp;</div>\n<div id=\"editor\"></div>\n<script type=\"application/json\" id=\"document\">");
        html.Append(JsonSerializer.Serialize(document, Json).Replace("</", "<\\/").Replace("<!--", "<\\u0021--"));
        return html.Append("</script>\n</body>\n</html>\n").ToString();
    }
}
