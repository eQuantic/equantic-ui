using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace eQuantic.UI.Web.Tests.Coverage.Repetition;

/// <summary>
/// The lines of code of a C# file, read from its syntax tree. What it leaves out: whitespace,
/// comments and preprocessor lines (trivia), a <c>using</c> directive and a file-scoped
/// <c>namespace</c> line. What it normalizes: a name the file declares as a local variable, a
/// parameter (method, constructor or lambda), a <c>foreach</c> variable, a <c>catch</c> variable or a
/// pattern or <c>out</c> variable becomes a <see cref="CodeToken.IsLocal"/> token, wherever it is
/// written but after a <c>.</c>. A field's name, a property's, a type's and a member's stay as they are.
/// <para>
/// Roslyn answers what a C# file declares, where a regex over its text would be the kind of
/// instrument this repository replaces (<c>OneTypePerFileTests</c> says the same).
/// </para>
/// </summary>
public sealed class CSharpCodeLines : ICodeLines
{
    public IReadOnlyList<CodeLine> Read(string source)
    {
        var tree = CSharpSyntaxTree.ParseText(source, new CSharpParseOptions(LanguageVersion.Preview));
        var root = tree.GetRoot();
        var text = tree.GetText();
        var locals = Locals(root);

        var lines = new List<CodeLine>();
        var current = new List<CodeToken>();
        var currentNumber = 0;
        foreach (var token in root.DescendantTokens())
        {
            if (token.IsKind(SyntaxKind.EndOfFileToken) || IsHeader(token)) continue;
            var number = text.Lines.GetLineFromPosition(token.SpanStart).LineNumber + 1;
            if (number != currentNumber)
            {
                if (current.Count > 0) lines.Add(new CodeLine(currentNumber, current));
                current = [];
                currentNumber = number;
            }

            var isLocal = token.IsKind(SyntaxKind.IdentifierToken)
                && locals.Contains(token.ValueText)
                && !IsMemberName(token);
            current.Add(new CodeToken(token.Text.ReplaceLineEndings("\n"), isLocal));
        }

        if (current.Count > 0) lines.Add(new CodeLine(currentNumber, current));
        return lines;
    }

    /// <summary>Whether the identifier names a member (<c>x.Name</c>, <c>x?.Name</c>, <c>A.Name</c>) and not a variable.</summary>
    private static bool IsMemberName(SyntaxToken token) => token.Parent is IdentifierNameSyntax name
        && (name.Parent is MemberBindingExpressionSyntax
            || (name.Parent is MemberAccessExpressionSyntax access && access.Name == name)
            || (name.Parent is QualifiedNameSyntax qualified && qualified.Right == name));

    /// <summary>A token of a <c>using</c> directive or of the <c>namespace X;</c> line.</summary>
    private static bool IsHeader(SyntaxToken token)
    {
        for (var node = token.Parent; node is not null; node = node.Parent)
            switch (node)
            {
                case UsingDirectiveSyntax:
                    return true;
                case FileScopedNamespaceDeclarationSyntax scoped:
                    return token.SpanStart < scoped.SemicolonToken.Span.End;
            }

        return false;
    }

    private static HashSet<string> Locals(SyntaxNode root)
    {
        var locals = new HashSet<string>(StringComparer.Ordinal);
        foreach (var node in root.DescendantNodes())
            switch (node)
            {
                case VariableDeclaratorSyntax { Parent.Parent: not (BaseFieldDeclarationSyntax) } declarator:
                    locals.Add(declarator.Identifier.ValueText);
                    break;
                case ParameterSyntax parameter:
                    locals.Add(parameter.Identifier.ValueText);
                    break;
                case ForEachStatementSyntax each:
                    locals.Add(each.Identifier.ValueText);
                    break;
                case CatchDeclarationSyntax { Identifier.RawKind: not 0 } caught:
                    locals.Add(caught.Identifier.ValueText);
                    break;
                case SingleVariableDesignationSyntax designation:
                    locals.Add(designation.Identifier.ValueText);
                    break;
            }

        locals.Remove("");
        return locals;
    }
}
