using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// A cut line ends ONE way, and every measurer on this machine is asked the same question.
///
/// <para>
/// `ITextMeasurer.Measure` has promised "truncated to maxLines with a trailing ellipsis" since it was
/// written, and a cut line used to end four different ways. The web drew the mark with CSS; Android
/// put the character into the string itself; CoreText and DirectWrite cut and drew nothing, with the
/// exemption written in one platform class's doc comment — where nobody reading the interface would
/// find it. Nothing asked the implementations whether they met the contract, which is why the answer
/// could differ per platform for as long as it did.
/// </para>
///
/// <para>
/// The fix is Flutter's shape: the truncation happens in the LAYOUT, so the width a measurer reports
/// already includes the mark and the glyphs a rasterizer draws are the same line. `didExceedMaxLines`
/// is their `Ellipsized` — the neutral fact that a cut happened, readable without knowing how any
/// platform drew it.
/// </para>
///
/// <para>
/// This suite runs against whatever is available where it executes: the reference measurer always,
/// CoreText on a Mac, DirectWrite on Windows. A platform this machine cannot host is not silently
/// skipped — the implementations exercised are asserted, so a suite that quietly tested nothing
/// fails instead.
/// </para>
///
/// <para>
/// Every one of them meets the contract. DirectWrite was the last: it cut and drew nothing, and this
/// file carried it as WITHHOLDING, with its own assertion that a cut line there still measured
/// exactly as wide as the wrap, so the exemption would fail the day it closed (raised by Copilot on
/// #136). It closed when DirectWrite's own trimming cut the rebuilt line (#170), on a Windows box.
/// </para>
/// </summary>
public class TruncationContractTests
{
    /// <summary>Long enough that one line cannot hold it, and made of real words so a greedy wrap has
    /// somewhere to break.</summary>
    private const string Paragraph =
        "the quick brown fox jumps over the lazy dog and keeps going well past the edge of the box";

    private static readonly TypeStyle Style = PhotonTheme.Instance.Type(TypeRole.BodyM);

    /// <summary>A measurer this machine can host.</summary>
    private sealed record Measurer(string Name, Func<ITextMeasurer> Create);

    private static readonly IReadOnlyList<Measurer> Hosted = Build();

    private static List<Measurer> Build()
    {
        var all = new List<Measurer> { new("reference", () => ApproximateTextMeasurer.Instance) };
        if (OperatingSystem.IsMacOS())
            all.Add(new("CoreText", () => new eQuantic.UI.Native.Shell.Apple.CoreTextService()));
        if (OperatingSystem.IsWindows())
            all.Add(new("DirectWrite",
                // The guard is repeated INSIDE the factory on purpose: the analyzer reasons about
                // where a lambda's body may run, not about the `if` that stored it — a Func is
                // callable from anywhere once it is in the list.
                static () => OperatingSystem.IsWindows()
                    ? new eQuantic.UI.Native.Shell.Windows.Graphics.DirectWriteTextService()
                    : throw new PlatformNotSupportedException("DirectWrite is Windows-only.")));
        return all;
    }

    internal static ITextMeasurer Named(string name) =>
        Hosted.First(m => m.Name == name).Create();

    /// <summary>Every measurer this machine hosts — what the theories below are about.</summary>
    public static TheoryData<string> Available
    {
        get
        {
            var data = new TheoryData<string>();
            foreach (var m in Hosted) data.Add(m.Name);
            return data;
        }
    }

    /// <summary>The platform measurers this machine hosts, each of which rasterizes the line it
    /// measures; the reference measurer draws nothing. A list rather than theory data, because on a
    /// machine that hosts no platform an empty theory is an xUnit error rather than a pass, and which
    /// platforms a machine hosts is asserted below.</summary>
    internal static IEnumerable<(string Name, ITextMeasurer Measurer, ITextRasterizer Rasterizer)> Rasterizers() =>
        Hosted.Where(m => m.Name != "reference").Select(m =>
        {
            var service = m.Create();
            return (m.Name, service, (ITextRasterizer)service);
        });

