using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Engine;
using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// A text entry of several lines on Photon (#2925): it draws its text wrapped to its width with its breaks, scrolls inside
/// its height to keep the caret in view, and its keys, a press, the selection, a composition and an input method all read the
/// line. It drew the first line alone, and Enter submitted it.
/// <para>
/// What is typed by a sequence of keys is held against the browser's in <see cref="TheSameKeysWriteTheSameTextTests"/>.
/// </para>
/// </summary>
public class EntryLinesTests
{
    private const float Width = 200;
    private const int Lines = 4;

    private static readonly IAppTheme Theme = PhotonTheme.Instance;
    private static readonly TypeStyle Style = Theme.Type(TypeRole.BodyL);
    private static readonly float LineHeight = Style.LineHeight;

    /// <summary>A field of four lines above one of a single line, on a page as wide as the field.</summary>
    private sealed class Page(string initial, int lines, bool obscure) : Primitives.StatefulComponent
    {
        public string Value = initial;
        public int Submitted;
        private int _lines = lines;

        public void GrowTo(int count) => SetState(() => _lines = count);

        public override VisualNode Build(ComponentContext context)
        {
            var column = new Column(gap: 0) { Width = SizeValue.Fill };
            column.Add(new TextEntry(Value, value => SetState(() => Value = value), label: "Note", obscure: obscure,
                placeholder: "Say something", onSubmit: () => Submitted++, lines: _lines));
            column.Add(new TextEntry("", _ => { }, label: "Below"));
            return column;
        }
    }

    private sealed class Clipboard : ITextClipboard
    {
        public string? Text { get; set; }

        public Task<string?> ReadAsync() => Task.FromResult(Text);

        public void Write(string text) => Text = text;
    }

    /// <summary>A page, its host and what the last frame drew.</summary>
    private sealed class Field
    {
        private readonly NamedLinesRasterizer _rasterizer = new();
        private double _now;

        public Field(string initial = "", int lines = Lines, bool obscure = false)
        {
            Page = new Page(initial, lines, obscure);
            Host = new PhotonHost(Page, Theme, TestSettings.Light, Width, 400)
            {
                TextRasterizer = _rasterizer,
                SmoothScroll = false,
                Clipboard = Copied,
            };
            Settle();
        }

        public Page Page { get; }

        public PhotonHost Host { get; }

        public Clipboard Copied { get; } = new();

        public DisplayList Frame { get; private set; } = null!;

        public Rect Bounds => Host.LastFrame!.TextRegions[0].Bounds;

        public string Value => Page.Value;

        public int Caret => Host.SelectionRange.Start + Host.SelectionRange.Length;

        /// <summary>Two frames: the second lands what the first one asked for.</summary>
        public void Settle()
        {
            for (var i = 0; i < 2; i++)
            {
                var builder = new DisplayListBuilder();
                Host.RenderFrame(builder, _now += 16);
                Frame = builder.Build();
            }
        }

        /// <summary>The lines drawn in the field, from its top.</summary>
        public (string Text, float Top)[] Drawn() =>
            [.. _rasterizer.Drawn(Frame).Where(line => line.At.Y < Bounds.Bottom).Select(line => (line.Text, line.At.Y - Bounds.Y))];

        /// <summary>The boxes filled with <paramref name="ink"/>, from the field's corner.</summary>
        public Rect[] Filled(Color ink)
        {
            var filled = new List<Rect>();
            foreach (var command in Frame.Commands)
                if (command.Kind == DrawCommandKind.FillRRect && command.Paint.Color == ink)
                    filled.Add(new Rect(command.Shape.Rect.X - Bounds.X, command.Shape.Rect.Y - Bounds.Y,
                        command.Shape.Rect.Width, command.Shape.Rect.Height));
            return [.. filled];
        }

        public Rect[] Selected() => Filled(Theme.Selection.Resolve(ThemeMode.Light, ContrastLevel.Standard));

