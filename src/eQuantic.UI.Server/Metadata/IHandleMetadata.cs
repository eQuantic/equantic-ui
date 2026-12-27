using eQuantic.UI.Primitives;

namespace eQuantic.UI.Server.Metadata;

/// <summary>A page that states its own title, description and tags, which the server writes into the document's head.</summary>
[NotAService]
public interface IHandleMetadata
{
    /// <summary>States the page's metadata. It runs on the server alone, after the page's data is loaded, so nothing of
    /// it reaches the browser and it may read whatever the server can.</summary>
    [ServerOnly]
    void ConfigureMetadata(SeoBuilder seo);
}
