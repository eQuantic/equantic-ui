using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace eQuantic.UI.Compiler.CodeGen.Extensions;

/// <summary>
/// A <c>partial</c> member whose code one of .NET's own source generators writes, from the attribute on the half the app
/// declares: <c>[GeneratedRegex]</c>, <c>[LoggerMessage]</c> and <c>[LibraryImport]</c>. That code stands over what only the
/// server has, a matcher over spans, a logger, a native library, and it is in a half of the app's own type, which crosses
/// (#3287). So no twin holds such a member, as it holds no <c>[ServerOnly]</c> one, with nothing said where the type is
/// declared: a page's Server Actions read a pattern this way. A call of it from client code is refused where it is written.
/// </summary>
internal static class GeneratedImplementations
{
    private static readonly Dictionary<string, string> Attributes = new(StringComparer.Ordinal)
    {
        ["System.Text.RegularExpressions.GeneratedRegexAttribute"] = "[GeneratedRegex]",
        ["Microsoft.Extensions.Logging.LoggerMessageAttribute"] = "[LoggerMessage]",
        ["System.Runtime.InteropServices.LibraryImportAttribute"] = "[LibraryImport]",
    };

    /// <summary>The attribute a generator of .NET's writes <paramref name="symbol"/>'s code for, as a file writes it, or null
    /// for a member whose code is the app's. An accessor is its property's.</summary>
    internal static string? WrittenFor(ISymbol symbol)
    {
        var member = symbol is IMethodSymbol { AssociatedSymbol: { } owner } ? owner : symbol;
        var isDivided = member is IMethodSymbol { IsPartialDefinition: true } or IMethodSymbol { PartialDefinitionPart: not null }
            or IPropertySymbol { IsPartialDefinition: true } or IPropertySymbol { PartialDefinitionPart: not null };
        if (!isDivided) return null;
        return member.GetAttributes()
            .Select(attribute => attribute.AttributeClass is { } named ? Attributes.GetValueOrDefault(named.ToDisplayString()) : null)
            .FirstOrDefault(written => written is not null);
    }

    /// <summary>Whether <paramref name="member"/>, either half of it, is one a generator of .NET's writes.</summary>
    internal static bool IsWrittenByDotNet(this MemberDeclarationSyntax member, SemanticModel? model) =>
        member is MethodDeclarationSyntax or PropertyDeclarationSyntax && member.Modifiers.Any(SyntaxKind.PartialKeyword)
        && model.ModelOf(member)?.GetDeclaredSymbol(member) is { } symbol && WrittenFor(symbol) is not null;

    /// <summary>Reports and returns true when client code names <paramref name="symbol"/>, a member a generator of .NET's
    /// writes.</summary>
    internal static bool ReportIfWrittenByDotNet(this ISymbol symbol, SyntaxNode node, ConversionContext context)
    {
        if (WrittenFor(symbol) is not { } attribute) return false;
        var remedy = attribute == "[GeneratedRegex]" ? "Write 'new Regex(…)' with its pattern in client code, or call it" : "Call it";
        context.Report(node, ConversionSeverity.Error, "EQ2010",
            $"'{symbol.ContainingType?.ToDisplayString()}.{symbol.Name}' has no code in the browser: .NET's source generator writes it for "
            + $"{attribute}, over what only the server has. {remedy} from server code: a [ServerAction], a [ServerOnly] method or class.");
        return true;
    }
}
