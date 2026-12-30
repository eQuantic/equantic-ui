using eQuantic.UI.Code;
using eQuantic.UI.Components;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;
using FluentAssertions;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// The light bulb and the list of actions on Photon, driven as a person drives them (#1122): where the bulb stands, a press
/// on it, ⌘. in the code, the arrows, Enter, Escape and a press on a row, and what the app hears of the edit.
/// </summary>
[Collection(ProcessDispatcherCollection.Name)]
public class CodeActionViewTests : IDisposable
{
    private const string BulbLabel = "Show code actions";

    private readonly IUiDispatcher? _outer = UiDispatcher.Current;

    public CodeActionViewTests() => UiDispatcher.Current = null;

    public void Dispose() => UiDispatcher.Current = _outer;

    private sealed class Offers(params CodeAction[] actions) : ICodeActionProvider
    {
        public int Asked { get; private set; }

        public Task<IReadOnlyList<CodeAction>> ActionsAsync(CodeActionRequest request, CancellationToken cancellation)
        {
            Asked++;
            return Task.FromResult<IReadOnlyList<CodeAction>>(actions);
        }
    }

    private static CodeTextEdit On(int line, int from, int to, string text) =>
        new(new CodeRange(new CodePosition(line, from), new CodePosition(line, to)), text);

    private static CodeAction Writes(string title, string text) =>
        new(title) { Kind = CodeActionKind.QuickFix, Edits = [new CodeDocumentEdit([On(0, 0, 5, text)])] };

    private sealed class Screen
    {
        private float _now;

        public Screen(string text, ICodeActionProvider provider, float width = 700, float height = 400, bool numbers = false,
            float? tall = null, KeyboardConvention convention = KeyboardConvention.Standard)
        {
            Editor = new CodeEditor(text, "csharp")
            {
                Height = tall is { } fixedAt ? SizeValue.Fixed(fixedAt) : SizeValue.Fill,
                ShowLineNumbers = numbers,
                ActionProviders = [provider],
                OnChanged = Changes.Add,
            };
            Editor.Editor.Actions.Delay = TimeSpan.Zero;
            Host = new PhotonHost(Editor, PhotonTheme.Instance, TestSettings.Light, width, height)
            {
                TextRasterizer = new FixedWidthRasterizer(),
                KeyboardConvention = convention,
                SmoothScroll = false,
            };
            Draw();
            Draw();
        }

        public CodeEditor Editor { get; }

        public PhotonHost Host { get; }

        public RealizeResult Frame { get; private set; } = null!;

        public List<string> Changes { get; } = [];

        public string Text => Editor.Editor.Document.Text;

        public float Row => Editor.Editor.Grid.Cell.Height;

        /// <summary>The bulb on screen, or null while there is none.</summary>
        public Rect? Bulb => Host.Semantics().Where(node => node.Label == BulbLabel).Select(node => (Rect?)node.Bounds).SingleOrDefault();

        public IReadOnlyList<SemanticNode> Rows => [.. Host.Semantics().Where(node => node.Role == SemanticRole.Option)];

        public void Draw() => Frame = Host.RenderFrame(new DisplayListBuilder(), _now += 1100);

        /// <summary>Where a place of the code is on screen.</summary>
        public Rect At(int line, int column)
        {
            var code = Frame.CodeRegions.Single().Bounds;
            var at = Editor.Editor.CaretRect(new CodePosition(line, column));
            return at with { X = code.X + at.X, Y = code.Y + at.Y };
        }

        public void PressAt(float x, float y)
        {
            Host.PressDown(x, y);
            Host.PressUp(x, y);
            Draw();
            Draw();
        }

        public void Press(Rect at) => PressAt(at.X + at.Width / 2, at.Y + at.Height / 2);

        /// <summary>A press in the code, which takes the keyboard and puts the caret there.</summary>
        public void Click(int line, int column)
        {
            var at = At(line, column);
            PressAt(at.X + 1, at.Y + at.Height / 2);
        }

        public bool Key(string key, KeyModifiers modifiers = KeyModifiers.None)
        {
            var claimed = Host.KeyDown(key, modifiers);
            Draw();
            Draw();
            return claimed;
        }

        public bool Ask() => Key(".", KeyModifiers.Command);
    }

    // ---- the bulb --------------------------------------------------------------------------------------------

