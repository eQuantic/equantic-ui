using eQuantic.UI.Code;
using eQuantic.UI.Components;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Engine;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// EDITING code with a keyboard and a mouse, through the host — the half the model cannot test.
/// <para>
/// Every test renders a frame between the events, and that is the point rather than ceremony: each
/// keystroke calls back into the app, the app calls SetState, and Build hands back brand new nodes.
/// Anything the host remembers as an OBJECT is pointing at a corpse by the time the next key
/// arrives, which is why the surface is resolved by PATH and carries a controller that is not.
/// </para>
/// </summary>
public class CodeEditorSurfaceTests
{
    private sealed class FixedWidthMeasurer : Framework.ITextMeasurer
    {
        public Framework.TextMeasurement Measure(string text, TypeStyle style, TypeScale typeScale,
            float maxWidth, int maxLines) =>
            new(text.Length * 8f, style.LineHeight, style.LineHeight,
                [new Framework.MeasuredLine(text.Length * 8f, false)]);
    }

    private static (PhotonHost Host, CodeSurface Surface, Rect Bounds) Open(string code)
    {
        var editor = new CodeEditor(code, "csharp") { ShowLineNumbers = false };
        var host = new PhotonHost(editor, PhotonTheme.Instance, TestSettings.Light, 400, 300,
            new FixedWidthMeasurer())
        {
            TextRasterizer = new FixedWidthRasterizer(),
        };
        // TWO frames. How wide the viewport turned out to be is layout's answer, not the author's,
        // so it comes back the way its height does — reported from the realized frame and folded in
        // on the next one. The first frame is as wide as the CODE; from the second the surface is
        // as wide as the space you can click in, which is what a pointer test is about. A host
        // renders continuously, so this is the steady state, not a special case.
        host.RenderFrame(new DisplayListBuilder());
        var frame = host.RenderFrame(new DisplayListBuilder());
        var region = frame.CodeRegions.Single();
        return (host, region.Surface, region.Bounds);
    }

    private static void Press(PhotonHost host, string key, KeyModifiers modifiers = KeyModifiers.None)
    {
        host.KeyDown(key, modifiers);
        host.RenderFrame(new DisplayListBuilder());
    }

    private static void Type(PhotonHost host, string text)
    {
        foreach (var c in text)
        {
            host.TextInput(c.ToString());
            host.RenderFrame(new DisplayListBuilder());
        }
    }

    // ---- reaching it -----------------------------------------------------------------------------

    [Fact]
    public void AClickPutsTheCaretWhereItWasAimed()
    {
        var (host, surface, bounds) = Open("var a = 1;\nvar b = 2;\nvar c = 3;");

        // Line 1, column 4 — dead centre of a character, so no rounding argument.
        host.PressDown(bounds.X + surface.Grid().Origin.X + 4 * surface.Grid().Cell.Width,
            bounds.Y + surface.Grid().Origin.Y + 1 * surface.Grid().Cell.Height + surface.Grid().Cell.Height / 2);
        host.PressUp(bounds.X, bounds.Y);
        host.RenderFrame(new DisplayListBuilder());

        surface.Engine().Caret.Should().Be(new CodePosition(1, 4));
    }

    [Fact]
    public void APointerPastTheEndOfALineLandsAtItsEnd_NotOutsideTheDocument()
    {
        var (host, surface, bounds) = Open("short\nlonger line here");

        host.PressDown(bounds.X + surface.Grid().Origin.X + 200, bounds.Y + surface.Grid().Origin.Y + 2);
        host.PressUp(bounds.X, bounds.Y);
        host.RenderFrame(new DisplayListBuilder());

        surface.Engine().Caret.Should().Be(new CodePosition(0, "short".Length));
    }

    [Fact]
    public void DraggingDrawsASelection_AndItSurvivesTheRebuildEachFrameCauses()
    {
        var (host, surface, bounds) = Open("one two three");
        var y = bounds.Y + surface.Grid().Origin.Y + surface.Grid().Cell.Height / 2;

        host.PressDown(bounds.X + surface.Grid().Origin.X, y);
        host.PointerMove(bounds.X + surface.Grid().Origin.X + 7 * surface.Grid().Cell.Width, y);
        host.RenderFrame(new DisplayListBuilder());
        host.PressUp(bounds.X + surface.Grid().Origin.X + 7 * surface.Grid().Cell.Width, y);

        surface.Engine().Document.TextIn(surface.Engine().Selection).Should().Be("one two");
    }

