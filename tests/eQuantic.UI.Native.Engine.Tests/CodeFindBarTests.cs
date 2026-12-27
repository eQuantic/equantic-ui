using eQuantic.UI.Code;
using eQuantic.UI.Components;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;
using FluentAssertions;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// The find bar on Photon, driven as a person drives it (#1120): the keys in the code and in the bar's fields, in both
/// keyboard traditions, what is typed, and what the bar says and offers a screen reader after each.
/// </summary>
[Collection(ProcessDispatcherCollection.Name)]
public class CodeFindBarTests : IDisposable
{
    private readonly IUiDispatcher? _outer = UiDispatcher.Current;

    public CodeFindBarTests() => UiDispatcher.Current = null;

    public void Dispose() => UiDispatcher.Current = _outer;

    private const KeyModifiers None = KeyModifiers.None;
    private const KeyModifiers Shift = KeyModifiers.Shift;
    private const KeyModifiers Command = KeyModifiers.Command;
    private const KeyModifiers Alt = KeyModifiers.Alt;

    /// <summary>An editor in a window with the keyboard in its code, and what it told the app.</summary>
    private sealed class Screen
    {
        public Screen(string text, KeyboardConvention convention, float width = 700, bool readOnly = false,
            IReadOnlyList<CodeKeyBinding>? keys = null)
        {
            Editor = new CodeEditor(text, "csharp")
            {
                ShowLineNumbers = false,
                ReadOnly = readOnly,
                KeyBindings = keys ?? [],
                OnSelectionChanged = Told.Add,
                OnChanged = Changes.Add,
            };
            // What the editor asks once a step rests, the places of the name at the caret and the regions of an edited
            // text, is asked and drawn within that step, and not into the next one on a slow machine.
            Editor.Editor.Occurrences.Delay = TimeSpan.Zero;
            Editor.Editor.Folding.Delay = TimeSpan.Zero;
            Host = new PhotonHost(Editor, PhotonTheme.Instance, TestSettings.Light, width, 400)
            {
                TextRasterizer = new FixedWidthRasterizer(),
                KeyboardConvention = convention,
            };
            Frame = Draw();
            FocusCode();
            Told.Clear();
        }

        public CodeEditor Editor { get; }

        public PhotonHost Host { get; }

        public RealizeResult Frame { get; private set; }

        public List<CodeRange> Told { get; } = [];

        public List<string> Changes { get; } = [];

        public CodeFind Find => Editor.Editor.Find;

        public string Text => Editor.Editor.Document.Text;

        public string Selected => Editor.Editor.Document.TextIn(Editor.Editor.Selection);

        public string Selection => $"{Editor.Editor.Selection.Start.Line}:{Editor.Editor.Selection.Start.Column}-"
            + $"{Editor.Editor.Selection.End.Line}:{Editor.Editor.Selection.End.Column}";

        /// <summary>The name of the field the keyboard is in, or "code" in the code.</summary>
        public string Keyboard => Host.Semantics()
            .Where(node => node.Id == Host.FocusedId && node.Role == SemanticRole.TextField)
            .Select(node => node.Label).FirstOrDefault() ?? "code";

        private float _now;

        /// <summary>The next frame, over a second after the last: a live region says one thing a second.</summary>
        public RealizeResult Draw() => Frame = Host.RenderFrame(new DisplayListBuilder(), _now += 1100);

        public void FocusCode()
        {
            var region = Frame.CodeRegions.Single();
            // The top left corner, clear of the bar: the caret goes to the document's start.
            Host.PressDown(region.Bounds.X + 4, region.Bounds.Y + 4);
            Host.PressUp(region.Bounds.X + 4, region.Bounds.Y + 4);
            Draw();
        }

