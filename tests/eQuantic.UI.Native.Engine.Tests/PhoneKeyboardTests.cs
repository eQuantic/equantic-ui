using eQuantic.UI.Code;
using eQuantic.UI.Components;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Engine;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// A phone's keyboard at the host (#770). Android's input connection and iOS's text input edit a
/// DOCUMENT: they hand back the field's whole new state, and the host turns it into the one edit the
/// app hears about. These tests drive what both phone shells drive, the editing value and the
/// session, and what the keyboard's rising does to the layout.
/// </summary>
public class PhoneKeyboardTests
{
    private sealed class Form : Primitives.StatefulComponent
    {
        public string Value = "";
        public readonly List<string> Changes = [];
        public Func<string, string> Rewrite = value => value;
        public bool ReadOnly;
        public int Submitted;

        public override VisualNode Build(ComponentContext context)
        {
            var column = new Column(gap: Space.S2) { Width = SizeValue.Fill };
            column.Add(new TextEntry(Value, ReadOnly ? null : v => SetState(() =>
            {
                Changes.Add(v);
                Value = Rewrite(v);
            }),
                placeholder: "Name",
                onSubmit: () => Submitted++));
            column.Add(new TextEntry("", _ => { }, placeholder: "Other"));
            return column;
        }
    }

    private static (PhotonHost Host, Form Form) Open(string initial = "", bool readOnly = false)
    {
        var form = new Form { Value = initial, ReadOnly = readOnly };
        var host = new PhotonHost(form, PhotonTheme.Instance, TestSettings.Light, 400, 300);
        var frame = host.RenderFrame(new DisplayListBuilder());
        Tap(host, frame.TextRegions[0].Bounds.Center);
        host.RenderFrame(new DisplayListBuilder(), 16);
        return (host, form);
    }

    private static void Tap(PhotonHost host, Point at)
    {
        host.PressDown(at.X, at.Y);
        host.PressUp(at.X, at.Y, PointerKind.Touch);
    }

    // ---- the editing value -----------------------------------------------------------------------

    [Fact]
    public void TheKeyboardsEdit_ReachesTheAppOnce_AsTheFieldsNewValue()
    {
        var (host, form) = Open();

        host.UpdateEditingValue(TextEditingValue.Collapsed("hello", 5)).Should().BeTrue();
        host.RenderFrame(new DisplayListBuilder(), 32);

        form.Changes.Should().Equal(["hello"]);
        host.EditingValue.Should().Be(TextEditingValue.Collapsed("hello", 5));
    }

    /// <summary>
    /// The word a keyboard is still suggesting for is IN the value, as on the web and in Flutter: a
    /// search field filters as the word is typed, not when the space after it is. Only the range
    /// marks it.
    /// </summary>
    [Fact]
    public void AComposition_IsPartOfTheValue_AndOnlyMarked()
    {
        var (host, form) = Open("say ");

        host.UpdateEditingValue(new TextEditingValue("say hel", 7, 7, 4, 7));
        host.RenderFrame(new DisplayListBuilder(), 32);

        form.Value.Should().Be("say hel");
        host.EditingValue.Should().Be(new TextEditingValue("say hel", 7, 7, 4, 7),
            "the composition survives the frame the app's value is drawn in");
    }

    [Fact]
    public void ACaretTheHostMoves_EndsTheComposition()
    {
        var (host, _) = Open();
        host.UpdateEditingValue(new TextEditingValue("hel", 3, 3, 0, 3));
        host.RenderFrame(new DisplayListBuilder(), 32);

        host.KeyDown("ArrowLeft");

        host.EditingValue.Should().Be(TextEditingValue.Collapsed("hel", 2));
    }

    [Fact]
    public void TheSelection_ComesBackAsTheKeyboardSentIt_EndsInOrder()
    {
        var (host, _) = Open("hello");

        host.UpdateEditingValue(new TextEditingValue("hello", 4, 1));

        host.Selection.Should().Be((1, 4));
        host.CaretIndex.Should().Be(1, "the extent is the end that moves");
        host.EditingValue.Should().Be(new TextEditingValue("hello", 4, 1));
    }

    [Fact]
    public void ASingleLineField_FlattensALineBreak_AsAPasteDoes()
    {
        var (host, form) = Open();

        host.UpdateEditingValue(TextEditingValue.Collapsed("a\nb", 3));

        form.Changes.Should().Equal(["a b"]);
    }

    /// <summary>A pasted CRLF becomes one space, and the caret sent after it lands after the same
    /// characters: it was left one past them.</summary>
    [Fact]
    public void AFlattenedLineBreak_KeepsTheSelectionOnItsText()
    {
        var (host, form) = Open();

        host.UpdateEditingValue(new TextEditingValue("a\r\nbc", 3, 3)).Should().BeTrue();

        form.Changes.Should().Equal(["a bc"]);
        host.CaretIndex.Should().Be(2, "the caret was before the b");
    }

    /// <summary>
    /// iOS autocorrects "teh" by deleting it and typing the fix, all before a frame. Read off the
    /// frame, each edit started from the value before all of them, and the field ended "tehthe"-ish
    /// rubbish; each now starts from the one before it.
    /// </summary>
    [Fact]
    public void EditsBetweenTwoFrames_EachStartFromTheOneBefore()
    {
        var (host, form) = Open("teh");

        host.KeyDown("Backspace");
        host.KeyDown("Backspace");
        host.KeyDown("Backspace");
        host.TextInput("the ");
        host.RenderFrame(new DisplayListBuilder(), 32);

        form.Value.Should().Be("the ");
        host.CaretIndex.Should().Be(4);
    }

    /// <summary>
    /// The frame that shows a typed character draws the caret after it. It was placed against the
    /// last frame's value, one character shorter, and drew a character behind until the next blink.
    /// </summary>
    [Fact]
    public void TheCaret_IsDrawnWhereTheEditPutIt_InTheFrameThatShowsIt()
    {
        var (host, bounds, _) = OpenMeasured("ab");
        host.TextInput("c");

        var drawn = Drawn(host, 32);

        CaretX(drawn).Should().Be(bounds.X + 3 * 8);
    }

    /// <summary>The keyboard's composition is underlined across its own range of the value.</summary>
    [Fact]
    public void AComposition_IsDrawnUnderlined_AcrossItsRange()
    {
        var (host, bounds, _) = OpenMeasured("say ");
        host.UpdateEditingValue(new TextEditingValue("say hel", 7, 7, 4, 7));

        var underline = Drawn(host, 32).Single(IsCompositionUnderline);

        underline.Shape.Rect.X.Should().Be(bounds.X + 4 * 8);
        underline.Shape.Rect.Width.Should().Be(3 * 8);
    }

    /// <summary>
    /// A composition is a range of the text the keyboard composed in. An app that rewrites that text
    /// ends it, as setting a controller's text does in Flutter: the keyboard is about to be told a
    /// text it never composed in, and an underline over it would mark a word nobody is suggesting.
    /// </summary>
    [Fact]
    public void AnAppThatRewritesTheText_EndsTheComposition()
    {
        var (host, _, form) = OpenMeasured("");
        form.Rewrite = value => value.ToUpperInvariant();
        host.UpdateEditingValue(new TextEditingValue("hel", 3, 3, 0, 3));

        var drawn = Drawn(host, 32);

        drawn.Should().NotContain(command => IsCompositionUnderline(command), "the field shows HEL, which nobody composed");
        host.EditingValue.Should().Be(TextEditingValue.Collapsed("HEL", 3));
    }