    /// <summary>
    /// Shift-click EXTENDS the selection from where it was, on this host as on the web — both hand
    /// the press to the same model, which is the only place that decides what Shift means. The host
    /// used to decide it itself, and set the caret whatever the modifiers said.
    /// </summary>
    [Fact]
    public void ShiftClickExtendsTheSelectionFromWhereItWas()
    {
        var (host, surface, bounds) = Open("one two three");
        var y = bounds.Y + surface.Grid().Origin.Y + surface.Grid().Cell.Height / 2;
        float X(int column) => bounds.X + surface.Grid().Origin.X + column * surface.Grid().Cell.Width;

        host.PressDown(X(4), y);
        host.PressUp(X(4), y);
        host.RenderFrame(new DisplayListBuilder());
        host.PressDown(X(13), y, modifiers: KeyModifiers.Shift);
        host.PressUp(X(13), y);
        host.RenderFrame(new DisplayListBuilder());

        surface.Engine().Document.TextIn(surface.Engine().Selection).Should().Be("two three");
    }

    // ---- typing ----------------------------------------------------------------------------------

    [Fact]
    public void TypingReachesTheDocument_AndTheAppHearsAboutIt()
    {
        var changes = new List<string>();
        var moves = new List<CodeRange>();
        var editor = new CodeEditor("", "csharp")
        {
            ShowLineNumbers = false,
            OnChanged = changes.Add,
            OnSelectionChanged = moves.Add,
        };
        var host = new PhotonHost(editor, PhotonTheme.Instance, TestSettings.Light, 400, 300)
        {
            TextRasterizer = new FixedWidthRasterizer(),
        };
        var frame = host.RenderFrame(new DisplayListBuilder());
        var region = frame.CodeRegions.Single();
        host.PressDown(region.Bounds.X + 4, region.Bounds.Y + 4);
        host.PressUp(region.Bounds.X + 4, region.Bounds.Y + 4);

        Type(host, "var x");

        region.Surface.Engine().Document.Text.Should().Be("var x");
        // One per character. The click moved the caret and changed nothing, so it is heard as a
        // MOVE: a status bar showing line:column listens to that, and an app re-reading the
        // document on every change no longer does it for a click.
        changes.Should().HaveCount(5);
        changes[^1].Should().Be("var x");
        moves.Should().HaveCount(5, "each character moved the caret, and the click left it where it was");
    }

    [Fact]
    public void EnterMakesALine_AndKeepsTheIndentation()
    {
        var (host, surface, bounds) = Open("    if (x) {");
        Focus(host, surface, bounds);
        Press(host, "End");
        Press(host, "Enter");

        surface.Engine().Document.Lines.Should().Equal(["    if (x) {", "        "],
            "a block opened, so the body steps in");
    }

    [Fact]
    public void TabIndentsInsteadOfLeaving()
    {
        var (host, surface, bounds) = Open("one\ntwo");
        Focus(host, surface, bounds);
        Press(host, "a", KeyModifiers.Command);   // everything
        Press(host, "Tab");

        surface.Engine().Document.Lines.Should().Equal("    one", "    two");
    }

    [Fact]
    public void UndoTakesBackARunOfTyping_ThroughTheHost()
    {
        var (host, surface, bounds) = Open("");
        Focus(host, surface, bounds);
        Type(host, "hello");

        Press(host, "z", KeyModifiers.Command);

        surface.Engine().Document.Text.Should().BeEmpty();

        Press(host, "z", KeyModifiers.Command | KeyModifiers.Shift);
        surface.Engine().Document.Text.Should().Be("hello", "and redo puts it back");
    }

    [Fact]
    public void ArrowsMoveTheCaret_AndShiftExtendsFromWhereItWas()
    {
        var (host, surface, bounds) = Open("abcdef");
        Focus(host, surface, bounds);
        Press(host, "ArrowRight");
        Press(host, "ArrowRight");
        Press(host, "ArrowRight", KeyModifiers.Shift);
        Press(host, "ArrowRight", KeyModifiers.Shift);

        surface.Engine().Document.TextIn(surface.Engine().Selection).Should().Be("cd");
    }

    [Fact]
    public void EscapeLEAVESTheEditor_RatherThanBeingSwallowed()
    {
        var (host, surface, bounds) = Open("code");
        Focus(host, surface, bounds);
        host.FocusedId.Should().NotBeNull();

        Press(host, "Escape");
        host.FocusedId.Should().BeNull("an editor that traps Escape is one you cannot get out of");
    }