    [Fact]
    public void ThereIsNoBulb_UntilTheCodeHasTheKeyboard_NorWithNothingToDo()
    {
        var screen = new Screen("total", new Offers(Writes("Fix", "sum")));
        screen.Bulb.Should().BeNull();
        screen.Click(0, 0);
        screen.Bulb.Should().NotBeNull();

        var idle = new Screen("total", new Offers());
        idle.Click(0, 0);
        idle.Bulb.Should().BeNull();
    }

    /// <summary>In the indent against the code, on the empty line over or under it, or past its end: never over the
    /// code.</summary>
    [Theory]
    [InlineData("a;\n        total = 1;\nb;", 1, 8, 1, 8, true)]
    [InlineData("\ntotal = 1;\nb;", 1, 0, 0, 0, false)]
    [InlineData("a;\ntotal = 1;\n   \nb;", 1, 0, 2, 0, false)]
    [InlineData("a;\ntotal = 1;\nb;", 1, 0, 1, 11, false)]
    [InlineData("a;\n\nb;", 1, 0, 1, 1, false)]
    public void TheBulbStandsByTheLine_NeverOverTheCode(string text, int line, int column, int bulbLine, int bulbColumn, bool before)
    {
        var screen = new Screen(text, new Offers(Writes("Fix", "sum")));
        screen.Click(line, column);
        var bulb = screen.Bulb!.Value;
        var cell = screen.Editor.Editor.Grid.Cell;
        bulb.Width.Should().BeApproximately(cell.Height, 0.5f);
        bulb.Height.Should().BeApproximately(cell.Height, 0.5f);
        // Column 0 of the same line is where the grid starts, and a column past the text is counted from there.
        var start = screen.At(bulbLine, 0);
        bulb.Y.Should().BeApproximately(start.Y, 0.5f);
        bulb.X.Should().BeApproximately(start.X + bulbColumn * cell.Width - (before ? bulb.Width : 0), 0.5f);
    }

    private sealed class Says(CodeInlayHint hint) : ICodeInlayHintProvider
    {
        public Task<IReadOnlyList<CodeInlayHint>?> HintsAsync(CodeDocument document, CodeRange range, CancellationToken cancellation) =>
            Task.FromResult<IReadOnlyList<CodeInlayHint>?>([hint]);
    }

    /// <summary>Nor over what a language service says inside the lines (#1124): past the one at the line's end, before the
    /// one in front of its code, and on no empty line that has one.</summary>
    [Theory]
    [InlineData("a;\nlet total\nb;", 1, 9, 1, 10, true, false)]
    [InlineData("a;\n        total;\nb;", 1, 8, 1, 8, false, true)]
    [InlineData("\ntotal = 1;\nb;", 0, 0, 1, 11, false, false)]
    public void TheBulbStandsPastWhatIsSaidInsideTheLine(string text, int hintLine, int hintColumn, int bulbLine, int bulbColumn,
        bool pastTheHint, bool before)
    {
        var hint = new CodeInlayHint(new CodePosition(hintLine, hintColumn), ": number");
        var screen = new Screen(text, new Offers(Writes("Fix", "sum")));
        screen.Editor.Editor.InlayHints.ViewDelay = TimeSpan.Zero;
        screen.Editor.Editor.InlayHints.Providers.Add(new Says(hint));
        screen.Editor.Editor.InlayHints.Check();
        screen.Draw();
        screen.Editor.Editor.InlayHints.Items.Should().ContainSingle();
        screen.Click(1, 0);

        var bulb = screen.Bulb!.Value;
        var start = screen.At(0, 1).X - screen.Editor.Editor.Grid.Cell.Width;
        if (hintLine == 0) start = screen.At(bulbLine, 0).X;
        bulb.Y.Should().BeApproximately(screen.At(bulbLine, 0).Y, 0.5f);
        bulb.X.Should().BeApproximately(start + (bulbColumn + (pastTheHint ? hint.Cells : 0)) * screen.Editor.Editor.Grid.Cell.Width
            - (before ? bulb.Width : 0), 0.5f);
    }

    [Fact]
    public void WithLineNumbers_TheBulbStandsInTheCodesOwnColumn()
    {
        var screen = new Screen("a;\n        total = 1;", new Offers(Writes("Fix", "sum")), numbers: true);
        screen.Click(1, 8);
        screen.Bulb!.Value.Right.Should().BeApproximately(screen.At(1, 8).X, 0.5f);
    }

