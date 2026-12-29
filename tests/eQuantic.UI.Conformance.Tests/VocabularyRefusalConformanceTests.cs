using eQuantic.UI.Conformance.Tests.Infrastructure;
using Xunit;

namespace eQuantic.UI.Conformance.Tests;

/// <summary>
/// A vocabulary type that refuses an argument refuses it in the browser with the exception .NET throws: its type, which
/// a page's <c>catch (ArgumentException)</c> reads, its <c>ParamName</c>, its actual value and its words (#2359).
/// The hand-written twins threw JavaScript's <c>RangeError</c> and <c>TypeError</c>, which no <c>catch</c> of an argument
/// exception takes, so the refusal went on to the next handler or to the component's boundary.
/// </summary>
public class VocabularyRefusalConformanceTests
{
    /// <summary>What a construction did, as a page's own catch clauses tell it apart, with what they can read of it: the
    /// message states the actual value in words, and <c>ActualValue</c> is asked only whether it is there, because the
    /// text of a point is not the browser's yet (#2838). A carriage return is taken out, so a Windows host's newline reads
    /// as the browser's.</summary>
    private const string Refusal = """
        string Refusal(Action build)
        {
            try { build(); return "built"; }
            catch (ArgumentOutOfRangeException e) { return "range|" + e.ParamName + "|" + (e.ActualValue is null) + "|" + e.Message.Replace("\r", ""); }
            catch (ArgumentNullException e) { return "null|" + e.ParamName + "|" + e.Message.Replace("\r", ""); }
            catch (ArgumentException e) { return "argument|" + e.ParamName + "|" + e.Message.Replace("\r", ""); }
            catch (Exception e) { return "another: " + e.Message; }
        }

        """;