    [Fact]
    public void AReadOnlyEditorTakesTheCaretButNotTheKeys()
    {
        var editor = new CodeEditor("fixed", "csharp") { ShowLineNumbers = false, ReadOnly = true };
        var host = new PhotonHost(editor, PhotonTheme.Instance, TestSettings.Light, 400, 300)
        {
            TextRasterizer = new FixedWidthRasterizer(),
        };
        var frame = host.RenderFrame(new DisplayListBuilder());
        var region = frame.CodeRegions.Single();
        host.PressDown(region.Bounds.X + 4, region.Bounds.Y + 4);
        host.PressUp(region.Bounds.X + 4, region.Bounds.Y + 4);

        Type(host, "x");
        Press(host, "Enter");

        region.Surface.Engine().Document.Text.Should().Be("fixed", "reading is not writing");
        // …but the caret is there, because selecting and copying are reading.
        host.FocusedId.Should().NotBeNull();
    }

    // ---- what is DRAWN ----------------------------------------------------------------------------

    [Fact]
    public void TheCaretAndTheSelectionAreDrawnWhereTheModelSaysTheyAre()
    {
        var (host, surface, bounds) = Open("one two three\nsecond line");
        Focus(host, surface, bounds);
        Press(host, "ArrowRight");
        Press(host, "ArrowRight");
        Press(host, "ArrowRight", KeyModifiers.Shift);

        var builder = new DisplayListBuilder();
        host.RenderFrame(builder, 0);
        var commands = builder.Build().Commands.ToArray();

        var caret = commands.Last(c => c.Kind == DrawCommandKind.FillRRect
            && MathF.Abs(c.Shape.Rect.Width - 2f) < 0.01f);
        caret.Shape.Rect.X.Should().BeApproximately(
            bounds.X + surface.Grid().Origin.X + 3 * surface.Grid().Cell.Width, 0.01f);
        caret.Shape.Rect.Y.Should().BeApproximately(bounds.Y + surface.Grid().Origin.Y, 0.01f);

        var band = commands.First(c => c.Kind == DrawCommandKind.FillRRect
            && MathF.Abs(c.Shape.Rect.Width - surface.Grid().Cell.Width) < 0.01f
            && MathF.Abs(c.Shape.Rect.Height - surface.Grid().Cell.Height) < 0.01f);
        band.Shape.Rect.X.Should().BeApproximately(
            bounds.X + surface.Grid().Origin.X + 2 * surface.Grid().Cell.Width, 0.01f);
    }

    /// <summary>
    /// The code is DRAWN on the cells the caret is placed on (defect 12): a tab as the spaces up to
    /// its stop, and a wide character in a box two cells wide. The caret after a tab stood one cell
    /// in while the glyph after it was drawn at the stop, or wherever the font put it.
    /// </summary>
    [Fact]
    public void TheGlyphAfterATabIsDrawnWhereTheCaretBeforeItStands()
    {
        var (host, surface, bounds) = Open("\tx");
        Focus(host, surface, bounds);
        surface.Engine().Selection = new CodeRange(new CodePosition(0, 1));

        var builder = new DisplayListBuilder();
        host.RenderFrame(builder, 0);
        var commands = builder.Build().Commands.ToArray();

        var caret = commands.Last(c => c.Kind == DrawCommandKind.FillRRect
            && MathF.Abs(c.Shape.Rect.Width - 2f) < 0.01f);
        var glyph = commands.Single(c => c.Kind == DrawCommandKind.Texture
            && MathF.Abs(c.Shape.Rect.Width - surface.Grid().Cell.Width) < 0.01f);
        caret.Shape.Rect.X.Should().BeApproximately(
            bounds.X + surface.Grid().Origin.X + 4 * surface.Grid().Cell.Width, 0.01f, "the tab runs to its stop");
        glyph.Shape.Rect.X.Should().BeApproximately(caret.Shape.Rect.X, 0.01f,
            "and the x is drawn where the caret before it stands");
    }

