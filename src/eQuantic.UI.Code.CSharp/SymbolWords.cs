using System.Text;
using System.Xml;
using System.Xml.Linq;
using Microsoft.CodeAnalysis;

namespace eQuantic.UI.Code.CSharp;

/// <summary>The documentation comment of a symbol as plain words. Roslyn writes it so for its own answers and lends nobody the
/// writer.</summary>
internal sealed class SymbolWords
{
    private readonly SemanticModel _model;
    /// <summary>The symbol's own comment, then the one it inherits from, and so on. A member with none has the one of what it overrides
    /// or implements, as Roslyn's own answers have it.</summary>
    private readonly List<XElement> _comments = [];

    public SymbolWords(ISymbol symbol, SemanticModel model)
    {
        _model = model;
        var read = new HashSet<ISymbol>(SymbolEqualityComparer.Default);
        // As it is declared: one with its type arguments written overrides nothing.
        var each = symbol is IMethodSymbol method ? (method.ReducedFrom ?? method).ConstructedFrom : symbol;
        while (each is not null && read.Add(each))
        {
            if (CommentOf(each) is not { } comment)
            {
                each = Implemented(each);
                continue;
            }
            _comments.Add(comment);
            each = comment.Element("inheritdoc") is { } inherits ? InheritedBy(each, (string?)inherits.Attribute("cref")) : null;
        }
        Summary = Of(_comments.Select(each => each.Element("summary")).FirstOrDefault(each => each is not null));
    }

    public string? Summary { get; }

    /// <summary>What the comment says of <paramref name="name"/>, in its element <paramref name="element"/>.</summary>
    public string? Of(string element, string name) =>
        Of(_comments.SelectMany(each => each.Elements(element)).FirstOrDefault(each => (string?)each.Attribute("name") == name));

    private static XElement? CommentOf(ISymbol symbol)
    {
        if (symbol.OriginalDefinition.GetDocumentationCommentXml() is not { Length: > 0 } xml) return null;
        try
        {
            return XElement.Parse(xml, LoadOptions.PreserveWhitespace);
        }
        catch (XmlException)
        {
            return null;
        }
    }

    /// <summary>The one <paramref name="symbol"/> takes its words from when it says it inherits them: the one it names, the base of a
    /// type, the constructor of the base that takes the same, or what it overrides or implements.</summary>
    private ISymbol? InheritedBy(ISymbol symbol, string? named) => symbol switch
    {
        _ when named is not null => DocumentationCommentId.GetFirstSymbolForDeclarationId(named, _model.Compilation),
        INamedTypeSymbol { BaseType: { SpecialType: SpecialType.None } parent } => parent,
        INamedTypeSymbol type => type.Interfaces.FirstOrDefault(),
        IMethodSymbol { MethodKind: MethodKind.Constructor } constructor => constructor.ContainingType.BaseType?.InstanceConstructors.FirstOrDefault(each =>
            each.Parameters.Select(parameter => parameter.Type).SequenceEqual(constructor.Parameters.Select(parameter => parameter.Type), SymbolEqualityComparer.Default)),
        _ => Implemented(symbol),
    };

    /// <summary>What <paramref name="symbol"/> overrides or implements.</summary>
    private static ISymbol? Implemented(ISymbol symbol)
    {
        ISymbol? overridden = symbol switch
        {
            IMethodSymbol method => method.OverriddenMethod,
            IPropertySymbol property => property.OverriddenProperty,
            _ => null,
        };
        return overridden ?? symbol.ContainingType?.AllInterfaces.SelectMany(each => each.GetMembers(symbol.Name))
            .FirstOrDefault(member => SymbolEqualityComparer.Default.Equals(symbol.ContainingType.FindImplementationForInterfaceMember(member), symbol));
    }

    private string? Of(XElement? element)
    {
        if (element is null) return null;
        var words = new StringBuilder();
        Write(element, words);
        var text = words.ToString().Trim();
        return text.Length == 0 ? null : text;
    }

    private void Write(XElement element, StringBuilder words)
    {
        foreach (var node in element.Nodes())
        {
            if (node is XText text) Write(text.Value, words);
            else if (node is not XElement inner) continue;
            else if (inner.Name.LocalName is "para" or "item" or "code")
            {
                Break(words, inner.Name.LocalName == "para" ? "\n\n" : "\n");
                Write(inner, words);
                Break(words, inner.Name.LocalName == "para" ? "\n\n" : "\n");
            }
            else if (inner.Name.LocalName == "br") Break(words, "\n");
            else if (!inner.IsEmpty) Write(inner, words);
            else words.Append((string?)inner.Attribute("name") ?? (string?)inner.Attribute("langword") ?? Named((string?)inner.Attribute("cref")) ?? (string?)inner.Attribute("href"));
        }
    }

    /// <summary>A comment is wrapped where its file wraps it, which is no break of what it says.</summary>
    private static void Write(string text, StringBuilder words)
    {
        foreach (var character in text)
        {
            if (!char.IsWhiteSpace(character)) words.Append(character);
            else if (words.Length > 0 && !char.IsWhiteSpace(words[^1])) words.Append(' ');
        }
    }

    private static void Break(StringBuilder words, string with)
    {
        while (words.Length > 0 && char.IsWhiteSpace(words[^1])) words.Length--;
        if (words.Length > 0) words.Append(with);
    }

    private string? Named(string? reference)
    {
        if (reference is null) return null;
        if (DocumentationCommentId.GetFirstSymbolForDeclarationId(reference, _model.Compilation) is { } symbol)
            return symbol.ToDisplayString(SymbolDisplayFormat.CSharpShortErrorMessageFormat);
        return reference[(reference.LastIndexOf(':') + 1)..];
    }
}
