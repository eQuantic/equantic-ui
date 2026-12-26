using eQuantic.UI.Web;
using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;

using eQuantic.UI.Server.Assets;
using eQuantic.UI.Server.Metadata;

namespace eQuantic.UI.Server.Rendering;

/// <summary>
/// Service responsible for server-side rendering of eQuantic.UI components.
/// </summary>
/// <remarks>
/// SSR enables:
/// <list type="bullet">
///   <item>SEO optimization - search engines can index the rendered HTML</item>
///   <item>Faster First Contentful Paint (FCP) - users see content immediately</item>
///   <item>Better performance on slow networks - no JS required for initial view</item>
///   <item>Social media preview cards - Open Graph tags rendered server-side</item>
/// </list>
///
/// The rendering flow is:
/// C# Component → Render() → HtmlNode (Virtual DOM) → ToHtml() → HTML String
///
/// This bypasses the TypeScript compilation entirely for the initial render.
/// </remarks>
internal interface IServerRenderingService
{
    /// <summary>
    /// Renders a page component to HTML string for SSR.
    /// </summary>
    /// <param name="pageType">The page, by its TYPE: two pages with one name in two namespaces are two
    /// pages, and a name looked one up as the other (#514).</param>
    /// <param name="context">The HTTP context for the current request.</param>
    /// <returns>The rendered HTML string, or null if SSR is not available for this page.</returns>
    Task<ServerRenderResult> RenderPageAsync(Type pageType, HttpContext context);

    /// <summary>
    /// Everything a page needs to START, without drawing it: the server data its prefetch loads,
    /// the metadata it describes itself with, and the status it answers.
    /// <para>
    /// A CLIENT NAVIGATION needs exactly this and no HTML — the browser already has the component
    /// and will build the tree itself. Rendering markup to throw away costs a whole tree build per
    /// navigation, which is affordable once and not affordable at all if the router is to warm the
    /// page on hover.
    /// </para>
    /// <para>
    /// It runs the same code as <see cref="RenderPageAsync"/>, minus the drawing: prefetch first,
    /// then metadata, from the request's own services. That order is the contract, and it is
    /// described in one place so the two paths cannot drift.
    /// </para>
    /// </summary>
    Task<ServerRenderResult> PreparePageAsync(Type pageType, HttpContext context);

    /// <summary>
    /// Renders a component instance to HTML string.
    /// </summary>
    /// <param name="component">The component instance to render.</param>
    /// <returns>The rendered HTML string.</returns>
    string RenderComponent(IComponent component);

    /// <summary>
    /// Checks if SSR is enabled for a specific page.
    /// </summary>
    /// <param name="pageType">The page, by its type.</param>
    /// <returns>True if SSR is enabled for this page.</returns>
    bool IsSsrEnabled(Type pageType);
}

/// <summary>
/// Result of server-side rendering operation.
/// </summary>
internal sealed class ServerRenderResult
{
    private ServerRenderResult(bool success, string? html, MetadataCollection? metadata, string? error, string? serializedState, AssetCollection? assets = null)
    {
        Success = success;
        Html = html;
        Metadata = metadata;
        Error = error;
        SerializedState = serializedState;
        Assets = assets;
    }

    /// <summary>
    /// Whether the rendering was successful.
    /// </summary>
    public bool Success { get; }

    /// <summary>
    /// The rendered HTML string (if successful).
    /// </summary>
    public string? Html { get; }

    /// <summary>
    /// The extracted metadata from the component (if implemented).
    /// </summary>
    public MetadataCollection? Metadata { get; }

    /// <summary>
    /// Error message (if unsuccessful).
    /// </summary>
    public string? Error { get; }

    /// <summary>
    /// Whether the render was attempted and broke, as opposed to not attempted: a page that opted
    /// out of server rendering (<c>ServerRendering = false</c>) is not a failure, and must not be answered with
    /// the app's error page.
    /// </summary>
    public bool Failed { get; private init; }

    /// <summary>
    /// Serialized state for client-side hydration (JSON).
    /// </summary>
    public string? SerializedState { get; }

    /// <summary>
    /// Asset dependencies collected from components during rendering.
    /// </summary>
    public AssetCollection? Assets { get; }

    /// <summary>
    /// What the page asked the server to ANSWER with (<see cref="Primitives.IHandleStatus"/>), or
    /// 200 when it asked for nothing. A route that matched while its content did not exist renders
    /// fine and must not answer OK — see the interface for why that is a machine-visible failure.
    /// </summary>
    public int StatusCode { get; private init; } = 200;

    /// <summary>
    /// The page's paint servers, as markup for the BODY — every gradient the render referenced,
    /// declared once for the document. Null when the page drew none. It rides beside the html
    /// rather than inside it because <c>#app</c>'s children belong to the reconciler, and an svg is
    /// not allowed in the head where the assets go.
    /// </summary>
    public string? VectorDefs { get; private init; }

    /// <summary>
    /// Creates a successful render result.
    /// </summary>
    public static ServerRenderResult Ok(string html, MetadataCollection? metadata = null,
        string? serializedState = null, AssetCollection? assets = null, int statusCode = 200,
        string? vectorDefs = null) =>
        new(true, html, metadata, null, serializedState, assets)
        {
            StatusCode = statusCode,
            VectorDefs = vectorDefs,
        };

    /// <summary>
    /// Creates a failed render result.
    /// </summary>
    public static ServerRenderResult Fail(string error) => new(false, null, null, error, null) { Failed = true };

    /// <summary>
    /// Creates a result indicating SSR is not available for this page.
    /// </summary>
    public static ServerRenderResult NotAvailable() => new(false, null, null, "SSR not available", null);
}
