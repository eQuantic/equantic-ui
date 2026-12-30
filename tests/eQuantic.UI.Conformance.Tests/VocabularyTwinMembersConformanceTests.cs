using eQuantic.UI.Conformance.Tests.Infrastructure;
using Xunit;

namespace eQuantic.UI.Conformance.Tests;

/// <summary>
/// A member of a vocabulary type answers in the browser what it answers in .NET (#2202). The runtime's hand-written
/// twins lacked some of them, and a member JavaScript does not find is <c>undefined</c>, with no error at the build: a
/// spreadsheet measured a cell's room as its width minus <c>CellPadding.Horizontal</c> and compared against <c>NaN</c>.
/// That a twin HAS each member is <c>TwinMembersTsGeneratorTests</c>' to hold, over the whole vocabulary; these say that
/// the ones that were missing answer the same value.
/// </summary>
public class VocabularyTwinMembersConformanceTests
{
    [SkippableTheory]
    // ---- the insets of a box, added in single precision ----
    [InlineData("return EdgeInsets.Symmetric(6, 4).Resolve(SpaceScale.Default).Horizontal;")]
    [InlineData("return new EdgeInsets(0.1f, 0.2f, 0.7f, 0.4f).Resolve(SpaceScale.Default).Horizontal;")]
    [InlineData("return new EdgeInsets(0.1f, 0.2f, 0.7f, 0.4f).Resolve(SpaceScale.Default).Vertical;")]
    [InlineData("return EdgeInsets.Zero.Resolve(SpaceScale.Default).Horizontal + EdgeInsets.Zero.Start.Value;")]
    // ---- what an initializer sets on a value built from its arguments, laid over it after the constructor ----
    [InlineData("var c = new CornerRadii(20) { TopLeft = 0 }; return c.TopLeft + \"|\" + c.TopRight + \"|\" + c.BottomRight + \"|\" + c.BottomLeft;")]
    [InlineData("var s = new Size(20, 20) { Width = 100 }; return s.Width + \"|\" + s.Height;")]
    [InlineData("var e = new EdgeInsets(20, 20, 20, 20) { Top = 0 }; return e.Start.Value + \"|\" + e.Top.Value + \"|\" + e.End.Value + \"|\" + e.Bottom.Value;")]
    [InlineData("var p = new Point(1, 2) { X = 3 }; return p.X + \"|\" + p.Y + \"|\" + (p == new Point(3, 2));")]
    [InlineData("var r = new Rect(1, 2, 3, 4) { Width = 9 }; return r.X + \"|\" + r.Y + \"|\" + r.Width + \"|\" + r.Height;")]
    [InlineData("var c = new CornerRadii(20) { TopLeft = 0 } with { TopRight = 5 }; return c.TopLeft + \"|\" + c.TopRight + \"|\" + c.BottomRight;")]
    // ---- a flexible track's least width, a part of the value ----
    [InlineData("return GridTrack.Flex(1, 64).Min + \"|\" + GridTrack.Flex().Min + \"|\" + GridTrack.Fixed(64).Min;")]
    [InlineData("return (GridTrack.Flex(1, 64) == GridTrack.Flex(1, 64)) + \"|\" + (GridTrack.Flex(1, 64) == GridTrack.Flex(1, 200)) + \"|\" + (GridTrack.Flex() == GridTrack.Flex(1, 0));")]
    // ---- the alpha of a colour's two modes, held in a byte ----
    [InlineData("return new ColorToken(new Color(1, 2, 3, 200), new Color(4, 5, 6, 100)).WithOpacity(2).Light.A;")]
    [InlineData("return new ColorToken(new Color(1, 2, 3, 200), new Color(4, 5, 6, 100)).WithOpacity(-1).Dark.A;")]
    [InlineData("return new ColorToken(new Color(1, 2, 3, 200), new Color(4, 5, 6, 100)).WithOpacity(float.NaN).Light.A;")]
    [InlineData("return new ColorToken(new Color(1, 2, 3, 200), new Color(4, 5, 6, 100)).WithOpacity(0.38f).Light.A;")]
    [InlineData("return new Color(1, 2, 3, 200).WithOpacity(float.NaN).A;")]
    // ---- the corners ----
    [InlineData("return CornerRadii.Zero.IsZero + \"|\" + new CornerRadii(0, 0, 0, 1).IsZero;")]
    [InlineData("var c = new CornerRadii(8, 0.3f, 2, 1).Deflate(0.1f); return c.TopLeft + \"|\" + c.TopRight + \"|\" + c.BottomRight + \"|\" + c.BottomLeft;")]
    [InlineData("return new CornerRadii(4).Deflate(6).IsZero;")]
    // ---- a shadow, and what a state changes ----
    [InlineData("return new ShadowSpec(0, 0, 0, 0, default).IsNone + \"|\" + new ShadowSpec(1, 0, 0, 0, default).IsNone + \"|\" + new ShadowSpec(0, 0, 0, 0, default) { Inner = true }.IsNone;")]
    [InlineData("var s = new ShadowSpec(0, 1, 2, 0, default) { Inner = true }; return s.Inner + \"|\" + (s with { Inner = false }).Inner + \"|\" + s.OffsetY + \"|\" + s.IsNone;")]
    [InlineData("return new StyleDiff().IsEmpty + \"|\" + new StyleDiff { Opacity = 0 }.IsEmpty + \"|\" + new StyleDiff { Border = new Border(1, default) }.IsEmpty;")]
    // ---- a run of text ----
    [InlineData("return new TextRun(\"a\").Destination ?? \"none\";")]
    [InlineData("return new TextRun(\"a\") { Destination = \"/b\" }.Destination;")]
    [InlineData("object style = new TextRun(\"a\").StyleOverride; return style is null;")]
    // ---- a transform ----
    [InlineData("return Transform2D.Translate(0, 0).IsIdentity + \"|\" + Transform2D.Rotate(1).IsIdentity + \"|\" + Transform2D.FractionalTranslate(0.5f).IsIdentity;")]
    [InlineData("var t = Transform2D.FractionalTranslate(0.1f, 0.7f).WithTranslate(0.3f, 1).WithRotate(5).Resolved(33.3f, 7.7f); return t.TranslateX + \"|\" + t.TranslateY + \"|\" + t.RotationDegrees + \"|\" + t.TranslateFractionX + \"|\" + t.TranslateFractionY;")]
    [InlineData("return Transform2D.Translate(3, 4).Resolved(10, 10).TranslateY;")]
    // ---- a drawing and its paints ----
    [InlineData("return new VectorDrawing(0, -1.5f, 24, 24.12345f, []).ViewBox;")]
    [InlineData("return VectorDrawing.Empty.IsEmpty + \"|\" + VectorDrawing.Empty.ViewBox;")]
    [InlineData("return new VectorDrawing(0, 0, 24, 24, [new VectorShape(\"M0 0\", VectorPaint.Inherit)]).IsEmpty;")]
    [InlineData("return VectorPaint.None.Paints + \"|\" + VectorPaint.Inherit.Paints + \"|\" + VectorPaint.None.Alpha + \"|\" + VectorPaint.Inherit.Alpha;")]
    [InlineData("return VectorPaint.Solid(Color.FromRgba(1, 2, 3, 100)).Alpha;")]
    [InlineData("return VectorPaint.Solid(Color.FromRgba(1, 2, 3, 100)).Resolve(Color.White);")]
    [InlineData("return new VectorPaint(VectorPaintKind.Inherit, Color.FromRgba(0, 0, 0, 100)).Resolve(Color.FromRgba(9, 8, 7, 201));")]
    [InlineData("return VectorPaint.None.Resolve(Color.White);")]
    [InlineData("return VectorPaint.Inherit.IsGradient ? \"gradient\" : \"flat\";")]
    // ---- what a person picked ----
    [InlineData("return new ImageData([1, 2, 3, 250], \"image/png\").ToDataUri();")]
    // ---- a layer's edges and an ink nobody gave ----
    [InlineData("var p = new Positioned(new Text(\"a\"), start: 0); return p.AnchorsStart + \"|\" + p.AnchorsEnd + \"|\" + p.AnchorsTop + \"|\" + p.AnchorsBottom;")]
    [InlineData("var p = new Positioned(new Text(\"a\")) { EndFraction = 0.5f, BottomFraction = 0, TopFraction = 1 }; return p.AnchorsStart + \"|\" + p.AnchorsEnd + \"|\" + p.AnchorsTop + \"|\" + p.AnchorsBottom;")]
    // ---- a container's children, walked as the container ----
    [InlineData("var row = new Row { new Text(\"a\"), new Text(\"b\") }; var n = 0; foreach (var child in row) n++; return n;")]
    [InlineData("var grid = new Grid([GridTrack.Flex()]) { new Text(\"a\") }; var n = 0; foreach (var child in grid) n++; return n;")]
    [InlineData("var column = new Column { new Text(\"a\"), new Text(\"b\") }; var n = 0; foreach (var child in column) n += child is Text ? 1 : 0; return n;")]
    // ---- the exit of a motion ----
    [InlineData("return Motion.ExitFor(Motion.SlowMs) + \"|\" + Motion.ExitFor(100) + \"|\" + Motion.ExitFor(-100) + \"|\" + Motion.ExitFor(int.MaxValue);")]
    // ---- the shape of a drawing's grid, a float ----
    [InlineData("return new VectorDrawing(0, 0, 1, 3, []).Aspect;")]
    [InlineData("var d = new Drawing(new VectorDrawing(0, 0, 8, 7, []), 105); return (d.Aspect == d.Artwork.Aspect) + \"|\" + (d.HeightAt(105) == 105 / d.Artwork.Aspect) + \"|\" + d.HeightAt(105);")]
    [InlineData("return (double)new Drawing(new VectorDrawing(0, 0, 1, 3, []), 10).Aspect;")]
    // ---- what a member holds before anything sets it: C#'s default, never null ----
    [InlineData("return new Text(\"a\").GridSpan + new Row().GridSpan;")]
    [InlineData("var s = new BoxStyle(); return s.Width.Kind + \"|\" + s.Height.Kind + \"|\" + (s.Width == SizeValue.Hug) + \"|\" + s.Cursor + \"|\" + s.Border.Start.Color.Light.A + \"|\" + s.CornerRadius.IsZero;")]
    [InlineData("var r = new Row(); var c = new Column(); return r.Width.Kind + \"|\" + r.Height.Kind + \"|\" + c.Width.Kind + \"|\" + c.Height.Kind;")]
    [InlineData("var g = new Grid([GridTrack.Flex()]); var s = new Stack(); return g.Width.Kind + \"|\" + g.Height.Kind + \"|\" + s.Width.Kind + \"|\" + s.Height.Kind;")]
    [InlineData("var v = new ScrollView(new Text(\"a\")); return v.Width.Kind + \"|\" + v.Height.Kind + \"|\" + v.Offset;")]
    [InlineData("var c = new Canvas(null); var h = new Canvas(null) { Width = SizeValue.Hug }; return c.Width.Kind + \"|\" + c.Height.Kind + \"|\" + h.Width.Kind;")]
    [InlineData("var f = new WebFrame(WebContent.Url(\"/a\"), \"a\"); return f.Width.Kind + \"|\" + f.Height.Kind + \"|\" + f.CornerRadius.IsZero;")]
    [InlineData("var f = new WebFrame(WebContent.Url(\"/a\"), \"a\", width: 40, height: SizeValue.Hug); return f.Width.Kind + \"|\" + f.Width.Value + \"|\" + f.Height.Kind;")]
    [InlineData("var f = new WebFrame(WebContent.Url(\"/a\"), \"a\", width: SizeValue.WindowMinus(8), height: 12.5f); return f.Width.Kind + \"|\" + f.Width.Value + \"|\" + f.Height.Kind + \"|\" + f.Height.Value;")]
    [InlineData("var f = new WebFrame(WebContent.Url(\"/a\"), \"a\", width: default(SizeValue), height: 12.5f); return f.Width.Kind + \"|\" + f.Height.Kind + \"|\" + f.Height.Value;")]
    [InlineData("SizeValue? none = null; var f = new WebFrame(WebContent.Url(\"/a\"), \"a\", width: none, height: none); return f.Width.Kind + \"|\" + f.Height.Kind;")]
    [InlineData("return new Image(\"a.png\", 10, 10).CornerRadius.IsZero;")]
    // ---- a picture's box, row by row of the table (#682) ----
    [InlineData("var i = new Image(\"a.png\", 320, 200); return i.HeightAt(320) + \"|\" + i.WidthAt(200) + \"|\" + i.Aspect + \"|\" + i.Width.Kind + \"|\" + i.Height.Value + \"|\" + i.AspectRatio;")]
    [InlineData("var i = new Image(new ImageSource(\"a.webp\", 1080, 1447), SizeValue.Fill, aspectRatio: 4f / 5); return i.HeightAt(600) + \"|\" + i.Height.Kind + \"|\" + i.Width.Kind + \"|\" + i.Aspect;")]
    [InlineData("var i = new Image(new ImageSource(\"a.webp\", 1080, 1447), 540); return i.HeightAt(540) + \"|\" + i.Aspect;")]
    [InlineData("var i = new Image(new ImageSource(\"logo.svg\", 132, 35), height: 28); return i.WidthAt(28) + \"|\" + i.Width.Kind;")]
    [InlineData("var i = new Image(new ImageSource(\"a.png\", 240, 160)); return i.HeightAt(i.Source.Width) + \"|\" + i.Source.Height;")]
    [InlineData("var i = new Image(\"a.png\", SizeValue.Fill, SizeValue.Fill); return i.Aspect + \"|\" + i.HeightAt(600) + \"|\" + i.WidthAt(600);")]
    [InlineData("var s = new ImageSource(\"a.png\", 1200, 900); var t = new ImageSource(\"a.png\", 1200, 900); return s.Location + \"|\" + s.Aspect + \"|\" + s.Equals(t) + \"|\" + (s == t) + \"|\" + (s.GetHashCode() == t.GetHashCode()) + \"|\" + (s == new ImageSource(\"a.png\", 1200, 901));")]
    [InlineData("ImageSource s = \"a.png\"; return s.Width + \"|\" + s.Aspect + \"|\" + s.Location;")]
    [InlineData("string none = null; ImageSource s = none; var i = new Image(\"a.png\", 10, 10, darkSource: none); return (s is null) + \"|\" + (i.DarkSource is null) + \"|\" + (new Image(\"a.png\", 10, 10, darkSource: \"b.png\").DarkSource == \"b.png\");")]
    [InlineData("return new SafeArea(new Text(\"a\")).Extra.Resolve(SpaceScale.Default).Horizontal;")]
    [InlineData("return new ShadowSpec(1, 0, 0, 0, default).Color.Light.A;")]
    // ---- a border and its sides (#712) ----
    [InlineData("var b = new Border(2, default); return b.IsUniform + \"|\" + b.IsNone + \"|\" + b.Start.Width + \"|\" + b.Bottom.Line + \"|\" + b.Room.Start + \"|\" + b.Align + \"|\" + b.Overlay;")]
    [InlineData("var b = Border.Only(BorderSides.Start | BorderSides.Bottom, 3, default, BorderLine.Dashed); return b.Start.Width + \"|\" + b.Top.Width + \"|\" + b.End.Width + \"|\" + b.Bottom.Width + \"|\" + b.IsUniform + \"|\" + b.Room.Bottom;")]
    [InlineData("return new Border(2, default) { Align = BorderAlign.Center }.Room.Top + \"|\" + new Border(2, default) { Align = BorderAlign.Outside }.Room.Top + \"|\" + new Border(2, default) { Overlay = true }.Room.Top;")]
    [InlineData("var b = new Border(default, new BorderSide(1, default), default, default).WithColor(PhotonTheme.Instance.Border); return b.Top.Color.Light.R + \"|\" + b.Start.Color.Light.A + \"|\" + b.Top.Width;")]
    [InlineData("return new BorderSide(0, default).IsNone + \"|\" + new BorderSide(1, default).IsNone + \"|\" + new Border().IsNone + \"|\" + new Border().IsUniform;")]
    [InlineData("var t = new ThemeBorder(1, ColorRole.BorderStrong) { Overlay = true }; var b = t.Resolve(PhotonTheme.Instance); return b.Overlay + \"|\" + b.Start.Width + \"|\" + b.Start.Color.Light.R + \"|\" + t.IsUniform + \"|\" + t.IsNone;")]
    [InlineData("ThemeBorder t = new Border(3, PhotonTheme.Instance.Border, BorderLine.Dotted); return t.Start.Width + \"|\" + t.Top.Line + \"|\" + t.Resolve(PhotonTheme.Instance).Bottom.Color.Light.R;")]
    [InlineData("var s = new BoxStyle { Width = 12, Height = 8, Pressed = new StyleDiff { Width = 16 } }; return StyleDiff.RequireStatedSize(s) + \"|\" + StyleDiff.RequireStatedSize(new BoxStyle());")]
    [InlineData("var s = new BoxStyle { Width = 12, MaxHeight = 4 }; return s.Width.Kind + \"|\" + s.Width.Value + \"|\" + s.Height.Kind;")]
    // A control's populated state, a state's type and an entry's look (#3010).
    [InlineData("var e = new TextEntry(\"\", _ => { }); return (e.Role == null) + \"|\" + e.DrawsPlaceholder + \"|\" + e.ReadOnly + \"|\" + new Control(new Text(\"a\")).Populated.HasValue + \"|\" + new Control(new Text(\"a\"), populated: true).Populated;")]
    [InlineData("var s = new BoxStyle { Populated = new StyleDiff { Type = PhotonTheme.Instance.Type(TypeRole.Caption) }, Content = new ContentStyle { Caret = PhotonTheme.Instance.Border } }; return s.Populated.Type.Value.Size + \"|\" + s.Populated.IsEmpty + \"|\" + StyleDiff.ChangesType(s) + \"|\" + StyleDiff.ChangesType(new BoxStyle()) + \"|\" + s.Content.Caret.HasValue;")]
    public void AMemberTheTwinLacked_AnswersAsInDotNet(string statements)
    {
        Skip.IfNot(JsExecutor.IsAvailable, "No JS engine available.");
        ConformanceRunner.AssertVocabularyStatementsSameAsDotNet(statements);
    }

    /// <summary>A member only a realizer or a host's own code calls has no twin, and the build says so where a page reads
    /// it: each of these compiled, and threw in the browser.</summary>
    [Theory]
    [InlineData("return new ImagePattern(\"a.png\", 10).SizeIn(new Size(1, 1), 1).Width;")]
    [InlineData("return new GridPattern(10, default).Accept<int, int>(null, 0);")]
    [InlineData("return new LinearOpacityGradient(0, [new OpacityStop(0, 1)]).Accept<int, int>(null, 0);")]
    [InlineData("return Touch.WheelTravel(1, true);")]
    [InlineData("return CalendarNames.DayNamesShortFor(null!).Count;")]
    public void AMemberOfTheHosts_IsRefusedByTheBuild(string statements) =>
        ConformanceRunner.AssertStatementsRefusedByTheBuild(statements, "EQ2010", ConformanceRunner.VocabularyPrelude);
}
