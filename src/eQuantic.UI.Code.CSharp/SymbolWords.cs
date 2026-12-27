using System.Text;
using System.Xml;
using System.Xml.Linq;
using System.Xml.XPath;
using Microsoft.CodeAnalysis;

namespace eQuantic.UI.Code.CSharp;

/// <summary>The documentation comment of a symbol as plain words. Roslyn writes it so for its own answers and lends nobody the
/// writer.</summary>
internal sealed class SymbolWords
{
    private readonly SemanticModel _model;
    /// <summary>The comments read, each with what it inherits written in it, and null for one being read.</summary>
    private readonly Dictionary<ISymbol, XElement?> _read = new(SymbolEqualityComparer.Default);
    private readonly XElement? _comment;

    public SymbolWords(ISymbol symbol, SemanticModel model)
    {
        _model = model;
        // As it is declared: one with its type arguments written overrides nothing.
        _comment = CommentOf(symbol is IMethodSymbol method ? (method.ReducedFrom ?? method).ConstructedFrom : symbol);
        Summary = Of(_comment?.Element("summary"));
    }

    public string? Summary { get; }

    /// <summary>What the comment says of <paramref name="name"/>, in its element <paramref name="element"/>.</summary>
    public string? Of(string element, string name) => Of(_comment?.Elements(element).FirstOrDefault(each => (string?)each.Attribute("name") == name));

    /// <summary>The comment of <paramref name="symbol"/>, with what it inherits written in it. A member with none has the one of what it
    /// overrides or implements, as Roslyn's own answers have it.</summary>
    private XElement? CommentOf(ISymbol? symbol)
    {
        if (symbol is null) return null;
        if (_read.TryGetValue(symbol, out var known)) return known;
        _read[symbol] = null;
        if (WrittenOf(symbol) is not { } comment) return _read[symbol] = CommentOf(Implemented(symbol));
        foreach (var inherits in comment.Descendants("inheritdoc").ToList())
        {
            var taken = CommentOf(InheritedBy(symbol, (string?)inherits.Attribute("cref"))) is { } from ? Taken(from, inherits).ToList() : [];
            if (inherits.Parent != comment) inherits.ReplaceWith(taken);
            // After what the comment says itself, which is read first.
            else comment.Add(taken);
        }
        return _read[symbol] = comment;
    }

    /// <summary>What <paramref name="inherits"/> takes of <paramref name="from"/>: what its path selects, or, without one, what stands in
    /// the same element, and all of it for one that is in none.</summary>
    private static IEnumerable<XNode> Taken(XElement from, XElement inherits)
    {
        if ((string?)inherits.Attribute("path") is { } path)
        {
            try
            {
                return new XDocument(from).XPathEvaluate(path.StartsWith("//", StringComparison.Ordinal) ? path : "/*" + path) is IEnumerable<object> found
                    ? [.. found.OfType<XNode>().Where(node => node is not XDocument)] : [];
            }
            catch (XPathException)
            {
                return [];
            }
        }
        var place = from;
        foreach (var holder in inherits.Ancestors().SkipLast(1).Reverse())
            place = place?.Elements(holder.Name).FirstOrDefault(each => (string?)each.Attribute("name") == (string?)holder.Attribute("name"));
        return place?.Nodes() ?? [];
    }

    private static XElement? WrittenOf(ISymbol symbol)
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
            else if (inner.Name.LocalName is "para" or "listheader" or "item" or "code")
            {
                Break(words, inner.Name.LocalName == "para" ? "\n\n" : "\n");
                if (inner.Name.LocalName == "code") words.AppendJoin('\n', LinesOf(inner));
                else Write(inner, words);
                Break(words, inner.Name.LocalName == "para" ? "\n\n" : "\n");
            }
            else if (inner.Name.LocalName == "term" && inner.ElementsAfterSelf("description").Any())
            {
                var start = words.Length;
                Write(inner, words);
                if (words.Length > start) Break(words, " – ");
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

    /// <summary>The lines of <paramref name="code"/> as they are written, without the indent they share.</summary>
    private static IEnumerable<string> LinesOf(XElement code)
    {
        var lines = code.Value.ReplaceLineEndings("\n").Split('\n').Select(line => line.TrimEnd()).SkipWhile(line => line.Length == 0).ToList();
        var indent = lines.Where(line => line.Length > 0).Select(line => line.Length - line.TrimStart().Length).DefaultIfEmpty().Min();
        return lines.Select(line => line.Length == 0 ? line : line[indent..]);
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
