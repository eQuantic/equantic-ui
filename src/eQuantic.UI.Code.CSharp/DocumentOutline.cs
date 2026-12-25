using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace eQuantic.UI.Code.CSharp;

/// <summary>What a file declares, as a list of its symbols shows it: read from its syntax alone, so a file that does not compile
/// has its symbols too.</summary>
internal sealed class DocumentOutline(TextLines lines)
{
    public IReadOnlyList<CodeSymbol> Of(SyntaxNode root) => Declared(root.ChildNodes()).ToList();

    private IEnumerable<CodeSymbol> Declared(IEnumerable<SyntaxNode> nodes) => nodes.SelectMany(Declared);

    private IEnumerable<CodeSymbol> Declared(SyntaxNode node) => node switch
    {
        BaseNamespaceDeclarationSyntax space => [Said(space.Name.ToString(), CodeSymbolKind.Namespace, space, space.Name.Span, null, Declared(space.Members))],
        EnumDeclarationSyntax type => [Said(type.Identifier, CodeSymbolKind.Enum, type, null, Declared(type.Members))],
        EnumMemberDeclarationSyntax member => [Said(member.Identifier, CodeSymbolKind.EnumMember, member)],
        ExtensionBlockDeclarationSyntax block =>
            [Said($"extension{block.ParameterList}", CodeSymbolKind.Class, block, block.Keyword.Span, null, Declared(block.Members))],
        TypeDeclarationSyntax type => [Type(type)],
        DelegateDeclarationSyntax type => [Said(type.Identifier, CodeSymbolKind.Class, type, Called(type.ParameterList, type.ReturnType))],
        MethodDeclarationSyntax method => [Said(method.Identifier, CodeSymbolKind.Method, method, Called(method.ParameterList, method.ReturnType))],
        LocalFunctionStatementSyntax local => [Said(local.Identifier, CodeSymbolKind.Function, local, Called(local.ParameterList, local.ReturnType))],
        GlobalStatementSyntax statement => Declared(statement.ChildNodes()),
        ConstructorDeclarationSyntax constructor => [Said(constructor.Identifier, CodeSymbolKind.Constructor, constructor, Called(constructor.ParameterList, null))],
        DestructorDeclarationSyntax destructor => [Said("~" + destructor.Identifier.Text, CodeSymbolKind.Method, destructor, destructor.Identifier.Span, null)],
        PropertyDeclarationSyntax property => [Said(property.Identifier, CodeSymbolKind.Property, property, Typed(property.Type))],
        IndexerDeclarationSyntax indexer =>
            [Said($"this{indexer.ParameterList}", CodeSymbolKind.Property, indexer, indexer.ThisKeyword.Span, Typed(indexer.Type))],
        EventDeclarationSyntax happening => [Said(happening.Identifier, CodeSymbolKind.Event, happening, Typed(happening.Type))],
        BaseFieldDeclarationSyntax field => field.Declaration.Variables.Select(variable => Said(variable.Identifier, KindOf(field), field, Typed(field.Declaration.Type))),
        OperatorDeclarationSyntax method => [Said($"operator {method.OperatorToken.Text}", CodeSymbolKind.Operator, method, method.OperatorToken.Span,
            Called(method.ParameterList, method.ReturnType))],
        ConversionOperatorDeclarationSyntax method => [Said($"{method.ImplicitOrExplicitKeyword.Text} operator {method.Type}", CodeSymbolKind.Operator, method,
            method.Type.Span, Called(method.ParameterList, null))],
        _ => [],
    };

    private CodeSymbol Type(TypeDeclarationSyntax type)
    {
        var kind = type switch
        {
            InterfaceDeclarationSyntax => CodeSymbolKind.Interface,
            StructDeclarationSyntax => CodeSymbolKind.Struct,
            RecordDeclarationSyntax record when record.ClassOrStructKeyword.IsKind(SyntaxKind.StructKeyword) => CodeSymbolKind.Struct,
            _ => CodeSymbolKind.Class,
        };
        // A record's parameters are its properties, and a class's are not.
        var written = type is RecordDeclarationSyntax { ParameterList: { } parameters }
            ? parameters.Parameters.Select(each => Said(each.Identifier, CodeSymbolKind.Property, each, each.Type is null ? null : Typed(each.Type)))
            : [];
        return Said(type.Identifier, kind, type, null, written.Concat(Declared(type.Members)));
    }

    /// <summary>The functions written in what <paramref name="member"/> runs, however deep, each under the one it is in.</summary>
    private IEnumerable<CodeSymbol> Inside(SyntaxNode member) =>
        member.DescendantNodes(node => node == member || node is not LocalFunctionStatementSyntax).OfType<LocalFunctionStatementSyntax>().SelectMany(Declared);

    private static CodeSymbolKind KindOf(BaseFieldDeclarationSyntax field) =>
        field is EventFieldDeclarationSyntax ? CodeSymbolKind.Event
        : field.Modifiers.Any(SyntaxKind.ConstKeyword) ? CodeSymbolKind.Constant : CodeSymbolKind.Field;

    private static string Called(ParameterListSyntax parameters, TypeSyntax? returned) =>
        OnOneLine(parameters) + (returned is null ? "" : " " + Typed(returned));

    private static string Typed(TypeSyntax type) => ": " + OnOneLine(type);

    private static string OnOneLine(SyntaxNode node) => node.ToString().Contains('\n') ? node.NormalizeWhitespace(" ", " ").ToString() : node.ToString();

    private CodeSymbol Said(SyntaxToken name, CodeSymbolKind kind, SyntaxNode node, string? detail = null, IEnumerable<CodeSymbol>? holds = null) =>
        Said(name.Text, kind, node, name.Span, detail, holds);

    private CodeSymbol Said(string name, CodeSymbolKind kind, SyntaxNode node, TextSpan named, string? detail, IEnumerable<CodeSymbol>? holds = null) =>
        new(name, kind, lines.RangeOf(node.Span), lines.RangeOf(named))
        {
            Detail = detail,
            Children = (holds ?? (node is BaseMethodDeclarationSyntax or BasePropertyDeclarationSyntax or LocalFunctionStatementSyntax ? Inside(node) : [])).ToList(),
            Deprecated = node is MemberDeclarationSyntax member && member.AttributeLists.SelectMany(list => list.Attributes).Any(IsObsolete),
        };

    private static bool IsObsolete(AttributeSyntax attribute) =>
        (attribute.Name is QualifiedNameSyntax qualified ? qualified.Right : attribute.Name).ToString() is "Obsolete" or "ObsoleteAttribute";
}
