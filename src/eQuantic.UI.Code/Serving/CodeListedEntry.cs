using eQuantic.UI.Primitives;

namespace eQuantic.UI.Code;

/// <summary>
/// An entry of a list as it crosses. What it writes with stops in it crosses as the words it is written in, and is read again where it
/// arrives: a <see cref="CodeSnippet"/> is what those words read as, and that is no data.
/// </summary>
/// <param name="Item">The entry, without its snippet.</param>
/// <param name="Snippet">The body of its snippet, when it has one.</param>
internal sealed record CodeListedEntry(CodeCompletionItem Item, string? Snippet)
{
    /// <summary><paramref name="item"/> as it crosses.</summary>
    [ServerOnly]
    internal static CodeListedEntry Of(CodeCompletionItem item) => new(item with { Snippet = null }, item.Snippet?.Body);

    /// <summary>The entry as its provider made it.</summary>
    internal CodeCompletionItem Whole() => Snippet is null ? Item : Item with { Snippet = CodeSnippet.Parse(Snippet) };
}
