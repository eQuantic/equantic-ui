using eQuantic.UI.Primitives;

namespace eQuantic.UI.Code;

/// <summary>
/// The completion of ONE editor: the providers it asks, and the list while one is open (the word
/// it completes, what that word matches, which entry is selected). It is the session of the plan's
/// fifth section: the keymap hands ↑, ↓, Enter, Tab and Escape here while a list shows, and every
/// behaviour is a method that a test drives with keystrokes and no screen.
/// <para>
/// Latency decides the shape (the plan's sixth section). A list asks its providers ONCE, when a word
/// starts: a trigger character, a word started by typing, ⌃Space. Every keystroke after that filters
/// and ranks what they answered, here and at once (<see cref="CodeFuzzyMatch"/>), and only a provider
/// that called its answer incomplete is asked again. Each answer shows as it arrives, listed in the
/// order of <see cref="Providers"/> whatever the order the answers land in, so a slow provider holds
/// back no other (#620). An answer that arrives after its word was left, or after its own provider was
/// asked again, is dropped rather than trusted to have been cancelled.
/// </para>
/// <para>
/// An editor with no language service still completes, from the language's own words
/// (<see cref="CodeKeywordCompletionProvider"/>) and the document's
/// (<see cref="CodeWordCompletionProvider"/>). <see cref="Providers"/> starts EMPTY, so an editor
/// that nothing draws a list for never routes a key to one: whoever shows the list says what it
/// offers.
/// </para>
/// </summary>
public sealed class CodeCompletion
{
    private readonly CodeEditorController _editor;
    private readonly List<CodeCompletionAnswer> _answers = [];
    // Every offer of every answer, in the order the providers answered, and how many groups of
    // offers that are one entry they make (see Gather).
    private List<CodeCompletionOffer> _candidates = [];
    private int _groups;
    private List<CodeCompletionMatch> _items = [];
    private List<CodeCompletionOffer> _shown = [];
    private int _selected = -1;

    /// <summary>The entry selected is the one somebody moved to, with a key or a pointer, and not the list's own first.</summary>
    private bool _moved;
    // The entry accepted before its provider said what it writes: it is written when that lands.
    private CodeCompletionOffer? _accepted;
    private bool _active;
    // How the list opened (⌃Space, a word typed, a trigger character): a provider asked again because the caret
    // went back past the word it answered is asked as the list opened, as VS Code keeps the list's `auto` (#1016).
    private CodeCompletionTrigger _openedBy;
    // The character that opened it was a space, which a line is broken after as often as not.
    private bool _openedBySpace;
    private CodePosition _start;
    private bool _openedEmpty;
    // The list shows a snippet's choice (#1013): every option while its placeholder is selected, and accepting
    // one writes it over every place the stop is written.
    private bool _choosing;
    // Every edit made since the list opened, in the order made: a provider's range is in the document it
    // was asked about, and stands where the edits made after it carried it (see CodeCompletionAnswer.Asked).
    private readonly List<CodeEdit> _edits = [];
    // Two lifetimes: a REQUEST, each provider's newest, is cancelled when its provider is asked again (a
    // word's incomplete answer), and the LIST by closing, which is what a resolve of one of its items is
    // waiting on.
    private readonly List<CodeCompletionRequest> _requests = [];
    private CancellationTokenSource? _list;

    internal CodeCompletion(CodeEditorController editor)
    {
        _editor = editor;
        // An edit is heard before the selection it leaves, so the word's start already stands where the
        // edit carried it when the word is read again.
        editor.Changed += Carry;
        // Every edit and every move ends in a selection change, typed or not: the word is read
        // again, and the list follows it or closes.
        editor.SelectionChanged += _ => Follow();
    }

    /// <summary>
    /// The providers this editor asks, in the order their answers are listed when they rank the same.
    /// None to begin with, and with none no list opens.
    /// </summary>
    public IList<ICodeCompletionProvider> Providers { get; } = [];

    /// <summary>Whether starting a word opens the list, as a code editor's does. Off, only a
    /// trigger character and ⌃Space open it.</summary>
    public bool OpensAsYouType { get; set; } = true;

    /// <summary>How many entries PageUp and PageDown step: the view sets it to the rows it shows.</summary>
    public int PageSize { get; set; } = 12;

    /// <summary>Whether a list is showing: a word is being completed and something matches it.</summary>
    public bool IsOpen => _active && _items.Count > 0;

    /// <summary>
    /// Whether the view draws the list, which the view says as it places it: not while the line it belongs to is out of
    /// sight, nor where it has no room (#1024). A list nobody sees takes no key: the arrows, Enter, Tab and Escape are the
    /// code's. True for a list that just opened, and where no view draws anything.
    /// </summary>
    public bool IsDrawn { get; set; } = true;

