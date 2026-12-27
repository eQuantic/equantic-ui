using eQuantic.UI.Code;
using eQuantic.UI.Components;
using eQuantic.UI.Primitives;

namespace NotesProbe;

/// <summary>A page that scrolls: a field, an editor one line tall, a field and a button under it, forty rows, and an editor at its foot.</summary>
public sealed class AppShell : StatefulComponent
{
    private readonly Dictionary<string, string> _heard = [];

    private static void Say(string what) => Console.WriteLine($"{Environment.TickCount64} {what}");

    private sealed class Items : ICodeCompletionProvider
    {
        public Task<CodeCompletionList> CompleteAsync(CodeDocument document, CodePosition position,
            CodeCompletionContext context, CancellationToken cancellation) =>
            Task.FromResult(new CodeCompletionList([.. Enumerable.Range(0, 12).Select(i => new CodeCompletionItem($"Item{i:00}"))]));
    }

    private sealed class Explainer : ICodeHoverProvider
    {
        public Task<CodeHover?> HoverAsync(CodeDocument document, CodePosition position, CancellationToken cancellation)
        {
            var word = document.WordAt(position);
            return Task.FromResult<CodeHover?>(word.IsEmpty ? null
                : new CodeHover(word, "What the word is for, said in one line.") { Signature = $"int {document.TextIn(word)}" });
        }
    }

    private CodeEditor Editor(string name) => new(_heard.GetValueOrDefault(name, ""), "csharp")
    {
        ShowLineNumbers = false,
        Height = SizeValue.Fixed(28),
        Completions = [new Items()],
        HoverProviders = [new Explainer()],
        OnChanged = text => { _heard[name] = text; Say($"{name}: {text}"); },
    };

    public override VisualNode Build(ComponentContext context)
    {
        var page = new Column(gap: Space.S3) { Width = SizeValue.Fill };
        page.Add(new Text("Filter", TypeRole.Label));
        page.Add(Editor("top"));
        page.Add(new TextInput("", text => Say($"field: {text}"), title: "Name"));
        page.Add(new Button("Apply", onPressed: () => Say("button")));
        for (var row = 1; row <= 40; row++)
        {
            page.Add(new Text($"Row {row}"));
            if (row == 14) page.Add(Editor("foot"));
        }
        return new Box(new BoxStyle { Width = SizeValue.Fill, Height = SizeValue.Fill, Background = context.Theme.Background },
            new ScrollView(new Box(new BoxStyle { Width = SizeValue.Fill, Padding = EdgeInsets.All(Space.S4) }, page))
            { Width = SizeValue.Fill, Height = SizeValue.Fill });
    }
}