    private static (PhotonHost Host, Rect Bounds, Form Form) OpenMeasured(string initial)
    {
        var form = new Form { Value = initial };
        var host = new PhotonHost(form, PhotonTheme.Instance, TestSettings.Light, 400, 300)
        {
            TextRasterizer = new FixedWidthRasterizer(),
        };
        var field = host.RenderFrame(new DisplayListBuilder()).TextRegions[0].Bounds;
        Tap(host, new Point(field.Right - 1, field.Center.Y));
        host.RenderFrame(new DisplayListBuilder(), 16);
        return (host, field, form);
    }

    private static IReadOnlyList<DrawCommand> Drawn(PhotonHost host, float timeMs)
    {
        var builder = new DisplayListBuilder();
        host.RenderFrame(builder, timeMs);
        return builder.Build().Commands.ToArray();
    }

    /// <summary>
    /// The composition's underline: a rule 1.5 units tall, in the text's colour, which lands on one or two whole device
    /// pixels, as a browser rounds a box's edges (#1344). It used to be found by its height of exactly 1.5, which no
    /// snapped fill keeps, and a search that finds nothing would let "no underline" pass whatever was drawn.
    /// </summary>
    private static bool IsCompositionUnderline(DrawCommand command) =>
        command.Kind == DrawCommandKind.FillRRect
        && command.Shape.Rect.Height is >= 1f and <= 2f
        && command.Shape.Rect.Width > command.Shape.Rect.Height * 2
        && command.Paint.Color == PhotonTheme.Instance.TextPrimary.Resolve(ThemeMode.Light, ContrastLevel.Standard);

    private static float? CaretX(IReadOnlyList<DrawCommand> commands) => commands
        .Where(command => command.Kind == DrawCommandKind.FillRRect
            && MathF.Abs(command.Shape.Rect.Width - 2f) < 0.01f && command.Shape.Rect.Height >= 8)
        .Select(command => (float?)command.Shape.Rect.X)
        .FirstOrDefault();

    [Fact]
    public void NoFieldBeingEdited_HasNoEditingValue_AndTakesNoEdit()
    {
        var form = new Form();
        var host = new PhotonHost(form, PhotonTheme.Instance, TestSettings.Light, 400, 300);
        host.RenderFrame(new DisplayListBuilder());

        host.EditingValue.Should().BeNull();
        host.UpdateEditingValue(TextEditingValue.Collapsed("x", 1)).Should().BeFalse();
        form.Changes.Should().BeEmpty();
    }

    // ---- the session -----------------------------------------------------------------------------

    [Fact]
    public void TheSession_OpensOnAField_AndClosesWhenTheEditEnds()
    {
        var form = new Form { Value = "hi" };
        var host = new PhotonHost(form, PhotonTheme.Instance, TestSettings.Light, 400, 300);
        var session = new TextInputSession(host);
        var frame = host.RenderFrame(new DisplayListBuilder());
        session.Poll().Should().Be(TextInputChange.None);

        Tap(host, frame.TextRegions[0].Bounds.Center);
        host.RenderFrame(new DisplayListBuilder(), 16);
        session.Poll().Should().Be(TextInputChange.Began);
        session.Target.Should().Be(TextInputTarget.Text);
        session.Value.Text.Should().Be("hi");
        session.Poll().Should().Be(TextInputChange.None, "each answer is given once");

        host.EndEditing();
        host.RenderFrame(new DisplayListBuilder(), 32);
        session.Poll().Should().Be(TextInputChange.Ended);
        session.Target.Should().Be(TextInputTarget.None);
    }

    [Fact]
    public void TheSession_StartsOver_WhenTheCaretMovesToAnotherField()
    {
        var (host, _) = Open();
        var session = new TextInputSession(host);
        session.Poll().Should().Be(TextInputChange.Began);

        host.KeyDown("Tab");
        host.RenderFrame(new DisplayListBuilder(), 32);

        session.Poll().Should().Be(TextInputChange.Retargeted);
        host.TextTarget!.Placeholder.Should().Be("Other");
    }

    /// <summary>What the keyboard sent is what it has: echoing it back would restart its word.</summary>
    [Fact]
    public void AnEditTheAppTakes_IsNeverEchoedToTheKeyboard()
    {
        var (host, _) = Open();
        var session = new TextInputSession(host);
        session.Poll();

        session.Update(new TextEditingValue("hel", 3, 3, 0, 3)).Should().BeTrue();
        host.RenderFrame(new DisplayListBuilder(), 32);

        session.Poll().Should().Be(TextInputChange.None);
    }

    [Fact]
    public void AnEditTheAppRewrites_ReachesTheKeyboard()
    {
        var (host, form) = Open();
        form.Rewrite = value => value.ToUpperInvariant();
        var session = new TextInputSession(host);
        session.Poll();

        session.Update(TextEditingValue.Collapsed("abc", 3));
        host.RenderFrame(new DisplayListBuilder(), 32);

        session.Poll().Should().Be(TextInputChange.ValueChanged);
        session.Value.Should().Be(TextEditingValue.Collapsed("ABC", 3));
    }

    [Fact]
    public void AReadOnlyField_PutsTheKeyboardBack()
    {
        var (host, _) = Open("fixed", readOnly: true);
        var session = new TextInputSession(host);
        session.Poll();

        session.Update(TextEditingValue.Collapsed("fixedx", 6));
        host.RenderFrame(new DisplayListBuilder(), 32);

        session.Poll().Should().Be(TextInputChange.ValueChanged);
        session.Value.Text.Should().Be("fixed");
    }

    /// <summary>
    /// A dictation into one field finishes after the person tapped another. Its text is the first
    /// field's, and it went into the second; it now goes nowhere, and the keyboard starts over on the
    /// field the caret is in.
    /// </summary>
    [Fact]
    public void AnEditThatArrivesAfterTheCaretMoved_GoesNowhere()
    {
        var (host, form) = Open("first");
        var session = new TextInputSession(host);
        session.Poll();
        Tap(host, host.LastFrame!.TextRegions[1].Bounds.Center);

        session.Update(TextEditingValue.Collapsed("first words", 11)).Should().BeFalse();
        session.Submit().Should().BeFalse();

        host.EditingValue!.Value.Text.Should().BeEmpty("the field tapped holds what it held");
        form.Changes.Should().BeEmpty();
        host.RenderFrame(new DisplayListBuilder(), 32);
        session.Poll().Should().Be(TextInputChange.Retargeted);
    }

    /// <summary>
    /// A shell follows a touch without waiting for the frame (#3371): the session already answers for the
    /// field that was tapped, and what is typed until the frame is that one's.
    /// </summary>
    [Fact]
    public void AFieldThatWasTapped_TakesWhatIsTypedBeforeTheNextFrame()
    {
        var (host, form) = Open("first");
        var session = new TextInputSession(host);
        session.Poll();
        Tap(host, host.LastFrame!.TextRegions[1].Bounds.Center);

        session.Poll().Should().Be(TextInputChange.Retargeted, "the touch moved the caret, and no frame was drawn");
        session.Value.Text.Should().BeEmpty();
        session.Update(TextEditingValue.Collapsed("n", 1)).Should().BeTrue();

        host.EditingValue!.Value.Text.Should().Be("n");
        form.Changes.Should().BeEmpty("the field the caret left holds what it held");
    }