    [SkippableTheory]
    // ---- sizes and tracks ----
    [InlineData("SizeValue.WindowMinus(-10.5f)")]
    [InlineData("SizeValue.WindowMinus(float.NaN)")]
    [InlineData("SizeValue.WindowMinus(0)")]
    [InlineData("GridTrack.Flex(1, -1)")]
    [InlineData("GridTrack.Flex(1, float.NaN)")]
    [InlineData("GridTrack.Flex(1, float.PositiveInfinity)")]
    [InlineData("GridTrack.Flex(1, 0)")]
    [InlineData("GridTrack.AutoFill(0.5f)")]
    [InlineData("GridTrack.AutoFill(100, 0.5f)")]
    [InlineData("GridTrack.AutoFill(float.PositiveInfinity)")]
    [InlineData("new Grid([GridTrack.AutoFill(100), GridTrack.Flex()])")]
    [InlineData("new Grid([GridTrack.AutoFill(100)])")]
    [InlineData("new Grid(null)")]
    // ---- headings ----
    [InlineData("new Text(\"a\", headingLevel: 7)")]
    [InlineData("new Text(\"a\") { HeadingLevel = -1 }")]
    [InlineData("new MergeSemantics(new Text(\"a\"), 0)")]
    [InlineData("new MergeSemantics(new Text(\"a\"), 6)")]
    // ---- the size of an icon ----
    [InlineData("new Icon(Icons.Search, 18.5f)")]
    [InlineData("new Icon(Icons.Search, 0)")]
    [InlineData("new Icon(Icons.Search, -0.5f)")]
    [InlineData("new Icon(Icons.Search, float.NaN)")]
    [InlineData("new Icon(Icons.Search)")]
    [InlineData("new Spinner(18)")]
    [InlineData("new Spinner(-1)")]
    [InlineData("new Spinner(float.PositiveInfinity)")]
    [InlineData("new ContentStyle { IconSize = 18 }")]
    [InlineData("new ContentStyle { IconSize = 0 }")]
    [InlineData("new Vector(Icons.Search, 0)")]
    [InlineData("new Vector(Icons.Search, float.NaN)")]
    [InlineData("new Vector(Icons.Search, float.PositiveInfinity)")]
    [InlineData("new Vector(Icons.Search, 13, height: -1)")]
    [InlineData("new Vector(Icons.Search, 13, height: float.NaN)")]
    [InlineData("new Vector(Icons.Search, 13)")]
    // ---- the shares of a line ----
    [InlineData("new Flexible(new Text(\"a\"), -1)")]
    [InlineData("new Flexible(new Text(\"a\"), 1, -20.5f)")]
    [InlineData("new Flexible(new Text(\"a\"), 1, float.NaN)")]
    [InlineData("new Flexible(new Text(\"a\")) { Shrink = -2 }")]
    [InlineData("new Spacer(0)")]
    [InlineData("new Spacer { Flex = -3 }")]
    // ---- the shadows of a box, and of a state ----
    [InlineData("new BoxStyle { Shadows = [new ShadowSpec(0, 1, -0.5f, 0, default)] }")]
    [InlineData("new BoxStyle { Shadows = [new ShadowSpec(0, 1, 2, 0, default), new ShadowSpec(0, 1, float.NaN, 0, default)] }")]
    [InlineData("new BoxStyle { Shadows = [new ShadowSpec(0, 1, 0, -4, default) { Inner = true }] }")]
    [InlineData("new StyleDiff { Shadows = [new ShadowSpec(0, 1, -2, 0, default)] }")]
    [InlineData("new StyleDiff { Shadows = [] }")]
    // ---- the width of a look's outline, whether or not it states one ----
    [InlineData("new PartStyle().WithOutlineWidth(-1)")]
    [InlineData("new PartStyle().WithOutlineWidth(float.NaN)")]
    [InlineData("new PartStyle().WithOutlineWidth(2)")]
    // ---- drawings ----
    [InlineData("new Drawing(VectorDrawing.Empty, 0)")]
    [InlineData("new Drawing(VectorDrawing.Empty, SizeValue.Hug)")]
    [InlineData("new Drawing(VectorDrawing.Empty, 10, -1)")]
    [InlineData("new VectorShape(\"M0 0\", VectorPaint.Inherit) { Hover = new StyleDiff { Elevation = 1 } }")]
    [InlineData("new VectorShape(\"M0 0\", VectorPaint.Inherit) { Hover = new StyleDiff { CornerRadius = new CornerRadii(4) } }")]
    [InlineData("new VectorShape(\"M0 0\", VectorPaint.Inherit) { Hover = new StyleDiff { Width = 10 } }")]
    [InlineData("new VectorShape(\"M0 0\", VectorPaint.Inherit) { Hover = new StyleDiff { Height = 10 } }")]
    [InlineData("new VectorShape(\"M0 0\", VectorPaint.Inherit) { Hover = new StyleDiff { Foreground = PhotonTheme.Instance.TextPrimary } }")]
    [InlineData("new VectorShape(\"M0 0\", VectorPaint.Inherit) { Hover = new StyleDiff { Type = PhotonTheme.Instance.Type(TypeRole.Caption) } }")]
    // ---- an animated value ----
    [InlineData("new AnimatedBuilder(1, null)")]
    [InlineData("new AnimatedBuilder(1, v => new Text(\"a\"), repeat: AnimationRepeat.Reverse)")]
    [InlineData("new LoopMotion(new Text(\"a\"), LoopEffect.Fade, 0, 1, 200, repeat: AnimationRepeat.None)")]
    [InlineData("new LoopMotion(new Text(\"a\"), LoopEffect.Fade, 0, 1, 200, phase: 1.5f)")]
    // ---- type and faces ----
    [InlineData("new TypeStyle(16, 24, FontWeight.Regular, 0, TypeScaling.Platform).WithFluidSize(0, 4, 20)")]
    [InlineData("new TypeStyle(16, 24, FontWeight.Regular, 0, TypeScaling.Platform).WithFluidSize(12, 0, 20)")]
    [InlineData("new TypeStyle(16, 24, FontWeight.Regular, 0, TypeScaling.Platform).WithFluidSize(12, 4, 11)")]
    // ---- how a style grows with the person's text size (#343) ----
    [InlineData("TypeScaling.Linear(-1)")]
    [InlineData("TypeScaling.Linear(2)")]
    [InlineData("TypeScaling.Linear(float.NaN, 1.3f)")]
    [InlineData("TypeScaling.Linear(1, 0.5f)")]
    [InlineData("TypeScaling.Linear(1, float.NaN)")]
    [InlineData("TypeScaling.Linear(1, 1.3f)")]
    [InlineData("TypeScaling.Stops()")]
    [InlineData("TypeScaling.Stops(new TypeStop(0.8f, 14, 19))")]
    [InlineData("TypeScaling.Stops(new TypeStop(0, 14, 19), new TypeStop(1, 17, 22))")]
    [InlineData("TypeScaling.Stops(new TypeStop(1, 0, 22))")]
    [InlineData("TypeScaling.Stops(new TypeStop(1, 17, float.NaN))")]
    [InlineData("TypeScaling.Stops(new TypeStop(1, 17, 22), new TypeStop(0.9f, 14, 19))")]
    [InlineData("TypeScaling.Stops(new TypeStop(1, 17, 22), new TypeStop(2, 16, 30))")]
    [InlineData("TypeScaling.Stops(new TypeStop(1, 17, 22), new TypeStop(2, 30, 20))")]
    [InlineData("new TypeStyle(16.5f, 22, FontWeight.Regular, 0, TypeScaling.Stops(new TypeStop(1, 17, 22)))")]
    [InlineData("new TypeStyle(17, 22, FontWeight.Regular, 0, TypeScaling.Platform) with { Scaling = TypeScaling.Stops(new TypeStop(1, 16.5f, 20)) }")]
    [InlineData("new TypeStyle(17, 22, FontWeight.Regular, 0, TypeScaling.Platform) { Scaling = TypeScaling.Stops(new TypeStop(1, 16, 20)) }")]
    [InlineData("new TypeStyle(17, 22, FontWeight.Regular, 0, TypeScaling.Stops(new TypeStop(1, 17, 22))) with { Size = 20 }")]
    [InlineData("new TypeStyle(17, 22, FontWeight.Regular, 0, TypeScaling.Stops(new TypeStop(1, 17, 22))).WithFluidSize(12, 4, 20)")]
    [InlineData("TypeScale.Proportional(0)")]
    [InlineData("TypeScale.Proportional(float.NaN)")]
    [InlineData("TypeScale.OfPlatform(1, null)")]
    [InlineData("new FontFile(\"\", \"a.ttf\", 400, 400)")]
    [InlineData("new FontFile(\"App\", \"a.woff2\", 400, 400)")]
    [InlineData("new FontFile(\"App\", \"a.ttf\", 0, 400)")]
    [InlineData("new FontFile(\"App\", \"a.ttf\", 700, 400)")]
    // ---- a stream with nobody to tell ----
    [InlineData("new AppLifecycleRelay().Subscribe(null)")]
    // ---- the palette of a chart ----
    [InlineData("DataPalette.Default.SeriesColor(8)")]
    [InlineData("DataPalette.Default.SeriesColor(-1)")]
    // ---- a box's look ----
    [InlineData("new BoxStyle { Border = new Border(1, default), Collapsed = new StyleDiff { Border = new Border(2, default) } }")]
    // ---- a border (#712) ----
    [InlineData("new Border(-1, default)")]
    [InlineData("new BorderSide(float.NaN, default)")]
    [InlineData("new ThemeBorderSide(-1, ColorRole.Border)")]
    [InlineData("new Border(default, new BorderSide(1, default), default, default) { Align = BorderAlign.Center }")]
    [InlineData("new Border(default, new BorderSide(1, default), default, default) { Overlay = true }")]
    [InlineData("new ThemeBorder(default, new ThemeBorderSide(1, ColorRole.Border), default, default) { Overlay = true }")]
    [InlineData("new PartStyle { Border = new Border(1, default) { Cutout = true } }")]
    [InlineData("new VectorShape(\"M0 0\", VectorPaint.Inherit) { Hover = new StyleDiff { Border = new Border(1, default, BorderLine.Dashed) } }")]
    [InlineData("new Pinned(new Text(\"a\")) { CollapseExtent = -0.5f }")]
    [InlineData("new Image(\"a.png\", 10, 10, focalPoint: new Point(1.5f, 0.25f))")]
    [InlineData("new Image(\"a.png\", 10, 10, zoom: 0.5f)")]
    // ---- a picture's box (#682) ----
    [InlineData("new ImageSource(null)")]
    [InlineData("new ImageSource(\"a.png\", -1, 10)")]
    [InlineData("new ImageSource(\"a.png\", 10, float.PositiveInfinity)")]
    [InlineData("new ImageSource(\"a.png\", float.NaN, float.NaN)")]
    [InlineData("new ImageSource(\"a.png\", 10)")]
    [InlineData("new ImageSource(\"a.png\", 0, 10.5f)")]
    [InlineData("new Image((string)null, 10, 10)")]
    [InlineData("new Image(\"a.png\", -1, 10)")]
    [InlineData("new Image(\"a.png\", 10, float.NaN)")]
    [InlineData("new Image(\"a.png\", 10, 10, aspectRatio: -1)")]
    [InlineData("new Image(\"a.png\", 10, 10, aspectRatio: float.PositiveInfinity)")]
    [InlineData("new Image(\"a.png\")")]
    [InlineData("new Image(\"a.png\", aspectRatio: 2)")]
    [InlineData("new Image(\"/uploads/\" + 7 + \".jpg\", SizeValue.Fill)")]
    [InlineData("new Image(\"a.png\", height: 200)")]
    [InlineData("new Image(new ImageSource(\"/mark.svg\", 180, 40), height: 20, darkSource: new ImageSource(\"/mark-white.svg\", 180, 60))")]
    // The two artworks of one box agree within one part in a hundred, read from the source each side states.
    [InlineData("new Image(new ImageSource(\"a.png\", 1000, 1000), SizeValue.Fill, darkSource: new ImageSource(\"b.png\", 1000, 1009))")]
    [InlineData("new Image(new ImageSource(\"a.png\", 1000, 1000), SizeValue.Fill, darkSource: new ImageSource(\"b.png\", 1000, 1020))")]
    [InlineData("new Image(new ImageSource(\"a.png\", 1000, 1000), SizeValue.Fill, darkSource: new ImageSource(\"b.png\", 1000, 1020), aspectRatio: 1)")]
    // Two arguments wrong at once: the one both sides name is the first in the C# constructor's order.
    [InlineData("new ImageSource(null, -1, 10)")]
    [InlineData("new ImageSource(\"a.png\", -1, -2)")]
    [InlineData("new ImageSource(\"a.png\", -1)")]
    [InlineData("new Image((string)null, -1, 10)")]
    [InlineData("new Image(\"a.png\", -1, float.NaN)")]
    [InlineData("new Image(\"a.png\", 10, -1, aspectRatio: -1)")]
    [InlineData("new Image(\"a.png\", 10, 10, aspectRatio: -1, focalPoint: new Point(2, 0))")]
    [InlineData("new Image(\"a.png\", 10, 10, focalPoint: new Point(2, 0), zoom: 0.5f)")]
    [InlineData("new Image(\"a.png\", zoom: 0.5f)")]
    // ---- patterns and masks ----
    [InlineData("new GridPattern(0, default)")]
    [InlineData("new GridPattern(10, default, float.NaN)")]
    [InlineData("TileLength.Fraction(1.5f)")]
    [InlineData("new ImagePattern(\"\", 10)")]
    [InlineData("new ImagePattern(\"a.png\", 10) { DarkSource = \"\" }")]
    [InlineData("new ImagePattern(\"a.png\", 10) { Fit = ImageFit.Cover }")]
    [InlineData("new ImagePattern(\"a.png\", 10) { Anchor = new Point(-0.5f, 2) }")]
    [InlineData("new ImagePattern(\"a.png\", 10) { Offset = new Point(float.NaN, 0) }")]
    [InlineData("new DrawingPattern(null, 10)")]
    [InlineData("new DrawingPattern(VectorDrawing.Empty, 10) { Opacity = 1.5f }")]
    [InlineData("RadialExtent.Dp(10, 0)")]
    [InlineData("new LinearOpacityGradient(0, null)")]
    [InlineData("new LinearOpacityGradient(0, [new OpacityStop(0, 2)])")]
    [InlineData("new LinearOpacityGradient(float.PositiveInfinity, [new OpacityStop(0, 1)])")]
    [InlineData("new RadialOpacityGradient(new Point(float.NaN, 0.5f), RadialExtent.FarthestCorner, [new OpacityStop(0, 1)])")]
    [InlineData("new OpacityMask(null, new Text(\"a\"))")]
    // ---- brushes (#2528) ----
    [InlineData("new BoxStyle { Collapsed = new StyleDiff { Background = new GridPattern(8, default) } }")]
    [InlineData("new BoxStyle { Collapsed = new StyleDiff { Background = Brush.Solid(default) with { ClipTo = BoxArea.Padding } } }")]
    [InlineData("new BoxStyle { Collapsed = new StyleDiff { Background = Brush.Solid(default) } }")]
    [InlineData("new BoxStyle() with { Collapsed = new StyleDiff { Background = new GridPattern(8, default) } }")]
    [InlineData("new VectorShape(\"M0 0\", VectorPaint.Inherit) { Hover = new StyleDiff { Background = new GridPattern(8, default) } }")]
    [InlineData("GradientLine.Angle(float.NaN)")]
    [InlineData("GradientLine.Angle(2000000)")]
    [InlineData("GradientLine.Between(new Point(float.NaN, 0), new Point(1, 1))")]
    [InlineData("GradientLine.Between(new Point(0, 0), new Point(1, float.PositiveInfinity))")]
    [InlineData("GradientLine.Between(new Point(0.5f, 0), new Point(0.5f, 0))")]
    [InlineData("new LinearGradient(GradientDirection.ToRight, null)")]
    [InlineData("Brush.Linear(GradientDirection.ToRight, new GradientStop(default, float.NaN))")]
    [InlineData("Brush.Linear(GradientDirection.ToRight, new GradientStop(default, 0.5f), new GradientStop(default, -2000000))")]
    [InlineData("Brush.Radial(new Point(float.NaN, 0.5f), RadialExtent.FarthestCorner, new GradientStop(default))")]
    [InlineData("new LayeredBrush(null)")]
    [InlineData("Brush.Layered(Brush.Solid(default), null)")]
    [InlineData("Brush.Solid(default).WithColors(null)")]
    [InlineData("Brush.Solid(default).WithColors([default, default])")]
    [InlineData("new ThemeBrush(null, [ColorRole.Background, ColorRole.Surface])")]
    [InlineData("ThemeBrush.Of(new GridPattern(8, default))")]
    // ---- a control's populated state (#3010): a collapsed look states no type ----
    [InlineData("new BoxStyle { Collapsed = new StyleDiff { Type = PhotonTheme.Instance.Type(TypeRole.Caption) } }")]
    [InlineData("new BoxStyle() with { Collapsed = new StyleDiff { Type = PhotonTheme.Instance.Type(TypeRole.Caption) } }")]
    [InlineData("new Pinned(new Text(\"a\")) { ScrolledStyle = new StyleDiff { Type = PhotonTheme.Instance.Type(TypeRole.Caption) } }")]
    // ---- layouts and values that need what they are given ----
    [InlineData("new LayoutBuilder(null)")]
    [InlineData("new LayoutId(null, new Text(\"a\"))")]
    [InlineData("new LayoutId(\"a\", null)")]
    [InlineData("new Theme(null, new Text(\"a\"))")]
    [InlineData("new Theme(PhotonTheme.Instance, null)")]
    [InlineData("new CustomMultiChildLayout(null)")]
    [InlineData("new CustomSingleChildLayout(null, new Text(\"a\"))")]
    [InlineData("new UploadPolicy(\" \", [], 1)")]
    [InlineData("new UploadPolicy(\"a\", null, 1)")]
    [InlineData("new UploadPolicy(\"a\", [], 0)")]
    [InlineData("new RouteValues(null, null, null)")]
    [InlineData("new RouteValues(null, null, \"/\")")]
    // ---- the records of a theme ----
    [InlineData("ThemeValues.Of((object)null)")]
    [InlineData("ThemeValues.Of(1)")]
    [InlineData("ThemeValues.Of(1.5f)")]
    [InlineData("ThemeValues.Of(true)")]
    [InlineData("ThemeValues.Of(ImageFit.Cover)")]
    [InlineData("ThemeValues.Of(\"a record of reference type\")")]
    // ---- a value refused where a copy changes it (#2359) ----
    [InlineData("new GridPattern(10, default) with { Cell = 0 }")]
    [InlineData("new GridPattern(10, default) with { Cell = 5 }")]
    [InlineData("new ImagePattern(\"a.png\", 10) with { DarkSource = \"\" }")]
    [InlineData("new ImagePattern(\"a.png\", 10) with { Anchor = new Point(2, 0) }")]
    [InlineData("new VectorShape(\"M0 0\", VectorPaint.Inherit) with { Hover = new StyleDiff { Elevation = 1 } }")]
    // ---- an argument refused before the initializer replaces it ----
    [InlineData("new Flexible(new Text(\"a\"), -1) { Flex = 2 }")]
    [InlineData("new Spacer(0) { Flex = 2 }")]
    [InlineData("new GridPattern(0, default) { Cell = 5 }")]
    [InlineData("new Text(\"a\", headingLevel: 9) { HeadingLevel = 2 }")]
    [InlineData("new ContentStyle { IconSize = 20 } with { IconSize = -18 }")]
    public void ARefusal_IsTheExceptionDotNetThrows(string built)
    {
        Skip.IfNot(JsExecutor.IsAvailable, "No JS engine available.");
        ConformanceRunner.AssertVocabularyStatementsSameAsDotNet(
            Refusal + "return Refusal(() => { var built = " + built + "; });");
    }