    [Fact]
    public void AnEmojiWithASkinToneIsDrawnInItsTwoCells()
    {
        var (host, surface, bounds) = Open("\u270C\U0001F3FBx");

        var builder = new DisplayListBuilder();
        host.RenderFrame(builder, 0);
        var x = builder.Build().Commands.ToArray()
            .Where(c => c.Kind == DrawCommandKind.Texture
                && MathF.Abs(c.Shape.Rect.Width - surface.Grid().Cell.Width) < 0.01f)
            .OrderBy(c => c.Shape.Rect.X)
            .Last();

        x.Shape.Rect.X.Should().BeApproximately(
            bounds.X + surface.Grid().Origin.X + 2 * surface.Grid().Cell.Width, 0.01f,
            "the emoji's box is two cells wide, and the x after it starts where the caret after it stands");
    }

    /// <summary>
    /// ⌘/ over three lines rewrites them in ONE edit, and the highlighter re-coloured only the first,
    /// so the line it emptied kept a comment token longer than itself. The block threw drawing it,
    /// and Photon's boundary put the failure panel where the editor had been.
    /// </summary>
    [Fact]
    public void CommentingOutSeveralLines_LeavesTheEditorOnScreen()
    {
        var (host, surface, bounds) = Open("// a\n//\n// b");
        Focus(host, surface, bounds);
        surface.Engine().Selection = new CodeRange(new CodePosition(0, 0), new CodePosition(2, 4));

        Press(host, "/", KeyModifiers.Command);

        surface.Engine().Document.Text.Should().Be("a\n\nb");
        host.Boundary.Contained.Should().BeEmpty("the editor drew the lines ⌘/ rewrote");
    }

    /// <summary>
    /// The block draws what the TEXT says, and a token is only its colour. A token that outlived its
    /// text (a line an edit emptied, while the highlighter still held its comment) threw when the
    /// block went to draw it. Whatever keeps the tokens honest, the drawing does not depend on it.
    /// </summary>
    [Fact]
    public void ATokenLongerThanItsLineIsDrawnAsFarAsTheLineGoes()
    {
        var stale = new CodeHighlighter(CodeLanguages.CSharp);
        stale.TokensFor(CodeDocument.FromText("// a\n// long comment\nb"), 2);
        var block = new CodeBlock("")
        {
            Document = CodeDocument.FromText("a\n\nb"),
            Language = CodeLanguages.CSharp,
            Highlighter = stale,
            ShowLineNumbers = false,
        };
        var host = new PhotonHost(block, PhotonTheme.Instance, TestSettings.Light, 400, 300, new FixedWidthMeasurer())
        {
            TextRasterizer = new FixedWidthRasterizer(),
        };

        host.RenderFrame(new DisplayListBuilder());

        host.Boundary.Contained.Should().BeEmpty("the block drew every line, the empty one too");
    }

    [Fact]
    public void TheGlyphAfterAWideCharacterIsDrawnTwoCellsOn()
    {
        var (host, surface, bounds) = Open("\u4E2Dx");

        var builder = new DisplayListBuilder();
        host.RenderFrame(builder, 0);
        var glyphs = builder.Build().Commands.ToArray()
            .Where(c => c.Kind == DrawCommandKind.Texture
                && MathF.Abs(c.Shape.Rect.Width - surface.Grid().Cell.Width) < 0.01f)
            .OrderBy(c => c.Shape.Rect.X)
            .ToArray();

        glyphs.Should().HaveCount(2, "the ideograph and the x");
        glyphs[1].Shape.Rect.X.Should().BeApproximately(
            bounds.X + surface.Grid().Origin.X + 2 * surface.Grid().Cell.Width, 0.01f,
            "the ideograph's box is two cells wide, whatever its glyph measures");
        surface.Engine().CaretRect(new CodePosition(0, 1)).X.Should().BeApproximately(
            surface.Grid().Origin.X + 2 * surface.Grid().Cell.Width, 0.01f);
    }

    /// <summary>Hangul that is no syllable stands in a box as wide as its cells, so what follows it is drawn where the caret
    /// before it stands (#860).</summary>
    [Theory]
    [InlineData("\u1161", 2)]
    [InlineData("\u1100\u1100", 4)]
    [InlineData("\u1100\u1100\u1100", 6)]
    [InlineData("\u1100\u1161\u11A8", 2)]
    public void TheGlyphAfterHangulIsDrawnAfterItsBlocks(string hangul, int cells)
    {
        var (host, surface, bounds) = Open(hangul + "x");

        var builder = new DisplayListBuilder();
        host.RenderFrame(builder, 0);
        var last = builder.Build().Commands.ToArray()
            .Where(c => c.Kind == DrawCommandKind.Texture).OrderBy(c => c.Shape.Rect.X).Last();

        var after = surface.Grid().Origin.X + cells * surface.Grid().Cell.Width;
        last.Shape.Rect.X.Should().BeApproximately(bounds.X + after, 0.01f, "the x stands after the blocks");
        surface.Engine().CaretRect(new CodePosition(0, hangul.Length)).X.Should().BeApproximately(after, 0.01f);
    }

