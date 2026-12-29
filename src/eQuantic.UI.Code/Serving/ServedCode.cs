namespace eQuantic.UI.Code;

/// <summary>
/// The page's half of a code server: one editor, which asks over a line.
/// <para>
/// Each text it asks about has a number, and a question says it as the lines that differ from the newest text the server is known to
/// have. A server that lost it says which it has, and is told from there: an instance that started again, an editor that was let go of
/// after a rest and a second instance are the same to it. The texts it has sent are kept for that, the last few of them, and share the
/// lines nobody edited.
/// </para>
/// </summary>
internal sealed class ServedCode : IServedCode
{
    /// <summary>How many texts and lists are kept, here and on the server. A server is told from the newest it answered, so an older one is needed only while
    /// questions cross each other.</summary>
    internal const int Kept = 8;

    private readonly string _served;
    private readonly string _path;
    private readonly ICodeServerLine _line;
    private readonly Guid _editor = Guid.NewGuid();
    private readonly Lock _gate = new();
    /// <summary>The texts asked about, the newest last.</summary>
    private readonly List<ServedText> _texts = [];
    private readonly List<ServedList> _lists = [];
    private int _revision;
    /// <summary>How many lists were asked for.</summary>
    private int _listed;
    /// <summary>The newest text the server is known to have.</summary>
    private int _held;
    private CodeServes? _serves;
    private bool _isRefused;
    private bool _isRefusalTold;
    /// <summary>The length of the shortest text the server found too long, or none.</summary>
    private int _tooLong = int.MaxValue;

    internal ServedCode(string served, string path, ICodeServerLine line)
    {
        _served = served;
        _path = path;
        _line = line;
        _ = OpenAsync();
    }

    /// <inheritdoc />
    public IReadOnlyList<char> TriggerCharacters => _serves?.Completes ?? [];

    /// <inheritdoc />
    public IReadOnlyList<char> SignatureTriggerCharacters => _serves?.Signs ?? [];

    /// <inheritdoc />
    public IReadOnlyList<char> SignatureRetriggerCharacters => _serves?.SignsAgain ?? [];

    /// <inheritdoc />
    public async Task<CodeCompletionList> CompleteAsync(CodeDocument document, CodePosition position, CodeCompletionContext context,
        CancellationToken cancellation)
    {
        int number;
        lock (_gate) number = ++_listed;
        var question = Asking(CodeAsk.Completion) with
        {
            List = number, Position = position, Trigger = context.Trigger, Character = context.Character, Language = context.Language.Name,
        };
        var listing = (await AskAsync(question, document, cancellation))?.List;
        if (listing is null) return CodeCompletionList.Empty;
        var list = listing.Whole();
        lock (_gate)
        {
            _lists.Add(new ServedList(number, list.Items));
            if (_lists.Count > Kept) _lists.RemoveAt(0);
        }
        return list;
    }

    /// <inheritdoc />
    public async Task<CodeCompletionItem> ResolveAsync(CodeCompletionItem item, CancellationToken cancellation)
    {
        var question = Asking(CodeAsk.Entry);
        var isListed = false;
        lock (_gate)
        {
            foreach (var list in _lists)
            {
                for (var i = 0; i < list.Items.Count && !isListed; i++)
                {
                    if (!ReferenceEquals(list.Items[i], item)) continue;
                    question = question with { List = list.Number, Entry = i };
                    isListed = true;
                }
            }
        }
        if (isListed && await AskAsync(question, null, cancellation) is { Entry: { } entry }) return entry.Whole();
        // The list is no longer kept, here or there, so what the entry is stays unsaid. One whose text is only known once it is resolved
        // has nothing to write but its label, which is no code.
        if (item.WrittenOnceResolved) throw new InvalidOperationException($"The code server no longer has the list '{item.Label}' was in.");
        return item;
    }

    /// <inheritdoc />
    public async Task<CodeHover?> HoverAsync(CodeDocument document, CodePosition position, CancellationToken cancellation) =>
        (await AskAsync(Asking(CodeAsk.Hover) with { Position = position }, document, cancellation))?.Hover;

    /// <inheritdoc />
    public async Task<CodeSignatureHelp?> SignatureHelpAsync(CodeDocument document, CodePosition position, CodeSignatureContext context,
        CancellationToken cancellation) =>
        (await AskAsync(Asking(CodeAsk.Signature) with { Position = position, Signature = context }, document, cancellation))?.Signature;

    /// <inheritdoc />
    public async Task<IReadOnlyList<CodeLocation>> DefinitionsAsync(CodeDocument document, CodePosition position, CodeDefinitionKind kind,
        CancellationToken cancellation) =>
        (await AskAsync(Asking(CodeAsk.Definitions) with { Position = position, Definition = kind }, document, cancellation))?.Places ?? [];

    /// <inheritdoc />
    public async Task<IReadOnlyList<CodeLocation>> ReferencesAsync(CodeDocument document, CodePosition position,
        CancellationToken cancellation) =>
        (await AskAsync(Asking(CodeAsk.References) with { Position = position }, document, cancellation))?.Places ?? [];