    /// <summary>Whether the list is there to take a key: open, and drawn.</summary>
    internal bool TakesKeys => IsOpen && IsDrawn;

    /// <summary>Whether a word is being completed and a provider asked for it has not answered yet.</summary>
    public bool IsLoading => _active && _requests.Any(request => !request.Answered);

    /// <summary>What matches the word, best first.</summary>
    public IReadOnlyList<CodeCompletionMatch> Items => _items;

    /// <summary>The entry Enter accepts, as an index into <see cref="Items"/>, or -1.</summary>
    public int Selected => _selected;

    /// <summary>Where the word being completed starts: where a list lines its labels up.</summary>
    public CodePosition Start => _start;

    /// <summary>Raised whenever what the list shows changes: it opened or closed, an answer arrived,
    /// the word filtered it, the selection moved, or an item was resolved.</summary>
    public event Action? Changed;

    /// <summary>
    /// Raised when a provider throws, with what it threw. The list still shows what the others
    /// offered, so a failing provider is otherwise silent. A callback a provider registered on its
    /// cancellation throws when the list cancels it, and arrives as the <c>AggregateException</c>
    /// cancelling gathers it in.
    /// </summary>
    public event Action<Exception>? Failed;

    /// <summary>
    /// Raised once an entry accepted before it was resolved (<see cref="CodeCompletionItem.WrittenOnceResolved"/>) is in the
    /// document: an edit made after the key that asked for it returned, which a view tells its app of.
    /// </summary>
    public event Action? AcceptedLate;

    // ---- opening ----------------------------------------------------------------------------

    /// <summary>
    /// Asks every provider for the word before the caret, or for the caret itself when no word is
    /// before it: ⌃Space. False when the editor reads only or has no provider.
    /// </summary>
    public bool Invoke()
    {
        if (_editor.ReadOnly || Providers.Count == 0) return false;
        // An app asks from a button of its own too, which no key told the list of actions of (#1122): it would keep the
        // arrows and Enter under this one.
        _editor.Actions.Leave();
        Open(_editor.Document.WordStart(_editor.Caret), CodeCompletionTrigger.Invoked, null, Providers.ToList());
        return true;
    }

    /// <summary>
    /// What typing <paramref name="typed"/> opens, the editor calls once the character is in the
    /// document: a provider's trigger character asks that provider alone, after the character; a
    /// word started outside a comment or a string asks every provider, from the word's start.
    /// </summary>
    internal void Typed(char typed)
    {
        if (_editor.ReadOnly || _active || Providers.Count == 0 || !_editor.Selection.IsEmpty) return;

        var triggered = new List<ICodeCompletionProvider>();
        foreach (var provider in Providers)
        {
            if (provider.TriggerCharacters.Contains(typed)) triggered.Add(provider);
        }
        if (triggered.Count > 0)
        {
            Open(_editor.Caret, CodeCompletionTrigger.Character, typed, triggered);
            return;
        }

        if (!OpensAsYouType || !CodeDocument.IsWordChar(typed)) return;
        var caret = _editor.Caret;
        var start = _editor.Document.WordStart(caret);
        var first = _editor.Document.Line(caret.Line)[start.Column];
        // A number is not a word anybody completes.
        if (!char.IsLetter(first) && first != '_') return;
        if (InCommentOrString(caret)) return;
        Open(start, CodeCompletionTrigger.Typing, typed, Providers.ToList());
    }

    /// <summary>Starts completing the word that begins at <paramref name="start"/>, dropping any
    /// list before it, and asks <paramref name="providers"/> for it. A snippet's choice is
    /// <paramref name="choosing"/>, set before the providers are asked, since an answer that is already
    /// there is filtered as it lands.</summary>
    private void Open(CodePosition start, CodeCompletionTrigger trigger, char? character,
        List<ICodeCompletionProvider> providers, bool choosing = false)
    {
        Close(raise: false);
        _active = true;
        _choosing = choosing;
        _edits.Clear();
        _openedBy = trigger;
        _openedBySpace = trigger == CodeCompletionTrigger.Character && character == ' ';
        _start = start;
        _openedEmpty = choosing || start == _editor.Caret;
        _list = new CancellationTokenSource();
        Ask(trigger, character, providers, announce: true);
    }

