using eQuantic.UI.Code;
using eQuantic.UI.Components;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Engine;
using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// What a finger does to the text of a field on Photon (#3432): held still or touched twice it takes a word, what it took has
/// a handle at each end and a menu of the platform's, and a finger that moves is there to scroll. On a phone with no keyboard
/// attached there was no way to select, copy or paste: a field of one line selected by dragging, as under a mouse, and nothing
/// was offered for what it had.
/// </summary>
public class TouchSelectionTests
{
    private const float Width = 200;
    private static readonly IAppTheme Theme = PhotonTheme.Instance;
    private static readonly TypeStyle Style = Theme.Type(TypeRole.BodyL);
    private static readonly float LineHeight = Style.LineHeight;

    /// <summary>What stands on the page, a field under a line of its own, and room under it to scroll through.</summary>
    private sealed class Page : Primitives.StatefulComponent
    {
        public string Value = "";
        public int Lines = 1;
        public bool Obscure, ReadOnly, Refuses;
        public Func<TextEntry, VisualNode> Around = entry => entry;
        public readonly List<string> Changes = [];
        public int Pressed;

        public void BuildAgain() => SetState(() => { });

        public override VisualNode Build(ComponentContext context)
        {
            var column = new Column(gap: 0) { Width = SizeValue.Fill };
            column.Add(new Box(new BoxStyle { Height = 60 }));
            column.Add(Around(new TextEntry(Value, Refuses ? null : value => SetState(() =>
            {
                Changes.Add(value);
                Value = value;
            }), label: "Note", obscure: Obscure, lines: Lines, readOnly: ReadOnly)));
            column.Add(new Button("Send", Variant.Secondary, onPressed: () => Pressed++));
            column.Add(new Box(new BoxStyle { Height = 900 }));
            return new ScrollView(column) { Height = SizeValue.Fill };
        }
    }

    private sealed class Clipboard : ITextClipboard
    {
        public string? Text { get; set; }

        public Task<string?> ReadAsync() => Task.FromResult(Text);

        public void Write(string text) => Text = text;
    }

    /// <summary>A recognizer that waits for the pointer to lift, and has it when nothing else took it.</summary>
    private sealed class Tapped : GestureRecognizer
    {
        private bool _won, _up;

        public Action? OnTap { get; set; }

        protected override void AddAllowedPointer(PointerEvent down) => (_won, _up) = (false, false);

        public override void AcceptGesture(int pointer)
        {
            _won = true;
            if (_up) OnTap?.Invoke();
        }

        protected override void HandleEvent(PointerEvent ev)
        {
            _up = ev.Phase == PointerPhase.Up;
            if (_up && _won) OnTap?.Invoke();
        }
    }

    /// <summary>A recognizer that asks for the pointer once it moves, as one that pans does.</summary>
    private sealed class Moved : GestureRecognizer
    {
        public Action? OnMoved { get; set; }

        protected override void AddAllowedPointer(PointerEvent down)
        {
        }

        public override void AcceptGesture(int pointer) => OnMoved?.Invoke();

        protected override void HandleEvent(PointerEvent ev)
        {
            if (ev.Phase == PointerPhase.Move) Resolve(GestureDisposition.Accepted);
        }
    }

    /// <summary>A phone with the page on it, and one finger.</summary>
    private sealed class Phone
    {
        private readonly NamedLinesRasterizer _rasterizer = new();
        private double _now = 1000;

        public Phone(string text = "", Action<Page>? with = null, KeyboardConvention convention = KeyboardConvention.Apple)
        {
            Page = new Page { Value = text };
            with?.Invoke(Page);
            Host = new PhotonHost(Page, Theme, TestSettings.Light, Width, 400)
            {
                TextRasterizer = _rasterizer,
                SmoothScroll = false,
                Clipboard = Copied,
                ClipboardHoldsText = () => Copied.Text is { Length: > 0 },
                KeyboardConvention = convention,
            };
            Session = new TextInputSession(Host);
            Frames(2);
        }

        public Page Page { get; }

        public PhotonHost Host { get; }

        public TextInputSession Session { get; }

        public Clipboard Copied { get; } = new();

        public DisplayList Drawn { get; private set; } = null!;

        public Rect Bounds => Host.LastFrame!.TextRegions[0].Bounds;

        public string Selected => Page.Value[Host.Selection.Start..Host.Selection.End];

        /// <summary>Where the page has scrolled to: the line over the field is 60 high.</summary>
        public float Scrolled => 60 - Bounds.Y;

        /// <summary>Draws <paramref name="count"/> frames of a display at 60 Hz.</summary>
        public void Frames(int count)
        {
            for (var i = 0; i < count; i++)
            {
                var builder = new DisplayListBuilder();
                Host.RenderFrame(builder, _now += 16);
                Drawn = builder.Build();
            }
        }

        /// <summary>The middle of a character of the field, on its line, from the corner of the field.</summary>
        public Point On(int index, string? line = null, int row = 0)
        {
            var text = line ?? (Page.Obscure ? new string('•', Page.Value.Length) : Page.Value);
            return new Point((Across(text[..index]) + Across(text[..(index + 1)])) / 2, (row + 0.5f) * LineHeight);
        }

        public Point InWindow(Point at) => new(Bounds.X + at.X, Bounds.Y + at.Y);

        public void Down(Point at, int clicks = 1) => Host.PressDown(at.X, at.Y, clicks, kind: PointerKind.Touch);

        public void Move(Point to)
        {
            Host.PointerMove(to.X, to.Y, PointerKind.Touch);
            Frames(1);
        }

        public void Up(Point at)
        {
            Host.PressUp(at.X, at.Y, PointerKind.Touch);
            Frames(3);
        }

        public void Tap(Point at, int clicks = 1)
        {
            Down(at, clicks);
            Frames(1);
            Up(at);
        }

        /// <summary>A finger that stays for longer than a hold and has not lifted.</summary>
        public void Hold(Point at)
        {
            Down(at);
            Frames((int)(ContextTarget.HoldMs / 16) + 3);
        }