    /// <summary>A line scrolled out of the view takes its bulb with it, and brings it back.</summary>
    [Fact]
    public void ALineOutOfTheView_ShowsNoBulb()
    {
        var text = string.Join("\n", Enumerable.Range(0, 100).Select(i => $"        line{i};"));
        var screen = new Screen(text, new Offers(Writes("Fix", "sum")));
        screen.Click(2, 8);
        screen.Bulb.Should().NotBeNull();
        screen.Host.ScrollBy(100, 100, 0, 30 * screen.Row);
        screen.Draw();
        screen.Draw();
        screen.Bulb.Should().BeNull();
        screen.Host.ScrollBy(100, 100, 0, -30 * screen.Row);
        screen.Draw();
        screen.Draw();
        screen.Bulb.Should().NotBeNull();
    }

    [Fact]
    public void AFoldedHeaderWithNoRoomInItsIndent_ShowsNoBulbOverItsMark()
    {
        var screen = new Screen("a;\nif (x)\n    total = 1;\nb;", new Offers(Writes("Fix", "sum")));
        screen.Click(1, 0);
        screen.Bulb.Should().NotBeNull();
        screen.Editor.Editor.Folding.Toggle(screen.Editor.Editor.Folding.Regions[0].StartLine).Should().BeTrue();
        screen.Draw();
        screen.Draw();
        screen.Editor.Editor.Folding.IsFolded(screen.Editor.Editor.Caret.Line).Should().BeTrue();
        screen.Bulb.Should().BeNull();
    }

    [Fact]
    public void APressOnTheBulb_ListsUnderIt_AndTheCodeKeepsTheKeyboard()
    {
        var screen = new Screen("total = 1;\n" + new string(' ', 60) + "x;", new Offers(Writes("Fix it", "sum"), Writes("Other", "all")));
        screen.Click(1, 61);
        var bulb = screen.Bulb!.Value;
        var caret = screen.Editor.Editor.Caret;
        screen.Press(bulb);

        screen.Rows.Select(row => row.Label).Should().Equal("Fix it", "Other");
        screen.Editor.Editor.Caret.Should().Be(caret, "a press on the bulb is not a press in the code");
        screen.Rows[0].Bounds.Y.Should().BeGreaterThanOrEqualTo(bulb.Bottom);
        screen.Rows[0].Bounds.X.Should().BeLessThan(bulb.X + bulb.Width);

        screen.Key("Enter").Should().BeTrue();
        screen.Text.Should().StartWith("sum = 1;");
        screen.Changes.Should().ContainSingle();
        screen.Rows.Should().BeEmpty();
    }

    [Fact]
    public void ASecondPressOnTheBulb_ClosesTheList()
    {
        var screen = new Screen("total", new Offers(Writes("Fix it", "sum")));
        screen.Click(0, 0);
        screen.Press(screen.Bulb!.Value);
        screen.Rows.Should().HaveCount(1);
        screen.Press(screen.Bulb!.Value);
        screen.Rows.Should().BeEmpty();
        screen.Text.Should().Be("total");
    }

    // ---- the list --------------------------------------------------------------------------------------------

    [Fact]
    public void TheKeyListsAtTheCaret_TheArrowsWalkWhatCanRun_AndEnterRunsIt()
    {
        var screen = new Screen("total = 1;", new Offers(Writes("Fix it", "sum"),
            new CodeAction("Extract method") { Kind = CodeActionKind.Extract, DisabledReason = "Select an expression" },
            new CodeAction("Rewrite") { Kind = CodeActionKind.Rewrite, Edits = [new CodeDocumentEdit([On(0, 0, 5, "all")])] }));
        screen.Click(0, 5);
        screen.Ask().Should().BeTrue();

        screen.Rows.Select(row => row.Label).Should().Equal("Fix it", "Extract method, Select an expression", "Rewrite");
        screen.Rows.Select(row => row.Disabled).Should().Equal(false, true, false);
        screen.Rows.Select(row => row.Selected == true).Should().Equal(true, false, false);
        var caret = screen.At(0, 5);
        screen.Rows[0].Bounds.Y.Should().BeGreaterThanOrEqualTo(caret.Bottom);

        screen.Key("ArrowDown").Should().BeTrue();
        screen.Rows.Select(row => row.Selected == true).Should().Equal(false, false, true);
        screen.Key("Enter").Should().BeTrue();
        screen.Text.Should().Be("all = 1;");
        screen.Changes.Should().Equal("all = 1;");
        screen.Host.TextInput("x");
        screen.Text.Should().Contain("x", "the code still has the keyboard");
    }

