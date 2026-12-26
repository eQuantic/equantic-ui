using Microsoft.CodeAnalysis;

namespace eQuantic.UI.Compiler.CodeGen;

/// <summary>
/// One thing a method does to an object a component holds: it replaces it, sets a member of it, calls a method on it,
/// or hands it to a call made for its effect.
/// </summary>
/// <param name="Member">The component's member that holds the object.</param>
/// <param name="Method">The method that does it.</param>
/// <param name="At">Where.</param>
/// <param name="Called">The method that may only have asked the object something: one called on it whose answer is read,
/// or one it is handed to; null where the work is a change whatever the method.</param>
/// <param name="Taken">The parameter of <paramref name="Called"/> the object is handed as; null for one called on it.</param>
/// <param name="Replaces">Whether the member is given another value, rather than its object worked on.</param>
/// <param name="Reached">What the work names of the object, or of one it holds: the property it sets, or the method it
/// calls. Null where it names nothing of the app's.</param>
internal sealed record HeldWork(ISymbol Member, IMethodSymbol Method, SyntaxNode At, IMethodSymbol? Called,
    IParameterSymbol? Taken, bool Replaces, ISymbol? Reached = null);