    /// <inheritdoc />
    public async Task<IReadOnlyList<CodeSymbol>> SymbolsAsync(CodeDocument document, CancellationToken cancellation) =>
        (await AskAsync(Asking(CodeAsk.Symbols), document, cancellation))?.Symbols ?? [];

    /// <inheritdoc />
    public async Task<IReadOnlyList<CodeFold>> FoldsAsync(CodeDocument document, CancellationToken cancellation) =>
        (await AskAsync(Asking(CodeAsk.Folds), document, cancellation))?.Folds ?? [];

    private CodeQuestion Asking(CodeAsk ask) => new(_served, _path, _editor, ask);

    /// <summary>Asks what the object answers, before anything is typed: the character that opens a list has to be known when it is.
    /// What fails here fails again for the question that comes next, which is where an editor hears of it.</summary>
    private async Task OpenAsync()
    {
        try
        {
            Learn(await _line.AskAsync(Asking(CodeAsk.Opening) with { Introduce = true }, CancellationToken.None));
        }
        catch (Exception)
        {
            // Asked again with the first question.
        }
    }

    /// <summary>Asks, about <paramref name="document"/> when the question is about a text. Null when the question is not asked at all:
    /// the object does not answer it, or the server refused before, or found a text no longer than this one too long. What fails is
    /// thrown, as any provider's failure is.</summary>
    private async Task<CodeReply?> AskAsync(CodeQuestion question, CodeDocument? document, CancellationToken cancellation)
    {
        if (_serves is { } serves && !serves.Asks.Contains(question.Ask)) return null;
        if (_isRefused) return Refused();
        if (document is not null && document.Length >= _tooLong) return null;

        var text = document is null ? null : Numbered(document);
        var reply = await _line.AskAsync(Stated(question, text, _held), cancellation);
        // Told from where it says it stands, even when that is behind. When that is lost too, another instance answered, and the whole
        // text is what any of them can be told.
        for (var again = 0; again < 2 && reply.Kind == CodeReplyKind.Lost && text is not null; again++)
            reply = await _line.AskAsync(Stated(question, text, again == 0 ? reply.Holds : 0), cancellation);
        Learn(reply);
        switch (reply.Kind)
        {
            case CodeReplyKind.Answered:
                if (text is not null) Hold(text.Revision);
                return reply;
            case CodeReplyKind.Refused:
                return Refused();
            case CodeReplyKind.TooLong:
                // A longer text's answer may come after a shorter one's.
                if (document is not null)
                {
                    lock (_gate) _tooLong = Math.Min(_tooLong, document.Length);
                }
                throw new InvalidOperationException($"The text is longer than the code server takes. Eq:CodeServer:MaxDocumentLength is its limit.");
            case CodeReplyKind.Busy:
                throw new InvalidOperationException("The code server had no room for the question. Eq:CodeServer:MaxConcurrentQuestions and MaxEditors are its limits.");
            default:
                throw new InvalidOperationException("The code server lost the text of the question, told whole.");
        }
    }

    private void Learn(CodeReply reply)
    {
        if (reply.Serves is { } serves) _serves = serves;
        if (reply.Kind == CodeReplyKind.Refused) _isRefused = true;
    }

    /// <summary>What a question refused comes to: the first one fails and says why, and every other, those on their way by then
    /// included, says nothing.</summary>
    private CodeReply? Refused()
    {
        lock (_gate)
        {
            if (_isRefusalTold) return null;
            _isRefusalTold = true;
        }
        throw new InvalidOperationException($"The app's server serves no code named '{_served}' to this person. UseCodeServer names what it serves, and its rule says to whom.");
    }

    /// <summary><paramref name="document"/> with its number: the last one's when it is that one.</summary>
    private ServedText Numbered(CodeDocument document)
    {
        lock (_gate)
        {
            if (_texts.Count > 0 && ReferenceEquals(_texts[_texts.Count - 1].Document, document)) return _texts[_texts.Count - 1];
            _revision++;
            var text = new ServedText(_revision, document);
            _texts.Add(text);
            // The one the server has is kept however old it is: the next question is told from it.
            for (var i = 0; i < _texts.Count && _texts.Count > Kept; i++)
            {
                if (_texts[i].Revision == _held) continue;
                _texts.RemoveAt(i);
                i--;
            }
            return text;
        }
    }

    /// <summary><paramref name="question"/> with what differs between <paramref name="text"/> and the one numbered <paramref name="held"/>,
    /// which the server has, or the empty text when that is not here.</summary>
    private CodeQuestion Stated(CodeQuestion question, ServedText? text, int held)
    {
        var introduce = _serves is null;
        if (text is null) return question with { Introduce = introduce };
        lock (_gate)
        {
            var since = 0;
            var from = CodeDocument.Empty;
            foreach (var each in _texts)
            {
                if (each.Revision != held) continue;
                since = each.Revision;
                from = each.Document;
            }
            var change = since == text.Revision ? null : CodeLinesChange.Between(from, text.Document);
            return question with
            {
                Introduce = introduce,
                Text = new CodeTextAsked(text.Revision, since, change, text.Document.LineCount, text.Document.Length),
            };
        }
    }

    private void Hold(int revision)
    {
        lock (_gate)
        {
            if (revision > _held) _held = revision;
        }
    }
}