    /// <summary>
    /// The guard that keeps the rest honest. A differential suite whose subjects all failed to load
    /// passes by reporting nothing, which is the empty pass this repo has been caught by before.
    /// </summary>
    [Fact]
    public void TheSuiteExercisesEveryMeasurerThisMachineCanHost()
    {
        var names = Hosted.Select(m => m.Name).ToList();
        names.Should().Contain("reference");
        if (OperatingSystem.IsMacOS())
            names.Should().Contain("CoreText", "a Mac hosts CoreText and the contract is per implementation");
        if (OperatingSystem.IsWindows())
            names.Should().Contain("DirectWrite", "and a Windows box hosts DirectWrite");
        names.Should().HaveCountGreaterThan(
            OperatingSystem.IsMacOS() || OperatingSystem.IsWindows() ? 1 : 0);
        Rasterizers().Should().HaveCount(names.Count - 1,
            "every platform measurer rasterizes, so the pixel assertions below ask each of them");
    }

    /// <summary>A long word for each measurer: by itself, after the spaces a text opens with, and with an accent written after
    /// its letter. The reference measurer's has an emoji of several code points too: a platform's breaks a plain text before
    /// one, as it does after a hyphen, and a text with runs breaks at its spaces alone (#2939).</summary>
    public static TheoryData<string, string> LongWords()
    {
        var data = new TheoryData<string, string>();
        foreach (var name in Hosted.Select(m => m.Name))
            foreach (var word in new[] { "Datenschutzerklärungsformularübersicht", "  Datenschutzerklärungsformularübersicht",
                         "Verkehrswegeplanungsbeschleu\u0308nigungsgesetz" })
                data.Add(name, word);
        data.Add("reference", "ab👨‍👩‍👧cde\u0301fgh👨‍👩‍👧ij👨‍👩‍👧kl");
        return data;
    }

    /// <summary>A word wider than its box is broken inside it by every measurer, and by the layout of a rich text over each of
    /// them, so a screen takes as many lines whichever way its sentence is written (#2912). The web's half is
    /// `long-word.spec.ts`. The reference measurer kept the word on one line, and so did a rich text on every platform.</summary>
    [Theory]
    [MemberData(nameof(LongWords))]
    public void AWordWiderThanItsBox_IsBrokenInAPlainTextAndInARichOne(string name, string word)
    {
        var measurer = Named(name);
        foreach (var room in new[] { 160f, 100f, 60f })
        {
            var plain = measurer.Measure(word, Style, TypeScale.None, room, maxLines: 0);
            var rich = LayoutEngine.Layout(new Text("", TypeRole.BodyM, spans: [new TextRun(word)]), room, 1000,
                new LayoutContext(PhotonTheme.Instance, measurer)).Text!;

            plain.Lines.Should().HaveCountGreaterThan(1, "{0} breaks the word in {1}", name, room);
            rich.Lines.Should().HaveCount(plain.Lines.Count, "{0} breaks both the same in {1}", name, room);
            plain.Lines.Concat(rich.Lines).Should().OnlyContain(line => line.Width <= room + 0.5f && !line.Ellipsized);
            foreach (var lines in new[] { plain.Lines, rich.Lines })
                lines.Select(line => line.Start).Append(word.Length).Should().Equal(lines.Select(line => line.End).Prepend(0),
                    "{0} says where each line begins and ends, one after the other, in {1}", name, room);
        }

        measurer.Measure(word, Style, TypeScale.None, maxWidth: 100, maxLines: 2).Lines.Should().HaveCount(2)
            .And.Contain(line => line.Ellipsized, "{0} cuts the line the limit ends the word on", name);
    }

    /// <summary>On the last line allowed, a word the spaces before it leave no room for is cut after them, though it fits the
    /// room by itself: by every measurer, as a plain text and as a rich one. The reference measurer said nothing was cut.</summary>
    [Theory]
    [MemberData(nameof(Available))]
    public void AWordTheSpacesBeforeItLeaveNoRoomFor_IsCutOnTheLastLine(string name)
    {
        var measurer = Named(name);
        var room = MathF.Ceiling(measurer.Measure("alphabet", Style, TypeScale.None, float.PositiveInfinity, 1).Width) + 1;

        var plain = measurer.Measure("  alphabet", Style, TypeScale.None, room, maxLines: 1);
        var rich = LayoutEngine.Layout(new Text("", TypeRole.BodyM, maxLines: 1, spans: [new TextRun("  alphabet")]), room, 1000,
            new LayoutContext(PhotonTheme.Instance, measurer)).Text!;

        plain.Lines.Should().ContainSingle().Which.Ellipsized.Should().BeTrue("{0} has no room for the whole of it", name);
        rich.Lines.Should().ContainSingle().Which.Ellipsized.Should().BeTrue("{0} has no room for the whole of it as a run", name);
        plain.Lines[0].Width.Should().BeLessThanOrEqualTo(room + 0.5f);
    }

