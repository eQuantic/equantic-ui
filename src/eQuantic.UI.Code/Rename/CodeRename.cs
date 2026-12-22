namespace eQuantic.UI.Code;

/// <summary>
/// The rename of ONE editor (#1121): F2 asks where the name at the caret is, a field opens at it, and Enter writes
/// what the providers answer for the new name, as one undo step. A session, as the find and the go-to field are: a
/// test drives it with no screen, an app's menu runs <see cref="CodeCommand.Rename"/>, and the editor draws the field
/// it holds.
/// <para>
/// The providers are asked one at a time, in the order the app gave them, and the first that answers is taken. The
/// one that said where the name is, is the first asked for the edits, as VS Code has it. One that refuses is passed
/// over while there is another to ask, and its reason is told when there is none (<see cref="Refusal"/>).
/// </para>
/// <para>
/// A rename is about one name in one text. The caret leaving the name, the text changing, or the code taking the
/// keyboard back from the field ends it, and an answer still out is dropped: written over a text that changed, it
/// would land in the wrong places.
/// </para>
/// </summary>
public sealed class CodeRename
{
    private readonly CodeEditorController _editor;
    // Where the rename was asked, the name it is about once that is known, and the provider that said so.
    private CodePosition _at;
    private CodeRange? _range;
    private int _by;
    private string _text = "";
    // Whether the code has lost the keyboard since the field opened, which is the field having it.
    private bool _held;
    private int _generation;
    private CancellationTokenSource? _request;

    internal CodeRename(CodeEditorController editor)
    {
        _editor = editor;
        editor.Changed += _ => Moved(edited: true);
        editor.SelectionChanged += _ => Moved(edited: false);
    }

    /// <summary>The language services this editor asks. None to begin with, and with none nothing is renamed and F2 is
    /// the app's.</summary>
    public IList<ICodeRenameProvider> Providers { get; } = [];

    /// <summary>
    /// Whether the host draws the field. The ready-made <c>CodeEditor</c> says it does, and an app that draws one of its
    /// own over a controller says so too. Off, as in a diff's sides and in a cell being edited, F2 opens nothing
    /// nobody would see, and goes on to the app.
    /// </summary>
    public bool HasField { get; set; }

    /// <summary>Whether the field shows.</summary>
    public bool IsOpen { get; private set; }

    /// <summary>Where the name being renamed stands, from the field's opening to the edit, or null.</summary>
    public CodeRange? Range => _range;

    /// <summary>The name as it is, which the field opened with.</summary>
    public string Name { get; private set; } = "";

    /// <summary>The name being given, which the field writes.</summary>
    public string Text
    {
        get => _text;
        set
        {
            if (value == _text) return;
            _text = value;
            Changed?.Invoke();
        }
    }

    /// <summary>What was said about the last rename that wrote nothing, while it is said, or null.</summary>
    public CodeRenameRefusal? Refusal { get; private set; }

    /// <summary>Raised whenever what the rename shows or did changes: the field opened or closed, the name typed, a
    /// refusal said or taken down, the edits written.</summary>
    public event Action? Changed;

    /// <summary>Raised when the field opens: it takes the keyboard.</summary>
    public event Action? Opened;

    /// <summary>Raised when a provider throws, with what it threw, and when one answers edits that cannot be written
    /// together. The first counts as having nothing to say, and either writes nothing.</summary>
    public event Action<Exception>? Failed;

    /// <summary>Whether F2 would ask anything.</summary>
    internal bool CanStart => HasField && !_editor.ReadOnly && Providers.Count > 0;

    /// <summary>Asks where the name at the caret is, and opens the field at it once a provider, or the word there,
    /// answers (F2). False, asking nothing, in a read-only editor, with no provider, and where the host draws no
    /// field.</summary>
    public bool Start()
    {
        if (!CanStart) return false;
        End();
        Unsay();
        _editor.GoTo.Dismiss();
        // What an input method is still composing is no part of the name, and goes before the document is asked about.
        if (_editor.Composition is not null) _editor.SetComposition("");
        _at = _editor.Selection.Focus;
        var request = new CancellationTokenSource();
        _request = request;
        _ = Prepare([.. Providers], 0, null, _generation, request.Token);
        return true;
    }

    /// <summary>
    /// Closes the field and has the providers rename to <see cref="Text"/> (Enter). A name that did not change, or that
    /// is blank, only closes it. False with the field closed.
    /// </summary>
    public bool Accept()
    {
        if (!IsOpen) return false;
        if (_editor.ReadOnly || _text == Name || string.IsNullOrWhiteSpace(_text)) return Close();
        IsOpen = false;
        _editor.RequestFocus();
        var request = new CancellationTokenSource();
        _request = request;
        Changed?.Invoke();
        _ = Rename([.. Providers], _by, _text, null, _generation, request.Token);
        return true;
    }

    /// <summary>Closes the field, the text and the caret as they were, and gives the code the keyboard back (Escape).
    /// False when it was closed.</summary>
    public bool Close()
    {
        if (!IsOpen) return false;
        End();
        _editor.RequestFocus();
        return true;
    }

    /// <summary>Drops a rename the person left for something else, before its field shows or with it showing, and asks
    /// no keyboard back: whatever they went to has it. One already accepted goes on.</summary>
    internal void Dismiss()
    {
        if (IsOpen || (_range is null && _request is not null)) End();
    }