        public void HoldAndLift(Point at)
        {
            Hold(at);
            Up(at);
        }

        /// <summary>Drags a finger from one point to another, in steps a display sees.</summary>
        public void Drag(Point from, Point to, int steps = 8)
        {
            Down(from);
            Frames(1);
            for (var i = 1; i <= steps; i++)
                Move(new Point(from.X + (to.X - from.X) * i / steps, from.Y + (to.Y - from.Y) * i / steps));
        }

        /// <summary>What was drawn in the colour of the handles.</summary>
        public Rect[] Handles()
        {
            var ink = Theme.FocusRing.Resolve(ThemeMode.Light, ContrastLevel.Standard);
            var drawn = new List<Rect>();
            foreach (var command in Drawn.Commands)
                if (command.Kind == DrawCommandKind.FillRRect && command.Paint.Color == ink) drawn.Add(command.Shape.Rect);
            return [.. drawn];
        }

        /// <summary>The middle of the ball at the start or at the end of what is selected, on a phone of Apple's.</summary>
        public Point Ball(bool end)
        {
            var balls = Handles().Where(shape => shape.Width == shape.Height).OrderBy(ball => ball.Y).ThenBy(ball => ball.X).ToArray();
            balls.Should().HaveCount(2);
            return (end ? balls[1] : balls[0]).Center;
        }

        /// <summary>Where the field's text was drawn, for the line that holds <paramref name="words"/>.</summary>
        public float LeftOf(string words) => _rasterizer.Drawn(Drawn).Single(line => line.Text == words).At.X - Bounds.X;
    }

    private static float Across(string text) => text.Length == 0 ? 0
        : ApproximateTextMeasurer.Instance.Measure(text, Style, TestSettings.Light.TypeScale, float.PositiveInfinity, 1).Lines[0].Width;

    // ---- Taking a word ---------------------------------------------------------------------------

    [Fact]
    public void AFingerHeldOnAWord_TakesIt_AndTheMenuOpensAsItLifts()
    {
        var phone = new Phone("send it today");
        var at = phone.InWindow(phone.On(6));

        phone.Hold(at);

        phone.Selected.Should().Be("it");
        phone.Host.TextMenu.Should().BeNull("the finger is still there");

        phone.Up(at);

        phone.Selected.Should().Be("it");
        phone.Host.TextMenu!.Value.Commands.Should().Be(TextCommands.Cut | TextCommands.Copy | TextCommands.SelectAll);
    }

    [Fact]
    public void AFingerThatLiftsBeforeTheHold_PutsTheCaretThere_AndTakesNothing()
    {
        var phone = new Phone("send it today");

        phone.Tap(phone.InWindow(phone.On(6)));

        phone.Host.HasSelection.Should().BeFalse();
        phone.Host.CaretIndex.Should().BeInRange(6, 7);
        phone.Host.TextMenu.Should().BeNull();
    }

    /// <summary>The hold is due by the frame clock, so a shell that draws only when it is asked to still sees it.</summary>
    [Fact]
    public void AHold_AsksForItsOwnFrame()
    {
        var phone = new Phone("send it today");
        phone.Down(phone.InWindow(phone.On(6)));
        phone.Host.NeedsRender.Should().BeTrue("the hold counts from a frame");
        phone.Frames(2);

        phone.Host.IsFrameDue(1000 + 32 + ContextTarget.HoldMs - 100).Should().BeFalse();
        phone.Host.IsFrameDue(1000 + 64 + ContextTarget.HoldMs).Should().BeTrue();
    }

    [Theory]
    [InlineData(2, "it")]
    [InlineData(3, "send it today")]
    public void QuickTouches_TakeTheWord_OrTheWholeText(int clicks, string taken)
    {
        var phone = new Phone("send it today");
        var at = phone.InWindow(phone.On(6));

        for (var i = 1; i <= clicks; i++) phone.Tap(at, i);

        phone.Selected.Should().Be(taken);
        phone.Host.TextMenu.Should().NotBeNull();
    }

    /// <summary>A platform counts the touches by where and when they land, and knows nothing of the fields.</summary>
    [Fact]
    public void AQuickTouchOnAnotherField_IsTheFirstThere()
    {
        var phone = new Phone("send it today", page => page.Around = entry => new Column(gap: 0)
        {
            entry, new TextEntry("the one below", _ => { }, label: "Below"),
        });
        var below = phone.Host.LastFrame!.TextRegions[1].Bounds;

        phone.Tap(phone.InWindow(phone.On(6)));
        phone.Tap(new Point(below.X + Across("the o"), below.Y + 5), clicks: 2);

        phone.Host.TextTarget!.Label.Should().Be("Below");
        phone.Host.HasSelection.Should().BeFalse();
    }

    /// <summary>What a finger did before the touch that a platform counts as the second, and it was no tap.</summary>
    public enum Before
    {
        Scrolled, LiftedFarAway, Held, MovedAnEnd, WasTakenAway,
    }

    /// <summary>A platform counts the touches by where and when they land, and not by what they did: one that stops a scroll is the
    /// second it counted there.</summary>
    [Theory]
    [InlineData(Before.Scrolled)]
    [InlineData(Before.LiftedFarAway)]
    [InlineData(Before.Held)]
    [InlineData(Before.MovedAnEnd)]
    [InlineData(Before.WasTakenAway)]
    public void ATouchAfterOneThatWasNoTap_IsTheFirst(Before before)
    {
        var phone = new Phone("send it today");
        var at = phone.InWindow(phone.On(1));
        var away = at with { Y = at.Y - 30 };
        switch (before)
        {
            case Before.Scrolled:
                phone.Drag(at, away);
                phone.Up(away);
                break;
            case Before.LiftedFarAway:
                phone.Down(at);
                phone.Up(away);
                break;
            case Before.Held:
                phone.HoldAndLift(at);
                break;
            case Before.MovedAnEnd:
                phone.HoldAndLift(at);
                var ball = phone.Ball(end: true);
                phone.Drag(ball, ball with { X = ball.X + 16 });
                phone.Up(ball with { X = ball.X + 16 });
                break;
            case Before.WasTakenAway:
                phone.Tap(at with { Y = 300 });
                phone.Down(at);
                phone.Host.PointerCancel(PointerKind.Touch);
                phone.Frames(1);
                break;
        }

        // Where the page left the field, in case it moved, and far from every handle.
        var word = phone.InWindow(phone.On(11));
        phone.Tap(word, clicks: 2);
        phone.Host.HasSelection.Should().BeFalse();

        phone.Tap(word, clicks: 3);
        phone.Selected.Should().Be("today", "it is the second tap");
    }

