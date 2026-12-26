namespace eQuantic.UI.Code;

/// <summary>
/// One item of an answer, kept with the answer it came in: accepting it reads where the provider
/// was asked, and resolving it asks that provider again and puts what it says in its place.
/// </summary>
internal sealed class CodeCompletionOffer
{
    public CodeCompletionOffer(CodeCompletionAnswer answer, CodeCompletionItem item)
    {
        Answer = answer;
        Answered = item;
        Item = item;
    }

    public CodeCompletionAnswer Answer { get; }

    /// <summary>The item as it was answered, which is what the word is matched against: resolving one can widen what it replaces
    /// to more than the word, and the word goes on being typed.</summary>
    public CodeCompletionItem Answered { get; }

    /// <summary>The item, replaced by what its provider resolves it to.</summary>
    public CodeCompletionItem Item { get; set; }

    /// <summary>What the word is matched against: the text it is filtered by, or its label.</summary>
    public string Filter => Answered.FilterText ?? Answered.Label;

    /// <summary>What is typed over it so far.</summary>
    public string Typed { get; set; } = "";

    /// <summary>Whether its provider has been asked to resolve it, so it is asked once.</summary>
    public bool Resolving { get; set; }

    /// <summary>Whether its provider has said what it left out of it.</summary>
    public bool Resolved { get; set; }

    /// <summary>
    /// The offers that are one entry share a group: one label and one inserted text, from whichever
    /// provider. Worked out once per answer, as <see cref="SortKey"/> is, rather than on every
    /// keystroke.
    /// </summary>
    public int Group { get; set; }

    /// <summary>What the list sorts it by among equal matches, case aside: its sort text, or its
    /// label. From the item as it was answered: resolving adds to an entry and never moves it.</summary>
    public string SortKey { get; set; } = "";
}