        public bool Press(string key, KeyModifiers modifiers = None)
        {
            var claimed = Host.KeyDown(key, modifiers);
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

        public void Click(string label, SemanticRole role = SemanticRole.Button)
        {
            var at = Node(label, role).Bounds;
            Host.PressDown(at.X + at.Width / 2, at.Y + at.Height / 2);
            Host.PressUp(at.X + at.Width / 2, at.Y + at.Height / 2);
            Draw();
        }

        public SemanticNode Node(string label, SemanticRole role = SemanticRole.Button) =>
            Host.Semantics().Single(node => node.Label == label && node.Role == role);

        public SemanticNode Field(string label) => Node(label, SemanticRole.TextField);

        public bool Offers(string label) => Host.Semantics().Any(node => node.Label == label);

        public bool Says(string text) => Drawn<Text>(Frame.Root).Any(said => said.Content == text);

        /// <summary>Where the text <paramref name="content"/> is drawn.</summary>
        public Rect Placed(string content)
        {
            static IEnumerable<LayoutNode> Every(LayoutNode node) => node.Children.SelectMany(Every).Prepend(node);
            return Every(Frame.Root).Single(node => node.Source is Text said && said.Content == content).Bounds;
        }

        /// <summary>The state the choice named <paramref name="label"/> declares: Photon's semantics drop it (#2624).</summary>
        public bool? IsOn(string label) => Drawn<Pressable>(Frame.Root).Single(choice => choice.Label == label).Selected;

        private static IEnumerable<T> Drawn<T>(LayoutNode node) where T : VisualNode
        {
            if (node.Source is T match) yield return match;
            foreach (var child in node.Children)
                foreach (var found in Drawn<T>(child)) yield return found;
        }
    }

    [Theory]
    [InlineData(KeyboardConvention.Apple)]
    [InlineData(KeyboardConvention.Standard)]
    public void TypingFinds_AndEnterWalks(KeyboardConvention convention)
    {
        var screen = new Screen("one two one\ntwo one", convention);

        screen.Press("f", Command).Should().BeTrue();
        screen.Type("one");
        screen.Says("? of 3").Should().BeTrue("the matches are counted before one is chosen");

        screen.Press("Enter");
        screen.Selection.Should().Be("0:0-0:3");
        screen.Says("1 of 3").Should().BeTrue();
        screen.Press("Enter");
        screen.Press("F3");
        screen.Selection.Should().Be("1:4-1:7");
        screen.Press("Enter", Shift);
        screen.Selection.Should().Be("0:8-0:11");
        screen.Press("F3", Shift);
        screen.Selection.Should().Be("0:0-0:3");
        screen.Told.Should().HaveCount(5, "the app is told of every step, as it is told of a key's");
        screen.Text.Should().Be("one two one\ntwo one", "nothing typed in the bar reached the code");

        screen.Type("x");
        screen.Says("No results").Should().BeTrue();
    }

    /// <summary>The chords a Mac has and nothing else does, and the other way round: in the code and in the field.</summary>
    [Fact]
    public void EachTradition_AnswersItsOwnChords()
    {
        foreach (var inField in new[] { false, true })
        {
            var mac = new Screen("one One", KeyboardConvention.Apple);
            var other = new Screen("one One", KeyboardConvention.Standard);
            foreach (var screen in new[] { mac, other })
            {
                screen.Press("f", Command);
                screen.Type("one");
                if (!inField) screen.FocusCode();
            }

            mac.Press("c", Alt | Command).Should().BeTrue();
            mac.Find.Search.MatchCase.Should().BeTrue($"in the field: {inField}");
            mac.Press("w", Alt | Command).Should().BeTrue();
            mac.Press("r", Alt | Command).Should().BeTrue();
            mac.Find.Search.Should().Be(new CodeSearch("one", true, true, true));
            mac.Press("c", Alt).Should().BeFalse("⌥C types a letter on a Mac");
            mac.Press("g", Command).Should().BeTrue();
            mac.Selection.Should().Be("0:0-0:3");
            mac.Press("g", Command | Shift).Should().BeTrue();

            other.Press("c", Alt).Should().BeTrue();
            other.Press("w", Alt).Should().BeTrue();
            other.Press("r", Alt).Should().BeTrue();
            other.Find.Search.Should().Be(new CodeSearch("one", true, true, true), $"in the field: {inField}");
            other.Press("c", Alt | Command);
            other.Find.Search.MatchCase.Should().BeTrue("Ctrl+Alt+C is no chord of this tradition");
        }
    }