    /// <summary>
    /// The caret is painted AFTER the code, over everything the block drew for its line. It was
    /// painted before, and the active line's wash, opaque and always under the caret, covered it: the
    /// caret never showed on the line it was on. The web had the same defect wherever a bracket
    /// beside the caret raised a decoration layer over it, the end of every line ending in `)`, `{`
    /// or `}` (defect 18, docs/CODE-EDITOR-PLAN.md).
    /// </summary>
    [Fact]
    public void TheCaretIsPaintedOverEverythingTheCodeDrew()
    {
        var (host, surface, bounds) = Open("if (ready) {\n}");
        Focus(host, surface, bounds);
        Press(host, "End");

        var builder = new DisplayListBuilder();
        host.RenderFrame(builder, 0);
        var commands = builder.Build().Commands.ToArray();

        var at = Array.FindLastIndex(commands, c => c.Kind == DrawCommandKind.FillRRect
            && MathF.Abs(c.Shape.Rect.Width - 2f) < 0.01f);
        at.Should().BeGreaterThan(-1, "a focused editor draws its caret");
        var caret = commands[at].Shape.Rect;

        // The wash that covered it is still drawn, under it, so this exercises the covering case …
        commands.Take(at).Should().Contain(c => c.Kind == DrawCommandKind.FillRRect
            && Covers(c.Shape.Rect, caret), "the active line's wash lies under the caret");
        // … and nothing drawn after the caret lies over it.
        commands.Skip(at + 1).Should().NotContain(c =>
            (c.Kind == DrawCommandKind.FillRRect || c.Kind == DrawCommandKind.Texture)
            && Covers(c.Shape.Rect, caret));
    }

    /// <summary>
    /// The pointer is a beam over the code and an arrow over the numbers beside it, as in every
    /// editor. It stayed an arrow over the code: the host DERIVES the pointer from the regions a
    /// frame registers, a text field's among them, and the code's was the one kind it never asked
    /// about (found by hand in the dashboard, #359).
    /// </summary>
    [Fact]
    public void ThePointerIsABeamOverTheCode_AndAnArrowOverTheGutter()
    {
        var editor = new CodeEditor("var a = 1;\nvar b = 2;", "csharp") { ShowLineNumbers = true };
        var host = new PhotonHost(editor, PhotonTheme.Instance, TestSettings.Light, 400, 300,
            new FixedWidthMeasurer())
        {
            TextRasterizer = new FixedWidthRasterizer(),
        };
        host.RenderFrame(new DisplayListBuilder());
        var code = host.RenderFrame(new DisplayListBuilder()).CodeRegions.Single().Bounds;

        host.CursorAt(code.X + 4, code.Y + 4).Should().Be(CursorShape.Text);
        // The gutter sits beside the code, outside the surface: the page's own pointer.
        host.CursorAt(code.X - 4, code.Y + 4).Should().Be(CursorShape.Default);
    }

    // ---- the platform's input ---------------------------------------------------------------------

    /// <summary>
    /// An input method, through the host: the marked text is IN the document while it is composed,
    /// and the commit lands as one edit. The host tracked a composition it never showed; the model
    /// shows it now, underlined, where it will land.
    /// </summary>
    [Fact]
    public void AnInputMethodComposesInTheDocument_AndCommitsAsOneEdit()
    {
        var (host, surface, bounds) = Open("ab");
        Focus(host, surface, bounds);
        surface.Engine().Selection = new CodeRange(new CodePosition(0, 1));

        host.SetMarkedText("k");
        host.RenderFrame(new DisplayListBuilder());
        surface.Engine().Document.Text.Should().Be("akb");
        surface.Engine().Composition.Should().NotBeNull();

        // The marked text GROWS in place: marking is not committing, so the second one replaces
        // the first rather than landing beside it.
        host.SetMarkedText("ka");
        host.RenderFrame(new DisplayListBuilder());
        surface.Engine().Document.Text.Should().Be("akab");
        surface.Engine().Composition.Should().NotBeNull();

        // The platform's commit, through the door its input client calls.
        host.CommitText("か");
        host.RenderFrame(new DisplayListBuilder());
        surface.Engine().Document.Text.Should().Be("aかb");
        surface.Engine().Composition.Should().BeNull();
        surface.Engine().Undo();
        surface.Engine().Document.Text.Should().Be("ab");
    }

