namespace eQuantic.UI.Code;

/// <summary>
/// What a completion offers, and what accepting it does: the Language Server Protocol's
/// <c>CompletionItem</c>, typed where it is stringly, so an LSP client is an adapter and nothing more.
/// </summary>
public sealed record CodeCompletionItem(string Label, CodeCompletionKind Kind = CodeCompletionKind.Text)
{
    /// <summary>What is actually inserted. Null inserts the label.</summary>
    public string? InsertText { get; init; }

    /// <summary>
    /// What the word being typed is matched against. Null matches the label. A provider sets it when
    /// the label carries more than a name (<c>List&lt;T&gt;</c>, a signature) and the name is what a
    /// person types.
    /// </summary>
    public string? FilterText { get; init; }

    /// <summary>
    /// Orders the items that match equally well, before the label does: a language server's own
    /// ranking. Null sorts by the label.
    /// </summary>
    public string? SortText { get; init; }

    /// <summary>The one-line explanation beside the label (a signature, a type).</summary>
    public string? Detail { get; init; }

    /// <summary>The longer text a details pane shows. A provider may leave it for
    /// <see cref="ICodeCompletionProvider.ResolveAsync"/> to fill in.</summary>
    public string? Documentation { get; init; }

    /// <summary>
    /// The range accepting replaces, on the line of the position the provider was asked about and as
    /// the document stood when it was asked: LSP's edit range. It is carried through every edit made
    /// since, at the caret and at every other caret, what is typed at its start or end taken in, so a
    /// move of the caret alone moves nothing (#1068). Null replaces the word typed before the caret.
    /// </summary>
    public CodeRange? Replacing { get; init; }

    /// <summary>
    /// What accepting inserts as a snippet, with tab stops, placeholders, choices and mirrors (#1013): LSP's
    /// <c>insertTextFormat</c> of <c>Snippet</c>, which an adapter reads with <see cref="CodeSnippet.Parse"/>.
    /// It goes in over what the entry replaces, at every caret, and its session starts at its first stop.
    /// Null inserts <see cref="InsertText"/>, or the label, as text.
    /// </summary>
    public CodeSnippet? Snippet { get; init; }

    /// <summary>
    /// What accepting writes away from the caret as well (#2947): the import a name needs, at the top of the file. LSP's
    /// <c>additionalTextEdits</c>. They are written once, however many carets there are, and are one undo step with the entry.
    /// Each stands in the document as it was when the provider was asked, as <see cref="Replacing"/> does, and none may overlap
    /// another or what the entry replaces. A provider that says them only of a resolved item sets
    /// <see cref="WrittenOnceResolved"/>, or the item is written without them when it is accepted first.
    /// </summary>
    public IReadOnlyList<CodeTextEdit>? AdditionalEdits { get; init; }

    /// <summary>
    /// Whether what accepting writes is too costly to say for every item, and is said by
    /// <see cref="ICodeCompletionProvider.ResolveAsync"/>: a whole method for a name. Accepted before it is resolved, the item
    /// is written once it is, unless the text, the caret or the selection moved meanwhile.
    /// </summary>
    public bool WrittenOnceResolved { get; init; }

    /// <summary>Selected when the list opens, among the items that match best: what a language
    /// server knows the person most likely wants next.</summary>
    public bool Preselect { get; init; }

    /// <summary>
    /// Characters that ACCEPT this item when typed while it is selected, and are then typed after
    /// it: <c>Console.</c> accepts <c>Console</c> and goes on to its members. Null accepts on none, and
    /// before a word is typed none accepts, unless the item is preselected or somebody moved to it.
    /// </summary>
    public IReadOnlyList<char>? CommitCharacters { get; init; }
}