        /// <summary>The caret as drawn, a bar two dp wide and a line tall.</summary>
        public Rect DrawnCaret() => Filled(Theme.TextPrimary.Resolve(ThemeMode.Light, ContrastLevel.Standard))
            .Single(bar => bar.Width == 2 && bar.Height == LineHeight);

        /// <summary>Presses the field at a distance from its corner, as <paramref name="kind"/>, and lifts.</summary>
        public void Press(float x, float y, PointerKind kind = PointerKind.Mouse)
        {
            Host.PressDown(Bounds.X + x, Bounds.Y + y, kind: kind);
            Host.PressUp(Bounds.X + x, Bounds.Y + y, kind);
            Settle();
        }

        public void Key(string key, KeyModifiers modifiers = KeyModifiers.None)
        {
            Host.KeyDown(key, modifiers).Should().BeTrue("the field takes {0}", key);
            Settle();
        }

        public void Type(string text)
        {
            foreach (var character in text) Host.TextInput(character.ToString());
            Settle();
        }

        /// <summary>Puts the caret at <paramref name="index"/>, from the start of the text.</summary>
        public void At(int index)
        {
            if (!Host.HasTextFocus) Press(1, 1);
            Host.KeyDown("Home", KeyModifiers.Command);
            for (var i = 0; i < index; i++) Host.KeyDown("ArrowRight", KeyModifiers.None);
            Settle();
            Caret.Should().Be(index);
        }
    }

    private static float Across(string text) =>
        ApproximateTextMeasurer.Instance.Measure(text, Style, TypeScale.None, float.PositiveInfinity, 1).Lines[0].Width;

    /// <summary>Six words of eight letters, two of which fit a line of the field.</summary>
    private const string Wrapped = "aaaaaaaa bbbbbbbb cccccccc dddddddd eeeeeeee ffffffff";

    [Fact]
    public void TheText_IsDrawnWrappedToTheWidth_WithItsBreaks()
    {
        var field = new Field("One\n\n" + Wrapped[..26]);

        field.Bounds.Height.Should().Be(Lines * LineHeight, "the field is as tall as its lines, whatever it holds");
        field.Drawn().Should().Equal(("One", 0f), ("aaaaaaaa bbbbbbbb ", 2 * LineHeight), ("cccccccc", 3 * LineHeight));
    }

    [Fact]
    public void ThePlaceholder_WrapsAsTheTextDoes()
    {
        var page = new TextEntry("", placeholder: Wrapped, lines: Lines);
        var rasterizer = new NamedLinesRasterizer();
        var host = new PhotonHost(page, Theme, TestSettings.Light, Width, 400) { TextRasterizer = rasterizer };
        var builder = new DisplayListBuilder();
        host.RenderFrame(builder);

        rasterizer.Drawn(builder.Build()).Select(line => line.Text)
            .Should().Equal("aaaaaaaa bbbbbbbb ", "cccccccc dddddddd ", "eeeeeeee ffffffff");
    }

    [Fact]
    public void Enter_WritesALine_AndSubmitsNothing()
    {
        var field = new Field();
        field.Press(1, 1);
        field.Type("One");
        field.Key("Enter");
        field.Type("two");

        field.Value.Should().Be("One\ntwo");
        field.Page.Submitted.Should().Be(0);
        field.Drawn().Should().Equal(("One", 0f), ("two", LineHeight));
    }

    [Fact]
    public void Enter_OnASelection_TakesItsPlace()
    {
        var field = new Field("One two");
        field.Press(1, 1);
        field.Key("a", KeyModifiers.Command);
        field.Key("Enter");

        field.Value.Should().Be("\n");
        field.Caret.Should().Be(1);
    }