    [Fact]
    public void EscapeClosesTheList_AndAPressOnARowRunsThatOne_ButNotOneThatCannotRun()
    {
        var screen = new Screen("total = 1;", new Offers(Writes("Fix it", "sum"), Writes("Other", "all"),
            new CodeAction("Never") { DisabledReason = "It cannot" }));
        screen.Click(0, 2);
        screen.Ask();
        screen.Key("Escape").Should().BeTrue();
        screen.Rows.Should().BeEmpty();
        screen.Text.Should().Be("total = 1;");

        screen.Ask();
        screen.Press(screen.Rows[2].Bounds);
        screen.Rows.Should().HaveCount(3);
        screen.Press(screen.Rows[1].Bounds);
        screen.Text.Should().Be("all = 1;");
        screen.Changes.Should().Equal("all = 1;");
    }

    /// <summary>A press in the code, where the caret is already too, and one that takes the keyboard elsewhere.</summary>
    [Fact]
    public void APressOutsideTheList_ClosesIt()
    {
        var screen = new Screen("total = 1;\nb;\nc;\nd;\ne;\nf;", new Offers(Writes("Fix it", "sum")));
        screen.Click(0, 8);
        screen.Ask();
        screen.Rows.Should().HaveCount(1);
        screen.Click(5, 1);
        screen.Rows.Should().BeEmpty();

        screen.Click(0, 8);
        screen.Ask();
        screen.Rows.Should().HaveCount(1);
        screen.Click(0, 8);
        screen.Rows.Should().BeEmpty("the press is not on the list, wherever the caret was");

        screen.Ask();
        screen.Editor.Editor.FocusNode.Unfocus();
        screen.Draw();
        screen.Draw();
        screen.Rows.Should().BeEmpty();
        screen.Bulb.Should().BeNull();
        screen.Text.Should().StartWith("total");
    }

    [Fact]
    public void ALongList_ShowsAPage_WhichFollowsTheKeyboard()
    {
        var screen = new Screen("total = 1;", new Offers([.. Enumerable.Range(0, 30).Select(i => Writes($"Action {i:00}", $"v{i}"))]));
        screen.Click(0, 2);
        screen.Ask();
        screen.Rows.Should().HaveCount(12);
        for (var i = 0; i < 20; i++) screen.Key("ArrowDown");
        screen.Rows.Single(row => row.Selected == true).Label.Should().Be("Action 20");
        screen.Key("Enter");
        screen.Text.Should().StartWith("v20");
    }

    /// <summary>In an editor of a few lines the list shows whole, past the editor's edge and inside the window, as the
    /// completion's does (#1024).</summary>
    [Fact]
    public void InASmallEditor_TheListShowsWhole_InsideTheWindow()
    {
        var screen = new Screen("a;\ntotal = 1;\nb;", new Offers([.. Enumerable.Range(0, 9).Select(i => Writes($"Action {i}", $"v{i}"))]),
            width: 260, tall: 110);
        screen.Click(1, 2);
        screen.Ask();
        screen.Rows.Should().HaveCount(9);
        var frame = screen.Frame.Offered()!.Value;
        frame.Bottom.Should().BeInRange(111, 400 - Anchored.ViewportInset, "the editor ends at 110, and the window at 400");
        frame.Right.Should().BeLessThanOrEqualTo(260 - Anchored.ViewportInset);
    }

    [Fact]
    public void WithNothingToDo_ItIsSaidAtTheCaret_AndHeard()
    {
        var screen = new Screen("total = 1;", new Offers());
        screen.Click(0, 2);
        screen.Host.TakeAnnouncements();
        screen.Ask().Should().BeTrue();
        screen.Rows.Should().BeEmpty();
        screen.Host.TakeAnnouncements().Select(said => said.Text).Should().Contain("No code actions available");
    }

    // ---- what the app hands ----------------------------------------------------------------------------------

    private sealed class Tidy(string to) : ICodeFormattingProvider
    {
        public Task<IReadOnlyList<CodeTextEdit>?> FormatAsync(CodeFormattingRequest request, CancellationToken cancellation) =>
            Task.FromResult<IReadOnlyList<CodeTextEdit>?>(
                [new CodeTextEdit(new CodeRange(CodePosition.Start, request.Document.End), to)]);
    }

