using BenchBoard.Data;
using eQuantic.UI.Code;
using eQuantic.UI.Components;
using eQuantic.UI.Primitives;

namespace EditorBench.Pages;

/// <summary>
/// One <see cref="CodeEditor"/> with a file open, and a button for each gesture the harness times
/// (benchmarks/editors/CONTRACT.md). The file comes from the server with the page, and everything after it runs in the
/// browser.
/// </summary>
[Page("/", Title = "CodeEditor")]
public sealed class EditorPage : StatefulComponent, IServerPrefetch
{
    private string _text = "";
    private string _state = "";
    private bool _closed;
    private CodeEditor? _editor;

    [ServerOnly]
    public Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken)
    {
        var request = services.GetRequiredService<IHttpContextAccessor>().HttpContext!.Request;
        _text = new EditorDocuments().Of(request.Query["doc"].FirstOrDefault() ?? "1000");
        // The server builds a page to learn what it loads, and builds this same page again once it has: the editor the
        // first build opened holds no file.
        _editor = null;
        return Task.CompletedTask;
    }

    // Kept, so the buttons reach the editor that is on the page. It opens once the file has arrived.
    private CodeEditor Open() => _editor ??= new CodeEditor(_text, "python")
    {
        Height = SizeValue.Fill,
        Autofocus = true,
    };

    private void Go(int line)
    {
        var editor = Open().Editor;
        var at = new CodePosition(line, editor.Document.Line(line).Length);
        editor.Selection = new CodeRange(at);
        editor.RevealInCenter(at);
        editor.RequestFocus();
    }

    private void Middle() => Go(Open().Editor.Document.LineCount / 2);

    private void End() => Go(Open().Editor.Document.LineCount - 1);

    private void Carets()
    {
        var editor = Open().Editor;
        editor.Selection = new CodeRange(new CodePosition(editor.Document.LineCount / 2, 0));
        for (var added = 1; added < 100; added++) editor.AddCursor(CodeDirection.Forward);
        editor.RevealInCenterIfOutsideView(editor.Caret);
        editor.RequestFocus();
    }

    private void Replace()
    {
        var find = Open().Editor.Find;
        find.Search = new CodeSearch("value", MatchCase: true, WholeWord: true);
        find.Replacement = "amount";
        find.ReplaceAll();
    }

    private void Undo() => Open().Editor.Undo();

    private void Close()
    {
        _closed = true;
        _editor = null;
        _text = "";
    }

    private void Read()
    {
        var editor = Open().Editor;
        var lines = editor.Document.Lines;
        var hash = 2166136261u;
        var length = 0;
        for (var i = 0; i < lines.Count; i++)
        {
            if (i > 0)
            {
                hash = unchecked((hash ^ '\n') * 16777619u);
                length++;
            }
            var line = lines[i];
            for (var at = 0; at < line.Length; at++) hash = unchecked((hash ^ line[at]) * 16777619u);
            length += line.Length;
        }
        var caret = editor.Caret;
        _state = $"lines={lines.Count} length={length} hash={hash:x8} caret={caret.Line}:{caret.Column} carets={editor.Selections.Count}";
    }

    public override VisualNode Build(ComponentContext context) =>
        Column(gap: Space.S2, children: [
            Row(gap: Space.S2, children: [
                Gesture("middle", Middle),
                Gesture("end", End),
                Gesture("carets", Carets),
                Gesture("replace", Replace),
                Gesture("undo", Undo),
                Gesture("close", Close),
                Gesture("read", Read),
            ]),
            new Text(_state, TypeRole.BodyM, context.Theme.TextSecondary, maxLines: 1) { Bookmark = "state" },
            new Box(new BoxStyle { Width = 960, Height = 600 }, _closed ? Gap(0) : Open()) { Bookmark = "editor" },
        ]);

    // The page draws again after each, since what a button does to the editor is the page's doing and not the person's.
    private VisualNode Gesture(string name, Action run) =>
        new Button(name, Variant.Outline, SizeVariant.Small, onPressed: () => SetState(run)) { Bookmark = name };
}