    /// <summary>A Mac has both keys, and a browser there submits with either.</summary>
    [Theory]
    [InlineData(KeyModifiers.Command)]
    [InlineData(KeyModifiers.Control)]
    public void TheChord_Submits_AndWritesNothing(KeyModifiers chord)
    {
        var field = new Field("One");
        field.Press(1, 1);
        field.Key("Enter", chord);

        field.Page.Submitted.Should().Be(1);
        field.Value.Should().Be("One");
        field.Host.HasTextFocus.Should().BeTrue("a submit leaves the field where it is");
    }

    [Fact]
    public void InAFieldOfOneLine_EnterSubmits()
    {
        var field = new Field("One", lines: 1);
        field.Press(1, 1);
        field.Key("Enter");

        field.Page.Submitted.Should().Be(1);
        field.Value.Should().Be("One");
    }

    [Theory]
    [InlineData(Lines, "a\nb\nc\n")]
    [InlineData(1, "a b c ")]
    public void APaste_KeepsItsBreaks_WhereTheFieldHasLinesForThem(int lines, string written)
    {
        var field = new Field(lines: lines);
        field.Press(1, 1);
        field.Copied.Text = "a\r\nb\rc\n";
        field.Key("v", KeyModifiers.Command);

        field.Value.Should().Be(written);
    }

    /// <summary>A phone pastes into its own text view, which tells the host the text with the breaks the clipboard had.</summary>
    [Fact]
    public void APhonesPaste_WritesItsBreaksAsOne_AndKeepsTheCaretOnItsText()
    {
        var field = new Field("");
        field.Press(1, 1);
        field.Host.UpdateEditingValue(new TextEditingValue("a\r\nb\rc", 4, 4));
        field.Settle();

        field.Value.Should().Be("a\nb\nc");
        field.Caret.Should().Be(3, "it stood after the b");
    }

    [Fact]
    public void WhatIsCopied_KeepsItsBreaks()
    {
        var field = new Field("One\ntwo");
        field.Press(1, 1);
        field.Key("a", KeyModifiers.Command);
        field.Key("c", KeyModifiers.Command);

        field.Copied.Text.Should().Be("One\ntwo");
    }

    /// <summary>The caret stands on the line under the press, at the boundary of letters nearest to it.</summary>
    [Theory]
    [InlineData("aa", 0, 2)]
    [InlineData("bbb", 1, 8)]
    [InlineData("", 2, 10)]
    [InlineData("cccc", 3, 15)]
    [InlineData("cccccccccccc", 3, 17)]
    public void APress_PutsTheCaretOnTheLineAndTheColumnUnderIt(string before, int line, int index)
    {
        var field = new Field("aaaa\nbbbb\n\ncccccc");

        field.Press(Across(before) + 1, (line + 0.5f) * LineHeight);

        field.Caret.Should().Be(index);
        field.DrawnCaret().Y.Should().Be(line * LineHeight);
    }

    [Fact]
    public void APressUnderTheLastLine_IsOnTheLastLine()
    {
        var field = new Field("aaaa\nbbbb");

        field.Press(Across("bb") + 1, 3.5f * LineHeight);

        field.Caret.Should().Be(7);
    }

    /// <summary>The end of a wrapped line and the start of the next are one index: the press says which it is.</summary>
    [Fact]
    public void APressPastTheEndOfAWrappedLine_StandsAtItsEnd()
    {
        var field = new Field(Wrapped);

        field.Press(Width - 1, 0.5f * LineHeight);
        field.Caret.Should().Be(18);
        field.DrawnCaret().Y.Should().Be(0);

        field.Press(0, 1.5f * LineHeight);
        field.Caret.Should().Be(18);
        field.DrawnCaret().Should().Be(new Rect(0, LineHeight, 2, LineHeight));
    }

