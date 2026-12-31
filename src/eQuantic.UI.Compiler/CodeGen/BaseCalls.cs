using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using eQuantic.UI.Compiler.CodeGen.Extensions;
using eQuantic.UI.Compiler.Services;

namespace eQuantic.UI.Compiler.CodeGen;

/// <summary>
/// Where the code of a type names a member of its base's, <c>base.ToString()</c> or the group <c>base.ToString</c>: what a
/// twin has to carry for the base's answer is decided by whether anything asks for it.
/// </summary>
internal static class BaseCalls
{
    /// <summary>Each place the code of <paramref name="type"/> that reaches the browser, its own and not that of a type nested in it,
    /// names its base's <paramref name="member"/>. A member kept on the server asks its twin's base for nothing.</summary>
    internal static IReadOnlyList<MemberAccessExpressionSyntax> Of(INamedTypeSymbol type, string member)
    {
        var definition = type.OriginalDefinition;
        var calls = definition.ReadDeclarations().Select(reference => reference.GetSyntax())
            .SelectMany(declaration => declaration.DescendantNodes(node => node == declaration || node is not BaseTypeDeclarationSyntax))
            .OfType<MemberAccessExpressionSyntax>()
            .Where(access => access.Expression is BaseExpressionSyntax && access.Name.Identifier.ValueText == member)
            .ToList();
        if (calls.Count == 0) return calls;
        var kept = definition.GetMembers().Where(own => StaysOnTheServer(own, definition))
            .SelectMany(own => own is IMethodSymbol { PartialImplementationPart: { } written } ? own.ReadDeclarations().Concat(written.ReadDeclarations()) : own.ReadDeclarations())
            .ToList();
        return calls.Where(call => !kept.Any(at => at.SyntaxTree == call.SyntaxTree && at.Span.Contains(call.Span))).ToList();
    }

    /// <summary>Whether the body of <paramref name="member"/> never crosses: one marked <c>[ServerOnly]</c>, and a component's Server
    /// Action and prefetch. A <c>[ServerAction]</c> on any other type is a method like the rest.</summary>
    private static bool StaysOnTheServer(ISymbol member, INamedTypeSymbol type) =>
        ExplicitImplementations.StaysOnTheServer(member) || type.IsUiComponent() && BrowserCode.IsTheServers(member);
}