    /// <summary>The field that was under the finger as the scroll began is not what the next touch is on.</summary>
    [Fact]
    public void ATouchRightAfterAScroll_IsOnWhatStandsThere()
    {
        var phone = new Phone("send it today");
        var at = phone.InWindow(phone.On(6));
        phone.Drag(at, at with { Y = at.Y - 30 });
        phone.Up(at with { Y = at.Y - 30 });

        phone.Tap(at, clicks: 2);

        phone.Page.Pressed.Should().Be(1, "the button is there now");
        phone.Host.TextTarget.Should().BeNull();
    }

    /// <summary>A code editor takes the word of a second touch too, and reads the same count.</summary>
    [Fact]
    public void ATouchOnCodeAfterASwipe_TakesNoWord_AndTwoTapsDo()
    {
        var code = new CodeEditorController("send it today");
        var phone = new Phone(with: page => page.Around = entry => new Column(gap: 0)
        {
            entry, new CodeSurface(new Box(new BoxStyle { Height = 100 }), code),
        });
        var box = phone.Host.LastFrame!.CodeRegions[0].Bounds;
        var line = new Point(box.X + 5, box.Y + 5);
        phone.Down(line);
        phone.Up(line with { Y = line.Y - 60 });

        phone.Tap(line, clicks: 2);
        code.Selection.IsEmpty.Should().BeTrue();

        phone.Tap(line, clicks: 3);
        code.Selection.Should().Be(new CodeRange(new CodePosition(0, 0), new CodePosition(0, 4)));
    }

    /// <summary>The drop under the caret has a finger's room around it, and the word it is under is touched twice through
    /// that.</summary>
    [Fact]
    public void AWordUnderTheDropOfTheCaret_IsTakenByTwoQuickTouches()
    {
        var phone = new Phone("send it today", convention: KeyboardConvention.Standard);
        var at = phone.InWindow(phone.On(6) with { Y = LineHeight - 6 });
        phone.Tap(at);
        phone.Handles().Should().ContainSingle();

        phone.Tap(at);
        phone.Tap(at, clicks: 2);

        phone.Selected.Should().Be("it");
    }

    [Fact]
    public void AFingerThatHeldAWord_AndMovesOn_TakesTheWordsItPasses()
    {
        var phone = new Phone("send it today");
        phone.Hold(phone.InWindow(phone.On(6)));

        phone.Move(phone.InWindow(phone.On(9)));
        phone.Selected.Should().Be("it today");

        phone.Move(phone.InWindow(phone.On(2)));
        phone.Selected.Should().Be("send it");
    }

    [Fact]
    public void AHeldEmoji_IsTakenWhole()
    {
        var phone = new Phone("a 👩‍🚀 b");

        phone.HoldAndLift(phone.InWindow(new Point(Across("a 👩") - 1, LineHeight / 2)));

        phone.Selected.Should().Be("👩‍🚀");
    }

    /// <summary>An emoji may end in the mark a letter may have, and one of a digit starts with it.</summary>
    [Theory]
    [InlineData("\u2764\uFE0Flove", 4, "love")]
    [InlineData("\u2764\uFE0Flove", 0, "\u2764\uFE0F")]
    [InlineData("love\u2764\uFE0F", 1, "love")]
    [InlineData("love\u2764\uFE0F", 5, "\u2764\uFE0F")]
    [InlineData("1\uFE0F\u20E3", 0, "1\uFE0F\u20E3")]
    public void AWordBesideAnEmoji_IsTakenWithoutAPartOfIt(string text, int at, string taken)
    {
        var phone = new Phone(text);

        phone.HoldAndLift(phone.InWindow(phone.On(at)));

        phone.Selected.Should().Be(taken);
    }

    /// <summary>An emoji in a field that hides what it holds is two dots, and an end never stands between them.</summary>
    [Fact]
    public void AnEndInAnObscuredField_NeverFallsInsideAnEmoji()
    {
        var phone = new Phone("pass😀word", page => page.Obscure = true);
        phone.HoldAndLift(phone.InWindow(phone.On(1)));
        var ball = phone.Ball(end: true);
        var across = Across("•");

        phone.Drag(ball, ball with { X = ball.X - 5 * across });

        phone.Host.Selection.Start.Should().Be(0);
        phone.Host.Selection.End.Should().BeOneOf(4, 6);
    }

    /// <summary>The words of a password would say where they end, so the whole of it is taken.</summary>
    [Fact]
    public void AHoldOnAnObscuredField_TakesTheWholeText()
    {
        var phone = new Phone("my secret", page => page.Obscure = true);

        phone.HoldAndLift(phone.InWindow(phone.On(1)));

        phone.Selected.Should().Be("my secret");
    }

    // ---- What it shares the finger with ----------------------------------------------------------

    [Theory]
    [InlineData(1)]
    [InlineData(4)]
    public void AFingerThatMovesBeforeTheHold_ScrollsThePage_AndTakesNothing(int lines)
    {
        var phone = new Phone("send it today", page => page.Lines = lines);
        var landed = phone.InWindow(phone.On(6));

        phone.Drag(landed, landed with { Y = landed.Y - 50 });
        phone.Frames(40);
        phone.Up(landed with { Y = landed.Y - 50 });

        phone.Scrolled.Should().BeGreaterThan(20);
        phone.Host.HasTextFocus.Should().BeFalse("the finger was there to scroll");
    }