    /// <summary>Two of the refusals name the value they refuse, a record and a list, whose text is not the browser's yet
    /// (#2838): the first line of the message, the argument and whether the value is there are.</summary>
    [SkippableTheory]
    [InlineData("new BoxStyle { Background = new ImagePattern(\"a.png\", 10) { Fit = ImageFit.Cover } }")]
    [InlineData("new BoxStyle { Background = new ImagePattern(\"a.png\") }")]
    [InlineData("new BoxStyle { Background = new ImagePattern(\"a.png\", 10) }")]
    [InlineData("new BoxStyle() with { Background = new ImagePattern(\"a.png\") }")]
    [InlineData("new StyleDiff { Background = new ImagePattern(\"a.png\") }")]
    [InlineData("new Column { Background = new ImagePattern(\"a.png\") }")]
    [InlineData("Brush.Layered(new ImagePattern(\"a.png\"))")]
    [InlineData("new BoxStyle { Background = null }")]
    [InlineData("Brush.Linear(GradientDirection.ToRight)")]
    [InlineData("new LayeredBrush([])")]
    [InlineData("new LinearOpacityGradient(0, [])")]
    public void ARefusalThatNamesARecord_IsTheExceptionDotNetThrows(string built)
    {
        Skip.IfNot(JsExecutor.IsAvailable, "No JS engine available.");
        ConformanceRunner.AssertVocabularyStatementsSameAsDotNet(
            Refusal + "return Refusal(() => { var built = " + built + "; }).Split('\\n')[0];");
    }
}