    [Theory]
    [InlineData(KeyboardConvention.Apple)]
    [InlineData(KeyboardConvention.Standard)]
    public void ReplacingByKeys(KeyboardConvention convention)
    {
        var apple = convention == KeyboardConvention.Apple;
        var screen = new Screen("a.Name b.Name c.Name", convention);

        screen.Press(apple ? "f" : "h", apple ? Alt | Command : Command).Should().BeTrue();
        screen.Keyboard.Should().Be("Find");
        screen.Press("r", apple ? Alt | Command : Alt);
        screen.Type(@"(\w).Name");
        screen.Click("Replace", SemanticRole.TextField);
        screen.Type("N($1)");
        screen.Press("Enter");
        screen.Text.Should().Be("a.Name b.Name c.Name", "the first press shows what will change");
        screen.Press("Enter");
        screen.Text.Should().Be("N(a) b.Name c.Name");
        screen.Selected.Should().Be("b.Name");
        screen.Changes.Should().Equal("N(a) b.Name c.Name");

        screen.Press("Enter", apple ? Command : Alt | Command).Should().BeTrue();
        screen.Text.Should().Be("N(a) N(b) N(c)");
        screen.Says("No results").Should().BeTrue();
    }

    [Fact]
    public void TheButtonsDoWhatTheKeysDo()
    {
        var screen = new Screen("one One one", KeyboardConvention.Standard);
        screen.Press("f", Command);
        screen.Type("one");

        screen.Click("Next match");
        screen.Click("Match case");
        screen.Says("1 of 2").Should().BeTrue();
        screen.Click("Next match");
        screen.Selection.Should().Be("0:8-0:11");
        screen.Click("Previous match");
        screen.Selection.Should().Be("0:0-0:3");
        screen.Offers("Replace all").Should().BeFalse();
        screen.Click("Show or hide the replacement");
        screen.Click("Replace all");
        screen.Text.Should().Be(" One ");
        screen.Click("Close find bar");
        screen.Offers("Find").Should().BeFalse();
    }

    /// <summary>⌘F with the bar open and the keyboard back in the code gives the field the keyboard again, its text
    /// selected: what is typed next takes its place.</summary>
    [Fact]
    public void FindAgain_GoesBackToTheField()
    {
        var screen = new Screen("one two", KeyboardConvention.Standard);
        screen.Press("f", Command);
        screen.Type("one");
        screen.FocusCode();
        screen.Keyboard.Should().Be("code");

        screen.Press("f", Command).Should().BeTrue();

        screen.Keyboard.Should().Be("Find");
        screen.Type("two");
        screen.Find.Search.Text.Should().Be("two");
        screen.Text.Should().Be("one two");
    }

    [Fact]
    public void Escape_GivesTheCodeTheKeyboard_WithTheMatchSelected()
    {
        var screen = new Screen("one two", KeyboardConvention.Standard);
        screen.Press("f", Command);
        screen.Type("two");
        screen.Press("Enter");

        screen.Press("Escape").Should().BeTrue();

        screen.Offers("Find").Should().BeFalse();
        screen.Type("2");
        screen.Text.Should().Be("one 2");
    }

    /// <summary>What a screen reader is told: a choice is a button that says whether it is on, the count is announced
    /// as it changes, and a pattern that does not parse says why, on its field and out loud.</summary>
    [Fact]
    public void AScreenReaderHearsTheBar()
    {
        var screen = new Screen("one One (", KeyboardConvention.Standard);
        screen.Press("f", Command);
        screen.IsOn("Match case").Should().Be(false, "a choice says it is off, where a button that chooses nothing says nothing");
        screen.Type("one");
        screen.Host.TakeAnnouncements();

        screen.Press("c", Alt);
        screen.IsOn("Match case").Should().Be(true);
        screen.Host.TakeAnnouncements().Select(said => said.Text).Should().Equal("? of 1");

        screen.Press("r", Alt);
        screen.Type("(");
        var field = screen.Field("Find");
        field.Invalid.Should().BeTrue();
        field.Description.Should().Contain("Not enough )'s");
        screen.Says(field.Description!).Should().BeTrue();
        screen.Host.TakeAnnouncements().Select(said => said.Text).Should().Contain("No results").And.Contain(field.Description!);
    }