    /// <summary>A tap never leaves the caret between the two code units of a character, wherever on it the finger was.</summary>
    [Fact]
    public void ATap_LeavesTheCaretBesideAnEmoji_AndNeverInsideIt()
    {
        var stood = new HashSet<int>();
        for (var x = 1f; x < Across("a😀b"); x += 1.5f)
        {
            var phone = new Phone("a😀b");
            phone.Tap(phone.InWindow(new Point(x, LineHeight / 2)));
            stood.Add(phone.Host.CaretIndex);
        }

        stood.Should().BeEquivalentTo([0, 1, 3, 4]);
    }

    /// <summary>Once the word is taken the page stays where it is: the finger selects.</summary>
    [Fact]
    public void AFingerThatHeldAWord_ScrollsNoPage()
    {
        var phone = new Phone("send it today");
        var at = phone.InWindow(phone.On(6));
        phone.Hold(at);

        phone.Move(at with { Y = at.Y - 60 });

        phone.Scrolled.Should().Be(0);
    }

    [Fact]
    public void AButtonOverAField_KeepsTheFingerHeldOnIt()
    {
        var pressed = 0;
        var phone = new Phone("send it today", page => page.Around = entry =>
        {
            var stack = new Stack { Width = SizeValue.Fill };
            stack.Add(entry);
            stack.Add(new Positioned(new Pressable(new Box(new BoxStyle { Width = 40, Height = 20 }), () => pressed++),
                top: 0f, start: 0f));
            return stack;
        });

        phone.HoldAndLift(phone.InWindow(new Point(10, 10)));

        pressed.Should().Be(1);
        phone.Host.HasTextFocus.Should().BeFalse();
    }

    /// <summary>A field in something a hold opens a menu of: the text is what is under the finger.</summary>
    [Fact]
    public void AHoldOnAFieldInsideAContextTarget_TakesTheWord()
    {
        var asked = 0;
        var phone = new Phone("send it today", page => page.Around = entry => new ContextTarget(entry, _ => asked++));

        phone.HoldAndLift(phone.InWindow(phone.On(6)));

        phone.Selected.Should().Be("it");
        asked.Should().Be(0);
    }

    /// <summary>A hold that took a word has the finger, so what pans around the field asks for it in vain.</summary>
    [Fact]
    public void AFingerThatHeldAWord_IsNotTakenByADetectorThatPans()
    {
        var pans = 0;
        var phone = new Phone("The quick brown fox", page => page.Around = entry => new RawGestureDetector(entry,
            [new GestureRecognizerFactoryWithHandlers<Moved>(() => new Moved(), pan => pan.OnMoved = () => pans++)]));

        phone.Hold(phone.InWindow(phone.On(12)));
        phone.Move(phone.InWindow(phone.On(14)));
        phone.Move(phone.InWindow(phone.On(17)));

        pans.Should().Be(0);
        phone.Selected.Should().Be("brown fox");
    }

    /// <summary>A hold that took a word has the finger: when it lifts, that is no tap for what stands around the field.</summary>
    [Fact]
    public void AHoldThatTookAWord_IsNoTapForADetectorAroundTheField()
    {
        var taps = 0;
        var phone = new Phone("send it today", page => page.Around = entry => new RawGestureDetector(entry,
            [new GestureRecognizerFactoryWithHandlers<Tapped>(() => new Tapped(), tap => tap.OnTap = () => taps++)]));

        phone.HoldAndLift(phone.InWindow(phone.On(6)));

        phone.Selected.Should().Be("it");
        taps.Should().Be(0);
    }

    /// <summary>What the app hears around the field goes on hearing a tap, as it did, and as it does in a browser.</summary>
    [Fact]
    public void ATapOnAField_IsStillHeardByADetectorAroundIt()
    {
        var taps = 0;
        var phone = new Phone("send it today", page => page.Around = entry => new RawGestureDetector(entry,
            [new GestureRecognizerFactoryWithHandlers<Tapped>(() => new Tapped(), tap => tap.OnTap = () => taps++)]));

        phone.Tap(phone.InWindow(phone.On(6)));

        taps.Should().Be(1);
        phone.Host.HasTextFocus.Should().BeTrue();
    }

    // ---- The handles -----------------------------------------------------------------------------

    [Fact]
    public void OnApplesPhone_ABallStandsOverTheStart_AndAnotherUnderTheEnd()
    {
        var phone = new Phone("send it today");
        phone.HoldAndLift(phone.InWindow(phone.On(6)));
        var line = phone.InWindow(Point.Zero);

        var (start, end) = (phone.Ball(end: false), phone.Ball(end: true));

        start.X.Should().BeApproximately(line.X + Across("send "), 1.5f);
        start.Y.Should().BeLessThan(line.Y);
        end.X.Should().BeApproximately(line.X + Across("send it"), 1.5f);
        end.Y.Should().BeGreaterThan(line.Y + LineHeight);
    }

    [Fact]
    public void OnAnotherPhone_ADropHangsUnderEachEnd_AndOneUnderTheCaret()
    {
        var phone = new Phone("send it today", convention: KeyboardConvention.Standard);
        phone.HoldAndLift(phone.InWindow(phone.On(6)));
        var line = phone.InWindow(Point.Zero);

        phone.Handles().Should().HaveCount(2).And.OnlyContain(drop => MathF.Abs(drop.Y - (line.Y + LineHeight)) < 0.5f);
        phone.Handles()[0].Right.Should().BeApproximately(line.X + Across("send "), 1.5f);
        phone.Handles()[1].X.Should().BeApproximately(line.X + Across("send it"), 1.5f);

        phone.Frames(30);
        phone.Tap(phone.InWindow(phone.On(11)));

        phone.Host.HasSelection.Should().BeFalse();
        phone.Handles().Should().ContainSingle();
    }

