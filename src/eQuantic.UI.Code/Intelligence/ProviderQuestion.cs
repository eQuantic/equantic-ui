namespace eQuantic.UI.Code;

/// <summary>
/// The question ONE session of an editor has out with its providers. A session says what it asks and what it does with
/// the answer, and this holds the rest: starting another cancels the one before it, whose answers are dropped when they
/// come, and a provider that throws is its own failure, reported and taken as having nothing to say.
/// <para>
/// The end of a pause and every answer are handed over on the UI thread (<see cref="UiThread"/>), where the document, the
/// providers and the session live.
/// </para>
/// </summary>
internal sealed class ProviderQuestion
{
    private readonly Action<Exception> _failed;
    private readonly Action? _check;
    private bool _enabled;
    // Which question is the newest: one that is over is still told from the one after it.
    private int _number;
    private CancellationTokenSource? _request;

    /// <summary>A session's question, whose failures go to <paramref name="failed"/>. <paramref name="check"/> is how the
    /// session asks it anew.</summary>
    internal ProviderQuestion(Action<Exception> failed, Action? check = null)
    {
        _failed = failed;
        _check = check;
    }

    /// <summary>The question of a session about the whole text of <paramref name="editor"/>: <paramref name="edited"/> hears
    /// of every change to it, and <paramref name="check"/> of another language, since what was said was said in the one
    /// before.</summary>
    internal static ProviderQuestion AboutText(CodeEditorController editor, Action<CodeChange> edited, Action check,
        Action<Exception> failed)
    {
        editor.Changed += edited;
        editor.Highlighter.LanguageChanged += check;
        return new ProviderQuestion(failed, check);
    }

    /// <summary>Whether the session's host draws what it asks for: false to begin with, for a session a host turns on. The
    /// session checks at every change.</summary>
    internal bool Enabled
    {
        get => _enabled;
        set
        {
            if (value == _enabled) return;
            _enabled = value;
            _check?.Invoke();
        }
    }

    /// <summary>Whether a question is waiting to be asked, or for its answer.</summary>
    internal bool IsOut => _request is not null;

    /// <summary>Whether a provider threw at this question. One that throws at a question dropped since says nothing of
    /// it.</summary>
    internal bool Threw { get; private set; }

    /// <summary>Drops the question that is out: nothing it asked is handed over any more.</summary>
    internal void Drop()
    {
        _number++;
        var request = _request;
        _request = null;
        ProviderRequest.Cancel(request, _failed);
    }

    /// <summary>The question has the answer it was waiting for, and is not out any more.</summary>
    internal void Over() => _request = null;

    /// <summary>
    /// Starts another question in the place of the one that is out: <paramref name="ask"/> asks it, once
    /// <paramref name="pause"/> has gone by with no other started, and at once when it is none. It is told the question's
    /// number, which every asking takes: an app hears of a session while it asks, and may start another question from
    /// there, and what is left of this one is not asked in its name.
    /// </summary>
    internal void Start(TimeSpan pause, Action<int> ask)
    {
        Drop();
        var request = new CancellationTokenSource();
        _request = request;
        Threw = false;
        var number = _number;
        if (pause > TimeSpan.Zero) _ = Rest(pause, ask, number, request.Token);
        else ask(number);
    }

    /// <summary>
    /// The text was edited: <paramref name="ask"/> asks again once nobody has typed for <paramref name="pause"/>, when
    /// <paramref name="asks"/> says there is somebody to ask. Either way an answer still to come is about the text before.
    /// Hands back <paramref name="asks"/>, whether that pause is what is waited for.
    /// </summary>
    internal bool Typed(bool asks, TimeSpan pause, Action<int> ask)
    {
        if (asks) Start(pause, ask);
        else Drop();
        return asks;
    }

    private async Task Rest(TimeSpan pause, Action<int> ask, int number, CancellationToken cancellation)
    {
        try
        {
            await Task.Delay(pause, cancellation);
        }
        catch (OperationCanceledException)
        {
            return;
        }
        UiThread.Run(() =>
        {
            if (number == _number) ask(number);
        });
    }

    /// <summary>
    /// Asks <paramref name="providers"/> one at a time, in their order, from the one at <paramref name="at"/>, until one
    /// answers what <paramref name="takes"/> takes, any answer when it is null. <paramref name="answered"/> hears that
    /// answer and which of them gave it, or null when none did.
    /// </summary>
    internal void First<TProvider, T>(int number, IReadOnlyList<TProvider> providers,
        Func<TProvider, CancellationToken, Task<T?>> ask, Action<T?, int> answered, Func<T, bool>? takes = null, int at = 0)
        where T : class
    {
        if (at >= providers.Count)
        {
            answered(null, at);
            return;
        }
        One<T>(number, cancellation => ask(providers[at], cancellation), answer =>
        {
            if (answer is not null && (takes is null || takes(answer))) answered(answer, at);
            else First(number, providers, ask, answered, takes, at + 1);
        });
    }

    /// <summary>Asks every one of <paramref name="providers"/> at once, and hands over which of them answered and what, as each
    /// does: null when it had nothing to say, or threw.</summary>
    internal void Each<TProvider, T>(int number, IReadOnlyList<TProvider> providers,
        Func<TProvider, CancellationToken, Task<T?>> ask, Action<int, T?> answered) where T : class
    {
        for (var i = 0; i < providers.Count; i++)
        {
            var at = i;
            One<T>(number, cancellation => ask(providers[at], cancellation), answer => answered(at, answer));
        }
    }

    /// <summary>Asks every one of <paramref name="providers"/> at once, and hands over what they answered, in their order,
    /// when the last one has.</summary>
    internal void Every<TProvider, T>(int number, IReadOnlyList<TProvider> providers,
        Func<TProvider, CancellationToken, Task<T?>> ask, Action<IReadOnlyList<T?>> answered) where T : class
    {
        var answers = new List<T?>();
        foreach (var _ in providers) answers.Add(null);
        var owed = providers.Count;
        if (owed == 0) answered(answers);
        Each<TProvider, T>(number, providers, ask, (at, answer) =>
        {
            answers[at] = answer;
            owed--;
            if (owed == 0) answered(answers);
        });
    }

    /// <summary>Asks one provider for the question numbered <paramref name="number"/>, while that is the one that is
    /// out.</summary>
    private void One<T>(int number, Func<CancellationToken, Task<T?>> ask, Action<T?> answered) where T : class
    {
        if (number != _number || _request is not { } request) return;
        _ = ProviderRequest.Answer(ask, request.Token, error =>
        {
            if (number == _number) Threw = true;
            _failed(error);
        }, answer =>
        {
            if (number == _number) answered(answer);
        });
    }
}
