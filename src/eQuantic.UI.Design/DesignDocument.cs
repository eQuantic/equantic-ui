using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Text;

namespace eQuantic.UI.Design;

/// <summary>
/// A buffer as the engine reads it, for an operation a host adds: its tree, its text, the construction an origin
/// names in it, and the semantic model of the project with the buffer applied.
/// </summary>
/// <param name="Tree">The buffer, parsed.</param>
/// <param name="Source">Its text, which an edit's positions are counted in.</param>
/// <param name="Construction">The node construction the origin names, or null when it names none.</param>
/// <param name="Model">The semantic model of <paramref name="Tree"/> in the project's compilation.</param>
public sealed record DesignDocument(SyntaxTree Tree, SourceText Source, SyntaxNode? Construction, SemanticModel Model);
