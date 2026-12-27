using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace eQuantic.UI.Design;

/// <summary>
/// Where a property sits, for an <see cref="IPropertyOptions"/> that offers values by scope as well as by type: the
/// locals and parameters around the construction, the members of the class that contains it.
/// </summary>
/// <param name="Name">The parameter's or the property's name.</param>
/// <param name="Type">Its type.</param>
/// <param name="Construction">The node construction it belongs to, whose position a lookup is made at.</param>
/// <param name="Written">What the file writes for it, or null when it is not written.</param>
/// <param name="Model">The semantic model of the file being edited.</param>
public sealed record PropertyContext(
    string Name, ITypeSymbol Type, SyntaxNode Construction, ExpressionSyntax? Written, SemanticModel Model);