    /// <summary>
    /// Shows <paramref name="options"/>, a snippet's choice, as the list at <paramref name="at"/>, the stop's
    /// placeholder (#1013): every option, in its order, while the placeholder is selected, and those that match
    /// what is typed in it after. Accepting one writes it over every place the stop is written.
    /// </summary>
    internal void OfferChoices(CodeRange at, IReadOnlyList<string> options)
    {
        if (_editor.ReadOnly) return;
        Open(at.Start, CodeCompletionTrigger.Invoked, null, [new CodeChoiceProvider(options)], choosing: true);
    }

    /// <summary>Closes the list when it shows a snippet's choice: the snippet's session ended.</summary>
    internal void DropChoices()
    {
        if (_choosing) Close(raise: true);
    }

    /// <summary>
    /// Asks <paramref name="providers"/> for the word, each with a request of its own: one still out for
    /// the same provider is cancelled, and another provider's goes on. Every provider is asked before any
    /// answer is applied, so they work at the same time.
    /// <para>
    /// A list opening (<paramref name="announce"/>) is heard of here, once its requests are out and
    /// before any answer lands, so <see cref="IsLoading"/> already says what is still out: it was heard
    /// of before its requests were made, and a list asked of providers that all answer late never said
    /// it was loading. A list asked again is heard of by whoever asked (a keystroke, an answer).
    /// </para>
    /// </summary>
    private void Ask(CodeCompletionTrigger trigger, char? character, List<ICodeCompletionProvider> providers,
        bool announce)
    {
        var document = _editor.Document;
        var position = _editor.Caret;
        var context = new CodeCompletionContext(trigger, _editor.Highlighter.Language) { Character = character };
        var asked = _edits.Count;
        var word = Word();

        var requests = new List<CodeCompletionRequest>();
        foreach (var provider in providers)
        {
            for (var i = _requests.Count - 1; i >= 0; i--)
            {
                if (!ReferenceEquals(_requests[i].Provider, provider)) continue;
                var stale = _requests[i];
                _requests.RemoveAt(i);
                Cancel(stale.Cancellation);
            }
            var request = new CodeCompletionRequest(provider, word);
            _requests.Add(request);
            requests.Add(request);
        }
        if (announce) Changed?.Invoke();
        foreach (var request in requests) _ = AskOne(request, document, position, context, asked);
    }

    private async Task AskOne(CodeCompletionRequest request, CodeDocument document, CodePosition position,
        CodeCompletionContext context, int asked)
    {
        var list = CodeCompletionList.Empty;
        Exception? failure = null;
        try
        {
            list = await request.Provider.CompleteAsync(document, position, context, request.Cancellation.Token);
        }
        catch (OperationCanceledException) when (request.Cancellation.IsCancellationRequested)
        {
            // Cancelled because the answer was no longer wanted: its request is no longer the list's, and
            // the answer is dropped. One the provider threw on its own, with the request still wanted, is
            // its failure.
        }
        catch (Exception error)
        {
            failure = error;
        }

        UiThread.Run(() =>
        {
            if (failure is not null) Failed?.Invoke(failure);
            Deliver(request, new CodeCompletionAnswer(request.Provider, request.Word, asked, list));
        });
    }

    /// <summary>
    /// Takes the answer to <paramref name="request"/>, unless its provider was asked again or the list
    /// closed while it was on its way. It is listed where its provider stands in
    /// <see cref="Providers"/>, and the entry selected stays selected if it is still listed. With nothing
    /// offered by any answer and nothing more to ask for, the list closes once no provider owes one.
    /// </summary>
    private void Deliver(CodeCompletionRequest request, CodeCompletionAnswer answer)
    {
        if (!_active || request.Answered || _requests.IndexOf(request) < 0) return;
        request.Answered = true;

        var known = _answers.FindIndex(held => ReferenceEquals(held.Provider, answer.Provider));
        if (known >= 0) _answers.RemoveAt(known);
        // In the providers' order, whatever the order the answers land in: the ranking's last tie is that
        // order, and it must not depend on which provider was quicker.
        var rank = RankOf(answer.Provider);
        var at = 0;
        while (at < _answers.Count && RankOf(_answers[at].Provider) <= rank) at++;
        _answers.Insert(at, answer);

        // Nothing offered and nothing more to ask for: no list shows for this word. While a provider is
        // still out the list waits for it, and still takes this answer, which may withdraw every entry it
        // showed before.
        if (_answers.All(held => held.Offers.Count == 0 && !held.IsIncomplete) && !IsLoading)
        {
            // A word begun while a character's question was out was asked about by nobody: it opens its own list now, as it
            // does when the answer comes before it.
            var begun = _openedBy == CodeCompletionTrigger.Character ? Word() : "";
            Close(raise: true);
            if (begun.Length > 0) Typed(begun[begun.Length - 1]);
            return;
        }

        // The entry, not the offer: an answer that lands may bring its own copy of the entry selected,
        // which is the one listed when its provider comes first.
        var selected = _selected >= 0 ? _shown[_selected] : null;
        Gather();
        Filter();
        var same = selected is null ? -1 : IndexOf(selected);
        var kept = same >= 0;
        if (kept) _selected = same;
        _moved = _moved && kept;
        // The same entry, in the copy listed now.
        if (_accepted is not null) _accepted = kept ? _shown[_selected] : null;
        AskAgainWhereTheWordLeftTheAnswer();
        ResolveSelected();
        Changed?.Invoke();
    }