    /// <summary>
    /// A composition the model refuses is one the host does not claim. A read-only editor answers
    /// false to it, and the host kept the marked text anyway and said so, and the platform asks the
    /// host, not the model, whether anything is marked. Found in review.
    /// </summary>
    [Fact]
    public void AReadOnlyEditorMarksNothing_AndTheHostDoesNotClaimItDid()
    {
        var editor = new CodeEditor("ab", "csharp") { ShowLineNumbers = false, ReadOnly = true };
        var host = new PhotonHost(editor, PhotonTheme.Instance, TestSettings.Light, 400, 300,
            new FixedWidthMeasurer())
        {
            TextRasterizer = new FixedWidthRasterizer(),
        };
        host.RenderFrame(new DisplayListBuilder());
        var region = host.RenderFrame(new DisplayListBuilder()).CodeRegions.Single();
        Focus(host, region.Surface, region.Bounds);

        host.SetMarkedText("k").Should().BeFalse("the model refused it");
        host.HasMarkedText.Should().BeFalse("the platform asks the host whether anything is marked");
        region.Surface.Engine().Document.Text.Should().Be("ab");
        host.SetMarkedText("").Should().BeTrue("a cancellation still clears the host's own marker");
    }

    [Fact]
    public void LeavingTheEditorCancelsAComposition()
    {
        var (host, surface, bounds) = Open("ab");
        Focus(host, surface, bounds);
        surface.Engine().Selection = new CodeRange(new CodePosition(0, 1));
        host.SetMarkedText("x");
        host.RenderFrame(new DisplayListBuilder());

        // A press on empty space ends editing, as in every form on every platform.
        host.PressDown(bounds.X + 2, bounds.Y + bounds.Height + 30);
        host.PressUp(bounds.X + 2, bounds.Y + bounds.Height + 30);
        host.RenderFrame(new DisplayListBuilder());

        surface.Engine().Document.Text.Should().Be("ab");
        surface.Engine().Composition.Should().BeNull();
    }

    /// <summary>
    /// A caret the keyboard moved out of the viewport is brought back into it. Arrowing past the
    /// bottom of a code viewport on Photon left you typing somewhere you could not see; the browser
    /// already scrolled its caret into view, and now both hosts do it for the model's reason, the
    /// caret having MOVED.
    /// </summary>
    [Fact]
    public void ACaretMovedPastTheViewportIsBroughtIntoView()
    {
        var code = string.Join("\n", Enumerable.Range(0, 80).Select(i => $"line {i}"));
        var editor = new CodeEditor(code, "csharp") { ShowLineNumbers = false, MaxHeight = 120 };
        var host = new PhotonHost(editor, PhotonTheme.Instance, TestSettings.Light, 400, 300,
            new FixedWidthMeasurer())
        {
            TextRasterizer = new FixedWidthRasterizer(),
        };
        host.RenderFrame(new DisplayListBuilder());
        var frame = host.RenderFrame(new DisplayListBuilder());
        var region = frame.CodeRegions.Single();
        Focus(host, region.Surface, region.Bounds);

        for (var i = 0; i < 20; i++) Press(host, "ArrowDown");
        host.RenderFrame(new DisplayListBuilder());
        var after = host.RenderFrame(new DisplayListBuilder());

        var viewport = after.ScrollRegions.First(r => r.Axis == ScrollAxis.Vertical
            && Positions.IsUnder(region.Element, r.Element));
        host.ScrollOffsetOf(viewport.Element).Should().BeGreaterThan(0, "the viewport followed the caret");

        var code2 = after.CodeRegions.Single();
        var caretY = code2.Bounds.Y + code2.Surface.Model.Carets[0].Y;
        caretY.Should().BeInRange(viewport.Bounds.Y, viewport.Bounds.Y + viewport.Bounds.Height);
    }

