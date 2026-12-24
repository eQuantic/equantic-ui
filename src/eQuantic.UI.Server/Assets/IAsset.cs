using System.Web;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Server.Assets;

/// <summary>
/// Represents an asset dependency (script, stylesheet, etc.) required by a component.
/// </summary>
[NotAService]
public interface IAsset
{
    /// <summary>
    /// Unique key for deduplication. Assets with the same key are considered identical.
    /// </summary>
    string Key { get; }

    /// <summary>
    /// Optional HTML id for client-side manipulation.
    /// </summary>
    string? Id { get; }

    /// <summary>
    /// Renders the asset as an HTML tag (e.g., script or link tag). A script or a style carries
    /// <paramref name="nonce"/>, the request's, so a Content-Security-Policy can admit it (#1266).
    /// </summary>
    string Render(string? nonce);
}

/// <summary>
/// An external script loaded via src attribute.
/// </summary>
public record ScriptAsset(string Src, bool Defer = true, string? Id = null) : IAsset
{
    public string Key => $"script:{Src}";
    public string Render(string? nonce)
    {
        var src = HttpUtility.HtmlAttributeEncode(Src);
        var idAttr = !string.IsNullOrWhiteSpace(Id) ? $" id=\"{HttpUtility.HtmlAttributeEncode(Id)}\"" : "";
        return Defer
            ? $"<script src=\"{src}\" defer{idAttr}{ShellNonce.Attribute(nonce)}></script>"
            : $"<script src=\"{src}\"{idAttr}{ShellNonce.Attribute(nonce)}></script>";
    }
}

/// <summary>
/// An inline script block.
/// </summary>
public record InlineScriptAsset(string Content, string? Id = null) : IAsset
{
    public string Key => $"inline-script:{Content.GetHashCode()}";
    public string Render(string? nonce)
    {
        var idAttr = !string.IsNullOrWhiteSpace(Id) ? $" id=\"{HttpUtility.HtmlAttributeEncode(Id)}\"" : "";
        return $"<script{idAttr}{ShellNonce.Attribute(nonce)}>{Content}</script>";
    }
}

/// <summary>
/// An external stylesheet loaded via link tag.
/// </summary>
public record StylesheetAsset(string Href, string? Id = null) : IAsset
{
    public string Key => $"stylesheet:{Href}";
    public string Render(string? nonce)
    {
        var href = HttpUtility.HtmlAttributeEncode(Href);
        var idAttr = !string.IsNullOrWhiteSpace(Id) ? $" id=\"{HttpUtility.HtmlAttributeEncode(Id)}\"" : "";
        return $"<link rel=\"stylesheet\" href=\"{href}\"{idAttr}{ShellNonce.Attribute(nonce)}>";
    }
}

/// <summary>
/// An inline style block.
/// </summary>
public record InlineStyleAsset(string Content, string? Id = null) : IAsset
{
    public string Key => $"inline-style:{Content.GetHashCode()}";
    public string Render(string? nonce)
    {
        var idAttr = !string.IsNullOrWhiteSpace(Id) ? $" id=\"{HttpUtility.HtmlAttributeEncode(Id)}\"" : "";
        // What the sheet holds can never end the element (#1295).
        return $"<style{idAttr}{ShellNonce.Attribute(nonce)}>{StyleElementText.Of(Content)}</style>";
    }
}