    /// <summary>Where the entry of <paramref name="offer"/> is listed now, or -1. A provider that offers one name twice says beside each
    /// what tells them apart, so its entry is the one with the same words there: the first of the name was the other
    /// <c>Timer</c>, and another <c>using</c> (#2947). Another provider's copy is the entry whatever it says of it.</summary>
    private int IndexOf(CodeCompletionOffer offer)
    {
        var entry = EntryOf(offer.Answered);
        var copy = -1;
        for (var i = 0; i < _shown.Count; i++)
        {
            var listed = _shown[i];
            if (EntryOf(listed.Answered) != entry) continue;
            if (listed.Answered.Detail == offer.Answered.Detail) return i;
            if (copy < 0 && !ReferenceEquals(listed.Answer.Provider, offer.Answer.Provider)) copy = i;
        }
        return copy;
    }

    /// <summary>Where <paramref name="provider"/> stands in <see cref="Providers"/>, or after all of
    /// them once it has been taken out.</summary>
    private int RankOf(ICodeCompletionProvider provider)
    {
        for (var i = 0; i < Providers.Count; i++)
            if (ReferenceEquals(Providers[i], provider)) return i;
        return Providers.Count;
    }

    // ---- following the word -----------------------------------------------------------------

    /// <summary>
    /// The word as it stands after an edit or a move: the list filters by it, or closes once the
    /// caret has left it (another line, before its start, a selection, or a character that ends a
    /// word between its start and the caret). A word typed away to nothing closes it too, unless the
    /// list opened with nothing typed (after a dot, or ⌃Space between two words), where an empty
    /// word is where it began. An answer the provider called incomplete is asked for again whenever
    /// the word changed.
    /// </summary>
    private void Follow()
    {
        if (!_active) return;
        var caret = _editor.Caret;
        // A choice's placeholder is selected while its list shows: the selection that closes a list is the
        // choice's own there.
        if ((!_editor.Selection.IsEmpty && !_choosing) || caret.Line != _start.Line || caret.Column < _start.Column
            || (caret.Column == _start.Column && !_openedEmpty))
        {
            Close(raise: true);
            return;
        }
        var word = Word();
        foreach (var c in word)
        {
            if (CodeDocument.IsWordChar(c)) continue;
            Close(raise: true);
            return;
        }
        if (_answers.Count == 0) return;

        _moved = false;
        _accepted = null;
        Filter();
        AskAgainWhereTheWordLeftTheAnswer();
        ResolveSelected();
        Changed?.Invoke();
    }

    /// <summary>
    /// Asks again every provider whose answer was incomplete, once the word is not the one that provider
    /// was asked for LAST: the word of its answer, or of a request of its still out. Each provider keeps
    /// its own word, so a slow provider's answer for a word left behind is asked again, whoever was asked
    /// last. And a request still out for another word is replaced even when the answer in hand is for
    /// the word typed (a letter typed, then backspaced): it would land over that answer, with what it
    /// offers for the other word. The rest keep their answers.
    /// <para>
    /// A COMPLETE answer covers every word that extends the word it was asked for, which is what LSP's
    /// <c>isIncomplete: false</c> promises, and no other (#1016): once the caret went back past that word
    /// (⌃Space at the end of <c>Col</c>, then Backspace), its provider is asked again for the word as it
    /// stands, as the list opened, and its answer is filtered meanwhile. Only the providers whose answer the
    /// word left are asked, rather than every one as VS Code does on a move left: an answer for a word the
    /// word typed still extends is still the whole of what its provider offers.
    /// </para>
    /// </summary>
    private void AskAgainWhereTheWordLeftTheAnswer()
    {
        var word = Word();
        var incomplete = new List<ICodeCompletionProvider>();
        var left = new List<ICodeCompletionProvider>();
        foreach (var answer in _answers)
        {
            if (LastAskedWord(answer.Provider) == word) continue;
            if (answer.IsIncomplete) incomplete.Add(answer.Provider);
            else if (!word.StartsWith(answer.AskedWord, StringComparison.Ordinal)) left.Add(answer.Provider);
        }
        if (incomplete.Count > 0) Ask(CodeCompletionTrigger.Incomplete, null, incomplete, announce: false);
        // A list a trigger character opened is asked again inside a word, with no character typed: invoked, as
        // VS Code re-triggers it, while one opened by a word typed stays a typing list.
        if (left.Count > 0)
            Ask(_openedBy == CodeCompletionTrigger.Character ? CodeCompletionTrigger.Invoked : _openedBy, null, left,
                announce: false);
    }

