using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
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

    /// <summary>
    /// A type as code at <paramref name="position"/> can write it: its own name, else the one the namespaces there leave, else
    /// the whole one, and null where C# reads none of them as it. Each is read back, since a short name can be another type's:
    /// inside <c>namespace App</c>, <c>Odd.Meter</c> is <c>App.Odd.Meter</c> where there is one. The first is asked for
    /// because the second is the whole name wherever a factory has the type's own.
    /// </summary>
    public static string? NameOf(ITypeSymbol type, SemanticModel model, int position) =>
        new[]
        {
            type.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat),
            type.ToMinimalDisplayString(model, position),
            type.ToDisplayString(Whole),
        }.FirstOrDefault(name => SymbolEqualityComparer.Default.Equals(type, model.GetSpeculativeTypeInfo(
            position, SyntaxFactory.ParseTypeName(name), SpeculativeBindingOption.BindAsTypeOrNamespace).Type));

    private static readonly SymbolDisplayFormat Whole = SymbolDisplayFormat.FullyQualifiedFormat
        .AddMiscellaneousOptions(SymbolDisplayMiscellaneousOptions.IncludeNullableReferenceTypeModifier);

    /// <summary>The text of a <c>new(…)</c> with its type written.</summary>
    public static string Naming(string written, string type) => $"new {type}{written["new".Length..]}";

    /// <summary>Where the initializer a creation does not have yet goes: after its arguments, or after the type of one
    /// that writes none. Only <c>new Type { … }</c> writes none, since <c>new</c> alone names nothing.</summary>
    public static int InitializerPosition(BaseObjectCreationExpressionSyntax creation) =>
        creation.ArgumentList?.Span.End ?? ((ObjectCreationExpressionSyntax)creation).Type.Span.End;
}