    /// <summary>A line whose letters take the room to a rounding of a sum holds them all, in a plain text and in a rich one:
    /// 24.599998 is a wide letter, a narrow one and another wide one less one bit, and the run took a letter fewer on every line.</summary>
    [Fact]
    public void ALineItsLettersFillExactly_HoldsThemAll()
    {
        var room = MathF.BitDecrement(24.6f);

        var plain = ApproximateTextMeasurer.Instance.Measure("- wmwmwm", Style, TypeScale.None, room, maxLines: 0);
        var rich = LayoutEngine.Layout(new Text("", TypeRole.BodyM, spans: [new TextRun("- wmwmwm")]), room, 1000,
            new LayoutContext(PhotonTheme.Instance, ApproximateTextMeasurer.Instance)).Text!;

        rich.Lines.Should().HaveCount(plain.Lines.Count);
        rich.Lines.Should().OnlyContain(line => line.Width <= room);
    }

    /// <summary>A text measured again in its own width, less one bit of a sum, stands on the one line it took: the spaces it
    /// opens with, and those between its words, are where a line breaks only when the next word does not fit.</summary>
    [Theory]
    [InlineData("  ab")]
    [InlineData("ab cd")]
    public void ATextInItsOwnWidthLessARounding_StaysOnItsLine(string content)
    {
        var measurer = ApproximateTextMeasurer.Instance;
        var room = MathF.BitDecrement(measurer.Measure(content, Style, TypeScale.None, float.PositiveInfinity, maxLines: 0).Width);

        var plain = measurer.Measure(content, Style, TypeScale.None, room, maxLines: 0);
        var rich = LayoutEngine.Layout(new Text("", TypeRole.BodyM, spans: [new TextRun(content)]), room, 1000,
            new LayoutContext(PhotonTheme.Instance, measurer)).Text!;

        plain.Lines.Should().ContainSingle().Which.Width.Should().BeLessThanOrEqualTo(room);
        rich.Lines.Should().ContainSingle();
    }

    /// <summary>A line that was cut says so. The neutral fact, which is all a caller should need.</summary>
    [Theory]
    [MemberData(nameof(Available))]
    public void ACutLine_ReportsTheCut(string name)
    {
        var measured = Named(name).Measure(Paragraph, Style, TypeScale.None, maxWidth: 160, maxLines: 2);

        measured.Lines.Should().HaveCount(2, "the paragraph does not fit in two lines by accident");
        measured.Lines[^1].Ellipsized.Should().BeTrue();
    }

    /// <summary>…and a line that was not cut does not, which is the half an assertion about presence
    /// forgets.</summary>
    [Theory]
    [MemberData(nameof(Available))]
    public void AWholeLine_ReportsNothing(string name)
    {
        var measured = Named(name).Measure("short", Style, TypeScale.None, maxWidth: 400, maxLines: 0);

        measured.Lines.Should().OnlyContain(line => !line.Ellipsized);
    }

    /// <summary>
    /// THE PIXELS, not only the number. `Measure` and `Rasterize` go through one helper so they
    /// cannot disagree — but that is a claim about the code, and this is the assertion that would
    /// fail if the helper stopped being shared. Found in review: every existing CoreText raster test
    /// uses an unconstrained width, so none of them exercises truncation at all, and a regression
    /// could leave measured widths carrying the mark while the glyphs drew the untruncated line.
    ///
    /// <para>
    /// A truncated raster is WIDER than the same paragraph's natural first line, for the reason the
    /// measurement is: the cut runs to the character and pays for the mark. The bitmap is compared
    /// against the measurement rather than against a golden, because a golden would pin this
    /// machine's font and this suite is about the contract.
    /// </para>
    /// <para>
    /// The width of the bitmap alone does not say it. DirectWrite sizes its bitmap from the width it
    /// measured, so a rasterizer that measured the cut line and drew the wrapped one would still hand
    /// back a bitmap of the right width. So the INK is read too: the last column the glyphs cover
    /// lies past where the wrap stopped, which only a line that ran on to the character and its mark
    /// reaches (#170).
    /// </para>
    /// </summary>
    [Fact]
    public void TheRasterDrawsTheLineThatWasMeasured()
    {
        foreach (var (name, measurer, rasterizer) in Rasterizers())
        {
            var cut = measurer.Measure(Paragraph, Style, TypeScale.None, maxWidth: 160, maxLines: 1);
            cut.Lines[0].Ellipsized.Should().BeTrue($"{name}: the fixture has to truncate for this to mean anything");
            var wrapped = measurer.Measure(Paragraph, Style, TypeScale.None, maxWidth: 160, maxLines: 0);

            var raster = rasterizer.Rasterize(Paragraph, Style, TypeScale.None, maxWidth: 160, maxLines: 1,
                scale: 1f, TextAlignment.Start);

            raster.Should().NotBeNull();
            // Within a pixel: the raster is cut to the ink it drew, and the measurement is typographic.
            raster!.Width.Should().BeInRange((int)cut.Lines[0].Width - 2, (int)cut.Lines[0].Width + 2,
                $"{name}: the rasterizer draws the line the measurer measured — the same truncated line, "
                + "not the frame's untruncated one");
            LastInkedColumn(raster).Should().BeGreaterThan((int)MathF.Ceiling(wrapped.Lines[0].Width),
                $"{name}: the glyphs run past the last word the wrap kept, to the character and the mark, "
                + "as the measurement does");
        }
    }