    [Fact]
    public void TheHostSaysWhichKeyboardTraditionItsUsersLiveIn()
    {
        var editor = new CodeEditor("one two three", "csharp") { ShowLineNumbers = false };
        var host = new PhotonHost(editor, PhotonTheme.Instance, TestSettings.Light, 400, 300,
            new FixedWidthMeasurer())
        {
            TextRasterizer = new FixedWidthRasterizer(),
            KeyboardConvention = KeyboardConvention.Standard,
        };
        host.RenderFrame(new DisplayListBuilder());
        var region = host.RenderFrame(new DisplayListBuilder()).CodeRegions.Single();
        Focus(host, region.Surface, region.Bounds);
        region.Surface.Engine().Selection = new CodeRange(new CodePosition(0, 13));

        Press(host, "ArrowLeft", KeyModifiers.Command);

        region.Surface.Engine().Caret.Column.Should().Be(8, "Ctrl+← is one word back outside Apple's");
    }

    [Fact]
    public void AnEditorWithNoCaptionIsNamedInTheLanguageOfItsInterface()
    {
        // The name was a literal, so a Portuguese screen reader heard "Code editor" in a window
        // that said everything else in Portuguese.
        var previous = System.Globalization.CultureInfo.CurrentUICulture;
        try
        {
            System.Globalization.CultureInfo.CurrentUICulture =
                System.Globalization.CultureInfo.GetCultureInfo("pt-BR");
            Open("var x = 1;").Surface.Label.Should().Be("Editor de código");
        }
        finally
        {
            System.Globalization.CultureInfo.CurrentUICulture = previous;
        }
    }

    private static bool Covers(Rect outer, Rect inner) =>
        outer.X <= inner.X + 0.01f && outer.Y <= inner.Y + 0.01f
        && outer.X + outer.Width >= inner.X + inner.Width - 0.01f
        && outer.Y + outer.Height >= inner.Y + inner.Height - 0.01f;

    /// <summary>
    /// A selection across lines is a BAND PER LINE, not one rectangle: a single rectangle over the
    /// range would cover the indentation of lines the range never touched.
    /// </summary>
    [Fact]
    public void AMultiLineSelectionDrawsOneBandPerLine()
    {
        var (host, surface, bounds) = Open("first line\nsecond\nthird line");
        Focus(host, surface, bounds);
        Press(host, "a", KeyModifiers.Command);

        var builder = new DisplayListBuilder();
        host.RenderFrame(builder, 0);
        // Past the gutter: the active-line WASH is the same height and spans the whole row, and
        // it is not what this is about.
        var bands = builder.Build().Commands.ToArray()
            .Where(c => c.Kind == DrawCommandKind.FillRRect
                && MathF.Abs(c.Shape.Rect.Height - surface.Grid().Cell.Height) < 0.01f
                && c.Shape.Rect.X >= bounds.X + surface.Grid().Origin.X - 0.01f)
            .ToArray();

        bands.Select(b => MathF.Round(b.Shape.Rect.Y)).Distinct().Should().HaveCount(3,
            "one per line of the range");
        bands[0].Shape.Rect.Y.Should().BeApproximately(bounds.Y + surface.Grid().Origin.Y, 0.01f);
        bands[2].Shape.Rect.Y.Should().BeApproximately(
            bounds.Y + surface.Grid().Origin.Y + 2 * surface.Grid().Cell.Height, 0.01f);
    }

    /// <summary>
    /// NOTHING SCROLLS INSIDE THE SURFACE. The caret and the selection are painted against the
    /// surface's own box, so anything that scrolled beneath it would move the code out from under
    /// them: scroll a long line sideways and the text travels while the marks stay put, and a
    /// pointer is read at the column it would have hit had nothing scrolled. It shipped that way —
    /// the block scrolled itself, and every mark in an editor was a line and a half off once you
    /// went right. The viewport belongs OUTSIDE the surface, so the surface travels with the code
    /// and the arithmetic is true wherever the file is scrolled to.
    /// </summary>
    [Fact]
    public void TheViewportIsOutsideTheSurface_SoTheMarksTravelWithTheCode()
    {
        var editor = new CodeEditor("short\n" + new string('x', 400), "csharp") { MaxHeight = 200 };
        var built = editor.Build(new ComponentContext(PhotonTheme.Instance));

        var surface = FindSurface(built);
        surface.Should().NotBeNull("the editor is built around one");
        ScrollersUnder(surface!.Child).Should().Be(0,
            "a scroll view under the surface puts the code in one coordinate space and the marks "
            + "in another — CodeBlock.Standalone is what keeps it out");

        // …and the scrolling did not simply disappear: both axes are still there, above it.
        ScrollersUnder(built).Should().BeGreaterThanOrEqualTo(2, "sideways for long lines, down for a long file");
    }