    [Fact]
    public void AMouse_LeavesNoHandles()
    {
        var phone = new Phone("send it today");
        var at = phone.InWindow(phone.On(6));

        phone.Host.PressDown(at.X, at.Y, 2);
        phone.Host.PressUp(at.X, at.Y);
        phone.Frames(3);

        phone.Selected.Should().Be("it");
        phone.Handles().Should().BeEmpty();
        phone.Host.TextMenu.Should().BeNull();
    }

    /// <summary>A mouse on an Android tablet puts the drop under the caret away, though the caret stays where it was.</summary>
    [Fact]
    public void AMouseWhereAFingerPutTheCaret_PutsItsHandleAway()
    {
        var phone = new Phone("send it today", convention: KeyboardConvention.Standard);
        var at = phone.InWindow(phone.On(6));
        phone.Tap(at);
        phone.Handles().Should().ContainSingle();
        var caret = phone.Host.CaretIndex;

        phone.Host.PressDown(at.X, at.Y);
        phone.Host.PressUp(at.X, at.Y);
        phone.Frames(3);

        phone.Host.CaretIndex.Should().Be(caret);
        phone.Handles().Should().BeEmpty();
    }

    [Fact]
    public void AHandleUnderAPanel_IsNotDrawn_AndItsMenuIsNotShown()
    {
        var open = false;
        var phone = new Phone("send it today", page => page.Around = entry => new Anchored(entry,
            new Box(new BoxStyle { Width = 180, Height = 120, Background = Theme.Surface }), at: Point.Zero, open: open));
        phone.HoldAndLift(phone.InWindow(phone.On(6)));
        phone.Ball(end: true);
        phone.Host.TextMenu.Should().NotBeNull();

        open = true;
        phone.Page.BuildAgain();
        phone.Frames(3);

        phone.Selected.Should().Be("it");
        phone.Handles().Should().BeEmpty();
        phone.Host.TextMenu.Should().BeNull();
    }

    /// <summary>A drop hangs over what is under its field: two quick touches on it are two touches on it.</summary>
    [Fact]
    public void TwoQuickTouchesOnADropOverAButton_PressNoButton()
    {
        var phone = new Phone("send it today", convention: KeyboardConvention.Standard);
        phone.Tap(phone.InWindow(phone.On(6)));
        var drop = phone.Handles().Single();
        // Turned on its corner, it is drawn by its own transform.
        var at = new Point(phone.Host.CaretRect()!.Value.Center.X, phone.Bounds.Bottom + 14);
        drop.Height.Should().Be(22);

        phone.Tap(at);
        phone.Tap(at, 2);

        phone.Page.Pressed.Should().Be(0);
        phone.Host.HasTextFocus.Should().BeTrue();
    }

    /// <summary>What a finger may miss a handle by is not taken from the button beside it.</summary>
    [Fact]
    public void AButtonBesideAHandle_KeepsItsPress()
    {
        var phone = new Phone("send it today");
        phone.HoldAndLift(phone.InWindow(phone.On(6)));
        var ball = phone.Ball(end: true);

        phone.Tap(new Point(ball.X + 16, phone.Bounds.Bottom + 9));

        phone.Page.Pressed.Should().Be(1);
    }

    /// <summary>Nor from the field below, which the handles of the one above hang over.</summary>
    [Theory]
    [InlineData(KeyboardConvention.Apple)]
    [InlineData(KeyboardConvention.Standard)]
    public void AFieldBesideAHandle_IsEditedByATapOnIt(KeyboardConvention convention)
    {
        var phone = new Phone("send it today", page => page.Around = entry => new Column(gap: 0)
        {
            entry, new TextEntry("the one below", _ => { }, label: "Below"),
        }, convention);
        phone.HoldAndLift(phone.InWindow(phone.On(6)));
        var edge = phone.Handles().Max(handle => handle.X + handle.Width);

        phone.Tap(new Point(edge + 6, phone.Bounds.Bottom + 9));

        phone.Host.TextTarget!.Label.Should().Be("Below");
        phone.Host.HasSelection.Should().BeFalse();
    }

    [Fact]
    public void TheEndIsMovedByItsHandle_AndStopsOneCharacterFromTheStart()
    {
        var phone = new Phone("send it today");
        phone.HoldAndLift(phone.InWindow(phone.On(6)));
        var ball = phone.Ball(end: true);

        phone.Drag(ball, ball with { X = ball.X + Across("send it to") - Across("send it") });
        phone.Selected.Should().Be("it to");
        phone.Host.TextMenu.Should().BeNull("a finger is on the handle");

        phone.Move(ball with { X = ball.X - 90 });
        phone.Selected.Should().Be("i");

        phone.Up(ball with { X = ball.X - 90 });
        phone.Host.TextMenu.Should().NotBeNull();
    }

    [Fact]
    public void TheStartIsMovedByItsHandle_AndStopsOneCharacterFromTheEnd()
    {
        var phone = new Phone("send it today");
        phone.HoldAndLift(phone.InWindow(phone.On(6)));
        var ball = phone.Ball(end: false);

        phone.Drag(ball, ball with { X = ball.X - Across("send ") + Across("se") });
        phone.Selected.Should().Be("nd it");

        phone.Move(ball with { X = ball.X + 90 });
        phone.Selected.Should().Be("t");
    }

    /// <summary>Its line, and not the ball that hangs under it, is what the finger moves over the text.</summary>
    [Fact]
    public void AnEndIsMovedToTheLineAbove_ByTheLineItIsOn()
    {
        var phone = new Phone("one two\nsix ten\nfar out", page => page.Lines = 4);
        phone.HoldAndLift(phone.InWindow(phone.On(1, "six ten", 1)));
        phone.Selected.Should().Be("six");
        var ball = phone.Ball(end: true);

        phone.Drag(ball, ball with { Y = ball.Y + LineHeight });
        phone.Selected.Should().Be("six ten\nfar");

        phone.Move(ball);
        phone.Selected.Should().Be("six");
    }