    /// <summary>The word <paramref name="provider"/> was asked for last: that of its newest request,
    /// answered or still out, the one request of it the list holds.</summary>
    private string? LastAskedWord(ICodeCompletionProvider provider)
    {
        foreach (var request in _requests)
        {
            if (ReferenceEquals(request.Provider, provider)) return request.Word;
        }
        return null;
    }

    /// <summary>
    /// Lays out what the answers offer for <see cref="Filter"/>, once per answer rather than once per
    /// keystroke: every offer in the order the providers answered, its sort key, case aside, and its
    /// group, the offers that are one entry (one label and one inserted text) whichever provider
    /// offered them. A provider that offers one twice means two things by it, <c>Timer</c> of two
    /// namespaces, so each of an answer's joins an entry of another answer alone (#2947).
    /// </summary>
    private void Gather()
    {
        _candidates = [];
        var groups = new Dictionary<string, int>();
        foreach (var answer in _answers)
        {
            var offered = new Dictionary<string, int>();
            foreach (var offer in answer.Offers)
            {
                // As it was answered: what a resolve says of one copy makes it no other entry.
                var item = offer.Answered;
                var entry = EntryOf(item);
                var before = offered.TryGetValue(entry, out var count) ? count : 0;
                offered[entry] = before + 1;
                var key = before + ":" + entry;
                if (!groups.TryGetValue(key, out var group))
                {
                    group = groups.Count;
                    groups[key] = group;
                }
                offer.Group = group;
                offer.SortKey = CodeCompletionRank.KeyOf(item);
                _candidates.Add(offer);
            }
        }
        _groups = groups.Count;
    }

    /// <summary>
    /// Matches every offer against the word typed over its range, keeps one of each group (the first
    /// provider's copy THAT MATCHES: a copy that does not must not hide one that does), and ranks
    /// them: the better match first, then the sort text (or the label) case aside, then the label,
    /// then the order the providers answered in. Selects the first entry, or the first one a provider
    /// preselected among those that match best.
    /// </summary>
    private void Filter()
    {
        var line = _editor.Document.Line(_start.Line);
        var caret = _editor.Caret;
        var word = Word();

        var matches = new List<CodeCompletionMatch>();
        var offers = new List<CodeCompletionOffer>();
        var listed = new bool[_groups];
        foreach (var offer in _candidates)
        {
            if (listed[offer.Group]) continue;
            var (item, answered) = (offer.Item, offer.Answered);

            var typed = answered.Replacing is { } asked
                ? CodeCompletionRank.TypedOver(line, _start, caret, offer.Answer.Carried(asked, _edits))
                : word;

            if (CodeFuzzyMatch.Of(typed, offer.Filter) is not { } match) continue;
            offer.Typed = typed;
            listed[offer.Group] = true;
            var highlights = offer.Filter == item.Label
                ? match.Positions
                : CodeFuzzyMatch.Of(typed, item.Label, anywhere: true)?.Positions ?? [];

            matches.Add(new CodeCompletionMatch(item, match.Score, highlights));
            offers.Add(offer);
        }

        var order = new List<int>();
        for (var i = 0; i < matches.Count; i++) order.Add(i);
        order.Sort((a, b) =>
        {
            var ranked = CodeCompletionRank.Compare(matches[a].Score, offers[a].SortKey, matches[a].Item.Label,
                matches[b].Score, offers[b].SortKey, matches[b].Item.Label);
            return ranked != 0 ? ranked : a - b;
        });

        _items = [];
        _shown = [];
        foreach (var i in order)
        {
            _items.Add(matches[i]);
            _shown.Add(offers[i]);
        }

        _selected = _items.Count > 0 ? 0 : -1;
        for (var i = 0; i < _items.Count && _items[i].Score == _items[0].Score; i++)
        {
            if (!_items[i].Item.Preselect) continue;
            _selected = i;
            break;
        }
    }