    [Fact]
    public void TheArrows_MoveByLine_AndKeepTheirColumn()
    {
        var field = new Field("aaaaaa\nbb\ncccccc");
        field.At(5);

        field.Key("ArrowDown");
        field.Caret.Should().Be(9, "the second line is shorter, and the caret stands at its end");
        field.Key("ArrowDown");
        field.Caret.Should().Be(15, "the third has the column the walk began in");
        field.Key("ArrowUp");
        field.Key("ArrowUp");
        field.Caret.Should().Be(5);

        field.Key("ArrowDown");
        field.Key("ArrowLeft");
        field.Key("ArrowDown");
        field.Caret.Should().Be(11, "a step along the line begins another column");
    }

    [Fact]
    public void TheArrows_PastTheFirstAndTheLastLine_LeadToTheEndsOfTheText()
    {
        var field = new Field("aaaa\nbbbb");
        field.At(2);

        field.Key("ArrowUp");
        field.Caret.Should().Be(0);
        field.At(7);
        field.Key("ArrowDown");
        field.Caret.Should().Be(9);
    }

    [Fact]
    public void TheArrows_WalkTheLinesAWrapMade()
    {
        var field = new Field(Wrapped);
        field.At(3);

        field.Key("ArrowDown");
        field.Caret.Should().Be(21);
        field.Key("ArrowDown", KeyModifiers.Shift);
        field.Host.SelectionRange.Should().Be((21, 18));
        field.Key("ArrowUp");
        field.Caret.Should().Be(3, "a selection is left by its start, on the way up");
    }

    [Fact]
    public void HomeAndEnd_GoToTheEndsOfTheLine_AndWithTheChordOfTheText()
    {
        var field = new Field("aaaa\nbbbb\ncccc");
        field.At(7);

        field.Key("Home");
        field.Caret.Should().Be(5);
        field.Key("End");
        field.Caret.Should().Be(9);
        field.Key("Home", KeyModifiers.Shift);
        field.Host.SelectionRange.Should().Be((5, 4));
        field.Key("End", KeyModifiers.Command);
        field.Caret.Should().Be(14);
        field.Key("Home", KeyModifiers.Command);
        field.Caret.Should().Be(0);
    }

    [Fact]
    public void End_OnAWrappedLine_StaysOnIt()
    {
        var field = new Field(Wrapped);
        field.At(20);

        field.Key("End");
        field.Caret.Should().Be(36);
        field.DrawnCaret().Y.Should().Be(LineHeight, "the index is the next line's start too");
        field.Key("End");
        field.Caret.Should().Be(36, "a second one goes no further");
        field.Key("Home");
        field.Caret.Should().Be(18);
        field.Key("ArrowRight");
        field.Key("ArrowLeft");
        field.DrawnCaret().Y.Should().Be(LineHeight);
    }

    /// <summary>A key that arrives before the frame which shows the one before it finds the lines as they are by then.</summary>
    [Fact]
    public void KeysThatArriveTogether_ReadTheLinesTheyMade()
    {
        var field = new Field();
        field.Press(1, 1);
        field.Host.TextInput("aaaa");
        field.Host.KeyDown("Enter");
        field.Host.TextInput("bb");
        field.Host.KeyDown("ArrowUp");
        field.Host.TextInput("x");
        field.Host.KeyDown("End");
        field.Host.TextInput("y");
        field.Settle();

        field.Value.Should().Be("aaxaay\nbb");
    }

    [Fact]
    public void WhatIsTypedPastTheLines_Scrolls_AndTheCaretStaysInView()
    {
        var field = new Field();
        field.Press(1, 1);
        field.Type("a\nb\nc\nd\ne\nf");

        field.Drawn().Should().Equal(("c", 0f), ("d", LineHeight), ("e", 2 * LineHeight), ("f", 3 * LineHeight));
        field.DrawnCaret().Y.Should().Be(3 * LineHeight);
        field.Key("ArrowUp");
        field.Drawn()[0].Should().Be(("c", 0f), "the line above is in view already, and nothing scrolls");
        for (var i = 0; i < 4; i++) field.Key("ArrowUp");
        field.Drawn()[0].Should().Be(("a", 0f));
        field.DrawnCaret().Y.Should().Be(0);
    }

