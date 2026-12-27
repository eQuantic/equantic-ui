using System;

namespace eQuantic.UI.Primitives;

/// <summary>
/// Marks a component as a routable page.
/// </summary>
[AttributeUsage(AttributeTargets.Class, AllowMultiple = true)]
public class PageAttribute : Attribute
{
    /// <summary>
    /// The route pattern for this page (e.g., "/counter", "/user/{id:int}").
    /// </summary>
    public string Route { get; }

    /// <summary>
    /// Optional page title for metadata.
    /// </summary>
    public string? Title { get; set; }

    /// <summary>
    /// Optional meta description for SEO.
    /// </summary>
    public string? Description { get; set; }

    /// <summary>
    /// Whether this page is rendered on the server, as an app's pages are unless it says otherwise. <c>false</c> is for a
    /// page only the browser can draw: the server answers a loading placeholder, and the page is built in the browser.
    /// </summary>
    public bool ServerRendering { get; set; } = true;

    public PageAttribute(string route)
    {
        Route = route ?? throw new ArgumentNullException(nameof(route));
    }
}