    [Fact]
    public void AFormattingByKey_IsDrawnAndHeardByTheApp()
    {
        var screen = new Screen("total=1;", new Offers());
        screen.Editor.FormattingProviders = [new Tidy("total = 1;")];
        screen.Editor.Build(new ComponentContext(PhotonTheme.Instance));
        screen.Click(0, 2);
        screen.Key("F", KeyModifiers.Shift | KeyModifiers.Alt).Should().BeTrue();
        screen.Text.Should().Be("total = 1;");
        screen.Changes.Should().Equal("total = 1;");
    }

    /// <summary>⌘F opens the find bar from anywhere in the editor, and after ⌘K it is the other half of the chord that
    /// formats what is selected, which the bar's own shortcut took.</summary>
    [Theory]
    [InlineData(KeyboardConvention.Standard)]
    [InlineData(KeyboardConvention.Apple)]
    public void ASelectionFormattedByItsTwoKeys_OpensNoFindBar(KeyboardConvention convention)
    {
        var screen = new Screen("total=1;", new Offers(), convention: convention);
        screen.Editor.FormattingProviders = [new Tidy("total = 1;")];
        screen.Editor.Build(new ComponentContext(PhotonTheme.Instance));
        screen.Click(0, 2);
        screen.Editor.Editor.Selection = new CodeRange(CodePosition.Start, new CodePosition(0, 8));
        screen.Draw();

        screen.Key("k", KeyModifiers.Command).Should().BeTrue();
        screen.Key("f", KeyModifiers.Command).Should().BeTrue();
        screen.Text.Should().Be("total = 1;");
        screen.Changes.Should().Equal("total = 1;");
        screen.Editor.Editor.Find.IsOpen.Should().BeFalse();

        screen.Key("f", KeyModifiers.Command).Should().BeTrue();
        screen.Editor.Editor.Find.IsOpen.Should().BeTrue("alone, the key is the bar's");
    }

    /// <summary>⌥ makes a key type a character of its own, which an Apple shell hands the text input: the code is offered
    /// the key before it, and takes the ones its keymap names.</summary>
    [Fact]
    public void AKeyPressedWithOption_IsTheCodesBeforeItIsText()
    {
        var screen = new Screen("total=1;\nnext;", new Offers(), convention: KeyboardConvention.Apple);
        screen.Editor.FormattingProviders = [new Tidy("total = 1;\nnext;")];
        screen.Editor.Build(new ComponentContext(PhotonTheme.Instance));
        screen.Click(0, 2);

        screen.Host.KeyBeforeText("Ï", KeyModifiers.Shift | KeyModifiers.Alt, "f").Should().BeTrue();
        screen.Text.Should().Be("total = 1;\nnext;");
        screen.Changes.Should().Equal("total = 1;\nnext;");
        screen.Host.KeyBeforeText("ArrowDown", KeyModifiers.Alt).Should().BeTrue("⌥↓ moves the line");
        screen.Text.Should().Be("next;\ntotal = 1;");

        screen.Host.KeyBeforeText("å", KeyModifiers.Alt, "a").Should().BeFalse("nothing is bound to it, and the input context types it");
        screen.Host.KeyBeforeText("Enter", KeyModifiers.None).Should().BeFalse("with no ⌥ the input context hears it first");
        screen.Text.Should().Be("next;\ntotal = 1;");
    }

    /// <summary>An editor Tab arrived at hears them too, and is entered by the one it takes: what is typed next is the
    /// code's (#1900).</summary>
    [Fact]
    public void AKeyPressedWithOption_WhereTabLanded_EntersTheCode()
    {
        var screen = new Screen("total=1;\nnext;", new Offers(), convention: KeyboardConvention.Apple);
        screen.Editor.FormattingProviders = [new Tidy("total = 1;\nnext;")];
        screen.Editor.Build(new ComponentContext(PhotonTheme.Instance));
        screen.Key("Tab").Should().BeTrue();
        screen.Host.HasTextFocus.Should().BeFalse("Tab arrived at the code and nothing has entered it");

        screen.Host.KeyBeforeText("å", KeyModifiers.Alt, "a").Should().BeFalse("nothing is bound to it, and the input context types it");
        screen.Host.HasTextFocus.Should().BeFalse();
        screen.Host.KeyBeforeText("Ï", KeyModifiers.Shift | KeyModifiers.Alt, "f").Should().BeTrue();
        screen.Text.Should().Be("total = 1;\nnext;");
        screen.Host.HasTextFocus.Should().BeTrue();
    }

