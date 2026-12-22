using Microsoft.CodeAnalysis;

namespace eQuantic.UI.Design.Tests;

/// <summary>An operation a host adds that reads the buffer through <see cref="DesignSession.Open"/>: the locals in scope
/// where the construction an origin names is written, or null when the origin names none.</summary>
internal sealed class LocalsOperation : IDesignOperation
{
    public string Method => "locals";

    public object Invoke(DesignSession session, DesignParams parameters) =>
        session.Open(parameters.Path!, parameters.Text!, parameters.Origin!) is { Construction: { } construction } document
            ? document.Model.LookupSymbols(construction.SpanStart).OfType<ILocalSymbol>().Select(local => local.Name).ToArray()
            : "no construction there";
}
