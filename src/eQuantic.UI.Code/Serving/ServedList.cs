namespace eQuantic.UI.Code;

/// <summary>A list a server answered with: the number the page asked for it by, and its entries as the editor has them.</summary>
internal sealed class ServedList(int number, IReadOnlyList<CodeCompletionItem> items)
{
    internal int Number { get; } = number;

    internal IReadOnlyList<CodeCompletionItem> Items { get; } = items;
}