    /// <summary>The rightmost column of a raster any glyph covers by more than a quarter.</summary>
    private static int LastInkedColumn(TextRaster raster)
    {
        raster.Alpha.Should().HaveCount(raster.Width * raster.Height, "a raster is one byte a pixel, row by row");
        for (var x = raster.Width - 1; x >= 0; x--)
            for (var y = 0; y < raster.Height; y++)
                if (raster.Alpha[y * raster.Width + x] > 64) return x;
        return -1;
    }

    /// <summary>
    /// On DirectWrite the cut runs to the CHARACTER, as CoreText's truncation, Android's ellipsizing
    /// and the browser's <c>text-overflow</c> do: the line holds more of the text than the wrap kept,
    /// and the mark comes on top of that. The contract theories above cannot tell this from a mark
    /// put after the last whole word, because the mark alone makes that line wider than the wrap.
    /// Measured at 160: the wrap keeps "the quick brown fox"; trimming the wrapped block by its height,
    /// the first thing DirectWrite offers, set the mark after it at 133.09; the rebuilt line runs on to
    /// 148.24 (#170).
    /// </summary>
    [Fact]
    public void ACutLine_RunsToTheCharacter_OnDirectWrite()
    {
        if (!OperatingSystem.IsWindows()) return;
        var service = new eQuantic.UI.Native.Shell.Windows.Graphics.DirectWriteTextService();

        var cut = service.Measure(Paragraph, Style, TypeScale.None, maxWidth: 160, maxLines: 1);
        var wrapped = service.Measure(Paragraph, Style, TypeScale.None, maxWidth: 160, maxLines: 0);
        var mark = service.Measure("…", Style, TypeScale.None, maxWidth: 160, maxLines: 0);

        (cut.Lines[0].Width - mark.Lines[0].Width).Should().BeGreaterThan(wrapped.Lines[0].Width + 1,
            "the text before the mark runs past the last word the wrap kept: the line was laid out again "
            + "to the end of its paragraph and cut at a character, not marked where the wrap stopped");
    }

    /// <summary>
    /// A line that ends its paragraph is not cut, on DirectWrite as on the stand-in: the block stops
    /// at the hard break with no mark, and the paragraph after it is neither measured into the line
    /// nor drawn on it. DirectWrite lays a line out again to cut it, and laid out from where it starts
    /// to the end of the CONTENT it would run the next paragraph into this one; so it is laid out to
    /// the end of its paragraph (#170).
    /// </summary>
    [Fact]
    public void ALineThatEndsItsParagraph_IsNotCut_OnDirectWrite()
    {
        if (!OperatingSystem.IsWindows()) return;
        var service = new eQuantic.UI.Native.Shell.Windows.Graphics.DirectWriteTextService();
        const string Text = "short\nthe second paragraph";

        var cut = service.Measure(Text, Style, TypeScale.None, maxWidth: 160, maxLines: 1);
        var alone = service.Measure("short", Style, TypeScale.None, maxWidth: 160, maxLines: 0);
        var stand = ApproximateTextMeasurer.Instance.Measure(Text, Style, TypeScale.None, maxWidth: 160, maxLines: 1);

        stand.Lines.Should().ContainSingle().Which.Ellipsized.Should().BeFalse("the stand-in stops at a hard break without a mark");
        cut.Lines.Should().ContainSingle();
        cut.Lines[0].Ellipsized.Should().BeFalse("nothing of the first paragraph was cut, and no mark was drawn");
        cut.Lines[0].Width.Should().BeApproximately(alone.Lines[0].Width, 0.01f,
            "the line is its own paragraph, not that paragraph run into the next one");

        var raster = service.Rasterize(Text, Style, TypeScale.None, maxWidth: 160, maxLines: 1, scale: 1f, TextAlignment.Start);
        var drawnAlone = service.Rasterize("short", Style, TypeScale.None, maxWidth: 160, maxLines: 0, scale: 1f, TextAlignment.Start);
        raster!.Alpha.Should().Equal(drawnAlone!.Alpha, "the raster draws the first paragraph and nothing after it");
    }