    /// <summary>
    /// A keyboard may still hold letters when another field is pressed: they were typed in the first one, which
    /// takes them, and the field pressed holds what it held.
    /// </summary>
    [Fact]
    public void TheFieldTheCaretLeft_TakesWhatWasTypedInItBefore()
    {
        var (host, form) = Open("first");
        var session = new TextInputSession(host);
        session.Poll();
        session.HasLeft.Should().BeFalse();
        session.Finish("first words").Should().BeFalse("the caret is there, and its edits go through Update");
        Tap(host, host.LastFrame!.TextRegions[1].Bounds.Center);

        session.HasLeft.Should().BeTrue();
        session.Finish("first words").Should().BeTrue();
        session.Finish("first words").Should().BeFalse("the app hears of it once, before a frame draws it");

        form.Changes.Should().Equal(["first words"]);
        host.EditingValue!.Value.Text.Should().BeEmpty("the field pressed holds what it held");
        host.RenderFrame(new DisplayListBuilder(), 32);
        host.LastFrame!.TextRegions[0].Entry.Value.Should().Be("first words");
        session.Poll().Should().Be(TextInputChange.Retargeted);
        session.HasLeft.Should().BeFalse();
    }

    [Fact]
    public void AReadOnlyFieldTheCaretLeft_TakesNothing()
    {
        var (host, form) = Open("first", readOnly: true);
        var session = new TextInputSession(host);
        session.Poll();
        Tap(host, host.LastFrame!.TextRegions[1].Bounds.Center);

        session.Finish("first words").Should().BeFalse();
        form.Changes.Should().BeEmpty();
    }

    // ---- what Android's keyboard still sends for the field the caret left (#3374) ----------------

    /// <summary>A field edited to <paramref name="holds"/>, and the one after it pressed before the keyboard heard.</summary>
    private static (PhotonHost Host, Form Form, TextInputSession Session) Left(TextEditingValue holds)
    {
        var (host, form) = Open();
        var session = new TextInputSession(host);
        session.Poll();
        session.Update(holds);
        session.Leave(holds).Should().BeFalse("the caret is there");
        form.Changes.Clear();
        Tap(host, host.LastFrame!.TextRegions[1].Bounds.Center);
        session.Leave(holds).Should().BeTrue();
        return (host, form, session);
    }

    /// <summary>
    /// Android's keyboard hears of another field after the touch, and what it typed in between comes as edits of the text it
    /// had. "second" was typed after the other field was pressed, so it is that one's, and the first keeps "abcdef".
    /// </summary>
    [Fact]
    public void WhatIsTypedAfterAnotherFieldIsPressed_IsThatFields()
    {
        var (host, form, session) = Left(TextEditingValue.Collapsed("abcdef", 6));

        session.Carry(TextEditingValue.Collapsed("abcdef", 6)).Should().BeTrue();
        host.EditingValue!.Value.Text.Should().BeEmpty("nothing was typed yet");
        session.Carry(TextEditingValue.Collapsed("abcdefsec", 9)).Should().BeTrue();
        session.Carry(TextEditingValue.Collapsed("abcdefsecond", 12)).Should().BeTrue();

        host.EditingValue!.Value.Should().Be(TextEditingValue.Collapsed("second", 6));
        form.Changes.Should().BeEmpty("the field the caret left holds what it held");
        session.Poll().Should().Be(TextInputChange.Retargeted);
        session.Value.Text.Should().Be("second", "the keyboard starts over on what was typed for it");
        session.Carry(TextEditingValue.Collapsed("abcdefseconds", 13));
        host.EditingValue!.Value.Text.Should().Be("second", "it has heard now");
    }

    /// <summary>What went in at the caret, whatever surrounds it. A keyboard that changed the text it had, which is the first
    /// field's, is not followed.</summary>
    [Theory]
    [InlineData("ab cd", 2, 2, "abx cd", "x")]
    [InlineData("ab cd", 0, 2, "xy cd", "xy")]
    [InlineData("", 0, 0, "x\ny", "x y")]
    [InlineData("teh", 3, 3, "the ", null)]
    [InlineData("abc", 3, 3, "ab", null)]
    public void OnlyWhatWasTypedAtTheCaret_IsCarried(string text, int start, int end, string holds, string? carried)
    {
        var (host, form, session) = Left(new TextEditingValue(text, start, end));

        session.Carry(TextEditingValue.Collapsed(holds, holds.Length)).Should().Be(carried is not null);

        host.EditingValue!.Value.Text.Should().Be(carried ?? "");
        form.Changes.Should().BeEmpty();
    }

    /// <summary>A finger left a word selected and pressed another field (#3432): the word is no text of the keyboard's, until
    /// it is typed.</summary>
    [Fact]
    public void WhatWasSelectedInTheFirstField_IsNotTypedInTheOneThatWasPressed()
    {
        var selected = new TextEditingValue("send it today", 5, 7);
        var (host, form, session) = Left(selected);

        session.Carry(selected).Should().BeTrue();
        host.EditingValue!.Value.Text.Should().BeEmpty("nothing was typed");

        session.Carry(TextEditingValue.Collapsed("send i today", 6)).Should().BeTrue();
        session.Carry(TextEditingValue.Collapsed("send it today", 7)).Should().BeTrue();
        host.EditingValue!.Value.Should().Be(TextEditingValue.Collapsed("it", 2), "the same word was typed there");

        session.Carry(selected).Should().BeTrue();
        host.EditingValue!.Value.Text.Should().BeEmpty("the keyboard took it back, and the word is selected as it was");
        form.Changes.Should().BeEmpty();
    }

    /// <summary>What the keyboard typed there may still change: a letter taken back, a composition converted, and the space it
    /// puts between two words it takes for one, which nobody typed.</summary>
    [Theory]
    [InlineData("firstsecond", "firstsecon", "secon")]
    [InlineData("firstsecond", "first", "")]
    [InlineData("firstかな", "first仮名", "仮名")]
    [InlineData("firstsecond", "first second ", "second ")]
    public void WhatWasCarried_FollowsTheKeyboard(string typed, string then, string holds)
    {
        var (host, form, session) = Left(TextEditingValue.Collapsed("first", 5));

        session.Carry(TextEditingValue.Collapsed(typed, typed.Length)).Should().BeTrue();
        session.Carry(TextEditingValue.Collapsed(then, then.Length)).Should().BeTrue();

        host.EditingValue!.Value.Should().Be(TextEditingValue.Collapsed(holds, holds.Length));
        form.Changes.Should().BeEmpty();
    }

    /// <summary>A keyboard may send Backspace as a key, which edits the field and not the keyboard's own text.</summary>
    [Fact]
    public void AKeyThatEditedTheField_StaysDone()
    {
        var (host, _, session) = Left(TextEditingValue.Collapsed("first", 5));

        session.Carry(TextEditingValue.Collapsed("firstab", 7));
        host.KeyDown("Backspace");
        session.Carry(TextEditingValue.Collapsed("firstabc", 8)).Should().BeTrue();

        host.EditingValue!.Value.Should().Be(TextEditingValue.Collapsed("ac", 2));
    }