    /// <summary>The spaces at the end of a wrapped line hang past its edge, and the end that stands after them is at that edge, as
    /// the caret is.</summary>
    [Fact]
    public void AnEndAfterSpacesPastTheEdge_HasItsHandleAtTheEdge()
    {
        var phone = new Phone("send it" + new string(' ', 60), page => page.Lines = 4);
        phone.HoldAndLift(phone.InWindow(phone.On(1, "send it")));
        phone.Host.RunTextCommand(TextCommands.SelectAll);
        phone.Frames(3);
        var ball = phone.Ball(end: true);
        ball.X.Should().BeApproximately(phone.Bounds.Right, 2);

        phone.Drag(ball, ball with { X = phone.InWindow(phone.On(5, "send it")).X });

        phone.Selected.Should().Be("send ");
    }

    /// <summary>A finger that lands on the caret takes it along, on every phone.</summary>
    [Fact]
    public void TheCaretIsMovedWithTheFinger()
    {
        var phone = new Phone("send it today");
        phone.Tap(phone.InWindow(phone.On(1)));
        phone.Frames(30);
        var caret = phone.Host.CaretRect()!.Value.Center;

        phone.Drag(caret, caret with { X = caret.X + 40 });

        phone.Host.HasSelection.Should().BeFalse();
        phone.Host.CaretRect()!.Value.Center.X.Should().BeApproximately(caret.X + 40, 5);
    }

    /// <summary>A field of one line has nothing under its caret, so that finger scrolls the page.</summary>
    [Fact]
    public void DownFromTheCaretOfAFieldOfOneLine_ThePageScrolls()
    {
        var phone = new Phone("send it today");
        phone.Tap(phone.InWindow(phone.On(6)));
        phone.Frames(30);
        var caret = phone.Host.CaretRect()!.Value.Center;
        var stood = phone.Host.CaretIndex;

        phone.Drag(caret, caret with { Y = caret.Y - 50 });

        phone.Scrolled.Should().BeGreaterThan(20);
        phone.Host.CaretIndex.Should().Be(stood);
    }

    // ---- Past the edge ---------------------------------------------------------------------------

    [Fact]
    public void AnEndHeldPastTheBottom_ScrollsTheLines_AndTakesThem()
    {
        var text = string.Join('\n', Enumerable.Range(10, 20).Select(line => $"line {line}"));
        var phone = new Phone(text, page => page.Lines = 3);
        phone.HoldAndLift(phone.InWindow(phone.On(6, "line 10")));
        phone.Selected.Should().Be("10");
        var ball = phone.Ball(end: true);

        phone.Drag(ball, ball with { Y = ball.Y + 4 * LineHeight });
        phone.Frames(30);
        var after = phone.Host.Selection.End;
        after.Should().BeGreaterThan(text.IndexOf("line 13", StringComparison.Ordinal), "the lines went on under a finger that was still");

        phone.Frames(400);
        phone.Selected.Should().EndWith("line 29");
        phone.Host.Selection.Start.Should().Be(5);
    }

    [Fact]
    public void AnEndHeldPastTheEdgeOfALongLine_SlidesIt_AndTakesTheRest()
    {
        const string text = "the quick brown fox jumps over the lazy dog and rests";
        var phone = new Phone(text);
        phone.HoldAndLift(phone.InWindow(phone.On(5)));
        phone.Selected.Should().Be("quick");
        var ball = phone.Ball(end: true);

        phone.Drag(ball, ball with { X = Width + 30 });
        phone.Frames(200);

        phone.Selected.Should().Be(text[4..]);
        phone.LeftOf(text).Should().BeLessThan(-100);
    }

    /// <summary>The line slid by the caret alone, so one step back from its end moved the text and not the caret.</summary>
    [Fact]
    public void ALineLongerThanItsField_StaysWhileTheCaretMovesInsideIt()
    {
        const string text = "the quick brown fox jumps over the lazy dog";
        var phone = new Phone(text);
        phone.Tap(phone.InWindow(phone.On(3)));
        phone.Host.KeyDown("End");
        phone.Frames(2);
        var slid = phone.LeftOf(text);
        var caret = phone.Host.CaretRect()!.Value.X;

        for (var i = 0; i < 4; i++) phone.Host.KeyDown("ArrowLeft");
        phone.Frames(2);

        phone.LeftOf(text).Should().Be(slid);
        phone.Host.CaretRect()!.Value.X.Should().BeApproximately(caret - (Across(text) - Across(text[..^4])), 1.5f);
    }

    /// <summary>A press on a line that slid lands on what is drawn there, and not on what was before it slid.</summary>
    [Fact]
    public void ATapOnALineThatSlid_LandsOnTheCharacterDrawnThere()
    {
        const string text = "the quick brown fox jumps over the lazy dog";
        var phone = new Phone(text);
        phone.Tap(phone.InWindow(phone.On(3)));
        phone.Host.KeyDown("End");
        phone.Frames(30);

        phone.HoldAndLift(phone.InWindow(new Point(phone.LeftOf(text) + Across("the quick brown fox jumps over the la"), LineHeight / 2)));

        phone.Selected.Should().Be("lazy");
    }

    // ---- The menu --------------------------------------------------------------------------------

    [Fact]
    public void AnEmptyField_OffersPaste_WhenTheClipboardHoldsText()
    {
        var phone = new Phone();
        var at = phone.InWindow(new Point(30, LineHeight / 2));

        phone.HoldAndLift(at);
        phone.Host.TextMenu.Should().BeNull("there is nothing to do");

        phone.Copied.Text = "here";
        phone.HoldAndLift(at);
        phone.Host.TextMenu!.Value.Commands.Should().Be(TextCommands.Paste);
    }

