namespace eQuantic.UI.Code.CSharp.Tests;

/// <summary>Questions as an editor asks them, written with the caret as a <c>|</c> in the text.</summary>
internal static class Asked
{
    public static (CodeDocument Document, CodePosition Caret) At(string marked)
    {
        var at = marked.IndexOf('|');
        var document = CodeDocument.FromText(marked.Remove(at, 1));
        return (document, document.PositionOf(at));
    }

    /// <summary>The character before the caret.</summary>
    public static char Before(string marked) => marked[marked.IndexOf('|') - 1];

    /// <summary>⌃Space at the caret.</summary>
    public static Task<CodeCompletionList> InvokedAsync(this CSharpFile file, string marked, CancellationToken cancellation = default)
    {
        var (document, caret) = At(marked);
        return file.CompleteAsync(document, caret, new CodeCompletionContext(CodeCompletionTrigger.Invoked, CodeLanguages.CSharp), cancellation);
    }

    /// <summary>The character before the caret, just typed.</summary>
    public static Task<CodeCompletionList> TypedAsync(this CSharpFile file, string marked)
    {
        var (document, caret) = At(marked);
        var typed = Before(marked);
        var trigger = file.TriggerCharacters.Contains(typed) ? CodeCompletionTrigger.Character : CodeCompletionTrigger.Typing;
        return file.CompleteAsync(document, caret, new CodeCompletionContext(trigger, CodeLanguages.CSharp) { Character = typed }, default);
    }

    public static IEnumerable<string> Labels(this CodeCompletionList list) => list.Items.Select(item => item.Label);

    public static CodeCompletionItem The(this CodeCompletionList list, string label) => list.Items.Single(item => item.Label == label);
}
