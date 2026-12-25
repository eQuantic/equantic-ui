using eQuantic.UI.Primitives;

namespace eQuantic.UI.Server.Metadata;

[NotAService]
public interface IHandleMetadata
{
    void ConfigureMetadata(SeoBuilder seo);
}
