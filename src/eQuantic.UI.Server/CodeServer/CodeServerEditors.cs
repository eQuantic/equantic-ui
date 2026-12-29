using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace eQuantic.UI.Server;

/// <summary>
/// The editors this instance keeps, no more than <see cref="CodeServerOptions.MaxEditors"/> and none that rested for
/// <see cref="CodeServerOptions.IdleTimeout"/>. One that is answering a question is not resting, however long it takes. Letting one go
/// loses nothing a person has: its next question says the whole text again.
/// </summary>
internal sealed class CodeServerEditors : IAsyncDisposable
{
    private readonly CodeServerOptions _options;
    private readonly TimeProvider _time;
    private readonly ILogger<CodeServerEditors> _logger;
    private readonly Lock _gate = new();
    private readonly Dictionary<CodeEditorKey, KeptCodeEditor> _editors = [];
    /// <summary>Goes off when the editor that rests longest has rested enough, and is still while there is none.</summary>
    private readonly ITimer _rested;

    public CodeServerEditors(IOptions<CodeServerOptions> options, TimeProvider time, ILogger<CodeServerEditors> logger)
    {
        _options = options.Value;
        _time = time;
        _logger = logger;
        // Made by the first question, whose request must not be kept for as long as the app runs.
        using (ExecutionContext.SuppressFlow())
            _rested = time.CreateTimer(_ => LetGoOfTheRested(), null, Timeout.InfiniteTimeSpan, Timeout.InfiniteTimeSpan);
    }

    /// <summary>How many are kept.</summary>
    internal int Count
    {
        get
        {
            lock (_gate) return _editors.Count;
        }
    }

    /// <summary>The editor of <paramref name="key"/>, kept from before or made now, for a question that gives it back when it is
    /// answered. Null when <see cref="CodeServerOptions.MaxEditors"/> are kept and each is answering.</summary>
    public KeptCodeEditor? Take(CodeEditorKey key)
    {
        KeptCodeEditor? forgotten = null;
        KeptCodeEditor? editor;
        lock (_gate)
        {
            if (!_editors.TryGetValue(key, out editor))
            {
                if (_editors.Count >= _options.MaxEditors)
                {
                    forgotten = _editors.Values.Where(each => each.Questions == 0).MinBy(each => each.RestingSince);
                    if (forgotten is null) return null;
                    _editors.Remove(forgotten.Key);
                }
                editor = new KeptCodeEditor(key);
                _editors.Add(key, editor);
            }
            editor.Questions++;
        }
        if (forgotten is not null) _ = LetGoAsync(forgotten);
        return editor;
    }

    /// <summary>Ends a question of <paramref name="editor"/>.</summary>
    public void GiveBack(KeptCodeEditor editor)
    {
        lock (_gate)
        {
            editor.Questions--;
            editor.RestingSince = _time.GetTimestamp();
            Wait();
        }
    }

    private void LetGoOfTheRested()
    {
        List<KeptCodeEditor> rested;
        lock (_gate)
        {
            rested = _editors.Values.Where(each => each.Questions == 0 && _time.GetElapsedTime(each.RestingSince) >= _options.IdleTimeout).ToList();
            foreach (var editor in rested) _editors.Remove(editor.Key);
            Wait();
        }
        foreach (var editor in rested) _ = LetGoAsync(editor);
    }

    /// <summary>Sets the timer for the editor that rests longest. Under the gate.</summary>
    private void Wait()
    {
        var longest = _editors.Values.Where(each => each.Questions == 0).MinBy(each => each.RestingSince);
        if (longest is null)
        {
            _rested.Change(Timeout.InfiniteTimeSpan, Timeout.InfiniteTimeSpan);
            return;
        }
        var left = _options.IdleTimeout - _time.GetElapsedTime(longest.RestingSince);
        _rested.Change(left > TimeSpan.Zero ? left : TimeSpan.Zero, Timeout.InfiniteTimeSpan);
    }

    private async Task LetGoAsync(KeptCodeEditor editor)
    {
        try
        {
            await editor.LetGoAsync();
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "What was served as '{Name}' to an editor threw as it was disposed.", editor.Key.Name);
        }
    }

    public async ValueTask DisposeAsync()
    {
        await _rested.DisposeAsync();
        List<KeptCodeEditor> editors;
        lock (_gate)
        {
            editors = [.. _editors.Values];
            _editors.Clear();
        }
        foreach (var editor in editors) await LetGoAsync(editor);
    }
}
