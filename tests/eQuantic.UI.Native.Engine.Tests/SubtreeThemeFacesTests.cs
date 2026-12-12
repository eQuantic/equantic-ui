using eQuantic.UI.Components;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;
using eQuantic.UI.Tests;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// A theme over part of a screen sets the faces of the text under it on Photon (#2300): a paragraph, a
/// run, a field and a code block under <c>new Theme(brand, …)</c> are measured and painted in the
/// section's faces, and a component measures in the face its text is painted in, the app's own code face
/// included. The issue said Photon already drew a subtree's face; the measure and paint walks resolved
/// every text against the host's theme, which these cases read off the measurer and the rasterizer.
/// </summary>
public class SubtreeThemeFacesTests
{
    /// <summary>Every text the measurer and the rasterizer were handed, with the family it named.</summary>
    private sealed class Recorder : ITextMeasurer, ITextRasterizer
    {
        public List<(string Content, string? Family)> Measured { get; } = [];
        public List<(string Content, string? Family)> Drawn { get; } = [];

        public TextMeasurement Measure(string content, TypeStyle style, float typeScale, float maxWidth, int maxLines)
        {
            Measured.Add((content, style.Family?.Name));
            return ApproximateTextMeasurer.Instance.Measure(content, style, typeScale, maxWidth, maxLines);
        }

        public TextRaster? Rasterize(string content, TypeStyle style, float typeScale,
            float maxWidth, int maxLines, float scale, TextAlignment align)
        {
            Drawn.Add((content, style.Family?.Name));
            if (string.IsNullOrEmpty(content)) return null;
            var width = Math.Max(1, (int)Math.Min(content.Length * 8 * scale, maxWidth * scale));
            var height = Math.Max(1, (int)(style.LineHeight * scale));
            return new TextRaster(width, height, new byte[width * height]);
        }

        /// <summary>The families every measure and every raster of <paramref name="content"/> named.</summary>
        public IEnumerable<string?> FamiliesOf(string content) =>
            Measured.Concat(Drawn).Where(entry => entry.Content == content).Select(entry => entry.Family);
    }

    private static (PhotonHost Host, Recorder Recorder) Draw(VisualNode root, IAppTheme? app = null)
    {
        var recorder = new Recorder();
        var host = new PhotonHost(root, app ?? PhotonTheme.Instance, ThemeMode.Light, 480, 320, recorder)
        {
            TextRasterizer = recorder,
        };
        host.RenderFrame(new DisplayListBuilder());
        return (host, recorder);
    }

    private static Column Column(params VisualNode[] children)
    {
        var column = new Column(gap: Space.S2);
        foreach (var child in children) column.Add(child);
        return column;
    }

    [Fact]
    public void AParagraphAndALineOfCode_UnderASection_AreMeasuredAndPaintedInItsFaces()
    {
        var (_, recorder) = Draw(new Theme(SubtreeFacesTheme.Section(PhotonTheme.Instance),
            Column(new Text("Pricing", TypeRole.BodyM), new Text("let x = 1;", TypeRole.BodyM, mono: true))));

        recorder.FamiliesOf("Pricing").Should().NotBeEmpty().And.OnlyContain(family => family == "Fraunces");
        recorder.FamiliesOf("let x = 1;").Should().NotBeEmpty().And.OnlyContain(family => family == "Victor Mono");
    }

    [Fact]
    public void ARunOfCode_InAParagraphUnderASection_IsMeasuredInItsCodeFace()
    {
        var paragraph = new Text("", TypeRole.BodyM) { Spans = [new TextRun("run "), new TextRun("it", Mono: true)] };

        var (_, recorder) = Draw(new Theme(SubtreeFacesTheme.Section(PhotonTheme.Instance), paragraph));

        recorder.FamiliesOf("run").Should().NotBeEmpty().And.OnlyContain(family => family == "Fraunces");
        recorder.FamiliesOf("it").Should().NotBeEmpty().And.OnlyContain(family => family == "Victor Mono");
    }

    /// <summary>A field is measured, painted, hit and given its caret in the section's face.</summary>
    [Fact]
    public void AFieldUnderASection_IsMeasuredPaintedAndHitInItsTextFace()
    {
        var (host, recorder) = Draw(new Theme(SubtreeFacesTheme.Section(PhotonTheme.Instance),
            new TextEntry("Handgloves", _ => { }) { Label = "Field" }));

        var field = host.LastFrame!.TextRegions.Single().Bounds;
        host.PressDown(field.X + 20, field.Center.Y);
        host.PressUp(field.X + 20, field.Center.Y);
        host.RenderFrame(new DisplayListBuilder());
        host.CaretRect().Should().NotBeNull();

        recorder.Measured.Concat(recorder.Drawn).Where(entry => "Handgloves".StartsWith(entry.Content, StringComparison.Ordinal) && entry.Content.Length > 0)
            .Select(entry => entry.Family).Should().NotBeEmpty().And.OnlyContain(family => family == "Fraunces",
                "the field's measure, its paint, the click that placed the caret and the caret itself read the section's face");
    }

