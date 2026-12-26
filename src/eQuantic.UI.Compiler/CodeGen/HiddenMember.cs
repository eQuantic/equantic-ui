using Microsoft.CodeAnalysis;

namespace eQuantic.UI.Compiler.CodeGen;

/// <summary>What a class keeps and the wire does not say.</summary>
/// <param name="Symbol">The field, the event, the property whose store it is, or the captured parameter.</param>
/// <param name="Through">A property that answers with it but for one value it stands in for (<c>Name =&gt; _name ?? "none"</c>),
/// which the browser may read all the same; null where nothing it shows says anything of it.</param>
internal readonly record struct HiddenMember(ISymbol Symbol, IPropertySymbol? Through = null);
