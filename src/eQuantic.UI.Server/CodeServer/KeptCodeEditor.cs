using eQuantic.UI.Code;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Server;

/// <summary>One editor of a page, as the server keeps it: what the app serves it, the last texts it asked about and the last lists it
/// was sent. Its questions come together, from any thread.</summary>
internal sealed class KeptCodeEditor(CodeEditorKey key)
{
    private readonly Lock _gate = new();
    private readonly SemaphoreSlim _opening = new(1, 1);
    /// <summary>The texts, the one used longest ago first.</summary>
    private readonly List<ServedText> _texts = [];
    private readonly List<ServedList> _lists = [];
    private int _list;
    private object? _provider;

    public CodeEditorKey Key { get; } = key;

    /// <summary>How many questions it is answering. <see cref="CodeServerEditors"/>' to write, under its gate.</summary>
    public int Questions { get; set; }

    /// <summary>When its last question ended, by the clock's timestamp. <see cref="CodeServerEditors"/>' to write, under its gate.</summary>
    public long RestingSince { get; set; }

    /// <summary>What the app serves this editor, made by the first question that asks. One that throws is made again by the next.</summary>
    public async Task<object> ProviderAsync(ServedCodeName served, CodeServerEditor editor, CancellationToken cancellation)
    {
        if (Volatile.Read(ref _provider) is { } made) return made;
        await _opening.WaitAsync(cancellation);
        try
        {
            if (_provider is not null) return _provider;
            var provider = await served.Open(editor);
            if (AsksOf(provider).Count == 0)
                throw new InvalidOperationException(
                    $"What is served as '{editor.Name}' answers no question of an editor: {provider?.GetType().FullName ?? "null"} implements none of the engine's provider contracts (ICodeCompletionProvider, ICodeHoverProvider…).");
            Volatile.Write(ref _provider, provider);
            return provider;
        }
        finally
        {
            _opening.Release();
        }
    }

    /// <summary>What <paramref name="provider"/> answers, by the contracts it has.</summary>
    public static CodeServes ServesOf(object provider) => new(AsksOf(provider),
        (provider as ICodeCompletionProvider)?.TriggerCharacters ?? [],
        (provider as ICodeSignatureProvider)?.SignatureTriggerCharacters ?? [],
        (provider as ICodeSignatureProvider)?.SignatureRetriggerCharacters ?? []);

    private static List<CodeAsk> AsksOf(object? provider)
    {
        var asks = new List<CodeAsk>();
        if (provider is ICodeCompletionProvider) asks.AddRange([CodeAsk.Completion, CodeAsk.Entry]);
        if (provider is ICodeHoverProvider) asks.Add(CodeAsk.Hover);
        if (provider is ICodeSignatureProvider) asks.Add(CodeAsk.Signature);
        if (provider is ICodeDefinitionProvider) asks.Add(CodeAsk.Definitions);
        if (provider is ICodeReferenceProvider) asks.Add(CodeAsk.References);
        if (provider is ICodeSymbolProvider) asks.Add(CodeAsk.Symbols);
        if (provider is ICodeFoldProvider) asks.Add(CodeAsk.Folds);
        return asks;
    }

    /// <summary>
    /// The text a question is about, or null when the one it is told from is not here, and then <paramref name="holds"/> is the newest
    /// that is. A change that comes out as another text than the page counted is a text lost too: a place in the wrong text is worse
    /// than a second question, and the page then sends it whole.
    /// </summary>
    public CodeDocument? TextOf(CodeTextAsked asked, out int holds)
    {
        lock (_gate)
        {
            holds = 0;
            foreach (var text in _texts) holds = Math.Max(holds, text.Revision);
            if (Find(asked.Revision) is { } known) return known.Document;
            var from = asked.Since == 0 ? CodeDocument.Empty : Find(asked.Since)?.Document;
            if (from is null || asked.Change is null) return null;
            var document = asked.Change.On(from);
            if (document is null || document.LineCount != asked.Lines || document.Length != asked.Length)
            {
                holds = 0;
                return null;
            }
            _texts.Add(new ServedText(asked.Revision, document));
            if (_texts.Count > ServedCode.Kept) _texts.RemoveAt(0);
            return document;
        }
    }

    /// <summary>The text of that number, which is now the one used last.</summary>
    private ServedText? Find(int revision)
    {
        var at = _texts.FindIndex(text => text.Revision == revision);
        if (at < 0) return null;
        var found = _texts[at];
        _texts.RemoveAt(at);
        _texts.Add(found);
        return found;
    }

    /// <summary>Keeps the entries sent, for one of them to be asked about, and answers the list's number.</summary>
    public int Keep(IReadOnlyList<CodeCompletionItem> items)
    {
        lock (_gate)
        {
            _lists.Add(new ServedList(++_list, items));
            if (_lists.Count > ServedCode.Kept) _lists.RemoveAt(0);
            return _list;
        }
    }

    /// <summary>The entry of that list at that place, as its provider made it, or null when the list was let go of.</summary>
    public CodeCompletionItem? EntryOf(int list, int entry)
    {
        lock (_gate)
        {
            var items = _lists.Find(each => each.Number == list)?.Items;
            return items is not null && entry >= 0 && entry < items.Count ? items[entry] : null;
        }
    }

    /// <summary>Disposes what the app served, when it can be.</summary>
    public async ValueTask LetGoAsync()
    {
        await _opening.WaitAsync();
        try
        {
            switch (_provider)
            {
                case IAsyncDisposable provider:
                    await provider.DisposeAsync();
                    break;
                case IDisposable provider:
                    provider.Dispose();
                    break;
            }
        }
        finally
        {
            _opening.Release();
        }
    }
}