    [Fact]
    public void AReadOnlyEditor_OffersNoReplacement()
    {
        var screen = new Screen("one", KeyboardConvention.Standard, readOnly: true);

        screen.Press("h", Command).Should().BeFalse();
        screen.Press("f", Command).Should().BeTrue();

        screen.Offers("Find").Should().BeTrue();
        screen.Offers("Show or hide the replacement").Should().BeFalse();
    }

    /// <summary>A command an app binds to a key of its own answers it in the field as in the code, and the default the
    /// app took away answers in neither.</summary>
    [Fact]
    public void AnAppsBindings_AreTheBarsToo()
    {
        var screen = new Screen("one two", KeyboardConvention.Standard, keys:
        [
            new CodeKeyBinding(new KeyChord("F6", None), CodeCommand.ToggleFindRegex),
            new CodeKeyBinding(new KeyChord("r", Alt), CodeCommand.None),
        ]);
        screen.Press("f", Command);

        screen.Press("F6").Should().BeTrue();
        screen.Find.Search.IsRegex.Should().BeTrue();
        screen.Press("r", Alt);
        screen.Find.Search.IsRegex.Should().BeTrue("Alt+R is the app's to answer now");
        screen.FocusCode();
        screen.Press("F6").Should().BeTrue();
        screen.Find.Search.IsRegex.Should().BeFalse();
    }

    /// <summary>In an editor too narrow for one row the choices stand under the field, and the bar stays inside the
    /// editor.</summary>
    [Theory]
    [InlineData(300)]
    [InlineData(320)]
    [InlineData(340)]
    [InlineData(700)]
    public void TheBarFitsItsEditor(float width)
    {
        var screen = new Screen("one two", KeyboardConvention.Standard, width);
        screen.Press("h", Command);

        var find = screen.Field("Find").Bounds;
        foreach (var label in new[] { "Find", "Show or hide the replacement", "Match case", "Regular expression",
            "Close find bar", "Replace all" })
        {
            var bounds = label == "Find" ? find : screen.Node(label).Bounds;
            bounds.X.Should().BeGreaterThanOrEqualTo(0, label);
            bounds.Right.Should().BeLessThanOrEqualTo(width, label);
        }
        (screen.Node("Match case").Bounds.Y > find.Bottom).Should().Be(width < 480);
    }

    /// <summary>What is wrong with a pattern is a sentence, longer than a narrow editor is wide: it wraps in the bar
    /// and the bar stays inside the editor.</summary>
    [Theory]
    [InlineData(300)]
    [InlineData(340)]
    [InlineData(700)]
    public void WhatIsWrongWithAPattern_StaysInsideTheEditor(float width)
    {
        var screen = new Screen("one two", KeyboardConvention.Standard, width);
        screen.Press("f", Command);
        screen.Press("r", Alt);
        screen.Type("(one|two|three|four|five");
        screen.Find.Error.Should().NotBeNull();

        var said = screen.Placed(screen.Find.Error!);
        said.X.Should().BeGreaterThanOrEqualTo(0);
        said.Right.Should().BeLessThanOrEqualTo(width);
        foreach (var label in new[] { "Match case", "Regular expression", "Close find bar" })
        {
            screen.Node(label).Bounds.X.Should().BeGreaterThanOrEqualTo(0, label);
            screen.Node(label).Bounds.Right.Should().BeLessThanOrEqualTo(width, label);
        }
    }

    /// <summary>An app's own search marks the code while the bar is closed or empty, and the bar's takes its place while
    /// it looks for something.</summary>
    [Fact]
    public void TheAppsSearch_YieldsToTheBars()
    {
        var context = new ComponentContext(PhotonTheme.Instance);
        var editor = new CodeEditor("one two one", "csharp") { MatchBrackets = false, Search = new CodeSearch("one") };
        int Marked() => All<CodeBlock>(editor.Build(context)).Single().Decorations.Count;

        Marked().Should().Be(2);
        editor.Editor.Find.Open();
        Marked().Should().Be(2, "the bar looks for nothing yet");
        editor.Editor.Find.Search = new CodeSearch("two");
        Marked().Should().Be(1);
        editor.Editor.Find.Close();
        Marked().Should().Be(2);
    }

