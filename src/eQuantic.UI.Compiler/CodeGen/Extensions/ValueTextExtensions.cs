using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace eQuantic.UI.Compiler.CodeGen.Extensions;

/// <summary>
/// A piece of syntax as C# READS it rather than as it was spelled: every identifier is its value, so
/// <c>Store.@Box</c> is <c>Store.Box</c>, and a name written with a Unicode escape is the letters it
/// escapes (#704).
/// </summary>
internal static class ValueTextExtensions
{
    /// <summary>
    /// The node's text, as <see cref="SyntaxNode.ToString"/> writes it (the trivia between its tokens
    /// kept, its own leading and trailing trivia not), with each identifier token written as its
    /// <see cref="SyntaxToken.ValueText"/>. A name eqc takes from a <c>TypeSyntax</c> (a module, an
    /// import, an annotation, a type it compares by name) is this, never the spelling: a type declared
    /// <c>@Box</c> is the type <c>Box</c>, and its module and every reference say so.
    /// </summary>
    public static string ValueText(this SyntaxNode node) => Written(node, renamed: null);

    /// <summary>
    /// The text of <paramref name="type"/> (<see cref="ValueText"/>) with every name a <c>using</c> gave it written as the
    /// type it stands for: <c>using L = App.Model.Ledger;</c> names the type in one file and nothing outside it, so an
    /// annotation that said <c>L</c> named what no module declares.
    /// </summary>
    public static string Unaliased(this TypeSyntax type, SemanticModel? model)
    {
        if (model is null) return type.ValueText();
        var renamed = type.DescendantNodesAndSelf().OfType<IdentifierNameSyntax>()
            .Select(name => (Token: name.Identifier, Target: model.GetAliasInfo(name)?.Target))
            .Where(alias => alias.Target is ITypeSymbol)
            .ToDictionary(alias => alias.Token, alias => alias.Target!.ToDisplayString());
        return renamed.Count == 0 ? type.ValueText() : Written(type, renamed);
    }

    private static string Written(SyntaxNode node, IReadOnlyDictionary<SyntaxToken, string>? renamed)
    {
        var spelled = node.ToString();
        // Only a verbatim identifier or an escaped one is spelled apart from its value.
        if (renamed is null && spelled.IndexOf('@') < 0 && spelled.IndexOf('\\') < 0) return spelled;

        var text = new StringBuilder(spelled.Length);
        var first = node.GetFirstToken();
        var last = node.GetLastToken();
        foreach (var token in node.DescendantTokens())
        {
            if (token != first) text.Append(token.LeadingTrivia.ToFullString());
            text.Append(renamed is not null && renamed.TryGetValue(token, out var target) ? target
                : token.IsKind(SyntaxKind.IdentifierToken) ? token.ValueText : token.Text);
            if (token != last) text.Append(token.TrailingTrivia.ToFullString());
        }

        return text.ToString();
    }
}