    /// <summary>
    /// The same on CoreText (#2174). <c>LineAt</c> rebuilds the last line a cut block shows so CoreText can put its
    /// mark on a line that overflows; rebuilt from where it starts to the end of the CONTENT, a line that ends its
    /// paragraph at a hard break ran the next paragraph into it, and the Mac drew "shortsec…" where the web, Android
    /// and Windows draw "short". It is rebuilt to the end of its own paragraph, and a line that ends it is the frame's.
    /// </summary>
    [Fact]
    public void ALineThatEndsItsParagraph_IsNotCut_OnCoreText()
    {
        if (!OperatingSystem.IsMacOS()) return;
        var service = new eQuantic.UI.Native.Shell.Apple.CoreTextService();
        const string Text = "short\nthe second paragraph";

        var cut = service.Measure(Text, Style, TypeScale.None, maxWidth: 160, maxLines: 1);
        var alone = service.Measure("short", Style, TypeScale.None, maxWidth: 160, maxLines: 0);

        cut.Lines.Should().ContainSingle();
        cut.Lines[0].Ellipsized.Should().BeFalse("nothing of the first paragraph was cut, and no mark was drawn");
        cut.Lines[0].Width.Should().BeApproximately(alone.Lines[0].Width, 0.01f,
            "the line is its own paragraph, not that paragraph run into the next one");

        var raster = service.Rasterize(Text, Style, TypeScale.None, maxWidth: 160, maxLines: 1, scale: 1f, TextAlignment.Start);
        var drawnAlone = service.Rasterize("short", Style, TypeScale.None, maxWidth: 160, maxLines: 0, scale: 1f, TextAlignment.Start);
        raster!.Width.Should().Be(drawnAlone!.Width, "the raster is as wide as the first paragraph alone");
        raster.Alpha.Should().Equal(drawnAlone.Alpha, "the raster draws the first paragraph and nothing after it");
    }

    /// <summary>
    /// A line cut inside its paragraph is cut there and nowhere after it (#2174): rebuilt to the end of its own
    /// paragraph, its mark comes before the hard break, and the next paragraph is not drawn on it.
    /// </summary>
    [Fact]
    public void ACutLine_StopsAtItsParagraphEnd_OnCoreText()
    {
        if (!OperatingSystem.IsMacOS()) return;
        var service = new eQuantic.UI.Native.Shell.Apple.CoreTextService();
        var first = Paragraph + " " + Paragraph;

        var cut = service.Measure(first + "\nX", Style, TypeScale.None, maxWidth: 160, maxLines: 1);
        var alone = service.Measure(first, Style, TypeScale.None, maxWidth: 160, maxLines: 1);

        cut.Lines.Should().ContainSingle().Which.Ellipsized.Should().BeTrue("the first paragraph runs past the line");
        cut.Lines[0].Width.Should().BeApproximately(alone.Lines[0].Width, 0.01f,
            "the line is cut out of its own paragraph, whatever follows the break");
        var raster = service.Rasterize(first + "\nX", Style, TypeScale.None, maxWidth: 160, maxLines: 1, scale: 1f, TextAlignment.Start);
        var drawnAlone = service.Rasterize(first, Style, TypeScale.None, maxWidth: 160, maxLines: 1, scale: 1f, TextAlignment.Start);
        raster!.Alpha.Should().Equal(drawnAlone!.Alpha, "the cut line draws the same glyphs with or without a paragraph after it");
    }

