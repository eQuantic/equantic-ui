using eQuantic.UI.Compiler.Services;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace eQuantic.UI.Design;

/// <summary>
/// Whether an edit leaves what every other file means as it was. A build asks that once a save, and takes an edit outside a body for one
/// that may change any file (<see cref="BodyOnlyEdit"/>). An editor asks at each key, and half of those are typed outside one: a private
/// field of the page, the space between two members. No other file can name a private member, and none reads the space.
/// </summary>
internal static class QuietEdit
{
    /// <param name="before">The file as it was.</param>
    /// <param name="after">The file as it is.</param>
    /// <param name="app">The app that holds it, in which a class another extends has no private member of its own: both are written into
    /// one class of the browser's.</param>
    public static bool Is(SyntaxTree before, SyntaxTree after, HandedSources app)
    {
        if (BodyOnlyEdit.Is(before, after)) return true;
        var extended = new Lazy<HashSet<string>>(() => Extended(app));
        return Outline(before.GetRoot(), extended).SequenceEqual(Outline(after.GetRoot(), extended), StringComparer.Ordinal);
    }

    /// <summary>What another file may read of <paramref name="node"/>, a word at a time, with a mark where a body was.</summary>
    private static IEnumerable<string> Outline(SyntaxNode node, Lazy<HashSet<string>> extended)
    {
        foreach (var child in node.ChildNodesAndTokens())
        {
            if (child.AsNode() is { } inner)
            {
                if (BodyOnlyEdit.IsBody(inner)) yield return "\u0001";
                else if (!IsItsClassesAlone(inner, extended))
                    foreach (var word in Outline(inner, extended)) yield return word;
                continue;
            }
            var token = child.AsToken();
            if (token.ContainsDirectives)
                foreach (var directive in token.LeadingTrivia.Where(trivia => trivia.IsDirective)) yield return directive.ToString();
            yield return token.Text;
        }
    }

    /// <summary>Whether <paramref name="member"/> is a private one of an instance, of a class written whole in one place that no other extends,
    /// and says nothing to what reads the class: it has no attribute, and no interface's member is it.</summary>
    private static bool IsItsClassesAlone(SyntaxNode member, Lazy<HashSet<string>> extended) =>
        member is FieldDeclarationSyntax or EventFieldDeclarationSyntax or PropertyDeclarationSyntax { ExplicitInterfaceSpecifier: null }
            or EventDeclarationSyntax { ExplicitInterfaceSpecifier: null } or MethodDeclarationSyntax { ExplicitInterfaceSpecifier: null }
        && member is MemberDeclarationSyntax { AttributeLists.Count: 0 } declared
        && declared.Modifiers.All(modifier => modifier.Kind() is SyntaxKind.PrivateKeyword or SyntaxKind.ReadOnlyKeyword or SyntaxKind.AsyncKeyword
            or SyntaxKind.VolatileKeyword or SyntaxKind.UnsafeKeyword or SyntaxKind.NewKeyword)
        && member.Parent is ClassDeclarationSyntax holder && !holder.Modifiers.Any(SyntaxKind.PartialKeyword) && !holder.Modifiers.Any(SyntaxKind.StaticKeyword)
        && !extended.Value.Contains(holder.Identifier.ValueText);

    /// <summary>The names a class or an alias of one is written over, in each file of the app and of what it references.</summary>
    private static HashSet<string> Extended(HandedSources app)
    {
        var names = new HashSet<string>(StringComparer.Ordinal);
        foreach (var tree in app.Projects.Values.Append(app.Compilation).SelectMany(compilation => compilation.SyntaxTrees))
            foreach (var node in tree.GetRoot().DescendantNodes(node => node is CompilationUnitSyntax or BaseNamespaceDeclarationSyntax or TypeDeclarationSyntax or BaseListSyntax))
                if (node is SimpleBaseTypeSyntax or PrimaryConstructorBaseTypeSyntax or UsingDirectiveSyntax { Alias: not null })
                    names.UnionWith(node.DescendantTokens().Where(token => token.IsKind(SyntaxKind.IdentifierToken)).Select(token => token.ValueText));
        return names;
    }
}
