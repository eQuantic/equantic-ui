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
    // What can be done, and what an action that was chosen writes, which goes on when the first is dropped.
    private readonly ProviderQuestion _question;
    private readonly ProviderQuestion _completing;

    internal CodeActions(CodeEditorController editor)
    {
        _editor = editor;
        _question = new ProviderQuestion(error => Failed?.Invoke(error));
        _completing = new ProviderQuestion(error => Failed?.Invoke(error));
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
            var changed = _enabled != value;
            _enabled = value;
            if (changed) Check();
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

    /// <summary>
    /// Whether the view draws the list, which the view says as it places it: not while the line it belongs to is out of
    /// sight, nor where it has no room (#1024). A list nobody sees takes no key, and any key closes it. True for a list that just
    /// opened, and where no view draws anything.
    /// </summary>
    public bool IsDrawn { get; set; } = true;

    /// <summary>Whether the list is there to take a key: open, and drawn.</summary>
    internal bool TakesKeys => IsOpen && IsDrawn;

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
        Hide();
        Unsay();
        _editor.GoTo.Dismiss();
        _editor.Completion.Dismiss();
        _editor.Hover.Dismiss();
        // What an input method is still composing goes before the document is asked about.
        if (_editor.Composition is not null) _editor.SetComposition("");
        Ask(CodeActionTrigger.Invoked, TimeSpan.Zero);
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
        else Complete(chosen);
        return true;
    }

    /// <summary>Closes the list, and leaves what is offered (Escape), which is asked about again: while the list shows
    /// nothing is, whatever moved or was reported. False when it was closed.</summary>
    public bool Close()
    {
        if (!Hide()) return false;
        AskSoon();
        return true;
    }

    private bool Hide()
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
        if (TakesKeys && modifiers == KeyModifiers.None)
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
        _completing.Drop();
        Unsay();
        Dismiss();
        AskSoon();
    }

    /// <summary>The caret moved: the list was about where it was, and so is what is out.</summary>
    private void Moved()
    {
        Unsay();
        Hide();
        Forget();
        if (_editor.Caret.Line != _line) Offer([]);
        AskSoon();
    }

    /// <summary>Drops what is out.</summary>
    private void Forget()
    {
        _question.Drop();
        _invoked = false;
    }

    /// <summary>Asks once the caret has rested, unless the list shows or the person's own question is out.</summary>
    private void AskSoon()
    {
        if (!CanShow || !_focused || IsOpen || _invoked) return;
        Ask(CodeActionTrigger.Automatic, Delay);
    }

    /// <summary>Asks every provider about the selection, after <paramref name="pause"/>, in the place of whatever was waiting
    /// or out, and takes what they answered when the last one has.</summary>
    private void Ask(CodeActionTrigger trigger, TimeSpan pause)
    {
        _invoked = trigger == CodeActionTrigger.Invoked;
        _question.Start(pause, number =>
        {
            var selection = _editor.Selection;
            var range = new CodeRange(selection.Start, selection.End);
            var asked = new CodeActionRequest(_editor.Document, range, _editor.Diagnostics.Over(range), trigger);
            ICodeActionProvider[] providers = [.. Providers];
            _question.Every<ICodeActionProvider, IReadOnlyList<CodeAction>>(number, providers,
                (provider, cancellation) => provider.ActionsAsync(asked, cancellation)!,
                answers => Answered(trigger, providers, answers));
        });
    }

    /// <summary>Every provider answered: what they offer is offered in the list's order, and listed when the person asked,
    /// or said to be nothing.</summary>
    private void Answered(CodeActionTrigger trigger, IReadOnlyList<ICodeActionProvider> providers,
        IReadOnlyList<IReadOnlyList<CodeAction>?> answers)
    {
        _question.Over();
        _invoked = false;
        var offers = new List<CodeActionOffer>();
        for (var i = 0; i < providers.Count; i++)
            foreach (var action in answers[i] ?? []) offers.Add(new CodeActionOffer(action, providers[i]));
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
        IsDrawn = true;
        Selected = -1;
        for (var i = 0; i < _items.Count && Selected < 0; i++)
            if (_items[i].DisabledReason is null) Selected = i;
        Changed?.Invoke();
    }

    /// <summary>Has the provider of <paramref name="chosen"/> fill in its edits, and writes them if the text is still the
    /// one it was chosen in.</summary>
    private void Complete(CodeActionOffer chosen) => _completing.Start(TimeSpan.Zero, number =>
        _completing.First<ICodeActionProvider, CodeAction>(number, [chosen.Provider],
            (provider, cancellation) => provider.ResolveActionAsync(chosen.Action, cancellation)!, (action, _) =>
            {
                _completing.Over();
                if (action is not null) Apply(action);
                else AskSoon();
            }));

    /// <summary>Does <paramref name="action"/>, and asks again what can be done where the caret stands: an edit asks by
    /// itself, and an action that writes nothing here leaves the line as it was, with as much to offer.</summary>
    private void Apply(CodeAction action)
    {
        var document = _editor.Document;
        Perform(action);
        if (ReferenceEquals(_editor.Document, document)) AskSoon();
    }

    /// <summary>Writes the edits of <paramref name="action"/>, and then runs what the app gave it. Edits that cannot be
    /// written together write nothing and run nothing.</summary>
    private void Perform(CodeAction action)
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