    /// <summary>
    /// WHICH SIDE survives — the half the rest of this file never asked about, and the half that
    /// was wrong for a whole release.
    ///
    /// <para>
    /// `0.2.0-preview.53` shipped `CTLineCreateTruncatedLine(..., 2, ...)` with a comment calling 2
    /// `kCTLineTruncationEnd`. `CTLine.h` says 2 is `kCTLineTruncationMiddle`. So macOS cut the
    /// MIDDLE out of every truncated label — "Replace hardco…with IAppTheme" — while the web
    /// realizer, emitting `text-overflow: ellipsis`, cut the end. The same tree, two different cuts,
    /// and each one looks deliberate on its own. Reported by the IDE consumer, who read the header,
    /// read the line and magnified the render rather than inferring from any one of them.
    /// </para>
    ///
    /// <para>
    /// Every other assertion here passed throughout: a mark appeared, the cut line was wider than a
    /// wrap, the raster matched the measurement. All of that is true of a middle cut. Nothing asked
    /// the one question that separates them, which is this file's own review question turned on
    /// itself — the instrument was never exercised in the condition it exists for.
    /// </para>
    ///
    /// <para>
    /// Asked without reading any text back, because a `MeasuredLine` carries a width and a flag and
    /// no characters: two strings that share a HEAD and differ in their TAIL must cut to the same
    /// width, since only the head survives. A middle cut keeps the tails and reports two widths; a
    /// start cut keeps them and reports two widths. Verified by putting each wrong constant back.
    /// </para>
    /// </summary>
    [Theory]
    [MemberData(nameof(Available))]
    public void ACutLine_KeepsTheBeginning(string name)
    {
        var measurer = Named(name);
        const string Head = "the quick brown fox jumps over the lazy dog and keeps going";

        var narrow = measurer.Measure(Head + " iiiiiiiiiiii", Style, TypeScale.None, maxWidth: 160, maxLines: 1);
        var wide = measurer.Measure(Head + " WWWWWWWWWWWW", Style, TypeScale.None, maxWidth: 160, maxLines: 1);

        narrow.Lines[0].Ellipsized.Should().BeTrue("both fixtures have to truncate for this to mean anything");
        wide.Lines[0].Ellipsized.Should().BeTrue();

        wide.Lines[0].Width.Should().BeApproximately(narrow.Lines[0].Width, 0.01f,
            "two strings with the same head cut to the same line, because the head is what a "
            + "trailing ellipsis keeps. A measurer that reports two widths kept the TAILS — it is "
            + "cutting the middle or the start, and the contract, the handoff and the other "
            + "realizer all say the end");
    }

    /// <summary>
    /// THE CONTRACT, and the assertion that took three attempts to make honest.
    ///
    /// <para>
    /// A truncated line FILLS the box further than a wrapped one. A wrap stops at the last word that
    /// fits; a truncation keeps going to the character and pays for the mark out of what is left. So
    /// the same text cut to one line must measure WIDER than the first line the same text wraps to
    /// when nothing is cut.
    /// </para>
    ///
    /// <para>
    /// The first two versions of this test asserted that the cut line fits the box — which the
    /// UNFIXED code also satisfied, because a line the frame already wrapped fits by construction.
    /// Both passed with the fix reverted. What settled it was measuring: CoreText reported 138.27 in
    /// a 160 box where the mark is 11.84 wide, which is the natural wrap point untouched, and 144.81
    /// once the last line was rebuilt from the remaining content before being truncated.
    /// </para>
    /// </summary>
    [Theory]
    [MemberData(nameof(Available))]
    public void ACutLine_FillsTheBoxFurtherThanAWrappedOne(string name)
    {
        var measurer = Named(name);

        var cut = measurer.Measure(Paragraph, Style, TypeScale.None, maxWidth: 160, maxLines: 1);
        cut.Lines.Should().ContainSingle();
        cut.Lines[0].Ellipsized.Should().BeTrue();

        var wrapped = measurer.Measure(Paragraph, Style, TypeScale.None, maxWidth: 160, maxLines: 0);
        wrapped.Lines.Count.Should().BeGreaterThan(1, "the paragraph has to overflow for this to mean anything");
        wrapped.Lines[0].Ellipsized.Should().BeFalse();

        cut.Lines[0].Width.Should().BeGreaterThan(wrapped.Lines[0].Width,
            "a truncation runs to the character and pays for the mark, where a wrap stops at the "
            + "last whole word — a measurer that reports the bare wrap is not truncating at all");

        cut.Lines[0].Width.Should().BeLessThanOrEqualTo(160.5f,
            "and it still fits what it was truncated to: the mark is inside the measurement, not "
            + "drawn on top of it");
    }
}
