using eQuantic.UI.Code;

namespace eQuantic.UI.Server.Tests.CodeServer;

/// <summary>A provider that lists the names it was given, and says what the text it was asked about is: what crosses is seen from both
/// sides.</summary>
internal class NamesProvider(params string[] names) : ICodeCompletionProvider, IDisposable
{
    private readonly List<CodeDocument> _asked = [];

    /// <summary>The texts it was asked about.</summary>
    public IReadOnlyList<CodeDocument> Asked
    {
        get
        {
            lock (_asked) return [.. _asked];
        }
    }

    /// <summary>What an answer waits for, or null to answer at once.</summary>
    public Func<CancellationToken, Task>? Waits { get; set; }

    /// <summary>Turns an entry into what the test asks about.</summary>
    public Func<CodeCompletionItem, CodeCompletionItem>? Written { get; init; }

    /// <summary>What an entry is once it is resolved, beside what it says of itself.</summary>
    public Func<CodeCompletionItem, CodeCompletionItem>? Resolved { get; init; }

    public bool IsDisposed { get; private set; }

    public IReadOnlyList<char> TriggerCharacters { get; init; } = ['.'];

    public async Task<CodeCompletionList> CompleteAsync(CodeDocument document, CodePosition position, CodeCompletionContext context,
        CancellationToken cancellation)
    {
        lock (_asked) _asked.Add(document);
        if (Waits is not null) await Waits(cancellation);
        var items = names.Select(name => new CodeCompletionItem(name, CodeCompletionKind.Method)
        {
            SortText = name, CommitCharacters = [' ', '('], WrittenOnceResolved = name.Length > 6,
        });
        return new CodeCompletionList(items.Select(item => Written?.Invoke(item) ?? item).ToList());
    }

    public Task<CodeCompletionItem> ResolveAsync(CodeCompletionItem item, CancellationToken cancellation) =>
        Task.FromResult((Resolved?.Invoke(item) ?? item) with { Documentation = $"What {item.Label} does." });

    public void Dispose() => IsDisposed = true;
}