    [Fact]
    public void WhatIsTakenOut_BringsTheTextBackDown()
    {
        var field = new Field("a\nb\nc\nd\ne\nf");
        field.Press(1, 1);
        field.Key("End", KeyModifiers.Command);
        for (var i = 0; i < 6; i++) field.Key("Backspace");

        field.Value.Should().Be("a\nb\nc");
        field.Drawn().Should().Equal(("a", 0f), ("b", LineHeight), ("c", 2 * LineHeight));
    }

    /// <summary>The wheel takes the text away from the caret, and a frame that moved nothing leaves it there.</summary>
    [Fact]
    public void TheWheel_ScrollsTheField_AndTypingBringsTheCaretBack()
    {
        var field = new Field("a\nb\nc\nd\ne\nf");
        field.At(0);

        field.Host.ScrollBy(10, 10, 0, 2 * LineHeight, stepped: false).Should().BeTrue();
        field.Settle();
        field.Drawn()[0].Should().Be(("c", 0f));
        field.Settle();
        field.Drawn()[0].Should().Be(("c", 0f), "nothing moved the caret");

        field.Type("x");
        field.Drawn()[0].Should().Be(("xa", 0f));
    }

    [Fact]
    public void APress_InAScrolledField_IsOnTheLineItShows()
    {
        var field = new Field("a\nb\nc\nd\ne\nf");
        field.Host.ScrollBy(10, 10, 0, 2 * LineHeight, stepped: false);
        field.Settle();

        field.Press(Width - 1, 1.5f * LineHeight);

        field.Caret.Should().Be(7, "the second line shown is the fourth");
        field.Drawn()[0].Should().Be(("c", 0f), "the line pressed is in view, and nothing scrolls");
    }

    /// <summary>A field drawn past its lines is cut at its edges: what it scrolled away is not over the page.</summary>
    [Fact]
    public void AScrolledField_DrawsNothingOutsideItself()
    {
        var field = new Field("a\nb\nc\nd\ne\nf");
        field.Host.ScrollBy(10, 10, 0, 1.5f * LineHeight, stepped: false);
        field.Settle();

        field.Drawn().Select(line => line.Text).Should().Equal("b", "c", "d", "e", "f");
        var textures = 0;
        foreach (var command in field.Frame.Commands)
        {
            if (command.Kind != DrawCommandKind.Texture || command.Shape.Rect.Y >= field.Bounds.Bottom) continue;
            textures++;
            command.Clip.Should().NotBeNull();
            command.Clip!.Value.Rect.Y.Should().BeGreaterThanOrEqualTo(field.Bounds.Y);
            command.Clip!.Value.Rect.Bottom.Should().BeLessThanOrEqualTo(field.Bounds.Bottom);
        }
        textures.Should().Be(5);
    }

    [Fact]
    public void TheSelection_IsDrawnOnEachLineItCovers()
    {
        var field = new Field("aaaa\n\nbbbb");
        field.At(2);
        for (var i = 0; i < 6; i++) field.Host.KeyDown("ArrowRight", KeyModifiers.Shift);
        field.Settle();

        var bands = field.Selected();
        bands.Should().HaveCount(3);
        bands[0].X.Should().BeApproximately(Across("aa"), 1f);
        bands[0].Right.Should().BeApproximately(Across("aaaa") + LineHeight / 4, 1f, "the break is selected, and shows");
        bands[1].Should().Be(new Rect(0, LineHeight, LineHeight / 4, LineHeight), "an empty line shows its break");
        bands[2].X.Should().Be(0);
        bands[2].Y.Should().Be(2 * LineHeight);
        bands[2].Right.Should().BeApproximately(Across("bb"), 1f, "the last line is selected up to the caret");
    }

