using System.Reflection;
using System.Runtime.CompilerServices;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// Two value types in the vocabulary that carry the SAME components are a question, and this is
/// where it gets asked.
///
/// <para>
/// It is a question rather than a defect: four floats are four floats, and `CornerRadii`, `Rect`,
/// `EdgeInsets` and `Curve` are all of them and all different. What makes it worth asking is the
/// record of the two that were not. `VectorPoint` was `(float, float)` beside `Point`, and
/// `VectorTransform` was six floats beside `Matrix2D` — the same numbers in the same order, proven
/// bit-identical over 200,000 random compositions before they were collapsed. BOTH would have
/// appeared here on the day they were written: one joining an existing group, one forming a new
/// one. Neither was noticed for months, because nothing asked.
/// </para>
///
/// <para>
/// So this measures SHAPE, not meaning — it cannot tell `Size` from `Point` and does not try. It
/// holds a baseline that may only shrink: a new group, or a new member of one, fails and asks for a
/// sentence saying which thing this is that the others are not. Most answers will be "a different
/// thing", and writing that down costs a line. The two answers that were not cost a year of two
/// implementations of the same arithmetic.
/// </para>
/// </summary>
public class ValueShapeCollisionTests
{
    /// <summary>
    /// The assemblies a duplicate can hide ACROSS, which is where the two real ones did: the
    /// vocabulary, the library written against it, and the native track under it. `VectorTransform`
    /// sat in the first and `Matrix2D` in the engine, so a scan of ONE assembly would have reported
    /// nothing — which is the mistake this list exists to not make. The web realizer is not here
    /// because it declares no value type of its own; `AssemblyLayeringTests` is what would notice
    /// if that changed.
    /// </summary>
    private static readonly Assembly[] Scanned =
    [
        typeof(VisualNode).Assembly,                    // Primitives — the vocabulary
        typeof(eQuantic.UI.Code.CodeEditorController).Assembly, // Code — the code editing engine
        typeof(eQuantic.UI.Sheet.SheetController).Assembly, // Sheet — the spreadsheet engine
        typeof(eQuantic.UI.Components.Button).Assembly, // the component library
        typeof(DisplayList).Assembly,                   // Native.Engine — the display list
        typeof(LayoutNode).Assembly,                    // Native.Framework — layout
        typeof(PhotonHost).Assembly,                    // Native.Components — the native realizer
    ];

    /// <summary>
    /// Each shape that more than one public value type carries, and the types that carry it —
    /// with the sentence that says they are different things.
    /// </summary>
    private static readonly Dictionary<string, (string[] Types, string Reason)> Known = new()
    {
        ["Single,Single,Single,Single"] = (
            ["CornerRadii", "Curve", "EdgeInsets", "PremultipliedColor", "Rect", "ResolvedInsets"],
            "four floats, six unrelated meanings: four corners, a cubic-bezier's two control "
            + "points, four insets, premultiplied encoded RGBA, a box's origin and extent, and the dp "
            + "four insets resolve to once a theme says what their steps mean. ResolvedInsets JOINED this "
            + "group asked its own reason rather than let in on theirs: it is what EdgeInsets becomes "
            + "once a measure resolves it (Flutter's EdgeInsetsGeometry.resolve gives an EdgeInsets) — "
            + "EdgeInsets takes a Space in the slice after the one that added it, and nothing resolves "
            + "to a ResolvedInsets before then — the one with no steps in it, so a layout reads one or "
            + "the other and never mixes them. "
            + "Nothing here composes with anything else here."),
        ["Single,Single"] = (
            ["OpacityStop", "Point", "Size"],
            "a position, an extent, and a mask's stop (#1938). Point "
            + "and Size are deliberately NOT one type: adding two sizes is meaningless and adding two points "
            + "is not, which is the distinction dart:ui draws with Offset and Size and we draw here. "
            + "OpacityStop JOINED this group asked its own reason rather than let in on theirs: it is an "
            + "opacity (0 to 1) at an offset along a gradient's ray, a pair that is ordered along its "
            + "list and read nowhere but an OpacityGradient, where a position's and an extent's components are "
            + "unrelated lengths. It is never added to, converted to or passed as any of them."),
        ["Int32,Int32,Int32"] = (
            ["CodeDiffFold", "TreePlace"],
            "three ints, two unrelated meanings: a folded run of a diff's lines (where it starts on each "
            + "side and how many it hides) and a tree item's level and place among its siblings (#1529). "
            + "Neither is ever read as the other."),
        ["Int32,Int32,Int32,Int32"] = (
            ["CodeCell", "RhiScissor", "TableRange"],
            "a code view's cell and a table's rectangle of cells: one is a place in a run of text, the "
            + "other a span of rows and columns in a grid. Nothing here converts one into the other. "
            + "RhiScissor JOINED this group asked its own reason rather than let in on theirs (#2608): it is a "
            + "rectangle of device pixels inside a GPU pass's target, a first column and row and how many of "
            + "each, handed to a command list before a draw. It counts pixels, where the other two index "
            + "text and cells, and nothing outside the engine ever holds one."),
        ["Int32,Int32"] = (
            ["CellRef", "CodePosition", "CodeStringStart", "TextSelection"],
            "a spreadsheet cell is (row, column) and a caret is (line, character). They look alike "
            + "and are never interchanged: one indexes a grid, the other a text buffer, and one of "
            + "them is 1-based to its user. A selection a reader is told (#2180) is two offsets into "
            + "ONE flat string, an anchor and a caret, with no line in it: a code surface's caret is "
            + "a CodePosition in its document and a TextSelection in the lines it hands a reader. "
            + "CodeStringStart JOINED this group asked its own reason rather than let in on theirs (#3087): "
            + "one of its numbers is a column and the other is no place at all, it is the state a language reads "
            + "the text of the string in. It is answered and read inside one pass over one line."),
        ["Point,Point,Single,Single"] = (
            ["PanZoomReading", "ScaleReading"],
            "what a trackpad says two fingers did and what two fingers did to the content (#1663). The first has how far they "
            + "went and how far since the last event, and says nothing of where. The second has where the content's own point is "
            + "now and how far it went, counted from the slop and across fingers that come and go. A recognizer reads the one to "
            + "write the other, member by member."),
        ["Single,Boolean"] = (
            ["MeasuredLine", "TileLength"],
            "a laid-out line's width and whether it was cut short, and one side of a tile (#1937): a number and "
            + "whether it is a fraction of the area rather than dp. One is a measurement the text engine answers, "
            + "the other a request a pattern makes; neither is ever read as the other."),
        ["Single,Single,Single"] = (
            ["FluidSize", "MotionVector", "RangeValue", "SpringSpec", "TypeStop"],
            "a device's three axes of acceleration, a spring's stiffness, damping and mass, and "
            + "where a value sits between two ends. RangeValue JOINED this group when #243 moved "
            + "the WORDS off it onto the nodes — it was (Single,Single,Single,String) and is now "
            + "three numbers like its neighbours. Asked its own reason rather than let in on "
            + "theirs: a now-min-max triple is ordered and bounded, where a motion vector's axes "
            + "are independent and a spring's three are unrelated units. None of them adds to, "
            + "converts to, or is ever passed as another. FluidSize joined with #652, asked its own "
            + "reason too: a type size's floor, share of the window and ceiling, a clamp that "
            + "resolves to ONE number in dp and is read nowhere but a TypeStyle. TypeStop joined with #343, asked "
            + "its own reason: a factor of the person's text size and the size and the line box a style has at it, "
            + "a row of a table that is read nowhere but a TypeScaling."),
    };

