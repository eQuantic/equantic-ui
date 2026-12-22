using eQuantic.UI.Primitives;

namespace eQuantic.UI.Code;

/// <summary>
/// What can be done at the caret of ONE editor (#1122): who offers it, when they are asked, the list ⌘. opens and what
/// choosing an action does. A session of the plan's fifth section, driven by keys and methods in a test with no screen.
/// <para>
/// Every provider is asked at once and the answers are joined, the fixes first, since two services offer different things
/// at one place. They are asked once the caret has rested for <see cref="Delay"/> while the code has the keyboard, and
/// what they answer lights a bulb (<see cref="IsOffering"/>). ⌘. asks them again, as asked by the person, and lists the
/// answer.
/// </para>
/// <para>
/// An answer is about one selection in one text. An edit, or a caret that moves, drops the question out and closes the
/// list. What was offered stays while the caret keeps to its line, so the bulb does not blink along it.
/// </para>
/// </summary>
public sealed class CodeActions
{
    private readonly CodeEditorController _editor;
    private IReadOnlyList<CodeActionOffer> _offers = [];
    private IReadOnlyList<CodeAction> _items = [];
    // The line what is offered is about.
    private int _line;
    private bool _enabled;
    // Whether the code has the keyboard: nobody looks for a fix in an editor nobody is in.
    private bool _focused;
    // Whether what is out was asked by the person, which nothing the editor asks by itself may replace.
    private bool _invoked;
    private int _generation;
    private CancellationTokenSource? _request;
    private CancellationTokenSource? _completing;

    internal CodeActions(CodeEditorController editor)
    {
        _editor = editor;
        editor.Changed += _ => Edited();
        editor.SelectionChanged += _ => Moved();
        editor.Diagnostics.Changed += AskSoon;
    }

    /// <summary>The language services this editor asks. None to begin with, and with none nothing is offered and ⌘. is
    /// the app's.</summary>
    public IList<ICodeActionProvider> Providers { get; } = [];

    /// <summary>
    /// Whether the host draws the bulb and the list: false to begin with. A controller is also a diff's side and a cell
    /// being edited, which draw neither, and nothing is asked for them. The ready-made <c>CodeEditor</c> turns it on, and
    /// an app that draws an editor of its own does so too.
    /// </summary>
    public bool Enabled
    {
        get => _enabled;
        set
        {
            if (_enabled == value) return;
            _enabled = value;
            if (value) AskSoon();
            else Dismiss();
        }
    }

    /// <summary>How long the caret has to rest before the providers are asked. VS Code's own pause.</summary>
    public TimeSpan Delay { get; set; } = TimeSpan.FromMilliseconds(250);

    /// <summary>What is offered at the caret, in the order it is listed. Empty when nothing is.</summary>
    public IReadOnlyList<CodeAction> Items => _items;

    /// <summary>Whether something that can run is offered at the caret's line: the bulb is lit.</summary>
    public bool IsOffering => _items.Any(action => action.DisabledReason is null);

    /// <summary>Whether the list shows.</summary>
    public bool IsOpen { get; private set; }

    /// <summary>The action of <see cref="Items"/> the keyboard is on while the list shows, or -1 when none can
    /// run.</summary>
    public int Selected { get; private set; } = -1;

    /// <summary>Where it was said that nothing is offered, while it is said, or null.</summary>
    public CodePosition? NothingAt { get; private set; }

    /// <summary>Raised whenever what this shows changes: what is offered, the list, the action the keyboard is on, that
    /// nothing is offered, an action's edits written.</summary>
    public event Action? Changed;

    /// <summary>Raised when a provider throws, or what an action runs does, with what it threw, and when an action
    /// answers edits that cannot be written together.</summary>
    public event Action<Exception>? Failed;

    /// <summary>Whether ⌘. would ask anything.</summary>
    internal bool CanShow => _enabled && !_editor.ReadOnly && Providers.Count > 0;

    /// <summary>
    /// Asks every provider what can be done at the selection, and lists it once they answered (⌘.), or says that nothing
    /// can. False, asking nothing, in a read-only editor, with no provider, and where the host draws no list.
    /// </summary>
    public bool Show()
    {
        if (!CanShow) return false;
        Close();
        Unsay();
        _editor.GoTo.Dismiss();
        _editor.Completion.Dismiss();
        _editor.Hover.Dismiss();
        // What an input method is still composing goes before the document is asked about.
        if (_editor.Composition is not null) _editor.SetComposition("");
        _ = Ask(CodeActionTrigger.Invoked, wait: false);
        return true;
    }

    /// <summary>Lists what is offered already (a press on the bulb). False when nothing is.</summary>
    public bool Open()
    {
        if (!CanShow || _items.Count == 0) return false;
        // An answer still on its way would take the place of what is listed, and close it under the person's hand.
        Forget();
        List();
        return true;
    }

    /// <summary>Moves the keyboard by <paramref name="delta"/> actions that can run, stopping at either end. False with
    /// the list closed.</summary>
    public bool Move(int delta)
    {
        if (!IsOpen) return false;
        var step = delta < 0 ? -1 : 1;
        var left = Math.Abs(delta);
        for (var at = Selected + step; left > 0 && at >= 0 && at < _items.Count; at += step)
        {
            if (_items[at].DisabledReason is not null) continue;
            Selected = at;
            left--;
        }
        Changed?.Invoke();
        return true;
    }