    /// <summary>An app's own chord wins over the code's, on every shell and in a browser: with the key offered to the code
    /// before the text input, one the app bound around the editor would be the code's on a Mac alone.</summary>
    [Fact]
    public void AChordOfTheAppsWithOption_IsTheAppsBeforeItIsTheCodes()
    {
        var log = new List<string>();
        var editor = new CodeEditor("one;\ntwo;", "csharp")
        {
            ShowLineNumbers = false,
            FormattingProviders = [new Tidy("ONE;\ntwo;")],
        };
        VisualNode tree = new Shortcut(editor, new KeyChord("ArrowDown", KeyModifiers.Alt), () => log.Add("down"));
        tree = new Shortcut(tree, new KeyChord("f", KeyModifiers.Shift | KeyModifiers.Alt), () => log.Add("format"));
        var host = new PhotonHost(tree, PhotonTheme.Instance, TestSettings.Light, 400, 300)
        {
            TextRasterizer = new FixedWidthRasterizer(),
            KeyboardConvention = KeyboardConvention.Apple,
        };
        var code = host.RenderFrame(new DisplayListBuilder()).CodeRegions.Single().Bounds;
        host.PressDown(code.X + 1, code.Y + 4);
        host.PressUp(code.X + 1, code.Y + 4);
        host.RenderFrame(new DisplayListBuilder());

        host.KeyBeforeText("ArrowDown", KeyModifiers.Alt).Should().BeTrue();
        host.KeyBeforeText("Ï", KeyModifiers.Shift | KeyModifiers.Alt, "f").Should().BeTrue();
        log.Should().Equal("down", "format");
        editor.Editor.Document.Text.Should().Be("one;\ntwo;");
        host.KeyBeforeText("ArrowRight", KeyModifiers.Alt).Should().BeTrue("the app bound nothing to it, and it is the code's");
    }

    /// <summary>Other providers take the place of the ones handed before, and one the app put on the session itself
    /// stays.</summary>
    [Fact]
    public void OtherProviders_TakeThePlaceOfTheOnesHanded_AndTheAppsOwnStay()
    {
        var context = new ComponentContext(PhotonTheme.Instance);
        var editor = new CodeEditor("total", "csharp") { ActionProviders = [new Offers()], FormattingProviders = [new Tidy("")] };
        editor.Build(context);
        var own = new Offers();
        var ownTidy = new Tidy("");
        editor.Editor.Actions.Providers.Add(own);
        editor.Editor.Formatting.Providers.Add(ownTidy);
        ICodeActionProvider[] next = [new Offers()];
        ICodeFormattingProvider[] nextTidy = [new Tidy("")];
        editor.AdoptConfig(new CodeEditor("total", "csharp") { ActionProviders = next, FormattingProviders = nextTidy });
        editor.Build(context);
        editor.Editor.Actions.Providers.Should().Equal(own, next[0]);
        editor.Editor.Formatting.Providers.Should().Equal(ownTidy, nextTidy[0]);
    }

    /// <summary>The bulb stands for what the providers answer now, with the caret where it was.</summary>
    [Fact]
    public void OtherProviders_AnswerForTheBulb()
    {
        var screen = new Screen("total", new Offers(Writes("Fix", "sum")));
        screen.Click(0, 0);
        screen.Bulb.Should().NotBeNull();

        screen.Editor.ActionProviders = [new Offers(Writes("Other", "all"))];
        screen.Editor.Build(new ComponentContext(PhotonTheme.Instance));
        screen.Editor.Editor.Actions.Items.Select(action => action.Title).Should().Equal("Other");

        screen.Editor.ActionProviders = [];
        screen.Editor.Build(new ComponentContext(PhotonTheme.Instance));
        screen.Draw();
        screen.Bulb.Should().BeNull();
    }

    [Fact]
    public void AReadOnlyEditor_OffersNothing()
    {
        var offers = new Offers(Writes("Fix", "sum"));
        var screen = new Screen("total", offers);
        screen.Editor.ReadOnly = true;
        screen.Editor.Build(new ComponentContext(PhotonTheme.Instance));
        screen.Click(0, 0);
        screen.Bulb.Should().BeNull();
        screen.Ask().Should().BeFalse();
        offers.Asked.Should().Be(0);
    }
}