    /// <summary>
    /// The components a record struct carries: its compiler-generated positional properties, in
    /// declaration order. Hand-written properties are excluded deliberately — a derived edge
    /// (<c>Rect.Right</c>) is not a component, and counting it would make two identical records
    /// look different because one of them is more helpful.
    /// </summary>
    private static string Shape(Type type) => string.Join(",", type
        .GetProperties(BindingFlags.Public | BindingFlags.Instance)
        .Where(p => p.GetIndexParameters().Length == 0 && p.CanRead)
        .Where(p => p.GetMethod!.GetCustomAttribute<CompilerGeneratedAttribute>() is not null)
        .Select(p => p.PropertyType.Name));

    [Fact]
    public void NoTwoValueTypesShareAShapeWithoutSayingWhy()
    {
        var groups = Scanned.SelectMany(a => a.GetExportedTypes())
            .Where(t => t is { IsValueType: true, IsEnum: false })
            .Select(t => (t.Name, Shape: Shape(t)))
            .Where(x => x.Shape.Length > 0)
            .GroupBy(x => x.Shape)
            .Where(g => g.Count() > 1)
            .ToDictionary(g => g.Key, g => g.Select(x => x.Name).OrderBy(n => n, StringComparer.Ordinal).ToArray());

        // A shape nobody has ruled on. The new type is named, because that is the one to look at.
        var unexplained = groups.Keys.Except(Known.Keys).ToList();
        unexplained.Should().BeEmpty(
            "these shapes are carried by more than one value type and nothing says they are "
            + "different things: "
            + string.Join("; ", unexplained.Select(s => $"({s}) → {string.Join(", ", groups[s])}"))
            + ". If they are, add the shape to Known with a sentence. If they are not, that is the "
            + "duplicate this test exists to find — VectorPoint and VectorTransform were both here.");

        // …and a type that JOINED a known group, which is the half a key-only check misses: the
        // shape was already excused, so the new arrival would ride in on somebody else's reason.
        foreach (var (shape, (types, _)) in Known)
        {
            groups.Should().ContainKey(shape,
                $"the baseline says {string.Join(", ", types)} share ({shape}) and no shape is "
                + "shared by two types any more — a group that emptied is a reason to delete, not "
                + "to keep");
            groups[shape].Should().BeEquivalentTo(types,
                $"({shape}) is excused for {types.Length} named types. A type that JOINS the group "
                + "rides in on their reason without ever being asked its own, which is exactly how "
                + "VectorPoint arrived beside Point and Size.");
        }
    }
}
