using eQuantic.UI.Code;
using eQuantic.UI.Components;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;
using FluentAssertions;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// The rename on Photon, driven as a person drives it (#1121): F2 in the code, the name typed in the field, Enter and
/// Escape, where the field stands, and the wash under the places of the name.
/// </summary>
[Collection(ProcessDispatcherCollection.Name)]
public class CodeRenameFieldTests : IDisposable
{
    private readonly IUiDispatcher? _outer = UiDispatcher.Current;

    public CodeRenameFieldTests() => UiDispatcher.Current = null;

    public void Dispose() => UiDispatcher.Current = _outer;

    /// <summary>Renames the word at the caret everywhere it stands, unless it is told to refuse.</summary>
    private sealed class Words(string? refusal = null) : ICodeRenameProvider
    {
        public Task<CodeRenameTarget?> PrepareAsync(CodeDocument document, CodePosition position, CancellationToken cancellation) =>
            Task.FromResult(refusal is null ? null : CodeRenameTarget.Refused(refusal));

        public Task<CodeRenameEdits?> RenameAsync(CodeDocument document, CodePosition position, string newName,
            CancellationToken cancellation) =>
            Task.FromResult<CodeRenameEdits?>(CodeRenameEdits.Here(
                [.. CodeWordOccurrenceProvider.Of(document, position).Select(place => new CodeTextEdit(place.Range, newName))]));
    }

    private sealed class Screen
    {
        private float _now;

        public Screen(string text, ICodeRenameProvider provider, float width = 700, float height = 400)
        {
            Editor = new CodeEditor(text, "csharp")
            {
                Height = SizeValue.Fill,
                RenameProviders = [provider],
                OnChanged = Changes.Add,
            };
            Editor.Editor.Occurrences.Delay = TimeSpan.Zero;
            Host = new PhotonHost(Editor, PhotonTheme.Instance, TestSettings.Light, width, height)
            {
                TextRasterizer = new FixedWidthRasterizer(),
                KeyboardConvention = KeyboardConvention.Standard,
            };
            Draw();
            Draw();
            var code = Frame.CodeRegions.Single().Bounds;
            Host.PressDown(code.X + 4, code.Y + 4);
            Host.PressUp(code.X + 4, code.Y + 4);
            Draw();
        }

        public CodeEditor Editor { get; }

        public PhotonHost Host { get; }

        public RealizeResult Frame { get; private set; } = null!;

        public List<string> Changes { get; } = [];

        public string Text => Editor.Editor.Document.Text;

        private IEnumerable<SemanticNode> Fields => Host.Semantics()
            .Where(node => node.Role == SemanticRole.TextField && node.Label == "New name");

        public bool Open => Fields.Any();

        public string? Name => Fields.Single().Value;

        public Rect Bounds => Fields.Single().Bounds;

        public bool InField => Fields.Any(node => node.Id == Host.FocusedId);

        public void Draw() => Frame = Host.RenderFrame(new DisplayListBuilder(), _now += 1100);

        public bool Press(string key)
        {
            var claimed = Host.KeyDown(key, KeyModifiers.None);
            Draw();
            return claimed;
        }

        public void Type(string text)
        {
            foreach (var c in text)
            {
                Host.TextInput(c.ToString());
                Draw();
            }
        }

        public void Caret(int line, int column)
        {
            Editor.Editor.Selection = new CodeRange(new CodePosition(line, column));
            Draw();
        }
    }

    [Fact]
    public void F2ThenANameThenEnter_RenamesEveryPlace_AndTypingGoesOnInTheCode()
    {
        var screen = new Screen("total = total + 1;", new Words());
        screen.Press("F2").Should().BeTrue();
        screen.InField.Should().BeTrue();
        screen.Name.Should().Be("total");

        screen.Type("sum");
        screen.Name.Should().Be("sum", "the whole name is selected, so what is typed takes its place");
        screen.Press("Enter").Should().BeTrue();

        screen.Text.Should().Be("sum = sum + 1;");
        screen.Changes.Should().Equal("sum = sum + 1;");
        screen.Open.Should().BeFalse();
        screen.Type("x");
        screen.Text.Should().Contain("x", "the code has the keyboard back");
    }

