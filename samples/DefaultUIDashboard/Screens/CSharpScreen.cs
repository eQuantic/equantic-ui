using eQuantic.UI.Code;
using eQuantic.UI.Components;
using eQuantic.UI.Primitives;

namespace DefaultUIDashboard.Screens;

/// <summary>
/// C# in a page, with the compiler where it can run: on the server. The editor on the right completes, explains and finds what
/// <c>Program.cs</c> can name in a project the server holds, whose other file is on the left. This screen asks for
/// <see cref="ICodeServer"/>, opens what <c>Program.cs</c> of the app serves as <c>pad</c>, and hands it to its editor (#2937).
/// </summary>
[Page("/csharp", Title = "C# editor — eQuantic Console")]
public sealed class CSharpScreen : StatefulComponent
{
    /// <summary>The project's file with the types: the server adds it to the project it serves, and the page shows it.</summary>
    public const string Shapes = """
        namespace Drawing;

        /// <summary>A circle, measured in points.</summary>
        public sealed class Circle(double radius)
        {
            /// <summary>How far it reaches from its centre.</summary>
            public double Radius { get; set; } = radius;

            /// <summary>How much of the page it covers.</summary>
            public double Area() => Math.PI * Radius * Radius;

            /// <summary>The same circle, larger or smaller.</summary>
            /// <param name="factor">How many times as far it reaches.</param>
            public Circle Scale(double factor) => new(Radius * factor);
        }
        """;

    private const string Script = """
        using Drawing;

        var circle = new Circle(12);
        Console.WriteLine($"{circle.Area():0.0} square points");

        """;

    /// <summary>Opened once, with the screen: each call is an editor of its own on the server.</summary>
    private readonly IServedCode _csharp;

    /// <summary>Kept, so that a definition found in its file moves its caret.</summary>
    private readonly CodeEditor _shapes = new(Shapes, "csharp") { Caption = "Shapes.cs", Height = SizeValue.Fill, ReadOnly = true };

    public CSharpScreen(ICodeServer server)
    {
        _csharp = server.Open("pad");
    }

    public override VisualNode Build(ComponentContext context) =>
        Box(new BoxStyle
        {
            Width = SizeValue.Fill,
            Height = SizeValue.Fill,
            Background = context.Theme.Background,
            Padding = EdgeInsets.All(Space.S4),
        },
        Column(gap: Space.S3, width: SizeValue.Fill, height: SizeValue.Fill, children:
        [
            Text("Type circle. and a member's name, rest the pointer on one, or press F12 on Circle to go to its file.",
                TypeRole.BodyM, context.Theme.TextSecondary),
            Box(new BoxStyle { Width = SizeValue.Fill, Height = 480 },
                Row(gap: Space.S4, cross: CrossAlign.Stretch, width: SizeValue.Fill, height: SizeValue.Fill,
                    children: [Flexible(_shapes), Flexible(Editor())])),
        ]));

    private CodeEditor Editor() => new(Script, "csharp")
    {
        Caption = "Program.cs",
        Height = SizeValue.Fill,
        Completions = [_csharp],
        HoverProviders = [_csharp],
        SignatureProviders = [_csharp],
        DefinitionProviders = [_csharp],
        ReferenceProviders = [_csharp],
        SymbolProviders = [_csharp],
        FoldProviders = [_csharp],
        OnOpenRequested = Open,
    };

    /// <summary>The project's other file is the one beside, and the framework's own have no text to go to.</summary>
    private void Open(CodeLocation place)
    {
        if (place.Document != _shapes.Caption) return;
        var editor = _shapes.Editor;
        editor.Selection = place.Range;
        editor.RevealInCenterIfOutsideView(place.Range.Start);
        editor.FocusNode.RequestFocus();
    }
}