    /// <summary>What makes two offers one entry: one label and one inserted text, or one snippet, whichever
    /// provider offered them. The label's length leads, so that no label and inserted text run together into
    /// another pair's: "ab" inserting "c" and "a" inserting "bc" are two entries.</summary>
    private static string EntryOf(CodeCompletionItem item) =>
        item.Label.Length + ":" + item.Label
        // A snippet is another entry than text that reads the same: a language's `for` and a snippet named
        // `for` are both listed, where the snippet went into the keyword's entry and was never offered (#1013).
        + (item.Snippet is { } snippet ? "s" + snippet.Body : "t" + (item.InsertText ?? item.Label));

    // ---- the list's keys --------------------------------------------------------------------

    /// <summary>
    /// Moves the selection by <paramref name="delta"/> entries, round from the last to the first and
    /// back: ↓ and ↑. False with fewer than two entries, so an arrow with one item showing moves the
    /// caret instead, as it does in VS Code.
    /// </summary>
    public bool Move(int delta)
    {
        if (!IsOpen || _items.Count < 2) return false;
        var count = _items.Count;
        SelectMoved(((_selected + delta) % count + count) % count);
        ResolveSelected();
        Changed?.Invoke();
        return true;
    }

    /// <summary>Moves the selection by <paramref name="pages"/> of <see cref="PageSize"/> entries,
    /// stopping at either end: PageDown and PageUp.</summary>
    public bool MovePage(int pages)
    {
        if (!IsOpen || _items.Count < 2) return false;
        SelectMoved(Math.Max(0, Math.Min(_items.Count - 1, _selected + pages * PageSize)));
        ResolveSelected();
        Changed?.Invoke();
        return true;
    }

    /// <summary>Selects the entry at <paramref name="index"/>: a pointer over the list.</summary>
    public bool Select(int index)
    {
        if (!IsOpen || index < 0 || index >= _items.Count) return false;
        SelectMoved(index);
        ResolveSelected();
        Changed?.Invoke();
        return true;
    }

    /// <summary>Selects the entry somebody moved to, in place of one accepted and not written yet.</summary>
    private void SelectMoved(int index)
    {
        _selected = index;
        _moved = true;
        _accepted = null;
    }

    /// <summary>
    /// Puts the selected entry in the document, over the word typed (or the provider's own range,
    /// see <see cref="CodeCompletionItem.Replacing"/>), and closes the list with the caret after
    /// it. One edit, so one undo gives back the word as it was typed: Enter and Tab. What it writes away from
    /// the caret (<see cref="CodeCompletionItem.AdditionalEdits"/>) is of that one step. An entry whose
    /// provider has not said yet what it writes (<see cref="CodeCompletionItem.WrittenOnceResolved"/>) is
    /// written when it does, the list open until then.
    /// </summary>
    public bool Accept()
    {
        if (!IsOpen || _selected < 0) return false;
        var offer = _shown[_selected];
        // A snippet's choice is written over every place its stop is written (#1013).
        if (_choosing)
        {
            var option = offer.Item.Label;
            Close(raise: true);
            return _editor.Snippet.Choose(option);
        }
        if (IsUnwritten(offer))
        {
            _accepted = offer;
            ResolveSelected();
            return true;
        }
        var range = RangeOf(offer);
        var text = offer.Item.InsertText ?? offer.Item.Label;
        var away = AwayFrom(offer, range);
        Close(raise: true);
        if (away is null)
        {
            // The name alone would be code that does not compile, with nothing said of it.
            Failed?.Invoke(new InvalidOperationException(
                "A completion answered additional edits that overlap, or that stand outside the document."));
            return true;
        }

        // With several carets the entry goes in at each, replacing around each what it replaces around the
        // primary, as VS Code applies one suggestion at every cursor (#1012). A snippet goes in the same way,
        // and its session starts (#1013). What is replaced is on the caret's line: the list closes when the caret
        // leaves the line its word starts on.
        var caret = _editor.Caret;
        if (offer.Item.Snippet is { } snippet)
            return _editor.InsertSnippetAround(snippet, caret.Column - range.Start.Column, range.End.Column - caret.Column, away);
        if (_editor.HasOtherCarets || away.Count > 0)
        {
            var replaced = _editor.ReplaceAroundEveryCaret(caret.Column - range.Start.Column, range.End.Column - caret.Column, text, away);
            if (replaced) Written(text);
            return replaced;
        }

        // Accepting what is already there is a step that changes nothing, and nothing to undo.
        if (_editor.Document.TextIn(range) == text)
        {
            _editor.Selection = new CodeRange(range.End);
            return true;
        }
        _editor.Apply(range, text);
        Written(text);
        return true;
    }