    [Fact]
    public void EscapeLeavesTheTextAsItWas()
    {
        var screen = new Screen("total = total + 1;", new Words());
        screen.Press("F2");
        screen.Type("sum");
        screen.Press("Escape").Should().BeTrue();
        screen.Open.Should().BeFalse();
        screen.Text.Should().Be("total = total + 1;");
        screen.Changes.Should().BeEmpty();
    }

    [Fact]
    public void APressInTheCode_LeavesTheField()
    {
        var screen = new Screen("total = total + 1;\n\n\n\n\n\n\n\nend", new Words());
        screen.Press("F2");
        var code = screen.Frame.CodeRegions.Single().Bounds;
        screen.Host.PressDown(code.X + 4, code.Y + 4);
        screen.Host.PressUp(code.X + 4, code.Y + 4);
        screen.Draw();
        screen.Open.Should().BeFalse();
    }

    /// <summary>The field stands under the name and inside the editor, and over the name at the view's foot.</summary>
    [Fact]
    public void TheFieldStandsAtTheName_InsideTheEditor()
    {
        var text = string.Join("\n", Enumerable.Range(0, 200).Select(i => $"line{i}" + new string(' ', 60) + $"tail{i}"));
        var screen = new Screen(text, new Words(), width: 480, height: 300);
        screen.Press("F2");
        var top = screen.Bounds;
        var line = screen.Editor.Editor.Grid.Cell.Height;
        top.Y.Should().BeGreaterThan(line).And.BeLessThan(4 * line);
        screen.Press("Escape");

        var last = (int)(300 / line) - 2;
        screen.Caret(last, 66);
        screen.Draw();
        screen.Press("F2");
        var foot = screen.Bounds;
        foot.Bottom.Should().BeLessThanOrEqualTo(300);
        foot.Bottom.Should().BeLessThan(last * line + line, "it stands over a name with no room under it");
        foot.Right.Should().BeLessThanOrEqualTo(480);
        foot.X.Should().BeGreaterThan(top.X);
    }

    /// <summary>An editor whose app opens a command palette over it, a modal dialog with one entry, the rename.</summary>
    private sealed class Commanded(CodeEditor editor) : StatefulComponent
    {
        private bool _shown;

        public void Show() => SetState(() => _shown = true);

        public override VisualNode Build(ComponentContext context)
        {
            var page = new Stack { Width = SizeValue.Fill, Height = SizeValue.Fill };
            page.Add(editor);
            if (_shown)
                page.Add(new Overlay(new Pressable(new Box(new BoxStyle { Width = SizeValue.Fixed(80), Height = SizeValue.Fixed(24) }),
                    () => SetState(() =>
                    {
                        _shown = false;
                        editor.Editor.Execute(CodeCommand.Rename);
                    }), label: "Rename symbol"), label: "Commands"));
            return page;
        }
    }

    [Fact]
    public void AModalPaletteThatAsksForIt_LeavesTheKeyboardInTheField()
    {
        var editor = new CodeEditor("total = total + 1;", "csharp") { Height = SizeValue.Fill, RenameProviders = [new Words()] };
        var app = new Commanded(editor);
        var host = new PhotonHost(app, PhotonTheme.Instance, TestSettings.Light, 700, 400)
        {
            TextRasterizer = new FixedWidthRasterizer(),
            KeyboardConvention = KeyboardConvention.Standard,
        };
        RealizeResult frame = null!;
        void Draw()
        {
            for (var i = 0; i < 3; i++) frame = host.RenderFrame(new DisplayListBuilder());
        }
        Draw();
        var code = frame.CodeRegions.Single().Bounds;
        host.PressDown(code.X + 4, code.Y + 4);
        host.PressUp(code.X + 4, code.Y + 4);
        Draw();

        app.Show();
        Draw();
        (host.Focused?.Label).Should().Be("Rename symbol");
        host.ActivateFocused().Should().BeTrue();
        Draw();

        var field = host.Semantics().Single(node => node.Role == SemanticRole.TextField && node.Label == "New name");
        host.FocusedId.Should().Be(field.Id);
        host.TextInput("sum");
        host.KeyDown("Enter", KeyModifiers.None);
        editor.Editor.Document.Text.Should().Be("sum = sum + 1;");
    }