    /// <summary>
    /// A code block measures its gutter and its column through its context: under a section whose code face
    /// is "Victor Mono", the measurer is handed that face, the one its rows are painted in. Resolved in the
    /// context of the owner, which answers the app's theme, it would be handed none.
    /// </summary>
    [Fact]
    public void ACodeBlockUnderASection_MeasuresInTheSectionsCodeFace()
    {
        var (_, recorder) = Draw(new Theme(SubtreeFacesTheme.Section(PhotonTheme.Instance), new CodeBlock("let x = 1;", "csharp")));

        recorder.Measured.Where(entry => entry.Content == "0000000000").Select(entry => entry.Family)
            .Should().NotBeEmpty().And.OnlyContain(family => family == "Victor Mono", "the column advance is measured in the code face");
    }

    /// <summary>
    /// With no section at all, an app theme's own code face: the rows are painted in it, so the column the
    /// caret is placed on is measured in it, never in the platform's face the shell falls back to.
    /// </summary>
    [Fact]
    public void ACodeBlockUnderAnAppWithACodeFace_MeasuresInThatFace()
    {
        var app = new SubtreeFacesTheme(PhotonTheme.Instance, text: null, SubtreeFacesTheme.VictorMono);

        var (_, recorder) = Draw(new CodeBlock("let x = 1;", "csharp"), app);

        recorder.Measured.Where(entry => entry.Content == "0000000000").Select(entry => entry.Family)
            .Should().NotBeEmpty().And.OnlyContain(family => family == "Victor Mono");
    }

    /// <summary>
    /// A layer shown from inside a section is laid out and painted on its own, after the page, and still in the
    /// section's faces: the web lowers it in place, inside the section's scope.
    /// </summary>
    [Fact]
    public void ALayerShownFromASection_IsMeasuredAndPaintedInItsFaces()
    {
        var (_, recorder) = Draw(new Theme(SubtreeFacesTheme.Section(PhotonTheme.Instance),
            Column(new Text("Page", TypeRole.BodyM), new Overlay(new Text("Layer", TypeRole.BodyM)) { Modal = false })));

        recorder.FamiliesOf("Layer").Should().NotBeEmpty().And.OnlyContain(family => family == "Fraunces");
        recorder.FamiliesOf("Page").Should().NotBeEmpty().And.OnlyContain(family => family == "Fraunces");
    }

    [Fact]
    public void NestedSections_TheNearestWins()
    {
        var newsreader = new SubtreeFacesTheme(PhotonTheme.Instance, new FontFamily("Newsreader"), SubtreeFacesTheme.VictorMono);

        var (_, recorder) = Draw(new Theme(SubtreeFacesTheme.Section(PhotonTheme.Instance),
            Column(new Theme(newsreader, new Text("Inner", TypeRole.BodyM)), new Text("Outer", TypeRole.BodyM))));

        recorder.FamiliesOf("Inner").Should().NotBeEmpty().And.OnlyContain(family => family == "Newsreader");
        recorder.FamiliesOf("Outer").Should().NotBeEmpty().And.OnlyContain(family => family == "Fraunces",
            "the section's face is back after the inner one");
    }

    /// <summary>A section that names no text face, under an app that names one, is set in the platform's face.</summary>
    [Fact]
    public void ASectionThatNamesNoTextFace_IsSetInThePlatformsFace()
    {
        var app = new SubtreeFacesTheme(PhotonTheme.Instance, new FontFamily("Atkinson Hyperlegible Next"), null);
        var plain = new SubtreeFacesTheme(PhotonTheme.Instance, text: null, mono: null);

        var (_, recorder) = Draw(Column(new Theme(plain, new Text("Inside", TypeRole.BodyM)), new Text("Outside", TypeRole.BodyM)), app);

        recorder.FamiliesOf("Inside").Should().NotBeEmpty().And.OnlyContain(family => family == null);
        recorder.FamiliesOf("Outside").Should().NotBeEmpty().And.OnlyContain(family => family == "Atkinson Hyperlegible Next");
    }
}
