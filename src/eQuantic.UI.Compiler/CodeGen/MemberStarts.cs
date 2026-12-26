using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using eQuantic.UI.Compiler.CodeGen.Extensions;
using eQuantic.UI.Compiler.Services;

namespace eQuantic.UI.Compiler.CodeGen;

/// <summary>What a member starts with: its initializer, and what a constructor assigns it.</summary>
internal static class MemberStarts
{
    /// <summary>The initializer of a field or a property.</summary>
    public static IEnumerable<ExpressionSyntax> InitializerOf(ISymbol member) => member.ReadDeclarations().Select(reference => reference.GetSyntax() switch
    {
        VariableDeclaratorSyntax variable => variable.Initializer?.Value,
        PropertyDeclarationSyntax property => property.Initializer?.Value,
        _ => null,
    }).OfType<ExpressionSyntax>();

    /// <summary>That, and each value <paramref name="constructors"/> assign the member.</summary>
    public static IEnumerable<ExpressionSyntax> Of(ISymbol member, IEnumerable<ISymbol> constructors, Compilation compilation) =>
        InitializerOf(member).Concat(constructors.SelectMany(constructor => constructor.ReadDeclarations())
            .Select(reference => reference.GetSyntax()).OfType<ConstructorDeclarationSyntax>()
            .SelectMany(constructor => constructor.DescendantNodes().OfType<AssignmentExpressionSyntax>())
            .Where(given => compilation.ModelOf(given.SyntaxTree)?.GetSymbolInfo(given.Left).Symbol is { } named
                && SymbolEqualityComparer.Default.Equals(named.OriginalDefinition, member.OriginalDefinition))
            .Select(given => given.Right));

    /// <summary>Whether <paramref name="given"/> is what <paramref name="member"/> starts with, so giving it again changes
    /// nothing in an object just made. What a captured parameter starts with is not in the source.</summary>
    public static bool IsTheStartOf(ISymbol member, ExpressionSyntax given, Compilation compilation)
    {
        if (member is IParameterSymbol || member.ContainingType is not { } type) return false;
        var starts = Of(member, type.InstanceConstructors, compilation).ToList();
        if (starts.Count == 0) return given.IsKind(SyntaxKind.DefaultLiteralExpression) || ConstantOf(given) is { HasValue: true, Value: var constant } && IsZero(constant);
        return starts.All(start => SyntaxFactory.AreEquivalent(start, given)
            || ConstantOf(start) is { HasValue: true, Value: var one } && ConstantOf(given) is { HasValue: true, Value: var other } && Equals(one, other));

        Optional<object?> ConstantOf(ExpressionSyntax value) => compilation.ModelOf(value.SyntaxTree)?.GetConstantValue(value) ?? default;
    }

    private static bool IsZero(object? constant) => constant switch
    {
        null => true,
        bool flag => !flag,
        char unit => unit == '\0',
        string => false,
        IConvertible number => number.ToDouble(System.Globalization.CultureInfo.InvariantCulture) == 0,
        _ => false,
    };
}