    /// <summary>
    /// A composition goes on over the touch: "かｎ" was on the screen, and "a", then "ka", make the keyboard's text "かなか".
    /// The "な" stands where the "ｎ" stood, so it is the first field's.
    /// </summary>
    [Theory]
    [InlineData("かｎ", "かな", true, "かな", "")]
    [InlineData("かｎ", "かなか", true, "かな", "か")]
    [InlineData("かな", "かなかな", true, null, "かな")]
    [InlineData("かｎ", "か", false, null, "")]
    public void ACompositionTheTouchCut_IsSharedByTheTwoFields(
        string left, string holds, bool followed, string? first, string second)
    {
        var (host, form, session) = Left(new TextEditingValue(left, left.Length, left.Length, 0, left.Length));

        session.Carry(new TextEditingValue(holds, holds.Length, holds.Length, 0, holds.Length)).Should().Be(followed);

        form.Changes.Should().Equal(first is null ? [] : [first]);
        host.EditingValue!.Value.Text.Should().Be(second);
    }

    [Fact]
    public void WithNothingBeingEdited_NothingIsCarried()
    {
        var (host, form, session) = Left(TextEditingValue.Collapsed("first", 5));
        host.EndEditing();

        session.Carry(TextEditingValue.Collapsed("firsts", 6));
        host.EditingValue.Should().BeNull();
        form.Changes.Should().BeEmpty();
    }

    /// <summary>Two touches before the keyboard hears: what was typed after the first is the second field's, and the first
    /// field takes the rest when the caret comes back to it.</summary>
    [Fact]
    public void AFieldPressedAgain_TakesWhatIsTypedAfterIt()
    {
        var (host, form, session) = Left(TextEditingValue.Collapsed("ab", 2));

        session.Carry(TextEditingValue.Collapsed("abcd", 4)).Should().BeTrue();
        host.EditingValue!.Value.Text.Should().Be("cd");
        Tap(host, host.LastFrame!.TextRegions[0].Bounds.Center);
        host.UpdateEditingValue(TextEditingValue.Collapsed("ab", 2));
        session.Leave(TextEditingValue.Collapsed("abcd", 4)).Should().BeTrue("the keyboard has not heard of either");
        session.Carry(TextEditingValue.Collapsed("abcdef", 6)).Should().BeTrue();

        form.Changes.Should().Equal(["abef"]);
    }

    // ---- what iOS asks for that would lose what was typed (#3371) --------------------------------

    /// <summary>
    /// The four edits an iPhone asked for while "One line and then some more." was typed as the keyboard
    /// opened. The first corrects the word, and each of the others takes back the one typed after it.
    /// </summary>
    [Theory]
    [InlineData("One", 0, 3, "one", false)]
    [InlineData("one line", 0, 8, "one", true)]
    [InlineData("one and", 0, 7, "one", true)]
    [InlineData("one line and then", 9, 8, "and", true)]
    [InlineData("a second", 0, 8, "a", true)]
    public void ACorrection_ThatTakesBackTheWordsAfterIt_IsTold(string text, int start, int length, string with, bool takesBack) =>
        TextInputSession.TakesBackWords(TextEditingValue.Collapsed(text, text.Length), start, length, with)
            .Should().Be(takesBack);

    /// <summary>Every other edit a keyboard makes up to the caret is what it was: the keyboard's to make.</summary>
    [Theory]
    [InlineData("teh", 0, 3, "the")]
    [InlineData("a lot of", 0, 8, "a lot off")]
    [InlineData("some one", 0, 8, "someone")]
    [InlineData("one ", 0, 4, "one")]
    [InlineData("one line", 4, 4, "")]
    [InlineData("oneself", 0, 7, "one")]
    [InlineData("one line", 0, 8, "One")]
    [InlineData("omw", 0, 3, "On my way!")]
    public void AnyOtherEdit_IsTheKeyboards(string text, int start, int length, string with) =>
        TextInputSession.TakesBackWords(TextEditingValue.Collapsed(text, text.Length), start, length, with)
            .Should().BeFalse();

    [Fact]
    public void WhatAPersonSelected_IsTheirsToReplace()
    {
        TextInputSession.TakesBackWords(new TextEditingValue("one line", 0, 8), 0, 8, "one").Should().BeFalse();
        TextInputSession.TakesBackWords(TextEditingValue.Collapsed("one line more", 13), 0, 8, "one").Should()
            .BeFalse("an edit away from the caret is not a correction of what is being typed");
        TextInputSession.TakesBackWords(new TextEditingValue("one line", 8, 8, 0, 8), 0, 8, "one").Should()
            .BeFalse("an input method rewrites what it is composing");
    }

    /// <summary>
    /// UIKit types the letters it held while the app was busy as the shell writes a field's new state, after
    /// its text wherever its caret is. They are typed at the caret, over what is selected.
    /// </summary>
    [Theory]
    [InlineData("", 0, 0, "hen", "hen", 3)]
    [InlineData("ABC", 3, 3, "ABCde", "ABCde", 5)]
    [InlineData("ABC", 1, 1, "ABCde", "AdeBC", 3)]
    [InlineData("ABC", 1, 2, "ABCde", "AdeC", 3)]
    [InlineData("ABC", 2, 1, "ABCde", "AdeC", 3)]
    [InlineData("ABC", 3, 3, "AB", "AB", 2)]
    public void LettersTypedAsAStateIsShown_AreTypedAtItsCaret(
        string shown, int anchor, int extent, string holds, string text, int caret) =>
        TextInputSession.WithTyped(new TextEditingValue(shown, anchor, extent), holds)
            .Should().Be(TextEditingValue.Collapsed(text, caret));

    [Fact]
    public void AStateShownWithNothingTyped_KeepsItsSelection() =>
        TextInputSession.WithTyped(new TextEditingValue("ABC", 0, 2), "ABC").Should().Be(new TextEditingValue("ABC", 0, 2));

    /// <summary>A phone's Done submits the field and puts the keyboard away with the edit.</summary>
    [Fact]
    public void TheActionKey_SubmitsTheField_AndEndsTheEdit()
    {
        var (host, form) = Open("hi");
        var session = new TextInputSession(host);
        session.Poll();

        session.Submit().Should().BeTrue();
        host.RenderFrame(new DisplayListBuilder(), 32);

        form.Submitted.Should().Be(1);
        session.Poll().Should().Be(TextInputChange.Ended);
    }

        [Fact]
    public void AKeyTheHostEdits_ReachesTheKeyboard()
    {
        var (host, _) = Open("abc");
        var session = new TextInputSession(host);
        session.Poll();

        host.KeyDown("Backspace");
        host.RenderFrame(new DisplayListBuilder(), 32);

        session.Poll().Should().Be(TextInputChange.ValueChanged);
        session.Value.Should().Be(TextEditingValue.Collapsed("ab", 2));
    }

    private sealed class Editor : Primitives.StatefulComponent
    {
        public readonly CodeEditorController Controller = new("x");

        public override VisualNode Build(ComponentContext context) =>
            new Focus(new CodeSurface(new Text("code", TypeRole.BodyM), Controller), autofocus: true);
    }

    /// <summary>A code surface keeps its text to itself: the keyboard types keys into it.</summary>
    [Fact]
    public void ACodeSurface_TakesTheKeyboardsKeys_NotADocument()
    {
        var editor = new Editor();
        var host = new PhotonHost(editor, PhotonTheme.Instance, TestSettings.Light, 400, 300);
        host.RenderFrame(new DisplayListBuilder());
        var session = new TextInputSession(host);

        session.Poll().Should().Be(TextInputChange.Began);
        session.Target.Should().Be(TextInputTarget.Keys);
        host.EditingValue.Should().BeNull();
        session.Update(TextEditingValue.Collapsed("y", 1)).Should().BeFalse();

        host.TextInput("y").Should().BeTrue("committed text types through the surface's model");
        host.KeyDown("Backspace").Should().BeTrue();
    }