    /// <summary>Puts the keyboard on the action at <paramref name="index"/> of <see cref="Items"/> (a press on it). False
    /// with the list closed, and on one that cannot run.</summary>
    public bool Select(int index)
    {
        if (!IsOpen || index < 0 || index >= _items.Count || _items[index].DisabledReason is not null) return false;
        Selected = index;
        Changed?.Invoke();
        return true;
    }

    /// <summary>Runs the action the keyboard is on (Enter), and closes the list. False with the list closed, or when none
    /// can run.</summary>
    public bool Accept()
    {
        if (!IsOpen || Selected < 0 || _editor.ReadOnly) return false;
        var chosen = _offers[Selected];
        Offer([]);
        if (chosen.Action.Edits.Count > 0 || chosen.Action.Run is not null) Apply(chosen.Action);
        else
        {
            var request = new CancellationTokenSource();
            _completing = request;
            _ = Complete(chosen, request);
        }
        return true;
    }

    /// <summary>Closes the list, and leaves what is offered (Escape). False when it was closed.</summary>
    public bool Close()
    {
        if (!IsOpen) return false;
        IsOpen = false;
        Selected = -1;
        Changed?.Invoke();
        return true;
    }

    /// <summary>Asks again, the caret where it is: when the providers change. What the ones before offered is
    /// dropped.</summary>
    public void Check()
    {
        Dismiss();
        AskSoon();
    }

    /// <summary>The person went on to something else, in the code still: the list closes, and one they asked for that has
    /// not come yet is not listed, or it would take the keys of what they went on to.</summary>
    internal void Leave()
    {
        Close();
        if (!_invoked) return;
        Forget();
        AskSoon();
    }

    /// <summary>
    /// The keys of the list while it shows, taken before the keymap's: the arrows, Enter and Escape. Any other key that is
    /// not a modifier closes it, or drops the question it is waited from, and is not taken, so it does what it does with no
    /// list.
    /// </summary>
    internal bool Key(string key, KeyModifiers modifiers)
    {
        if (CodeKeymap.IsModifierKey(key)) return false;
        if (IsOpen && modifiers == KeyModifiers.None)
        {
            switch (key)
            {
                case "ArrowDown": return Move(1);
                case "ArrowUp": return Move(-1);
                case "Escape": return Close();
                case "Enter":
                    // The list's even when nothing in it can run: it would otherwise break the line under it.
                    Accept();
                    return true;
            }
        }
        Leave();
        return false;
    }

    /// <summary>Takes down that nothing is offered. Answers whether it was said.</summary>
    internal bool Unsay()
    {
        if (NothingAt is null) return false;
        NothingAt = null;
        Changed?.Invoke();
        return true;
    }

    /// <summary>The code took the keyboard, or lost it: what is offered is for who is in it.</summary>
    internal void CodeFocusChanged(bool focused)
    {
        _focused = focused;
        if (focused) AskSoon();
        else Dismiss();
    }

    /// <summary>Drops what is offered, what is out and the list. An action already chosen goes on.</summary>
    internal void Dismiss()
    {
        Forget();
        Offer([]);
    }

    /// <summary>The text changed: what was offered was about another one, and so was what is being completed.</summary>
    private void Edited()
    {
        ProviderRequest.Cancel(_completing, Failed);
        _completing = null;
        Unsay();
        Dismiss();
        AskSoon();
    }

    /// <summary>The caret moved: the list was about where it was, and so is what is out.</summary>
    private void Moved()
    {
        Unsay();
        Close();
        Forget();
        if (_editor.Caret.Line != _line) Offer([]);
        AskSoon();
    }

    /// <summary>Drops what is out.</summary>
    private void Forget()
    {
        _generation++;
        ProviderRequest.Cancel(_request, Failed);
        _request = null;
        _invoked = false;
    }

    /// <summary>Asks once the caret has rested, unless the list shows or the person's own question is out.</summary>
    private void AskSoon()
    {
        if (!CanShow || !_focused || IsOpen || _invoked) return;
        _ = Ask(CodeActionTrigger.Automatic, wait: true);
    }

    /// <summary>Asks about the selection, after the pause when <paramref name="wait"/> says so. Whatever was waiting or out
    /// is cancelled first, and an answer is taken only while its generation is the latest.</summary>
    private async Task Ask(CodeActionTrigger trigger, bool wait)
    {
        Forget();
        var generation = _generation;
        var request = new CancellationTokenSource();
        _request = request;
        _invoked = trigger == CodeActionTrigger.Invoked;
        if (wait && Delay > TimeSpan.Zero)
        {
            try
            {
                await Task.Delay(Delay, request.Token);
            }
            catch (OperationCanceledException)
            {
                return;
            }
        }
        // Back where the editor lives: a timer ends the wait on a thread of its own, and the document and the
        // providers are the UI thread's.
        UiThread.Run(() =>
        {
            if (generation == _generation) AskEvery(trigger, generation, request.Token);
        });
    }