    /// <summary>The find bar open beside the rename's field keeps the keyboard the person gave it: its own Enter moves the
    /// caret off the name, which ends the rename, and a second one goes on to the next match where it wrote a line break
    /// over the first.</summary>
    [Fact]
    public void TheFindSteppingOffTheName_EndsTheRename_AndKeepsTheKeyboard()
    {
        var screen = new Screen("total = total + 1;\nif (total > 0) return;\nif (total > 1) return;", new Words());
        screen.Editor.Editor.Find.Search = new CodeSearch("if");
        screen.Editor.Editor.Find.Open();
        screen.Draw();
        screen.Caret(0, 2);
        screen.Editor.Editor.Execute(CodeCommand.Rename).Should().BeTrue();
        screen.Draw();
        screen.InField.Should().BeTrue();

        var find = screen.Host.Semantics().Single(node => node.Role == SemanticRole.TextField && node.Label == "Find");
        screen.Host.PressDown(find.Bounds.X + find.Bounds.Width / 2, find.Bounds.Y + find.Bounds.Height / 2);
        screen.Host.PressUp(find.Bounds.X + find.Bounds.Width / 2, find.Bounds.Y + find.Bounds.Height / 2);
        screen.Draw();
        screen.Open.Should().BeTrue("the keyboard went elsewhere, and the name is still being given");

        screen.Press("Enter");
        screen.Open.Should().BeFalse("the step took the caret off the name");
        screen.Press("Enter");
        screen.Text.Should().Be("total = total + 1;\nif (total > 0) return;\nif (total > 1) return;");
        screen.Editor.Editor.Selection.Start.Should().Be(new CodePosition(2, 0));
    }

    /// <summary>A field that closed with the keyboard in it says that it lost it, so the next rename opens on a field that
    /// has not had it, and a palette giving the keyboard back to the code leaves that one open.</summary>
    [Theory]
    [InlineData("Escape")]
    [InlineData("Enter")]
    public void AFieldThatClosed_LeavesNothingToTheNextOne(string key)
    {
        var screen = new Screen("total = total + 1;", new Words());
        screen.Press("F2");
        screen.InField.Should().BeTrue();
        if (key == "Enter") screen.Type("sum");
        screen.Press(key);
        screen.Open.Should().BeFalse();
        screen.Draw();

        // The palette has the keyboard as it asks for the rename, and gives it back to the code as it closes.
        screen.Editor.Editor.FocusNode.Unfocus();
        screen.Editor.Editor.Execute(CodeCommand.Rename).Should().BeTrue();
        screen.Editor.Editor.FocusNode.RequestFocus();
        screen.Draw();
        screen.Editor.Editor.Rename.IsOpen.Should().BeTrue();
    }

    /// <summary>An editor under a button of the app's that asks for the rename.</summary>
    private sealed class Tooled(CodeEditor editor) : StatefulComponent
    {
        public override VisualNode Build(ComponentContext context)
        {
            var page = new Column { Width = SizeValue.Fill, Height = SizeValue.Fill };
            page.Add(new Pressable(new Box(new BoxStyle { Width = SizeValue.Fixed(80), Height = SizeValue.Fixed(48) }),
                () => SetState(() => editor.Editor.Execute(CodeCommand.Rename)), label: "Rename symbol"));
            page.Add(new Flexible(editor));
            return page;
        }
    }

    /// <summary>The code is without the keyboard before the button's rename opens its field, and taking it from the field
    /// still ends the rename.</summary>
    [Fact]
    public void ARenameAButtonAskedFor_EndsAsTheKeyboardGoesFromTheFieldToTheCode()
    {
        var editor = new CodeEditor("total = total + 1;", "csharp") { Height = SizeValue.Fill, RenameProviders = [new Words()] };
        var host = new PhotonHost(new Tooled(editor), PhotonTheme.Instance, TestSettings.Light, 700, 400)
        {
            TextRasterizer = new FixedWidthRasterizer(),
            KeyboardConvention = KeyboardConvention.Standard,
        };
        var code = default(Rect);
        void Draw()
        {
            for (var i = 0; i < 3; i++) code = host.RenderFrame(new DisplayListBuilder()).CodeRegions.Single().Bounds;
        }
        Draw();
        host.KeyDown("Tab", KeyModifiers.None);
        Draw();
        (host.Focused?.Label).Should().Be("Rename symbol");
        host.ActivateFocused().Should().BeTrue();
        Draw();
        editor.Editor.Rename.IsOpen.Should().BeTrue();

        // On the name still, so that the caret going elsewhere is not what ends it.
        host.PressDown(code.X + 4, code.Y + 4);
        host.PressUp(code.X + 4, code.Y + 4);
        Draw();
        editor.Editor.Rename.IsOpen.Should().BeFalse();
        host.TextInput("x");
        editor.Editor.Document.Text.Should().Be("xtotal = total + 1;", "the code has the keyboard");
    }