    /// <summary>A field the app takes away or disables while it is being edited: a PIN that moves
    /// on by itself at its last digit, a form that locks while it sends.</summary>
    private sealed class Vanishing : Primitives.StatefulComponent
    {
        private bool _shown = true;
        private bool _disabled;

        public override VisualNode Build(ComponentContext context)
        {
            var column = new Column(gap: Space.S2) { Width = SizeValue.Fill };
            if (_shown) column.Add(new TextEntry("1234", _ => { }, placeholder: "PIN", disabled: _disabled));
            column.Add(new Text("Sending", TypeRole.BodyM));
            return column;
        }

        public void Remove() => SetState(() => _shown = false);

        public void Disable() => SetState(() => _disabled = true);
    }

    /// <summary>
    /// The field being edited leaves the frame: nothing is there to type into, so the keyboard goes
    /// down. Before, the host's caret still named the field's place, and the session read that as a
    /// surface taking keys: the keyboard started over, empty, over a screen with no field on it.
    /// </summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void AFieldTheAppTakesAway_PutsTheKeyboardAway(bool removed)
    {
        var form = new Vanishing();
        var host = new PhotonHost(form, PhotonTheme.Instance, TestSettings.Light, 400, 300);
        var session = new TextInputSession(host);
        var frame = host.RenderFrame(new DisplayListBuilder());
        Tap(host, frame.TextRegions[0].Bounds.Center);
        host.RenderFrame(new DisplayListBuilder(), 16);
        session.Poll().Should().Be(TextInputChange.Began);

        if (removed) form.Remove();
        else form.Disable();
        host.RenderFrame(new DisplayListBuilder(), 32);

        session.Poll().Should().Be(TextInputChange.Ended);
        session.Target.Should().Be(TextInputTarget.None);
    }

    private sealed class LongEditor : Primitives.StatefulComponent
    {
        public readonly CodeEditorController Controller = new("x");

        public override VisualNode Build(ComponentContext context)
        {
            var list = new Column(gap: Space.S4) { Width = SizeValue.Fill };
            for (var i = 0; i < 11; i++) list.Add(new TextEntry("", _ => { }, placeholder: $"F{i}"));
            list.Add(new Focus(new CodeSurface(new Text("code", TypeRole.BodyM), Controller), autofocus: true));
            return new ScrollView(list) { Width = SizeValue.Fill, Height = SizeValue.Fill };
        }
    }

    /// <summary>
    /// A code surface the rising keyboard clips for a frame is still the one being edited, as a field
    /// is: its focus stop names it wherever it is. The keyboard stays up and keeps typing keys.
    /// </summary>
    [Fact]
    public void ACodeSurfaceTheKeyboardCovers_StillTakesTheKeys()
    {
        var host = new PhotonHost(new LongEditor(), PhotonTheme.Instance, TestSettings.Light, 390, 600);
        var session = new TextInputSession(host);
        var frame = host.RenderFrame(new DisplayListBuilder());
        var code = frame.CodeRegions.Single();
        code.Bounds.Bottom.Should().BeLessThanOrEqualTo(600, "the surface starts on screen");
        session.Poll().Should().Be(TextInputChange.Began);
        session.Target.Should().Be(TextInputTarget.Keys);

        host.ViewInsets = new EdgeInsets(0, 0, 0, 300);
        frame = host.RenderFrame(new DisplayListBuilder(), 32);
        frame.CodeRegions.Should().NotContain(region => ReferenceEquals(region.Element, code.Element),
            "the surface is under the keyboard in this frame");

        session.Poll().Should().Be(TextInputChange.None);
        session.Target.Should().Be(TextInputTarget.Keys);
    }

    // ---- the keyboard's area ---------------------------------------------------------------------

    private sealed class LongForm : Primitives.StatefulComponent
    {
        public override VisualNode Build(ComponentContext context)
        {
            var list = new Column(gap: Space.S4) { Width = SizeValue.Fill };
            for (var i = 0; i < 12; i++) list.Add(new TextEntry("", _ => { }, placeholder: $"F{i}"));
            return new ScrollView(list) { Width = SizeValue.Fill, Height = SizeValue.Fill };
        }
    }

    /// <summary>
    /// The keyboard covers the bottom of the window: the tree lays out in what is left, and the
    /// field being typed in is scrolled into it. Before, a field low on the screen was typed into
    /// under the keyboard, unseen.
    /// </summary>
    [Fact]
    public void TheKeyboardRising_LaysTheTreeOutAboveIt_AndRevealsTheField()
    {
        var host = new PhotonHost(new LongForm(), PhotonTheme.Instance, TestSettings.Light, 390, 600);
        var frame = host.RenderFrame(new DisplayListBuilder());
        var low = frame.TextRegions.Last(region => region.Bounds.Bottom <= 600);
        Tap(host, low.Bounds.Center);
        host.RenderFrame(new DisplayListBuilder(), 16);

        host.ViewInsets = new EdgeInsets(0, 0, 0, 300);
        frame = host.RenderFrame(new DisplayListBuilder(), 32);
        frame.ScrollRegions.Single().Bounds.Bottom.Should().BeApproximately(300, 0.5f,
            "the view lays out in what the keyboard leaves");

        frame = host.RenderFrame(new DisplayListBuilder(), 48);
        var field = frame.TextRegions.Single(region => ReferenceEquals(region.Element, low.Element));
        field.Bounds.Bottom.Should().BeLessThanOrEqualTo(300, "the field is scrolled above the keyboard");
        field.Bounds.Top.Should().BeGreaterThanOrEqualTo(0);
    }

    /// <summary>
    /// Where the system makes room for the keyboard by resizing the window (Android before it went
    /// edge to edge) the keyboard reaches the host as a shorter window, and the field is revealed
    /// all the same. So it is when a phone turns on its side.
    /// </summary>
    [Fact]
    public void AWindowThatShrinks_RevealsTheFieldBeingEdited()
    {
        var host = new PhotonHost(new LongForm(), PhotonTheme.Instance, TestSettings.Light, 390, 600);
        var frame = host.RenderFrame(new DisplayListBuilder());
        var low = frame.TextRegions.Last(region => region.Bounds.Bottom <= 600);
        Tap(host, low.Bounds.Center);
        host.RenderFrame(new DisplayListBuilder(), 16);

        host.Resize(390, 300);
        host.RenderFrame(new DisplayListBuilder(), 32);
        frame = host.RenderFrame(new DisplayListBuilder(), 48);

        var field = frame.TextRegions.Single(region => ReferenceEquals(region.Element, low.Element));
        field.Bounds.Bottom.Should().BeLessThanOrEqualTo(300);
        field.Bounds.Top.Should().BeGreaterThanOrEqualTo(0);
    }