    /// <summary>A mouse draws the selection over the lines as it moves.</summary>
    [Fact]
    public void ADrag_SelectsAcrossTheLines()
    {
        var field = new Field("aaaa\nbbbb\ncccc");
        var at = field.Bounds;
        field.Host.PressDown(at.X + Across("aa") + 1, at.Y + 0.5f * LineHeight);
        field.Host.PointerMove(at.X + Across("ccc") + 1, at.Y + 2.5f * LineHeight);
        field.Settle();
        field.Host.PressUp(at.X + Across("ccc") + 1, at.Y + 2.5f * LineHeight);

        field.Host.SelectionRange.Should().Be((2, 11));
    }

    [Fact]
    public void AComposition_IsUnderlinedOnEachLineItCovers_AndTheCaretStandsAfterIt()
    {
        var field = new Field("aaaaaaaa ");
        field.Press(1, 1);
        field.Key("End");
        field.Host.SetMarkedText("bbbbbbbb cccccccc");
        field.Settle();

        field.Drawn().Should().Equal(("aaaaaaaa bbbbbbbb ", 0f), ("cccccccc", LineHeight));
        var underlines = field.Filled(Theme.TextPrimary.Resolve(ThemeMode.Light, ContrastLevel.Standard))
            .Where(line => line.Height <= 2 && line.Width > 2).ToArray();
        underlines.Should().HaveCount(2);
        underlines[0].X.Should().BeApproximately(Across("aaaaaaaa "), 1f);
        underlines[0].Y.Should().Be(LineHeight - 2);
        underlines[1].X.Should().Be(0);
        underlines[1].Y.Should().Be(2 * LineHeight - 2);
        underlines[1].Width.Should().BeApproximately(Across("cccccccc"), 1f);
        field.DrawnCaret().Y.Should().Be(LineHeight);
        field.Host.CaretRect()!.Value.Y.Should().Be(field.Bounds.Y + LineHeight);
    }

    [Fact]
    public void AnInputMethod_OpensAtTheCaretsOwnLine()
    {
        var field = new Field("aaaa\nbbbb\ncccc\ndddd\neeee\nffff");
        field.At(7);

        var caret = field.Host.CaretRect()!.Value;
        caret.Y.Should().Be(field.Bounds.Y + LineHeight);
        caret.X.Should().BeApproximately(field.Bounds.X + Across("bb"), 1f);
        caret.Height.Should().Be(LineHeight);

        field.Key("End", KeyModifiers.Command);
        field.Host.CaretRect()!.Value.Y.Should().Be(field.Bounds.Y + 3 * LineHeight, "the field scrolled to its last line");
    }

    [Fact]
    public void AScreenReader_IsToldTheValueWithItsBreaks()
    {
        var field = new Field("One\n\ntwo");

        field.Host.Semantics().First(node => node.Role == SemanticRole.TextField).Value.Should().Be("One\n\ntwo");
    }

    /// <summary>A field that hides what is typed has no lines to show: its dots stand for every letter, on one line.</summary>
    [Fact]
    public void AFieldThatHidesItsText_StaysOnOneLine()
    {
        var field = new Field("ab\ncd", obscure: true);

        field.Drawn().Should().Equal(("•••••", 0f));
    }

    // ---- a finger --------------------------------------------------------------------------------

    /// <summary>A finger that moves scrolls the text under it, and the keyboard stays where it was.</summary>
    [Fact]
    public void AFingerThatMoves_ScrollsTheField_AndOpensNoKeyboard()
    {
        var field = new Field("a\nb\nc\nd\ne\nf");
        var at = field.Bounds;

        field.Host.PressDown(at.X + 20, at.Y + 3 * LineHeight, kind: PointerKind.Touch);
        for (var y = 0f; y <= 3 * LineHeight; y += 6)
        {
            field.Host.PointerMove(at.X + 20, at.Y + 3 * LineHeight - y, PointerKind.Touch);
            field.Settle();
        }
        field.Host.PressUp(at.X + 20, at.Y, PointerKind.Touch);
        field.Settle();

        field.Host.HasTextFocus.Should().BeFalse();
        field.Drawn()[^1].Text.Should().Be("f", "the finger took the text to its end");
    }

