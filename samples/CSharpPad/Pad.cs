using eQuantic.UI.Code;
using eQuantic.UI.Code.CSharp;
using eQuantic.UI.Components;
using eQuantic.UI.Primitives;

namespace eQuantic.CSharpPad;

/// <summary>
/// The types on the left, the program that uses them on the right. A member added to <c>Circle</c> is in the list the other
/// editor opens after <c>circle.</c>, with what its comment says of it, and F12 on <c>Area</c> goes to where it is written.
/// </summary>
public sealed class Pad : StatefulComponent
{
    private const string Shapes = """
        namespace Drawing;

        /// <summary>A circle, measured in points.</summary>
        public sealed class Circle(double radius)
        {
            /// <summary>How far it reaches from its centre.</summary>
            public double Radius { get; set; } = radius;

            /// <summary>How much of the page it covers.</summary>
            public double Area() => Math.PI * Radius * Radius;
        }
        """;

    private const string Script = """
        using Drawing;

        var circle = new Circle(12);
        Console.WriteLine($"{circle.Area():0.0} square points");

        """;

    // One project for as long as the window is open: making it starts the compiler's services, and a file named starts reading it.
    private readonly CSharpProject _project = new();
    // The editors are kept, so a definition in one file can move the caret of the other.
    private readonly CodeEditor _shapes;
    private readonly CodeEditor _script;

    public Pad()
    {
        // A file nobody has typed in yet is in the project too.
        _project.Add("Shapes.cs", Shapes);
        _shapes = EditorOf("Shapes.cs", Shapes, autofocus: false);
        _script = EditorOf("Program.cs", Script, autofocus: true);
    }

    public override VisualNode Build(ComponentContext context) =>
        Box(new BoxStyle
        {
            Width = SizeValue.Fill,
            Height = SizeValue.Fill,
            Background = context.Theme.Background,
            Padding = EdgeInsets.All(Space.S4),
        },
        new Row(gap: Space.S4) { Width = SizeValue.Fill, Height = SizeValue.Fill, Cross = CrossAlign.Stretch }
            .With(Flexible(_shapes))
            .With(Flexible(_script)));

    private void Open(CodeLocation place) => SetState(() =>
    {
        var editor = (place.Document == _shapes.Caption ? _shapes : _script).Editor;
        editor.Selection = place.Range;
        editor.RevealInCenterIfOutsideView(place.Range.Start);
        editor.FocusNode.RequestFocus();
    });

    private CodeEditor EditorOf(string path, string code, bool autofocus)
    {
        var file = _project.File(path);
        return new CodeEditor(code, "csharp")
        {
            Caption = path,
            Height = SizeValue.Fill,
            Autofocus = autofocus,
            Completions = [file],
            HoverProviders = [file],
            SignatureProviders = [file],
            DefinitionProviders = [file],
            ReferenceProviders = [file],
            SymbolProviders = [file],
            FoldProviders = [file],
            OnOpenRequested = Open,
            // The file's own editor asks with its text. The other one hears of an edit here.
            OnChanged = text => file.Document = CodeDocument.FromText(text),
        };
    }
}
