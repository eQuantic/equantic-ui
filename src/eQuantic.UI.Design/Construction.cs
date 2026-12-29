using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace eQuantic.UI.Design;

/// <summary>
/// A component as a file writes it: <c>new Type(…)</c>, <c>new(…)</c> where the type is said by what it is assigned to or
/// handed to, or a factory's call. The compiler stamps all three, so the engine reads what each holds here, and nowhere
/// by one form alone: a component written <c>new(…)</c> answered nothing, or answered as the one around it (#3259).
/// </summary>
internal static class Construction
{
    /// <summary>Whether <paramref name="node"/> is one of the three.</summary>
    public static bool Is(SyntaxNode node) => node is BaseObjectCreationExpressionSyntax or InvocationExpressionSyntax;

    /// <summary>Its argument list, or null where <c>new Type { … }</c> writes none.</summary>
    public static ArgumentListSyntax? ListOf(SyntaxNode construction) => construction switch
    {
        BaseObjectCreationExpressionSyntax creation => creation.ArgumentList,
        InvocationExpressionSyntax invocation => invocation.ArgumentList,
        _ => null,
    };

    /// <summary>What it is given, or null where it writes no list.</summary>
    public static SeparatedSyntaxList<ArgumentSyntax>? ArgumentsOf(SyntaxNode construction) => ListOf(construction)?.Arguments;

    /// <summary>The text of a <c>new(…)</c> with its type written, as the file names it at <paramref name="position"/>.</summary>
    public static string Naming(string written, ITypeSymbol type, SemanticModel model, int position) =>
        $"new {type.WithNullableAnnotation(NullableAnnotation.NotAnnotated).ToMinimalDisplayString(model, position)}{written["new".Length..]}";

    /// <summary>Where the initializer a creation does not have yet goes: after its arguments, or after the type of one
    /// that writes none. Only <c>new Type { … }</c> writes none, since <c>new</c> alone names nothing.</summary>
    public static int InitializerPosition(BaseObjectCreationExpressionSyntax creation) =>
        creation.ArgumentList?.Span.End ?? ((ObjectCreationExpressionSyntax)creation).Type.Span.End;
}