    [Fact]
    public void AFingersTap_PutsTheCaretUnderIt_WhenItLifts()
    {
        var field = new Field("aaaa\nbbbb");
        var at = field.Bounds;

        field.Host.PressDown(at.X + Across("bb") + 1, at.Y + 1.5f * LineHeight, kind: PointerKind.Touch);
        field.Settle();
        field.Host.HasTextFocus.Should().BeFalse("the finger may be there to scroll");
        field.Host.PressUp(at.X + Across("bb") + 1, at.Y + 1.5f * LineHeight, PointerKind.Touch);
        field.Settle();

        field.Host.HasTextFocus.Should().BeTrue();
        field.Caret.Should().Be(7);
    }

    /// <summary>Across a text with nothing to scroll, and lifted far away with no move told in between: neither is a tap.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void AFingerThatSlides_IsNoTap(bool moves)
    {
        var field = new Field("aaaa\nbbbb");
        var at = field.Bounds;

        field.Host.PressDown(at.X + 5, at.Y + 5, kind: PointerKind.Touch);
        // There and back again, or away without a word.
        if (moves) field.Host.PointerMove(at.X + 60, at.Y + 5, PointerKind.Touch);
        field.Host.PressUp(at.X + (moves ? 5 : 60), at.Y + 5, PointerKind.Touch);
        field.Settle();

        field.Host.HasTextFocus.Should().BeFalse();
    }

    /// <summary>
    /// Gboard ends its composition once a finger lifts, and says again what the field holds. Nothing moved by it: a text the
    /// finger scrolled stays where it was left, and a caret at the end of a wrapped line stays on that line.
    /// </summary>
    [Fact]
    public void AKeyboardThatRepeatsTheState_MovesNothing()
    {
        var field = new Field("a\nb\nc\nd\ne\nf");
        field.At(11);
        field.Host.ScrollBy(10, 10, 0, -2 * LineHeight, stepped: false).Should().BeTrue();
        field.Settle();
        field.Drawn()[0].Text.Should().Be("a");

        field.Host.UpdateEditingValue(field.Host.EditingValue!.Value);
        field.Settle();
        field.Drawn()[0].Text.Should().Be("a", "the keyboard changed nothing");

        field.Host.UpdateEditingValue(new TextEditingValue("a\nb\nc\nd\ne\nfg", 12, 12));
        field.Settle();
        field.Drawn()[^1].Text.Should().Be("fg", "and what it writes is shown");

        var wrapped = new Field(Wrapped);
        wrapped.At(20);
        wrapped.Key("End");
        wrapped.Host.UpdateEditingValue(wrapped.Host.EditingValue!.Value);
        wrapped.Settle();
        wrapped.DrawnCaret().Y.Should().Be(LineHeight, "End took it to the end of this line");
    }

    /// <summary>A keyboard with an action key beside its Enter: the key submits, whatever Enter means.</summary>
    [Fact]
    public void APhonesActionKey_SubmitsAFieldOfSeveralLines()
    {
        var field = new Field("One");
        field.Press(1, 1);
        var session = new TextInputSession(field.Host);
        session.Poll();

        session.Submit().Should().BeTrue();
        field.Settle();

        field.Page.Submitted.Should().Be(1);
        field.Value.Should().Be("One");
        field.Host.HasTextFocus.Should().BeFalse();
    }