    /// <summary>
    /// The frame laid out above the rising keyboard clips the field under it before the reveal
    /// scrolls it back. It is still the field being edited: the keyboard stays a text keyboard, and
    /// what is typed in that frame reaches it.
    /// </summary>
    [Fact]
    public void AFieldTheKeyboardCovers_IsStillTheOneBeingEdited()
    {
        var host = new PhotonHost(new LongForm(), PhotonTheme.Instance, TestSettings.Light, 390, 600);
        var session = new TextInputSession(host);
        var frame = host.RenderFrame(new DisplayListBuilder());
        var low = frame.TextRegions.Last(region => region.Bounds.Bottom <= 600);
        Tap(host, low.Bounds.Center);
        host.RenderFrame(new DisplayListBuilder(), 16);
        session.Poll().Should().Be(TextInputChange.Began);

        host.ViewInsets = new EdgeInsets(0, 0, 0, 300);
        frame = host.RenderFrame(new DisplayListBuilder(), 32);
        frame.TextRegions.Should().NotContain(region => ReferenceEquals(region.Element, low.Element),
            "the field is under the keyboard in this frame");

        session.Poll().Should().Be(TextInputChange.None);
        session.Target.Should().Be(TextInputTarget.Text);
        host.TextInput("x").Should().BeTrue();
    }

    /// <summary>A screen that does not scroll, with its field low on it: the Wallet's onboarding
    /// step, or any form on a phone turned on its side.</summary>
    private sealed class FixedForm : Primitives.StatefulComponent
    {
        public string Value = "abcdef";

        public override VisualNode Build(ComponentContext context)
        {
            var column = new Column(gap: 8) { Width = SizeValue.Fill };
            column.Add(new Box(new BoxStyle { Width = SizeValue.Fill, Height = 360 }));
            column.Add(new TextEntry(Value, v => SetState(() => Value = v), placeholder: "Key"));
            return column;
        }
    }

    /// <summary>
    /// Where nothing scrolls, nothing could bring the field into what the keyboard leaves, and it was
    /// typed into under the keyboard. The screen is lifted until it shows, as Android does for a
    /// window with nothing to scroll; a press lands where the screen is drawn, the caret and the
    /// semantics are reported there, and the screen comes back down with the keyboard.
    /// </summary>
    [Fact]
    public void AFieldNothingScrolls_IsLiftedAboveTheKeyboard()
    {
        var host = new PhotonHost(new FixedForm(), PhotonTheme.Instance, TestSettings.Light, 390, 600)
        {
            TextRasterizer = new FixedWidthRasterizer(),
        };
        var laid = host.RenderFrame(new DisplayListBuilder()).TextRegions.Single().Bounds;
        Tap(host, laid.Center);
        host.RenderFrame(new DisplayListBuilder(), 16);

        host.ViewInsets = new EdgeInsets(0, 0, 0, 300);
        host.RenderFrame(new DisplayListBuilder(), 32);
        host.RenderFrame(new DisplayListBuilder(), 48);

        var caret = host.CaretRect()!.Value;
        caret.Bottom.Should().BeLessThanOrEqualTo(300, "the field is drawn above the keyboard");
        var lift = laid.Y - caret.Y;
        lift.Should().BeGreaterThan(0);
        host.Semantics().Single(node => node.Role == SemanticRole.TextField).Bounds.Y
            .Should().BeApproximately(laid.Y - lift, 0.5f, "a screen reader finds the field where it is drawn");

        Tap(host, new Point(laid.X + 2 * 8 + 1, laid.Center.Y - lift));
        host.HasTextFocus.Should().BeTrue("the press landed on the field where it is drawn");
        host.CaretIndex.Should().Be(2);

        host.ViewInsets = default;
        host.RenderFrame(new DisplayListBuilder(), 64);
        host.CaretRect()!.Value.Y.Should().BeApproximately(laid.Y, 0.5f, "the screen comes back down");
    }

    /// <summary>
    /// Android before 15, for an app not drawn edge to edge, makes room for the keyboard by
    /// shortening the window: no inset arrives, and the field is lifted all the same.
    /// </summary>
    [Fact]
    public void AFieldAShorterWindowCovers_IsLiftedToo()
    {
        var host = new PhotonHost(new FixedForm(), PhotonTheme.Instance, TestSettings.Light, 390, 600);
        var laid = host.RenderFrame(new DisplayListBuilder()).TextRegions.Single().Bounds;
        Tap(host, laid.Center);
        host.RenderFrame(new DisplayListBuilder(), 16);

        host.Resize(390, 300);
        host.RenderFrame(new DisplayListBuilder(), 32);
        host.RenderFrame(new DisplayListBuilder(), 48);

        host.CaretRect()!.Value.Bottom.Should().BeLessThanOrEqualTo(300);

        host.Resize(390, 600);
        host.RenderFrame(new DisplayListBuilder(), 64);
        host.CaretRect()!.Value.Y.Should().BeApproximately(laid.Y, 4, "the screen comes back down");
    }

    /// <summary>
    /// A window that was always too short for its form, with nothing taken from it by a keyboard: a
    /// desktop's. Its layout is the app's to scroll, and the screen is not moved under it.
    /// </summary>
    [Fact]
    public void AWindowThatWasAlwaysTooShort_IsNotLifted()
    {
        var host = new PhotonHost(new FixedForm(), PhotonTheme.Instance, TestSettings.Light, 390, 300);
        var frame = host.RenderFrame(new DisplayListBuilder());
        host.KeyDown("Tab").Should().BeTrue();
        host.RenderFrame(new DisplayListBuilder(), 16);
        frame = host.RenderFrame(new DisplayListBuilder(), 32);

        host.HasTextFocus.Should().BeTrue();
        var field = frame.FocusStops.Single(stop => stop.Id == host.FocusedId).Bounds;
        field.Bottom.Should().BeGreaterThan(300, "the field is below the window");
        host.Semantics().Single(node => node.Role == SemanticRole.TextField).Bounds.Y
            .Should().BeApproximately(field.Y, 0.5f, "the screen is drawn where it was laid out");
    }

    /// <summary>
    /// With the keyboard up, the person scrolls the field being edited down under it. A scroll view
    /// holds it, and the scroll is theirs: the screen is not lifted to fight it, as Flutter leaves
    /// it.
    /// </summary>
    [Fact]
    public void AFieldScrolledUnderTheKeyboard_IsNotLifted()
    {
        var host = new PhotonHost(new LongForm(), PhotonTheme.Instance, TestSettings.Light, 390, 600)
        {
            SmoothScroll = false,
        };
        var frame = host.RenderFrame(new DisplayListBuilder());
        var low = frame.TextRegions.Last(region => region.Bounds.Bottom <= 600);
        Tap(host, low.Bounds.Center);
        host.RenderFrame(new DisplayListBuilder(), 16);
        host.ViewInsets = new EdgeInsets(0, 0, 0, 300);
        host.RenderFrame(new DisplayListBuilder(), 32);
        host.RenderFrame(new DisplayListBuilder(), 48);

        host.ScrollBy(100, 100, 0, -1000).Should().BeTrue();
        host.RenderFrame(new DisplayListBuilder(), 64);
        frame = host.RenderFrame(new DisplayListBuilder(), 80);

        frame.FocusStops.Single(stop => stop.Id == low.Element.Id).Bounds.Top
            .Should().BeGreaterThan(300, "the field is under the keyboard, where it was scrolled");
        host.Semantics().Where(node => node.Role == SemanticRole.TextField).Min(node => node.Bounds.Y)
            .Should().BeApproximately(frame.TextRegions.Min(region => region.Bounds.Y), 0.5f,
                "the screen is drawn where it was laid out");
    }

