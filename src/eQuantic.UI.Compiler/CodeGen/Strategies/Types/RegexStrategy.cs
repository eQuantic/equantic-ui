using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using eQuantic.UI.Compiler.CodeGen.Extensions;

namespace eQuantic.UI.Compiler.CodeGen.Strategies.Types;

/// <summary>
/// Maps <c>System.Text.RegularExpressions</c> to the runtime's twin (#1131), which reads a pattern as .NET reads
/// it and runs it on the browser's engine. The twin is the runtime's <c>Regex</c>, a module of the runtime's set of its
/// own that a page imports only where it uses one (<c>standalone-modules.ts</c>): <c>new Regex(…)</c> is the twin's
/// constructor, the statics of <c>Regex</c> are its statics (<c>replaceEach</c> for a <c>MatchEvaluator</c>),
/// <c>Match.Empty</c> its <c>emptyMatch()</c>, and the members of <c>Regex</c>, <c>Match</c>, <c>Group</c>,
/// <c>MatchCollection</c> and <c>GroupCollection</c> the twin's own in camelCase, each argument in its parameter's
/// place. The collections' indexers are the twin's <c>item</c> (<see cref="CarriesIndexer"/>).
/// <para>
/// What the twin does not carry is refused by the build, never sent to the browser to fail there: the captures of
/// a repeated group, which the browser's engine does not keep; a span, which JavaScript does not have; reading the
/// match timeout, which it cannot enforce, and which an overload that takes one accepts; the cache's size; the
/// collections' synchronization; and a method that writes into an out argument. Writing <c>Regex.IsMatch(s, p)</c> as JavaScript's <c>new RegExp(p).test(s)</c> read
/// the pattern as JavaScript reads it, and every other member passed the build to fail in the browser.
/// </para>
/// </summary>
/// <remarks>Priority 16, ahead of the collections' <c>Count</c> and the member-access fallbacks.</remarks>
public class RegexStrategy : ConversionStrategyBase
{
    private const string Namespace = "System.Text.RegularExpressions";

    /// <summary>The runtime's twin, which every emission names and the module imports.</summary>
    internal const string Twin = "Regex";

    private static readonly string[] Types = ["Regex", "Match", "Group", "Capture", "MatchCollection", "GroupCollection"];

    public override int Priority => 16;

