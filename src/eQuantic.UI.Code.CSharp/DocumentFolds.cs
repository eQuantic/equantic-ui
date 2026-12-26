using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace eQuantic.UI.Code.CSharp;

/// <summary>
/// What folds in a file: what stands between braces or brackets, the usings, a case of a switch, a comment or a text of several
/// lines, a <c>#region</c> and what an <c>#if</c> holds. Read from the syntax alone.
/// <para>
/// A body folds onto the line that names it, whichever line its brace opens on, and takes the line of its closing brace too when
/// nothing goes on after it there. The line that ends a condition of several names the body under it, and stays.
/// </para>
/// </summary>
internal sealed class DocumentFolds(CodeDocument document, TextLines lines)
{
    private readonly List<CodeFold> _folds = [];
    /// <summary>The line each brace, bracket and text still open folds onto.</summary>
    private readonly Stack<int> _open = [];
    /// <summary>The regions and conditions still open, with their lines.</summary>
    private readonly Stack<int> _directives = [];
    /// <summary>The comments of one line each that stand one under another.</summary>
    private (int First, int Last) _comments = (-1, -2);

    public IReadOnlyList<CodeFold> Of(SyntaxNode root)
    {
        var before = default(SyntaxToken);
        foreach (var token in root.DescendantTokens())
        {
            foreach (var trivia in token.LeadingTrivia) Read(trivia);
            Read(token, before);
            foreach (var trivia in token.TrailingTrivia) Read(trivia);
            if (token.Span.Length > 0) before = token;
        }
        Comments();
        foreach (var node in root.DescendantNodesAndSelf())
        {
            if (node is CompilationUnitSyntax { Usings: { Count: > 1 } file }) Add(LineOf(file[0].SpanStart), file.Span.End);
            else if (node is BaseNamespaceDeclarationSyntax { Usings: { Count: > 1 } space }) Add(LineOf(space[0].SpanStart), space.Span.End);
            else if (node is SwitchSectionSyntax section) Add(LineOf(section.Labels.Last().Span.End), section.Span.End);
        }
        return Apart();
    }

    /// <summary>The folds, each without its last line where another folds onto that one: of two that cross an editor keeps one.</summary>
    private List<CodeFold> Apart()
    {
        var named = new HashSet<int>();
        var apart = new List<CodeFold>();
        // From the end, so what folds onto a fold's last line is known before it.
        foreach (var fold in _folds.OrderByDescending(each => each.StartLine))
        {
            var last = named.Contains(fold.EndLine) ? fold.EndLine - 1 : fold.EndLine;
            if (last <= fold.StartLine) continue;
            named.Add(fold.StartLine);
            apart.Add(new CodeFold(fold.StartLine, last));
        }
        apart.Reverse();
        return apart;
    }

    private void Read(SyntaxToken token, SyntaxToken before)
    {
        switch (token.Kind())
        {
            case SyntaxKind.OpenBraceToken or SyntaxKind.OpenBracketToken:
                _open.Push(LineOf(IsNamed(token, before) ? before.Span.End : token.SpanStart));
                break;
            case SyntaxKind.InterpolatedStringStartToken or SyntaxKind.InterpolatedVerbatimStringStartToken
                or SyntaxKind.InterpolatedMultiLineRawStringStartToken or SyntaxKind.InterpolatedSingleLineRawStringStartToken:
                _open.Push(LineOf(token.SpanStart));
                break;
            case SyntaxKind.CloseBraceToken or SyntaxKind.CloseBracketToken or SyntaxKind.InterpolatedStringEndToken or SyntaxKind.InterpolatedRawStringEndToken:
                if (_open.TryPop(out var line) && !token.IsMissing) Add(line, token.Span.End);
                break;
            case SyntaxKind.StringLiteralToken or SyntaxKind.MultiLineRawStringLiteralToken or SyntaxKind.Utf8MultiLineRawStringLiteralToken or SyntaxKind.Utf8StringLiteralToken:
                Add(LineOf(token.SpanStart), token.Span.End);
                break;
        }
    }

    /// <summary>Whether what <paramref name="open"/> opens is said by what comes before it, a method's body by its method. A block on
    /// its own, a value of a list and an attribute are said by nothing.</summary>
    private static bool IsNamed(SyntaxToken open, SyntaxToken before) => before.Kind() switch
    {
        SyntaxKind.None or SyntaxKind.CommaToken or SyntaxKind.SemicolonToken or SyntaxKind.OpenBraceToken or SyntaxKind.CloseBraceToken
            or SyntaxKind.OpenBracketToken or SyntaxKind.OpenParenToken => false,
        SyntaxKind.CloseBracketToken => open.IsKind(SyntaxKind.OpenBraceToken),
        _ => true,
    };

    private void Read(SyntaxTrivia trivia)
    {
        if (trivia.GetStructure() is DirectiveTriviaSyntax directive) Read(directive);
        else if (trivia.IsKind(SyntaxKind.SingleLineCommentTrivia))
        {
            var at = lines.PositionOf(trivia.SpanStart);
            if (!string.IsNullOrWhiteSpace(document.Line(at.Line)[..at.Column])) return;
            if (at.Line != _comments.Last + 1) Comments();
            _comments = (_comments.First < 0 ? at.Line : _comments.First, at.Line);
        }
        else if (trivia.IsKind(SyntaxKind.MultiLineCommentTrivia) || trivia.IsKind(SyntaxKind.MultiLineDocumentationCommentTrivia))
            Add(LineOf(trivia.SpanStart), trivia.Span.End);
        // The break after its last line is the comment's.
        else if (trivia.IsKind(SyntaxKind.SingleLineDocumentationCommentTrivia)) Fold(LineOf(trivia.SpanStart), LineOf(trivia.Span.End - 1));
    }

    private void Read(DirectiveTriviaSyntax directive)
    {
        var line = LineOf(directive.SpanStart);
        // One that closes what is not open is no directive to Roslyn, so each closes the last. A region goes whole, and a condition
        // leaves the line that ends it, which is where the next one starts.
        if (directive is EndRegionDirectiveTriviaSyntax or EndIfDirectiveTriviaSyntax or ElifDirectiveTriviaSyntax or ElseDirectiveTriviaSyntax
            && _directives.TryPop(out var open))
            Fold(open, directive is EndRegionDirectiveTriviaSyntax ? line : line - 1);
        if (directive is RegionDirectiveTriviaSyntax or IfDirectiveTriviaSyntax or ElifDirectiveTriviaSyntax or ElseDirectiveTriviaSyntax)
            _directives.Push(line);
    }

    private void Comments()
    {
        Fold(_comments.First, _comments.Last);
        _comments = (-1, -2);
    }

    /// <summary>Folds what ends at <paramref name="end"/> onto <paramref name="line"/>, its last line with it when only what closes it
    /// is left there.</summary>
    private void Add(int line, int end)
    {
        var at = lines.PositionOf(end);
        var rest = document.Line(at.Line)[at.Column..].TrimStart(')', ';', ',', ' ', '\t');
        Fold(line, rest.Length == 0 || rest.StartsWith("//", StringComparison.Ordinal) ? at.Line : at.Line - 1);
    }

    private void Fold(int first, int last)
    {
        if (last > first) _folds.Add(new CodeFold(first, last));
    }

    private int LineOf(int offset) => lines.PositionOf(offset).Line;
}