    /// <summary>What <paramref name="offer"/> writes away from the caret, in the document's order and where it stands now, or null
    /// when it cannot be written beside <paramref name="replaced"/>, what the entry replaces.</summary>
    private IReadOnlyList<CodeTextEdit>? AwayFrom(CodeCompletionOffer offer, CodeRange replaced)
    {
        if (offer.Item.AdditionalEdits is not { Count: > 0 } additional) return [];
        var away = offer.Answer.CarriedAway(additional, _edits);
        List<CodeTextEdit> all = [.. away, new CodeTextEdit(replaced, "")];
        return CodeTextEdit.InOrder(all, _editor.Document) is null ? null : CodeTextEdit.InOrder(away, _editor.Document);
    }

    /// <summary>Whether what accepting <paramref name="offer"/> writes is still its provider's to say.</summary>
    private static bool IsUnwritten(CodeCompletionOffer offer) => offer.Item.WrittenOnceResolved && !offer.Resolved;

    /// <summary>
    /// An entry written that ends in a character the panel of a call opens on asks for the panel as typing that
    /// character would: a function's name written with its parenthesis is a call begun (#989). VS Code's function
    /// completions carry <c>editor.action.triggerParameterHints</c> for it, and Excel shows its ScreenTip as soon as
    /// Tab writes <c>SUM(</c>.
    /// </summary>
    private void Written(string text)
    {
        if (text.Length > 0) _editor.SignatureHelp.Typed(text[text.Length - 1]);
    }

    /// <summary>
    /// Whether accepting the selected entry would change the text, which is when Enter accepts it.
    /// A word typed out in full and a list still showing it is a line to end, not a completion to
    /// take, so Enter ends the line there, which VS Code does only when asked to (its "smart"). So is a line
    /// broken after a space that opened a list, <c>new Point { X = 1, </c>, with no word typed since.
    /// </summary>
    public bool AcceptChangesText
    {
        get
        {
            if (!IsOpen || _selected < 0) return false;
            var offer = _shown[_selected];
            // A space is typed for the layout as much as for the list it opened.
            if (_openedBySpace && Word().Length == 0 && !IsAskedFor(offer.Item)) return false;
            // A choice taken, and a snippet, which starts a session whatever its text, are always accepted.
            if (_choosing || offer.Item.Snippet is not null || IsUnwritten(offer)) return true;
            return offer.Item.AdditionalEdits is { Count: > 0 }
                || _editor.Document.TextIn(RangeOf(offer)) != (offer.Item.InsertText ?? offer.Item.Label);
        }
    }

    /// <summary>
    /// Whether typing <paramref name="typed"/> accepts the selected entry first (its
    /// <see cref="CodeCompletionItem.CommitCharacters"/>). A character is typed for the text, and the list may have nothing of
    /// it: a type nobody imported, a name yet to be declared. So the entry is one somebody asked for, or the word typed is short
    /// for it. One character alone is short for nothing: it is a discard, a lambda's parameter, an index.
    /// </summary>
    internal bool AcceptsOn(char typed)
    {
        if (!TakesKeys || _selected < 0) return false;
        var offer = _shown[_selected];
        if (offer.Item.CommitCharacters is not { } characters || !characters.Contains(typed)) return false;
        if (IsAskedFor(offer.Item)) return true;
        return offer.Typed.Length > 1 && offer.Typed.Any(char.IsLetterOrDigit)
            && CodeFuzzyMatch.Of(offer.Typed, offer.Filter)?.IsShort(offer.Typed, offer.Filter) == true;
    }

    /// <summary>Whether <paramref name="item"/>, the entry selected, is one somebody asked for: by moving to it, or its provider,
    /// which preselected it. The list's first is selected because it is first.</summary>
    private bool IsAskedFor(CodeCompletionItem item) => _moved || item.Preselect;

    /// <summary>Closes the list, and drops whatever is still on its way: Escape. False when nothing
    /// was being completed.</summary>
    public bool Dismiss()
    {
        if (!_active) return false;
        Close(raise: true);
        return true;
    }

    private void Close(bool raise)
    {
        // A request still out is no longer wanted: its answer, and every resolve, is dropped.
        var requests = _requests.ToList();
        _requests.Clear();
        var list = _list;
        _list = null;
        var was = _active;
        _active = false;
        IsDrawn = true;
        _choosing = false;
        _accepted = null;
        _edits.Clear();
        _answers.Clear();
        _candidates = [];
        _groups = 0;
        _items = [];
        _shown = [];
        _selected = -1;
        // Once the list is closed, so that what cancelling runs at once finds it closed.
        foreach (var request in requests) Cancel(request.Cancellation);
        Cancel(list);
        if (raise && was) Changed?.Invoke();
    }