    [Fact]
    public void AnObscuredField_OffersPaste_AndNeitherCopyNorCut()
    {
        var phone = new Phone("secret", page => page.Obscure = true) { Copied = { Text = "other" } };
        phone.HoldAndLift(phone.InWindow(phone.On(2)));

        phone.Host.TextMenu!.Value.Commands.Should().Be(TextCommands.Paste);
        phone.Host.RunTextCommand(TextCommands.Copy).Should().BeFalse();
        phone.Host.RunTextCommand(TextCommands.Cut).Should().BeFalse();
        phone.Copied.Text.Should().Be("other");
        phone.Page.Value.Should().Be("secret");
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void AFieldThatIsOnlyRead_OffersCopy_AndNeitherCutNorPaste(bool readOnly)
    {
        var phone = new Phone("send it today", page => (page.ReadOnly, page.Refuses) = (readOnly, !readOnly)) { Copied = { Text = "other" } };
        phone.HoldAndLift(phone.InWindow(phone.On(6)));

        phone.Host.TextMenu!.Value.Commands.Should().Be(TextCommands.Copy | TextCommands.SelectAll);
        phone.Host.RunTextCommand(TextCommands.Paste).Should().BeFalse();
        phone.Host.RunTextCommand(TextCommands.Copy).Should().BeTrue();
        phone.Copied.Text.Should().Be("it");
    }

    [Fact]
    public void Cut_TakesTheWordOut_AndTellsTheAppOnce()
    {
        var phone = new Phone("send it today");
        phone.HoldAndLift(phone.InWindow(phone.On(6)));

        phone.Host.RunTextCommand(TextCommands.Cut).Should().BeTrue();
        phone.Frames(2);

        phone.Copied.Text.Should().Be("it");
        phone.Page.Changes.Should().Equal("send  today");
        phone.Host.TextMenu.Should().BeNull();
        phone.Handles().Should().BeEmpty();
    }

    /// <summary>What is pasted goes the way typed text goes: a field of one line has no breaks, and the app hears once.</summary>
    [Theory]
    [InlineData(1, "send one two today")]
    [InlineData(4, "send one\ntwo today")]
    public void Paste_TakesThePlaceOfTheWord_AndTellsTheAppOnce(int lines, string value)
    {
        var phone = new Phone("send it today", page => page.Lines = lines) { Copied = { Text = "one\r\ntwo" } };
        phone.HoldAndLift(phone.InWindow(phone.On(6)));

        phone.Host.RunTextCommand(TextCommands.Paste).Should().BeTrue();
        phone.Frames(2);

        phone.Page.Changes.Should().Equal(value);
        phone.Host.CaretIndex.Should().Be("send one two".Length);
        phone.Host.TextMenu.Should().BeNull();
    }

    /// <summary>After a copy a field of iOS keeps what is selected, and one of Android leaves the caret at its end.</summary>
    [Theory]
    [InlineData(KeyboardConvention.Apple, 5)]
    [InlineData(KeyboardConvention.Standard, 7)]
    public void Copy_LeavesWhatThePhonesOwnFieldsLeave(KeyboardConvention convention, int start)
    {
        var phone = new Phone("send it today", convention: convention);
        phone.HoldAndLift(phone.InWindow(phone.On(6)));

        phone.Host.RunTextCommand(TextCommands.Copy).Should().BeTrue();
        phone.Frames(3);

        phone.Copied.Text.Should().Be("it");
        phone.Host.Selection.Should().Be((start, 7));
        phone.Host.TextMenu.Should().BeNull();
    }

    [Fact]
    public void SelectAll_TakesTheWholeText_AndTheMenuGoesOnWithoutIt()
    {
        var phone = new Phone("send it today");
        phone.HoldAndLift(phone.InWindow(phone.On(6)));

        phone.Host.RunTextCommand(TextCommands.SelectAll).Should().BeTrue();
        phone.Frames(3);

        phone.Selected.Should().Be("send it today");
        phone.Host.TextMenu!.Value.Commands.Should().Be(TextCommands.Cut | TextCommands.Copy);
    }

    /// <summary>UIKit puts its menu away for any command, and says so once the command ran: what it closed is the menu that was
    /// there, and not the one that comes up over the whole text.</summary>
    [Fact]
    public void ThePlatformClosingTheMenuACommandWasChosenIn_LeavesTheOneThatCommandOpened()
    {
        var phone = new Phone("send it today");
        phone.HoldAndLift(phone.InWindow(phone.On(6)));

        phone.Host.RunTextCommand(TextCommands.SelectAll);
        phone.Host.CloseTextMenu();
        phone.Frames(3);
        phone.Host.TextMenu!.Value.Commands.Should().Be(TextCommands.Cut | TextCommands.Copy);

        phone.Host.CloseTextMenu();
        phone.Frames(3);
        phone.Host.TextMenu.Should().BeNull("that one was on the screen");
    }

    [Fact]
    public void TheMenu_StandsOverWhatIsSelectedAndItsHandles()
    {
        var phone = new Phone("send it today");
        phone.HoldAndLift(phone.InWindow(phone.On(6)));

        var over = phone.Host.TextMenu!.Value.Over;

        foreach (var handle in phone.Handles())
            Rect.FromLTRB(over.Left - 0.01f, over.Top - 0.01f, over.Right + 0.01f, over.Bottom + 0.01f)
                .Contains(handle.Center).Should().BeTrue();
        over.Width.Should().BeLessThan(Across("it") + 14);
    }

    /// <summary>A menu of the platform's stays where it was shown, so it goes while the page moves and comes back.</summary>
    [Fact]
    public void TheMenuGoesWhileThePageScrolls_AndIsBackOnceItRests()
    {
        var phone = new Phone("send it today");
        phone.HoldAndLift(phone.InWindow(phone.On(6)));
        var stood = phone.Host.TextMenu!.Value.Over;
        var landed = phone.InWindow(phone.On(11));

        phone.Drag(landed, landed with { Y = landed.Y - 30 });
        phone.Host.TextMenu.Should().BeNull();
        phone.Frames(30);
        phone.Up(landed with { Y = landed.Y - 30 });

        phone.Host.TextMenu!.Value.Over.Y.Should().BeLessThan(stood.Y - 10);
    }

    [Fact]
    public void AHoldOnAnotherWord_WithTheMenuOpen_OpensItThere()
    {
        var phone = new Phone("send it today");
        phone.HoldAndLift(phone.InWindow(phone.On(6)));

        phone.HoldAndLift(phone.InWindow(phone.On(1)));

        phone.Selected.Should().Be("send");
        phone.Host.TextMenu.Should().NotBeNull();
    }

    /// <summary>A page that moves with no finger on it, under a wheel or a keyboard that rises, has no menu until it rests.</summary>
    [Fact]
    public void TheMenuWaitsForWhatItStandsOverToRest()
    {
        var phone = new Phone("send it today");
        phone.HoldAndLift(phone.InWindow(phone.On(6)));
        var stood = phone.Host.TextMenu!.Value.Over;

        phone.Host.ScrollBy(10, 300, 0, 30);
        phone.Frames(1);
        phone.Scrolled.Should().BeApproximately(30, 1);
        phone.Host.TextMenu.Should().BeNull();

        phone.Frames(2);
        phone.Host.TextMenu!.Value.Over.Y.Should().BeApproximately(stood.Y - 30, 1);
    }

    /// <summary>The bar over an iPad's keyboard has buttons for them, with no menu open.</summary>
    [Fact]
    public void WhatCanBeDone_IsSaidWithNoMenuOpen()
    {
        var phone = new Phone("send it today") { Copied = { Text = "now" } };
        phone.Host.CanRunTextCommand(TextCommands.Paste).Should().BeFalse("nothing is edited");
        phone.Tap(phone.InWindow(phone.On(6)));

        phone.Host.TextMenu.Should().BeNull();
        phone.Host.CanRunTextCommand(TextCommands.Paste).Should().BeTrue();
        phone.Host.CanRunTextCommand(TextCommands.Copy).Should().BeFalse("nothing is selected");
    }

    [Fact]
    public void WhatIsTyped_PutsTheMenuAndTheHandlesAway()
    {
        var phone = new Phone("send it today");
        phone.HoldAndLift(phone.InWindow(phone.On(6)));

        phone.Host.TextInput("x");
        phone.Frames(2);

        phone.Page.Value.Should().Be("send x today");
        phone.Host.TextMenu.Should().BeNull();
        phone.Handles().Should().BeEmpty();
    }

    /// <summary>On a phone of Apple's a tap on what is selected puts the menu away, and the next one opens it again.</summary>
    [Fact]
    public void ATapOnWhatIsSelected_PutsTheMenuAway_AndTheNextOneOpensIt()
    {
        var phone = new Phone("send it today");
        var at = phone.InWindow(phone.On(6));
        phone.HoldAndLift(at);

        phone.Tap(at);
        phone.Host.TextMenu.Should().BeNull();
        phone.Selected.Should().Be("it");

        phone.Tap(at);
        phone.Host.TextMenu.Should().NotBeNull();
    }

    [Fact]
    public void ATapWhereTheCaretAlreadyIs_OpensTheMenu()
    {
        var phone = new Phone("send it today") { Copied = { Text = "now" } };
        var at = phone.InWindow(phone.On(6));

        phone.Tap(at);
        phone.Host.TextMenu.Should().BeNull();

        phone.Tap(at);
        phone.Host.TextMenu!.Value.Commands.Should().Be(TextCommands.Paste | TextCommands.SelectAll);
    }

    /// <summary>The end of a wrapped line and the start of the next are one place in the text, and two on the screen.</summary>
    [Fact]
    public void ATapOnTheOtherSideOfAWrap_MovesTheCaretThere()
    {
        var phone = new Phone(string.Concat(Enumerable.Repeat("abcdefghij", 12)), page => page.Lines = 6);
        var start = phone.InWindow(new Point(1, 1.5f * LineHeight));
        var end = phone.InWindow(new Point(Width - 1, 0.5f * LineHeight));
        phone.Tap(start);
        var (index, second) = (phone.Host.CaretIndex, phone.Host.CaretRect()!.Value.Y);

        phone.Tap(end);

        phone.Host.CaretIndex.Should().Be(index);
        phone.Host.CaretRect()!.Value.Y.Should().Be(second - LineHeight);
        phone.Host.TextMenu.Should().BeNull();

        phone.Tap(end);
        phone.Host.TextMenu.Should().NotBeNull("the caret is there now");
    }

    // ---- The keyboard ----------------------------------------------------------------------------

    /// <summary>A keyboard that rose under a finger still holding would lift the text from under it.</summary>
    [Fact]
    public void TheKeyboard_WaitsForTheFingerThatHolds()
    {
        var phone = new Phone("send it today");
        var at = phone.InWindow(phone.On(6));

        phone.Hold(at);
        phone.Session.Poll().Should().Be(TextInputChange.None);

        phone.Up(at);
        phone.Session.Poll().Should().Be(TextInputChange.Began);
        phone.Session.Value.Should().Be(new TextEditingValue("send it today", 5, 7));
    }

    [Fact]
    public void AFieldThatIsOnlyRead_OpensNoKeyboard()
    {
        var phone = new Phone("send it today", page => page.ReadOnly = true);

        phone.Tap(phone.InWindow(phone.On(6)));

        phone.Host.HasTextFocus.Should().BeTrue();
        phone.Session.Poll().Should().Be(TextInputChange.None);
        phone.Session.Target.Should().Be(TextInputTarget.None);
    }

    /// <summary>The first of two touches opens the keyboard, and the screen lifts before the second one lands.</summary>
    [Fact]
    public void TheSecondTouch_IsOnTheWordOfTheFirst_ThoughTheScreenLiftedBetweenThem()
    {
        var phone = new Phone("send it today");
        var at = phone.InWindow(phone.On(6));
        var stood = phone.Bounds.Y;
        phone.Tap(at);
        phone.Host.ViewInsets = new EdgeInsets(0, 0, 0, 330);
        phone.Frames(3);
        phone.Host.CaretRect()!.Value.Y.Should().BeLessThan(stood, "the keyboard moved the field");

        phone.Tap(at, 2);

        phone.Selected.Should().Be("it");
        phone.Page.Pressed.Should().Be(0);
    }
}