    /// <summary>
    /// The code took the keyboard, or lost it. Taking it back from the field leaves the rename, a press on the name
    /// itself too, which moves no caret. Taking it before the field ever had it does not: a menu or a palette that asked
    /// for the rename gives the code the keyboard back as it closes, with the field open already. Losing it drops a
    /// rename whose field does not show yet, and one whose field shows took the keyboard itself.
    /// </summary>
    internal void CodeFocusChanged(bool focused)
    {
        if (!IsOpen)
        {
            if (!focused) Dismiss();
        }
        else if (!focused) _held = true;
        else if (_held) Dismiss();
    }

    /// <summary>Takes down what was said about a rename that wrote nothing. Answers whether something was.</summary>
    internal bool Unsay()
    {
        if (Refusal is null) return false;
        Refusal = null;
        Changed?.Invoke();
        return true;
    }

    /// <summary>The caret moved or the text changed: what was said goes, and a rename whose name it left ends.</summary>
    private void Moved(bool edited)
    {
        Unsay();
        if (!IsOpen && _request is null) return;
        var selection = _editor.Selection;
        if (!edited && _range is { } name && name.Start <= selection.Start && selection.End <= name.End) return;
        // The field goes, and the keyboard was in it.
        if (!Close()) End();
    }

    /// <summary>Drops what is being asked, and closes the field.</summary>
    private void End()
    {
        _generation++;
        ProviderRequest.Cancel(_request, Failed);
        _request = null;
        _range = null;
        if (!IsOpen) return;
        IsOpen = false;
        Changed?.Invoke();
    }

    /// <summary>Ends the rename with nothing written, and says why at the caret.</summary>
    private void Refuse(string? reason)
    {
        _request = null;
        End();
        Refusal = new CodeRenameRefusal(_editor.Selection.Focus, reason);
        Changed?.Invoke();
    }

    /// <summary>Asks the provider at <paramref name="at"/> where the name is, and the one after it when that one has
    /// nothing to say or refuses. After the last, the reason of a refusal is told, and with none the word at the caret
    /// is the name.</summary>
    private async Task Prepare(IReadOnlyList<ICodeRenameProvider> providers, int at, string? refused, int generation,
        CancellationToken cancellation)
    {
        CodeRenameTarget? target = null;
        try
        {
            target = await providers[at].PrepareAsync(_editor.Document, _at, cancellation);
        }
        catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
        {
            return;
        }
        catch (Exception error)
        {
            UiThread.Run(() => Failed?.Invoke(error));
        }
        UiThread.Run(() =>
        {
            if (generation != _generation) return;
            if (target is { Refusal: null })
            {
                Open(target.Range, target.Name, at);
                return;
            }
            var said = Said(refused, target?.Refusal);
            if (at + 1 < providers.Count) _ = Prepare(providers, at + 1, said, generation, cancellation);
            else if (said is null && _editor.Document.NameAt(_at) is { } word) Open(word, null, 0);
            else Refuse(said);
        });
    }

    /// <summary>Opens the field at <paramref name="range"/>, held to the document, with the name in it.</summary>
    private void Open(CodeRange range, string? name, int by)
    {
        var document = _editor.Document;
        var held = new CodeRange(document.Clamp(range.Start), document.Clamp(range.End));
        _editor.LeaveCode();
        _request = null;
        _range = held;
        _by = by;
        Name = name ?? document.TextIn(held);
        _text = Name;
        _held = false;
        IsOpen = true;
        Changed?.Invoke();
        Opened?.Invoke();
    }

    /// <summary>Asks the provider at <paramref name="at"/> for the edits, and the one after it when that one has nothing
    /// to say or refuses. After the last, nothing is written and the reason is told.</summary>
    private async Task Rename(IReadOnlyList<ICodeRenameProvider> providers, int at, string name, string? refused,
        int generation, CancellationToken cancellation)
    {
        CodeRenameEdits? edits = null;
        try
        {
            edits = await providers[at].RenameAsync(_editor.Document, _at, name, cancellation);
        }
        catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
        {
            return;
        }
        catch (Exception error)
        {
            UiThread.Run(() => Failed?.Invoke(error));
        }
        UiThread.Run(() =>
        {
            if (generation != _generation) return;
            if (edits is { Refusal: null })
            {
                Write(edits);
                return;
            }
            var said = Said(refused, edits?.Refusal);
            if (at + 1 < providers.Count) _ = Rename(providers, at + 1, name, said, generation, cancellation);
            else Refuse(said);
        });
    }

    /// <summary>
    /// Writes the edits of the editor's document as one undo step and says so, then hands those of the others to the app,
    /// all in one call: an app that saves its files as it writes them has this one's new text already. Edits that cannot be written together write nothing, in any document: half a rename is worse than
    /// none, and the person cannot see which half.
    /// </summary>
    private void Write(CodeRenameEdits edits)
    {
        var here = new List<CodeTextEdit>();
        var elsewhere = new List<CodeDocumentEdit>();
        foreach (var document in edits.Documents)
        {
            if (document.Document is null) here.AddRange(document.Edits);
            else if (document.Edits.Count > 0) elsewhere.Add(document);
        }
        if (CodeTextEdit.InOrder(here, _editor.Document) is not { } ordered)
        {
            Refuse(null);
            Failed?.Invoke(new InvalidOperationException("A rename answered edits that overlap, or that stand outside the document."));
            return;
        }
        // Over before the edit is heard, which would end it.
        _request = null;
        End();
        if (_editor.ReadOnly) return;
        _editor.Rewrite(ordered);
        Changed?.Invoke();
        if (elsewhere.Count > 0) _editor.RequestEdits(elsewhere);
    }

    /// <summary>The reasons given so far with <paramref name="reason"/> after them, a line each, or null when nobody
    /// refused.</summary>
    private static string? Said(string? before, string? reason)
    {
        if (reason is null) return before;
        return before is { Length: > 0 } ? before + "\n" + reason : reason;
    }
}