    public override bool CanConvert(SyntaxNode node, ConversionContext context) => node switch
    {
        BaseObjectCreationExpressionSyntax creation => IsRegex(context.SemanticHelper.GetType(creation)),
        InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax member } => Owned(member, context),
        MemberAccessExpressionSyntax member => Owned(member, context),
        _ => false,
    };

    public override string Convert(SyntaxNode node, ConversionContext context)
    {
        // The twin is imported from the module the runtime's manifest names, as every name the runtime provides is.
        context.UsedRuntimeTypes.Add(Twin);
        switch (node)
        {
            case BaseObjectCreationExpressionSyntax creation:
            {
                var constructor = context.SemanticHelper.GetSymbol(creation) as IMethodSymbol;
                if (constructor is not null && Uncrossable(constructor) is { } why) return Refuse(creation, why, context);
                return ByParameter($"new {Twin}", creation.ArgumentList, constructor, context);
            }

            case InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax member } invocation:
            {
                if (context.SemanticHelper.GetSymbol(member) is not IMethodSymbol method)
                    return context.Unhandled(invocation, "Regex");
                if (Uncrossable(method) is { } why) return Refuse(invocation, why, context);
                var name = RuntimeName(method);
                return method.IsStatic
                    ? ByParameter($"{Twin}.{name}", invocation.ArgumentList, method, context)
                    : ByParameter($".{name}", invocation.ArgumentList, method, context, member.Expression);
            }

            case MemberAccessExpressionSyntax member:
            {
                var symbol = context.SemanticHelper.GetSymbol(member);
                if (symbol is IPropertySymbol { IsStatic: true, Name: "Empty", ContainingType.Name: "Match" })
                    return $"{Twin}.emptyMatch()";
                if (Uncrossable(symbol) is { } why) return Refuse(member, why, context);
                if (symbol!.IsStatic) return Refuse(member, $"{symbol.ContainingType.Name}.{symbol.Name}", context);
                var receiver = context.Converter.ConvertExpression(member.Expression);
                return $"{receiver}.{member.Name.Identifier.ValueText.ToCamelCase()}";
            }

            default:
                return context.Unhandled(node, "Regex");
        }
    }

    /// <summary>The twin's method an overload is: its name in camelCase, and <c>Replace</c> with a
    /// <c>MatchEvaluator</c> as <c>replaceEach</c>, since a null cannot say which of the two it was meant for.</summary>
    private static string RuntimeName(IMethodSymbol method) =>
        method.Name == "Replace" && method.Parameters.Any(parameter => parameter.Type.Name == "MatchEvaluator")
            ? "replaceEach"
            : method.Name.ToCamelCase();

    /// <summary>Why a member does not cross, or null when the twin carries it.</summary>
    private static string? Uncrossable(ISymbol? symbol) => symbol switch
    {
        null => "this member",
        IPropertySymbol { Name: "Captures" } => "the captures of a repeated group, which the browser's engine does not keep",
        IPropertySymbol { Name: "MatchTimeout" } or IFieldSymbol { Name: "InfiniteMatchTimeout" } =>
            "the match timeout, which the browser cannot enforce",
        IPropertySymbol { Name: "CacheSize" } => "the cache's size",
        IPropertySymbol { Name: "IsReadOnly" or "IsSynchronized" or "SyncRoot" } => "a collection's synchronization",
        IMethodSymbol { Name: "EnumerateMatches" or "EnumerateSplits" or "ValueMatch" } =>
            "a match over a span, which JavaScript does not have",
        IMethodSymbol { Name: "Synchronized" or "CopyTo" or "CompileToAssembly" or "TryGetValue" } =>
            $"{symbol.ContainingType.Name}.{symbol.Name}",
        IPropertySymbol { Type.Name: "ReadOnlySpan" } => "a span, which JavaScript does not have",
        IMethodSymbol method when method.Parameters.Any(parameter => parameter.Type.Name is "ReadOnlySpan" or "Span") =>
            "a span, which JavaScript does not have",
        _ => null,
    };

    private static string Refuse(SyntaxNode node, string why, ConversionContext context)
    {
        var text = node.ToString();
        var shown = text.Length > 80 ? text[..77] + "…" : text;
        context.Report(node, ConversionSeverity.Error, "EQ1004",
            $"'{shown}' does not cross to JavaScript: {why}. The rest of System.Text.RegularExpressions crosses, "
            + "read as .NET reads it.");
        return text;
    }

    /// <summary>Whether a member access reads one of the five types, other than what every object has.</summary>
    private static bool Owned(MemberAccessExpressionSyntax member, ConversionContext context) =>
        context.SemanticHelper.GetSymbol(member) is { ContainingType: { } type } symbol
        && IsOwn(type)
        && symbol.Name is not ("Equals" or "GetHashCode" or "GetType" or "ReferenceEquals");

    private static bool IsOwn(INamedTypeSymbol type) =>
        type.ContainingNamespace?.ToDisplayString() == Namespace && Types.Contains(type.Name);

    private static bool IsRegex(ITypeSymbol? type) => TwinOf(type) == Twin;

    /// <summary>The runtime's class one of the types crosses as, by the name the runtime exports, which an annotation and
    /// a type test write; null for any other type. The names a page imports are one namespace and <c>Group</c> is the
    /// vocabulary's, so every twin but <c>Regex</c> itself is named after it: <c>RegexMatch</c>, <c>RegexGroup</c>.</summary>
    internal static string? TwinOf(ITypeSymbol? type) =>
        type is INamedTypeSymbol named && IsOwn(named) ? named.Name == Twin ? Twin : Twin + named.Name : null;

    /// <summary>Whether an indexer is a collection's of matches or of groups, which the twin carries as
    /// <c>item</c>.</summary>
    internal static bool CarriesIndexer(IPropertySymbol indexer) =>
        indexer.ContainingType is { Name: "MatchCollection" or "GroupCollection" } type && IsOwn(type);
}