    private sealed class TwoFiles : ICodeRenameProvider
    {
        public Task<CodeRenameTarget?> PrepareAsync(CodeDocument document, CodePosition position, CancellationToken cancellation) =>
            Task.FromResult<CodeRenameTarget?>(null);

        public Task<CodeRenameEdits?> RenameAsync(CodeDocument document, CodePosition position, string newName,
            CancellationToken cancellation)
        {
            var name = new CodeTextEdit(new CodeRange(new CodePosition(0, 0), new CodePosition(0, 5)), newName);
            return Task.FromResult<CodeRenameEdits?>(new CodeRenameEdits(
                [new CodeDocumentEdit([name]), new CodeDocumentEdit([name]) { Document = "Other.cs" }]));
        }
    }

    /// <summary>An app that saves its files as it writes the others already has this one's new text.</summary>
    [Fact]
    public void TheAppHearsThisTextBeforeTheOthersEdits()
    {
        var heard = new List<string>();
        var editor = new CodeEditor("total = 1;", "csharp")
        {
            RenameProviders = [new TwoFiles()],
            OnChanged = heard.Add,
            OnEditRequested = edits => heard.Add(edits.Single().Document!),
        };
        Marks(editor);
        editor.Editor.Execute(CodeCommand.Rename).Should().BeTrue();
        editor.Editor.Rename.Text = "sum";
        editor.Editor.Rename.Accept();
        heard.Should().Equal("sum = 1;", "Other.cs");
    }

    [Fact]
    public void ARefusalIsSaidAtTheCaret_AndHeard()
    {
        var screen = new Screen("total = 1;", new Words("A keyword cannot be renamed."));
        screen.Host.TakeAnnouncements();
        screen.Press("F2").Should().BeTrue();
        screen.Open.Should().BeFalse();
        screen.Host.TakeAnnouncements().Select(said => said.Text).Should().Contain("A keyword cannot be renamed.");
        screen.Press("Escape").Should().BeTrue();
        screen.Host.Semantics().Should().NotContain(node => node.Label == "A keyword cannot be renamed.");
    }

    // ---- the wash ----------------------------------------------------------------------------------------

    private sealed class Kinds(params CodeOccurrence[] places) : ICodeOccurrenceProvider
    {
        public Task<IReadOnlyList<CodeOccurrence>?> OccurrencesAsync(CodeDocument document, CodePosition position,
            CancellationToken cancellation) => Task.FromResult<IReadOnlyList<CodeOccurrence>?>(places);
    }

    private static CodeOccurrence Place(int from, int to, CodeOccurrenceKind kind) =>
        new(new CodeRange(new CodePosition(0, from), new CodePosition(0, to)), kind);

    private static IReadOnlyList<CodeDecoration> Marks(CodeEditor editor)
    {
        var found = new List<CodeDecoration>();
        void Walk(VisualNode? node)
        {
            switch (node)
            {
                case CodeBlock block: found.AddRange(block.Decorations); break;
                case FlexNode flex: foreach (var child in flex.Children) Walk(child); break;
                case Stack stack: foreach (var child in stack.Children) Walk(child); break;
                case Box box: Walk(box.Child); break;
                case CodeSurface surface: Walk(surface.Child); break;
                case SingleChildNode single: Walk(single.Child); break;
                case InheritedComponent inherited: Walk(inherited.Child); break;
            }
        }
        Walk(editor.Build(new ComponentContext(PhotonTheme.Instance)));
        return found;
    }