    /// <summary>A field a scroll view brought into view is above the keyboard already: the screen
    /// around it stays where it is.</summary>
    [Fact]
    public void AFieldAScrollViewReveals_IsNotLifted()
    {
        var host = new PhotonHost(new LongForm(), PhotonTheme.Instance, TestSettings.Light, 390, 600);
        var frame = host.RenderFrame(new DisplayListBuilder());
        var low = frame.TextRegions.Last(region => region.Bounds.Bottom <= 600);
        Tap(host, low.Bounds.Center);
        host.RenderFrame(new DisplayListBuilder(), 16);

        host.ViewInsets = new EdgeInsets(0, 0, 0, 300);
        host.RenderFrame(new DisplayListBuilder(), 32);
        frame = host.RenderFrame(new DisplayListBuilder(), 48);
        host.RenderFrame(new DisplayListBuilder(), 64);

        var field = frame.TextRegions.Single(region => ReferenceEquals(region.Element, low.Element)).Bounds;
        host.CaretRect()!.Value.Y.Should().BeApproximately(field.Y, 0.5f);
    }

    private sealed class Padded : Primitives.StatefulComponent
    {
        public override VisualNode Build(ComponentContext context) =>
            new SafeArea(new Box(new BoxStyle { Width = SizeValue.Fill, Height = SizeValue.Fill }));
    }

    /// <summary>
    /// The home indicator's inset is under the keyboard once it rises, as Flutter's padding is under
    /// its view insets: a SafeArea at the bottom pads what the keyboard leaves of it, not both.
    /// </summary>
    [Fact]
    public void TheSafeAreaBelowTheKeyboard_CountsOnce()
    {
        var host = new PhotonHost(new Padded(), PhotonTheme.Instance, TestSettings.Light, 390, 600)
        {
            SafeAreaInsets = new EdgeInsets(0, 47, 0, 34),
        };
        var frame = host.RenderFrame(new DisplayListBuilder());
        BoxOf(frame).Bounds.Bottom.Should().BeApproximately(600 - 34, 0.5f);

        host.ViewInsets = new EdgeInsets(0, 0, 0, 300);
        frame = host.RenderFrame(new DisplayListBuilder(), 16);

        BoxOf(frame).Bounds.Bottom.Should().BeApproximately(300, 0.5f,
            "the keyboard already covers the home indicator");
    }

    private static Framework.LayoutNode BoxOf(RealizeResult frame)
    {
        var node = frame.Root;
        while (node.Source is not Box && node.Children.Count > 0) node = node.Children[0];
        return node;
    }

    // ---- the field's kind (#1761) ------------------------------------------------------------------

    private sealed class KindsForm : Primitives.StatefulComponent
    {
        public TextEntryKind Second = TextEntryKind.Phone;

        public void Change(TextEntryKind kind) => SetState(() => Second = kind);

        public override VisualNode Build(ComponentContext context)
        {
            var column = new Column(gap: Space.S2) { Width = SizeValue.Fill };
            column.Add(new TextEntry("", _ => { }, placeholder: "Name"));
            column.Add(new TextEntry("", _ => { }, placeholder: "Phone", kind: Second));
            column.Add(new TextEntry("", _ => { }, placeholder: "Price", kind: TextEntryKind.Decimal));
            column.Add(new TextEntry("", _ => { }, placeholder: "Note", kind: TextEntryKind.Email, lines: 3));
            return column;
        }
    }

    private static (PhotonHost Host, KindsForm Form, TextInputSession Session) OpenKinds()
    {
        var form = new KindsForm();
        var host = new PhotonHost(form, PhotonTheme.Instance, TestSettings.Light, 400, 400);
        var frame = host.RenderFrame(new DisplayListBuilder());
        Tap(host, frame.TextRegions[0].Bounds.Center);
        host.RenderFrame(new DisplayListBuilder(), 16);
        var session = new TextInputSession(host);
        session.Poll().Should().Be(TextInputChange.Began);
        return (host, form, session);
    }

    /// <summary>A keyboard reads what it describes when it opens, so a field of another kind starts it over,
    /// and a multi-line field is prose whatever its kind.</summary>
    [Fact]
    public void TheSession_SaysTheFieldsKind_AndStartsOverForAnother()
    {
        var (host, _, session) = OpenKinds();
        session.Kind.Should().Be(TextEntryKind.Text);

        var seen = new List<(TextInputChange, TextEntryKind)>();
        for (var i = 0; i < 3; i++)
        {
            host.KeyDown("Tab");
            host.RenderFrame(new DisplayListBuilder(), 32 + i);
            seen.Add((session.Poll(), session.Kind));
        }

        seen.Should().Equal(
            (TextInputChange.Retargeted, TextEntryKind.Phone),
            (TextInputChange.Retargeted, TextEntryKind.Decimal),
            (TextInputChange.Retargeted, TextEntryKind.Text));
    }

    [Fact]
    public void AFrameInTheSameField_ChangesNothing()
    {
        var (host, _, session) = OpenKinds();
        host.KeyDown("Tab");
        host.RenderFrame(new DisplayListBuilder(), 32);
        session.Poll().Should().Be(TextInputChange.Retargeted);

        host.RenderFrame(new DisplayListBuilder(), 48);
        session.Poll().Should().Be(TextInputChange.None);
        session.Kind.Should().Be(TextEntryKind.Phone);
    }

    /// <summary>The app changing the kind of the field being edited is another keyboard: it starts over.</summary>
    [Fact]
    public void AKindTheAppChanges_StartsTheKeyboardOver()
    {
        var (host, form, session) = OpenKinds();
        host.KeyDown("Tab");
        host.RenderFrame(new DisplayListBuilder(), 32);
        session.Poll();

        form.Change(TextEntryKind.Email);
        host.RenderFrame(new DisplayListBuilder(), 48);

        session.Poll().Should().Be(TextInputChange.Retargeted);
        session.Kind.Should().Be(TextEntryKind.Email);
    }

    // ---- the autofill a field asks (#2047) ---------------------------------------------------------

    private sealed class AutofillForm : Primitives.StatefulComponent
    {
        public override VisualNode Build(ComponentContext context)
        {
            var column = new Column(gap: Space.S2) { Width = SizeValue.Fill };
            column.Add(new TextEntry("", _ => { }, placeholder: "Name"));
            column.Add(new TextEntry("", _ => { }, placeholder: "Email", kind: TextEntryKind.Email));
            column.Add(new TextEntry("", _ => { }, placeholder: "Phone", kind: TextEntryKind.Phone));
            column.Add(new TextEntry("", _ => { }, placeholder: "Site", kind: TextEntryKind.Url));
            column.Add(new TextEntry("", _ => { }, placeholder: "PIN", kind: TextEntryKind.Number));
            column.Add(new TextEntry("", _ => { }, placeholder: "Price", kind: TextEntryKind.Decimal));
            column.Add(new TextEntry("", _ => { },
                placeholder: "Secret email",
                kind: TextEntryKind.Email,
                obscure: true));
            column.Add(new TextEntry("", _ => { }, placeholder: "Password", obscure: true));
            return column;
        }
    }