    /// <summary>Cancels <paramref name="source"/>: a callback that throws is its provider's failure
    /// (<see cref="Failed"/>), and never the keystroke's that closed the list.</summary>
    private void Cancel(CancellationTokenSource? source) => ProviderRequest.Cancel(source, Failed);

    // ---- resolving ------------------------------------------------------------------------------

    /// <summary>Asks the selected entry's provider, once, for what it left out of it.</summary>
    private void ResolveSelected()
    {
        if (_selected < 0 || _list is null) return;
        var offer = _shown[_selected];
        if (offer.Resolving) return;
        offer.Resolving = true;
        Resolve(offer, _list.Token);
    }

    private void Resolve(CodeCompletionOffer offer, CancellationToken cancellation) =>
        _ = ProviderRequest.Answer<CodeCompletionItem>(token => offer.Answer.Provider.ResolveAsync(offer.Item, token)!,
            cancellation, error => ResolveFailed(offer, error), resolved => ResolvedAs(offer, resolved));

    private void ResolveFailed(CodeCompletionOffer offer, Exception error)
    {
        // What it writes is still to be said, so accepting it again asks again.
        if (IsUnwritten(offer)) offer.Resolving = false;
        if (ReferenceEquals(_accepted, offer)) _accepted = null;
        Failed?.Invoke(error);
    }

    private void ResolvedAs(CodeCompletionOffer offer, CodeCompletionItem? resolved)
    {
        // The provider may have failed, which was said, and the list it was resolved for may be gone.
        if (resolved is null || !_active) return;
        offer.Resolved = true;
        var accepted = ReferenceEquals(_accepted, offer);
        if (!ReferenceEquals(resolved, offer.Item))
        {
            offer.Item = resolved;
            var at = _shown.IndexOf(offer);
            if (at < 0) return;
            _items[at] = _items[at] with { Item = resolved };
            if (!accepted) Changed?.Invoke();
        }
        if (!accepted) return;
        Accept();
        AcceptedLate?.Invoke();
    }

    // ---- what the word is -------------------------------------------------------------------------

    /// <summary>The word typed so far: from where it starts to the caret, and nothing while a choice's
    /// placeholder is selected, so every option shows.</summary>
    private string Word()
    {
        if (_choosing && !_editor.Selection.IsEmpty) return "";
        var caret = _editor.Caret;
        if (caret.Line != _start.Line || caret.Column < _start.Column) return "";
        return _editor.Document.Line(caret.Line).Substring(_start.Column, caret.Column - _start.Column);
    }

    /// <summary>
    /// The range accepting <paramref name="offer"/> replaces: the provider's own, or the word typed so
    /// far. The provider's range stands where the edits made since it was asked carried it, and reaches
    /// the caret at least: what was typed at its end is in it, and a move of the caret alone moves
    /// nothing. Measured from the caret, an arrow moved the end with it, and accepting after one left the
    /// rest of the word behind; measured from the end of the line, a caret further on the line moved it.
    /// </summary>
    private CodeRange RangeOf(CodeCompletionOffer offer)
    {
        var caret = _editor.Caret;
        if (offer.Item.Replacing is { } asked)
        {
            var replacing = offer.Answer.Carried(asked, _edits);
            if (replacing.Start.Line == caret.Line && replacing.End.Line == caret.Line
                && replacing.Start.Column <= caret.Column)
                return new CodeRange(replacing.Start, replacing.End < caret ? caret : replacing.End);
        }
        return new CodeRange(_start, caret);
    }

    /// <summary>
    /// Carries the word's start through <paramref name="change"/>'s edits, and keeps them, for a provider's
    /// range to be carried through. An edit at another caret moves the word as an edit at the caret does:
    /// with a caret before it on its line, a character typed or deleted there moved the word, and the
    /// start, left where the word had been, took a character of it out of what was replaced (#1012's review).
    /// A document replaced whole is no edit: the editor dismisses the list before it replaces it.
    /// </summary>
    private void Carry(CodeChange change)
    {
        if (!_active) return;
        foreach (var edit in change.Edits)
        {
            _start = edit.CarryAnchor(_start);
            _edits.Add(edit);
        }
    }

    /// <summary>Whether the character before <paramref name="caret"/> is in a comment or a string,
    /// where a word started is prose rather than code, and no list opens unasked.</summary>
    private bool InCommentOrString(CodePosition caret)
    {
        if (caret.Column == 0) return false;
        foreach (var token in _editor.Highlighter.GrammarFor(_editor.Document, caret.Line))
        {
            if (token.Start <= caret.Column - 1 && caret.Column - 1 < token.End)
                return token.Kind is CodeTokenKind.Comment or CodeTokenKind.String;
        }
        return false;
    }
}