    /// <summary>A keyboard attached to a phone edits a field in the platform's own text view, which has the text and not
    /// Photon's lines: the keys that walk them are the host's, and only where several are drawn. One that hides what is
    /// typed draws one.</summary>
    [Theory]
    [InlineData(Lines, false, true)]
    [InlineData(1, false, false)]
    [InlineData(Lines, true, false)]
    public void TheKeysThatWalkTheLines_AreTheHosts_WhereTheFieldHasSeveral(int lines, bool obscure, bool walks)
    {
        var field = new Field("One", lines, obscure);
        var session = new TextInputSession(field.Host);
        session.Poll();
        session.WalksLines("ArrowUp").Should().BeFalse("nothing is being edited");
        field.Press(1, 1);
        session.Poll();

        new[] { "ArrowUp", "ArrowDown", "Home", "End" }.Should().OnlyContain(key => session.WalksLines(key) == walks);
        new[] { "ArrowLeft", "Enter", "Backspace", null }.Should().OnlyContain(key => !session.WalksLines(key));
    }

    /// <summary>A field given more lines while somebody types in it: the keyboard's Done becomes an Enter, so the keyboard
    /// is told of the field again.</summary>
    [Fact]
    public void AFieldThatGrowsToSeveralLines_StartsTheKeyboardOver()
    {
        var field = new Field("One", lines: 1);
        field.Press(1, 1);
        var session = new TextInputSession(field.Host);
        session.Poll();

        field.Page.GrowTo(Lines);
        field.Settle();

        session.Poll().Should().Be(TextInputChange.Retargeted);
        session.Poll().Should().Be(TextInputChange.None);
    }

    // ---- the page around it ----------------------------------------------------------------------

    /// <summary>A field taller than what the keyboard leaves of the page: the page shows the line being typed.</summary>
    [Fact]
    public void APage_ScrollsToTheLineBeingTyped()
    {
        var value = "a\nb\nc\nd\ne\nf\ng\nh\ni\nj";
        var column = new Column(gap: 0) { Width = SizeValue.Fill };
        column.Add(new TextEntry(value, _ => { }, lines: 10));
        var host = new PhotonHost(new ScrollView(column), Theme, TestSettings.Light, Width, 4 * LineHeight)
        {
            SmoothScroll = false,
        };
        host.RenderFrame(new DisplayListBuilder());
        host.PressDown(5, 5);
        host.PressUp(5, 5);
        host.KeyDown("End", KeyModifiers.Command);
        for (var i = 0; i < 3; i++) host.RenderFrame(new DisplayListBuilder(), 16 * (i + 1));

        var caret = host.CaretRect()!.Value;
        caret.Bottom.Should().BeLessThanOrEqualTo(4 * LineHeight + 0.5f);
        caret.Y.Should().BeGreaterThanOrEqualTo(0);
    }

    /// <summary>The same field on a page nothing scrolls: the screen the host lifts above a phone's keyboard is lifted to the
    /// line being typed, and back to the field's first where the caret goes there.</summary>
    [Fact]
    public void AScreenLiftedByTheKeyboard_ShowsTheLineBeingTyped()
    {
        var room = 4 * LineHeight;
        var column = new Column(gap: 0) { Width = SizeValue.Fill };
        column.Add(new TextEntry("a\nb\nc\nd\ne\nf\ng\nh\ni\nj", _ => { }, lines: 10));
        var host = new PhotonHost(column, Theme, TestSettings.Light, Width, 12 * LineHeight);
        var time = 0;
        host.RenderFrame(new DisplayListBuilder());
        host.PressDown(5, 5, kind: PointerKind.Touch);
        host.PressUp(5, 5, PointerKind.Touch);
        host.ViewInsets = new EdgeInsets(0, 0, 0, 8 * LineHeight);

        CaretAfter("End").Bottom.Should().BeLessThanOrEqualTo(room + 0.5f, "the last line is above the keyboard");
        CaretAfter("Home").Y.Should().BeGreaterThanOrEqualTo(-0.5f, "the first line is on the screen");

        Rect CaretAfter(string key)
        {
            host.KeyDown(key, KeyModifiers.Command);
            for (var i = 0; i < 3; i++) host.RenderFrame(new DisplayListBuilder(), time += 16);
            return host.CaretRect()!.Value;
        }
    }
}
