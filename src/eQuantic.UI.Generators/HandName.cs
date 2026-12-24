using Microsoft.CodeAnalysis;

namespace eQuantic.UI.Generators;

/// <summary>A name the code gives a hand of the host, or what holds one: a local, a pattern's, a loop's, a lambda's
/// parameter.</summary>
internal readonly struct HandName(ISymbol symbol, bool isApart, SyntaxNode? writtenBy)
{
    /// <summary>The local or the parameter.</summary>
    public ISymbol Symbol { get; } = symbol;

    /// <summary>Whether what it names is apart from the component, a list of the code's own that holds the component's
    /// hands.</summary>
    public bool IsApart { get; } = isApart;

    /// <summary>The place that writes the name and gave it the hand, or null where nothing writes it: a loop's name, a
    /// pattern's, a lambda's parameter.</summary>
    public SyntaxNode? WrittenBy { get; } = writtenBy;
}