    /// <summary>
    /// What an app's own menu does to the find, with no key and no control of the bar: each is drawn, and the app hears
    /// of the selection and of the text as it hears of a key's.
    /// </summary>
    [Fact]
    public void WhatAnAppsMenuDoes_IsDrawnAndTold()
    {
        var screen = new Screen("one two one", KeyboardConvention.Apple);
        screen.Find.Search = new CodeSearch("one");
        screen.Find.Replacement = "six";
        screen.Draw();

        void Does(string what, Func<bool> run, string text, int told, int changed)
        {
            screen.Told.Clear();
            screen.Changes.Clear();
            screen.Host.NeedsRender.Should().BeFalse($"nothing is owed before {what}");
            run().Should().BeTrue(what);
            screen.Host.NeedsRender.Should().BeTrue($"{what} is drawn");
            screen.Draw();
            screen.Text.Should().Be(text, what);
            screen.Told.Should().HaveCount(told, what);
            screen.Changes.Should().Equal(changed == 0 ? [] : [text], what);
        }

        Does("the next", screen.Find.Next, "one two one", told: 1, changed: 0);
        Does("the one before", screen.Find.Previous, "one two one", told: 1, changed: 0);
        Does("a replacement", screen.Find.Replace, "one two six", told: 1, changed: 1);
        Does("every match selected", screen.Find.SelectAll, "one two six", told: 0, changed: 0);
        // "six" stands where "one" did, so the selection over it is where it was.
        Does("every replacement", screen.Find.ReplaceAll, "six two six", told: 0, changed: 1);
    }

    /// <summary>
    /// A diff's sides are editors with no find bar, so the find's keys are not theirs: ⌘F goes on to the browser's own
    /// find, or to the app's. Every controller answered them, and the key opened a bar nobody drew.
    /// </summary>
    [Theory]
    [InlineData(KeyboardConvention.Apple)]
    [InlineData(KeyboardConvention.Standard)]
    public void ADiff_LeavesTheFindsKeysToWhateverIsAroundIt(KeyboardConvention convention)
    {
        var app = 0;
        var diff = new CodeDiff("one two one", "one two one", "plaintext");
        var host = new PhotonHost(new Shortcut(diff, new KeyChord("f", Command), () => app++), PhotonTheme.Instance,
            TestSettings.Light, 700, 400)
        {
            TextRasterizer = new FixedWidthRasterizer(),
            KeyboardConvention = convention,
        };
        var frame = host.RenderFrame(new DisplayListBuilder(), 0);
        var region = frame.CodeRegions.Single(r => ReferenceEquals(r.Surface.Model, diff.Editor));
        host.PressDown(region.Bounds.X + 60, region.Bounds.Y + 6);
        host.PressUp(region.Bounds.X + 60, region.Bounds.Y + 6);
        host.RenderFrame(new DisplayListBuilder(), 1100);
        host.CodeTarget!.Model.Should().BeSameAs(diff.Editor);
        diff.Editor.Selection = new CodeRange(new CodePosition(0, 0), new CodePosition(0, 3));

        host.KeyDown("f", Command).Should().BeTrue();
        app.Should().Be(1);
        foreach (var (key, modifiers) in new[] { ("F3", None), ("F3", Shift), ("h", Command), ("f", Alt | Command), ("Enter", Alt) })
            diff.Editor.HandleKey(key, modifiers, convention, null).Should().BeFalse($"{modifiers} {key}");
        diff.Editor.HandleKey("f", Command, convention, null).Should().BeFalse();
        diff.Editor.Find.IsOpen.Should().BeFalse();
        diff.Editor.Selection.Focus.Column.Should().Be(3, "nothing moved the selection");
    }

    private static IEnumerable<T> All<T>(VisualNode node) where T : VisualNode
    {
        if (node is T match) yield return match;
        IEnumerable<VisualNode> children = node switch
        {
            FlexNode flex => flex.Children,
            Stack stack => stack.Children,
            Box box => box.Child is { } child ? [child] : [],
            Anchored anchored => [anchored.Anchor, anchored.Panel],
            CodeSurface surface => [surface.Child],
            SingleChildNode single => [single.Child],
            InheritedComponent inherited => [inherited.Child],
            _ => [],
        };
        foreach (var child in children)
            foreach (var found in All<T>(child)) yield return found;
    }
}