    [Fact]
    public void AWrittenPlaceIsWashedApart_AndTheWashIsTheAppsToTurnOff()
    {
        var editor = new CodeEditor("total = total + 1;", "csharp")
        {
            MatchBrackets = false,
            OccurrenceProviders = [new Kinds(Place(0, 5, CodeOccurrenceKind.Write), Place(8, 13, CodeOccurrenceKind.Read))],
        };
        editor.Editor.Occurrences.Delay = TimeSpan.Zero;
        Marks(editor).Should().BeEmpty("the caret is where the editor opened, and nobody moved it there");

        editor.Editor.Selection = new CodeRange(new CodePosition(0, 2));
        var marks = Marks(editor);
        marks.Select(mark => mark.Range.Start.Column).Should().Equal(0, 8);
        marks[0].Color.Should().NotBe(marks[1].Color);

        editor.HighlightOccurrences = false;
        Marks(editor).Should().BeEmpty();
    }

    /// <summary>Other providers are asked at once about the name the caret is on, and the editor takes out only what it
    /// put in.</summary>
    [Fact]
    public void OtherProviders_AreAskedAgain_AndTheAppsOwnStays()
    {
        var own = new Words();
        var editor = new CodeEditor("total = total + 1;", "csharp") { MatchBrackets = false, RenameProviders = [new Words()] };
        editor.Editor.Occurrences.Delay = TimeSpan.Zero;
        editor.Editor.Rename.Providers.Add(own);
        Marks(editor);
        editor.Editor.Selection = new CodeRange(new CodePosition(0, 2));
        Marks(editor).Should().HaveCount(2);

        editor.OccurrenceProviders = [new Kinds(Place(0, 5, CodeOccurrenceKind.Write))];
        editor.RenameProviders = [];
        Marks(editor);
        Marks(editor).Should().ContainSingle();
        editor.Editor.Rename.Providers.Should().Equal(own);
    }

    /// <summary>The names are read through the wash: each ink a name is written in keeps 4.5 to 1 on it, on the code's
    /// slab and on the caret's line, and the wash itself is seen.</summary>
    [Theory]
    [InlineData(ThemeMode.Light)]
    [InlineData(ThemeMode.Dark)]
    public void TheWashIsSeen_AndTheNamesAreReadThroughIt(ThemeMode mode)
    {
        IAppTheme theme = PhotonTheme.Instance;
        var editor = new CodeEditor("total = total + 1;", "csharp")
        {
            MatchBrackets = false,
            OccurrenceProviders = [new Kinds(Place(0, 5, CodeOccurrenceKind.Write), Place(8, 13, CodeOccurrenceKind.Read))],
        };
        editor.Editor.Occurrences.Delay = TimeSpan.Zero;
        Marks(editor);
        editor.Editor.Selection = new CodeRange(new CodePosition(0, 2));

        foreach (var mark in Marks(editor))
            foreach (var under in new[] { theme.SurfaceSubtle, theme.Colors(Variant.Primary).Subtle })
            {
                var ground = under.Resolve(mode, ContrastLevel.Standard);
                var washed = Over(mark.Color!.Value.Resolve(mode, ContrastLevel.Standard), ground);
                Ratio(washed, ground).Should().BeGreaterThan(1.1);
                foreach (var kind in new[] { CodeTokenKind.Plain, CodeTokenKind.Type, CodeTokenKind.Function, CodeTokenKind.Property, CodeTokenKind.Keyword })
                    Ratio(theme.Code(kind).Resolve(mode, ContrastLevel.Standard), washed).Should().BeGreaterThanOrEqualTo(4.5, $"{kind} on {washed}");
            }
    }

    private static Color Over(Color wash, Color ground)
    {
        var alpha = wash.A / 255f;
        byte Mix(byte top, byte under) => (byte)MathF.Round(top * alpha + under * (1 - alpha));
        return new Color(Mix(wash.R, ground.R), Mix(wash.G, ground.G), Mix(wash.B, ground.B), 255);
    }

    private static double Ratio(Color one, Color other)
    {
        static double Light(Color color)
        {
            static double Linear(byte channel)
            {
                var value = channel / 255.0;
                return value <= 0.04045 ? value / 12.92 : Math.Pow((value + 0.055) / 1.055, 2.4);
            }
            return 0.2126 * Linear(color.R) + 0.7152 * Linear(color.G) + 0.0722 * Linear(color.B);
        }
        var (high, low) = (Math.Max(Light(one), Light(other)), Math.Min(Light(one), Light(other)));
        return (high + 0.05) / (low + 0.05);
    }
}