    /// <summary>Asks every provider at once, and takes what they answered when the last one has.</summary>
    private void AskEvery(CodeActionTrigger trigger, int generation, CancellationToken cancellation)
    {
        var selection = _editor.Selection;
        var range = new CodeRange(selection.Start, selection.End);
        var asked = new CodeActionRequest(_editor.Document, range, _editor.Diagnostics.Over(range), trigger);
        ICodeActionProvider[] providers = [.. Providers];
        var answers = new List<IReadOnlyList<CodeAction>>();
        for (var i = 0; i < providers.Length; i++) answers.Add([]);
        var owed = providers.Length;
        if (owed == 0) Answered(trigger, providers, answers);
        for (var i = 0; i < providers.Length; i++)
        {
            var at = i;
            _ = AskOne(providers[at], asked, cancellation, answer =>
            {
                if (generation != _generation) return;
                answers[at] = answer;
                owed--;
                if (owed == 0) Answered(trigger, providers, answers);
            });
        }
    }

    /// <summary>Asks <paramref name="provider"/>, and hands what it offers to <paramref name="answered"/>. One that throws
    /// offers nothing.</summary>
    private async Task AskOne(ICodeActionProvider provider, CodeActionRequest asked, CancellationToken cancellation,
        Action<IReadOnlyList<CodeAction>> answered)
    {
        IReadOnlyList<CodeAction> answer = [];
        try
        {
            answer = await provider.ActionsAsync(asked, cancellation);
        }
        catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
        {
            return;
        }
        catch (Exception error)
        {
            UiThread.Run(() => Failed?.Invoke(error));
        }
        UiThread.Run(() => answered(answer));
    }

    /// <summary>Every provider answered: what they offer is offered in the list's order, and listed when the person asked,
    /// or said to be nothing.</summary>
    private void Answered(CodeActionTrigger trigger, IReadOnlyList<ICodeActionProvider> providers,
        IReadOnlyList<IReadOnlyList<CodeAction>> answers)
    {
        _request = null;
        _invoked = false;
        var offers = new List<CodeActionOffer>();
        for (var i = 0; i < providers.Count; i++)
            foreach (var action in answers[i]) offers.Add(new CodeActionOffer(action, providers[i]));
        // The fixes, then what is preferred, then by kind. The order is stable, so what is alike stays as it was answered.
        Offer(offers
            .OrderBy(offer => offer.Action.Kind == CodeActionKind.QuickFix ? 0 : 1)
            .ThenBy(offer => offer.Action.IsPreferred ? 0 : 1)
            .ThenBy(offer => (int)offer.Action.Kind)
            .ToList());
        if (trigger != CodeActionTrigger.Invoked) return;
        if (offers.Count > 0) List();
        else
        {
            NothingAt = _editor.Caret;
            Changed?.Invoke();
        }
    }

    /// <summary>Offers <paramref name="offers"/> at the caret's line, the list closed.</summary>
    private void Offer(IReadOnlyList<CodeActionOffer> offers)
    {
        _line = _editor.Caret.Line;
        if (offers.Count == 0 && _offers.Count == 0) return;
        _offers = offers;
        _items = offers.Select(offer => offer.Action).ToList();
        IsOpen = false;
        Selected = -1;
        Changed?.Invoke();
    }

    /// <summary>Shows the list, the keyboard on the first action that can run.</summary>
    private void List()
    {
        _editor.Completion.Dismiss();
        _editor.Hover.Dismiss();
        IsOpen = true;
        Selected = -1;
        for (var i = 0; i < _items.Count && Selected < 0; i++)
            if (_items[i].DisabledReason is null) Selected = i;
        Changed?.Invoke();
    }

    /// <summary>Has the provider of <paramref name="chosen"/> fill in its edits, and writes them if the text is still the
    /// one it was chosen in.</summary>
    private async Task Complete(CodeActionOffer chosen, CancellationTokenSource request)
    {
        CodeAction action;
        try
        {
            action = await chosen.Provider.ResolveAsync(chosen.Action, request.Token);
        }
        catch (OperationCanceledException) when (request.IsCancellationRequested)
        {
            return;
        }
        catch (Exception error)
        {
            UiThread.Run(() => Failed?.Invoke(error));
            return;
        }
        UiThread.Run(() =>
        {
            if (!ReferenceEquals(_completing, request)) return;
            _completing = null;
            Apply(action);
        });
    }

    /// <summary>Writes the edits of <paramref name="action"/>, and then runs what the app gave it. Edits that cannot be
    /// written together write nothing and run nothing.</summary>
    private void Apply(CodeAction action)
    {
        if (CodeEditSet.Of(action.Edits, _editor.Document) is not { } edits)
        {
            Failed?.Invoke(new InvalidOperationException("A code action answered edits that overlap, or that stand outside the document."));
            return;
        }
        if (!_editor.Write(edits, () => Changed?.Invoke())) return;
        try
        {
            action.Run?.Invoke();
        }
        catch (Exception error)
        {
            Failed?.Invoke(error);
        }
    }
}