    /// <summary>
    /// THE GUTTER IS OUTSIDE THE SIDEWAYS SCROLL, and the code is inside it.
    /// <para>
    /// Two arrangements were tried and both were wrong in the same way. Inside the scroll, the
    /// numbers left with the code and a reader lost the number of the line they were reading.
    /// Overlaid on top of it, the code slid UNDER an opaque column and real characters disappeared —
    /// `using` became `eQuantic.UI.Core;`.
    /// </para>
    /// <para>
    /// Beside it, both stay true with nothing compensating for anything, and the price is the one
    /// paid here: ContentLeft counts from where the CODE begins, so the caret, the selection and
    /// every decoration all start there. That is why this test and the ones above travel together.
    /// </para>
    /// </summary>
    [Fact]
    public void TheGutterIsOutsideTheSidewaysScroll_SoTheCodeNeverSlidesUnderIt()
    {
        var editor = new CodeEditor("short\n" + new string('x', 400), "csharp");
        var built = editor.Build(new ComponentContext(PhotonTheme.Instance));

        var sideways = FindScroll(built, ScrollAxis.Horizontal);
        sideways.Should().NotBeNull("long lines scroll");
        FindGutter(sideways!).Should().BeNull(
            "inside the scroll the numbers leave with the code");
        FindGutter(built).Should().NotBeNull("…but they are somewhere, beside it");
    }

    /// <summary>Column zero counts from the CODE, not from the gutter — the change that made a
    /// pinned gutter possible, stated where it can fail.</summary>
    [Fact]
    public void ColumnZeroCountsFromTheCode()
    {
        var narrow = new CodeBlock.CodeMetrics(TypeStyle.OfSize(12, FontWeight.Regular, 0f, TypeScaling.Platform), 17, 7, GutterWidth: 20);
        var wide = narrow with { GutterWidth = 200 };

        // A file with a thousand lines has a wider gutter than one with ten, and column zero is in
        // the same place in both: it counts from the CODE. Were it still measured past the gutter,
        // ten times the gutter would move every caret, band and decoration ten times as far.
        wide.ContentLeft.Should().Be(narrow.ContentLeft);
    }

    private static ScrollView? FindScroll(VisualNode node, ScrollAxis axis) => node switch
    {
        ScrollView view when view.Axis == axis => view,
        _ => Children(node).Select(child => FindScroll(child, axis)).FirstOrDefault(f => f is not null),
    };

    /// <summary>A gutter cell is the only Text carrying a LINE NUMBER — tabular, and a bare int.</summary>
    private static Text? FindGutter(VisualNode node) => node switch
    {
        Text text when text.Tabular && int.TryParse(text.Content, out _) => text,
        _ => Children(node).Select(FindGutter).FirstOrDefault(found => found is not null),
    };

    private static CodeSurface? FindSurface(VisualNode node) => node switch
    {
        CodeSurface surface => surface,
        _ => Children(node).Select(FindSurface).FirstOrDefault(found => found is not null),
    };

    private static int ScrollersUnder(VisualNode node) =>
        (node is ScrollView ? 1 : 0) + Children(node).Sum(ScrollersUnder);

    /// <summary>
    /// Every child, whatever the wrapper. A walker that stops at a node it does not know reports
    /// "not found" and "none below" with equal confidence — the first shape this test did not know
    /// (a Row) turned an invariant about scroll views into a test that walked three levels and gave
    /// up.
    /// </summary>
    private static IEnumerable<VisualNode> Children(VisualNode node) => node switch
    {
        CodeSurface surface => [surface.Child],
        ScrollView view => [view.Child],
        Box box => box.Child is { } child ? [child] : [],
        Stack stack => stack.Children,
        Positioned positioned => [positioned.Child],
        Shortcut shortcut => [shortcut.Child],
        Flexible flexible => [flexible.Child],
        FlexNode flex => flex,
        UiComponent component => [component.Build(new ComponentContext(PhotonTheme.Instance))],
        InheritedComponent inherited => [inherited.Child],
        _ => [],
    };

    private static void Focus(PhotonHost host, CodeSurface surface, Rect bounds)
    {
        host.PressDown(bounds.X + surface.Grid().Origin.X, bounds.Y + surface.Grid().Origin.Y + 2);
        host.PressUp(bounds.X + surface.Grid().Origin.X, bounds.Y + surface.Grid().Origin.Y + 2);
        host.RenderFrame(new DisplayListBuilder());
        surface.Engine().Selection = new CodeRange(CodePosition.Start);
    }
}