    /// <summary>
    /// A field asks the system for an autofill only when its kind names one, and one that hides what is
    /// typed asks for none, whatever its kind. The answer is a value of its own, never a missing one: iOS's
    /// binding of <c>textContentType</c> refuses a null, and a field that asked for no autofill closed the app
    /// that tried to say so. A field with none still tells the keyboard, so the autofill the field before it
    /// asked is not offered here.
    /// </summary>
    [Fact]
    public void TheSession_SaysTheAutofillAFieldAsks_AndNoneIsAnAnswer()
    {
        var host = new PhotonHost(new AutofillForm(), PhotonTheme.Instance, TestSettings.Light, 400, 800);
        var frame = host.RenderFrame(new DisplayListBuilder());
        Tap(host, frame.TextRegions[0].Bounds.Center);
        host.RenderFrame(new DisplayListBuilder(), 16);
        var session = new TextInputSession(host);

        var seen = new List<(string, TextAutofill)>();
        session.Poll().Should().Be(TextInputChange.Began);
        seen.Add((host.TextTarget!.Placeholder!, session.Autofill));
        for (var i = 1; i < 8; i++)
        {
            host.KeyDown("Tab");
            host.RenderFrame(new DisplayListBuilder(), 32 + i);
            session.Poll().Should().Be(TextInputChange.Retargeted);
            seen.Add((host.TextTarget!.Placeholder!, session.Autofill));
        }

        seen.Should().Equal(
            ("Name", TextAutofill.None),
            ("Email", TextAutofill.Email),
            ("Phone", TextAutofill.Phone),
            ("Site", TextAutofill.Url),
            ("PIN", TextAutofill.None),
            ("Price", TextAutofill.None),
            ("Secret email", TextAutofill.None),
            ("Password", TextAutofill.None));
    }

    /// <summary>A money field on Photon: the decimal keypad's edit reaches the app as cents, read in the
    /// culture, and the separator the keypad shows need not be the page's (#1764).</summary>
    [Fact]
    public void AMoneyField_TakesTheKeypadsEdit_AsCents()
    {
        var previous = System.Globalization.CultureInfo.CurrentCulture;
        System.Globalization.CultureInfo.CurrentCulture = new System.Globalization.CultureInfo("pt-PT");
        try
        {
            var handed = new List<long?>();
            var field = new MoneyInput(null, handed.Add, null, Currency.Euro, min: 0, semanticLabel: "Price");
            var host = new PhotonHost(field, PhotonTheme.Instance, TestSettings.Light, 400, 200);
            var frame = host.RenderFrame(new DisplayListBuilder());
            Tap(host, frame.TextRegions[0].Bounds.Center);
            host.RenderFrame(new DisplayListBuilder(), 16);
            var session = new TextInputSession(host);
            session.Poll().Should().Be(TextInputChange.Began);
            session.Kind.Should().Be(TextEntryKind.Decimal);
            host.TextTarget!.Label.Should().Be("Price (€)");

            session.Update(TextEditingValue.Collapsed("12.5", 4)).Should().BeTrue();
            host.RenderFrame(new DisplayListBuilder(), 32);

            handed.Should().Equal([1250L]);
        }
        finally
        {
            System.Globalization.CultureInfo.CurrentCulture = previous;
        }
    }

    // ---- a signed number (#2077) -------------------------------------------------------------------

    /// <summary>A price and a count of days that are never below zero, an adjustment and a temperature that may
    /// be, and an outflow with no minimum and a maximum below zero: what francinebolos-web's forms hold.</summary>
    private sealed class SignedForm : Primitives.StatefulComponent
    {
        public long? Adjustment;
        public int? Offset;

        public override VisualNode Build(ComponentContext context)
        {
            var column = new Column(gap: Space.S2) { Width = SizeValue.Fill };
            column.Add(new MoneyInput(null, _ => { }, null, Currency.Euro, min: 0, semanticLabel: "Price"));
            column.Add(new MoneyInput(Adjustment, value => SetState(() => Adjustment = value), null, Currency.Euro,
                min: -100000, max: 100000, semanticLabel: "Adjustment"));
            column.Add(new NumberInput(Offset, value => SetState(() => Offset = value), null, "°C", min: -10, max: 40,
                semanticLabel: "Offset"));
            column.Add(new NumberInput(null, _ => { }, null, "dias", min: 1, max: 30, semanticLabel: "Days"));
            column.Add(new NumberInput(null, _ => { }, null, "kg", max: -1, semanticLabel: "Outflow"));
            return column;
        }
    }

    /// <summary>
    /// A field that takes a negative value tells the shell a signed kind, which opens a keyboard with the minus
    /// (iOS's numbers and punctuation, Android's digits with the sign): neither of iOS's number pads has one.
    /// Only a minimum of zero or more keeps the pads; a minimum below zero, and none at all, take a sign
    /// (#2077, #2115). The keyboard starts over between a signed field and an unsigned one, since each is another
    /// keyboard, and the minus typed on it reaches the app as a negative value.
    /// </summary>
    [Fact]
    public void AMinimumBelowZero_TellsTheShellASignedKind_AndTheMinusReachesTheApp()
    {
        var previous = System.Globalization.CultureInfo.CurrentCulture;
        System.Globalization.CultureInfo.CurrentCulture = new System.Globalization.CultureInfo("pt-PT");
        try
        {
            var form = new SignedForm();
            var host = new PhotonHost(form, PhotonTheme.Instance, TestSettings.Light, 400, 600);
            var frame = host.RenderFrame(new DisplayListBuilder());
            Tap(host, frame.TextRegions[0].Bounds.Center);
            host.RenderFrame(new DisplayListBuilder(), 16);
            var session = new TextInputSession(host);

            var seen = new List<(TextInputChange, string, TextEntryKind)>();
            seen.Add((session.Poll(), host.TextTarget!.Label!, session.Kind));
            for (var i = 1; i < 5; i++)
            {
                host.KeyDown("Tab");
                host.RenderFrame(new DisplayListBuilder(), 32 + i);
                seen.Add((session.Poll(), host.TextTarget!.Label!, session.Kind));
            }

            seen.Should().Equal(
                (TextInputChange.Began, "Price (€)", TextEntryKind.Decimal),
                (TextInputChange.Retargeted, "Adjustment (€)", TextEntryKind.SignedDecimal),
                (TextInputChange.Retargeted, "Offset (°C)", TextEntryKind.SignedNumber),
                (TextInputChange.Retargeted, "Days (dias)", TextEntryKind.Number),
                (TextInputChange.Retargeted, "Outflow (kg)", TextEntryKind.SignedNumber));

            // Back to the adjustment, and the minus typed on its keyboard: the Euribor of 2020.
            host.KeyDown("Tab", KeyModifiers.Shift);
            host.KeyDown("Tab", KeyModifiers.Shift);
            host.KeyDown("Tab", KeyModifiers.Shift);
            host.RenderFrame(new DisplayListBuilder(), 48);
            session.Poll().Should().Be(TextInputChange.Retargeted);
            session.Kind.Should().Be(TextEntryKind.SignedDecimal);
            session.Update(TextEditingValue.Collapsed("-0,5", 4)).Should().BeTrue();
            host.RenderFrame(new DisplayListBuilder(), 64);
            form.Adjustment.Should().Be(-50);

            host.KeyDown("Tab");
            host.RenderFrame(new DisplayListBuilder(), 80);
            session.Poll().Should().Be(TextInputChange.Retargeted);
            session.Update(TextEditingValue.Collapsed("-5", 2)).Should().BeTrue();
            host.RenderFrame(new DisplayListBuilder(), 96);
            form.Offset.Should().Be(-5);
        }
        finally
        {
            System.Globalization.CultureInfo.CurrentCulture = previous;
        }
    }
}
