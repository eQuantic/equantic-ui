using eQuantic.UI.Components;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Engine;
using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;
using FluentAssertions;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// What a table's cell draws stays inside its column on Photon (#2681), as <c>tests/e2e/tests/table-cells.spec.ts</c> proves
/// it in a browser: the dashboard's payments table at the widths the issue measured, read from the frame's own draw commands,
/// each under the clip it is drawn with. What a cell opens, a menu, and what it draws around itself, a focus ring, show whole.
/// </summary>
public class ATablesCellIsCutAtItsColumnTests
{
    private static readonly DataColumn[] Payments =
    [
        new("Customer", GridTrack.Flex(), Sortable: true),
        new("Method", GridTrack.Fixed(120)),
        new("Date", GridTrack.Fixed(120), Sortable: true),
        new("Status", GridTrack.Fixed(120), Sortable: true),
        new("Amount", GridTrack.Fixed(140), TextAlignment.End, Sortable: true),
    ];

    /// <summary>A row as the sample writes it: a picture and a name over an id, an icon and a word, a badge, an amount.</summary>
    private static DataRow Payment(string id, string customer, string method, string amount)
    {
        var identity = new Column(gap: 0);
        identity.Add(new Text(customer, TypeRole.Caption, maxLines: 1));
        identity.Add(new Text(id, TypeRole.Caption, maxLines: 1));
        var who = new Row(gap: Space.S2) { Cross = CrossAlign.Center };
        who.Add(new Avatar("AB", SizeVariant.Small, customer));
        who.Add(identity);
        var how = new Row(gap: 6) { Cross = CrossAlign.Center };
        how.Add(new Icon(Icons.Search, IconSize.Sm));
        how.Add(new Text(method, TypeRole.Caption, maxLines: 1));
        return new DataRow(id, [who, how, new Text("12 Jul 2026", TypeRole.Caption, maxLines: 1),
            new Box(new BoxStyle { Padding = EdgeInsets.Symmetric(Space.S2, 2) }, new Text("Paid", TypeRole.Caption, maxLines: 1)), new Text(amount, TypeRole.Caption, maxLines: 1)]);
    }

    private static DataTable PaymentsTable() => new(Payments,
    [
        Payment("#3841", "Constantinople Trading", "Bank transfer", "$12,480.00"),
        Payment("#3840", "Ana", "Card", "$80.00"),
    ])
    {
        SortColumn = 3,
        SortDirection = SortDirection.Descending,
        OnSort = _ => { },
        Selection = new HashSet<string> { "#3841" },
        OnToggleRow = _ => { },
        OnToggleAll = () => { },
        PendingRows = 1,
    };

    /// <summary>Six dp a character and no wrap, and each raster remembers its text: which text a draw command draws is read
    /// from the texture it samples.</summary>
    private sealed class Typewriter : ITextMeasurer, ITextRasterizer
    {
        public Dictionary<byte[], string> TextOf { get; } = [];

        public TextMeasurement Measure(string content, TypeStyle style, float typeScale, float maxWidth, int maxLines) =>
            new(content.Length * 6f, style.LineHeight, style.LineHeight, [new MeasuredLine(content.Length * 6f, false)]);

        public TextRaster? Rasterize(string content, TypeStyle style, float typeScale, float maxWidth, int maxLines, float scale,
            TextAlignment align)
        {
            if (content.Length == 0) return null;
            var (width, height) = (content.Length * 6, (int)style.LineHeight);
            var alpha = new byte[width * height];
            TextOf[alpha] = content;
            return new TextRaster(width, height, alpha);
        }
    }

    /// <summary>One text of a frame: where all of it would be, and the part its clip shows.</summary>
    private sealed record Drawn(string Text, Rect Whole, Rect Shown);

    private sealed record Frame(PhotonHost Host, LayoutNode Root, DrawCommand[] Commands, List<Drawn> Texts)
    {
        /// <summary>The cells of the table's rows, the header's first, each row as its columns are drawn.</summary>
        public List<LayoutNode[]> Rows => Walk(Root).Where(node => node.Source is Grid).Select(row => row.Children.ToArray()).ToList();

        /// <summary>The texts of <paramref name="cell"/>, each found by its words and by where it was laid out.</summary>
        public List<Drawn> In(LayoutNode cell) => Walk(cell).SelectMany(node => node.Source is Text laid
            ? Texts.Where(drawn => drawn.Text == laid.Content && Close(drawn.Whole.X, node.Bounds.X) && Close(drawn.Whole.Y, node.Bounds.Y))
            : []).ToList();

        private static bool Close(float one, float other) => MathF.Abs(one - other) < 0.01f;
    }

    private static IEnumerable<LayoutNode> Walk(LayoutNode node) => node.Children.SelectMany(Walk).Prepend(node);

    private static (PhotonHost Host, Typewriter Type) Open(VisualNode root, float width, float height = 400)
    {
        var type = new Typewriter();
        return (new PhotonHost(root, PhotonTheme.Instance, TestSettings.Light, width, height, type) { TextRasterizer = type }, type);
    }

    private static Frame Draw((PhotonHost Host, Typewriter Type) open, float at = 0)
    {
        var builder = new DisplayListBuilder();
        var root = open.Host.RenderFrame(builder, at).Root;
        var list = builder.Build();
        var commands = list.Commands.ToArray();
        var texts = commands.Where(command => command is { Kind: DrawCommandKind.Texture, Glyphs: true })
            .Select(command => new Drawn(open.Type.TextOf[list.Textures[command.TextureId].Alpha], command.Shape.Rect,
                command.Clip is { } clip ? command.Shape.Rect.Intersect(clip.Rect) : command.Shape.Rect)).ToList();
        return new Frame(open.Host, root, commands, texts);
    }

    [Theory]
    [InlineData(314, 0)]
    [InlineData(424, 0)]
    [InlineData(600, 54)]
    [InlineData(624, 78)]
    [InlineData(980, 434)]
    public void NoTextOfTheTable_IsDrawnPastItsColumn(float table, float customer)
    {
        var frame = Draw(Open(PaymentsTable(), table));

        frame.Rows.Should().HaveCount(4, "the header, the two rows and the pending one");
        foreach (var cells in frame.Rows)
        {
            cells.Should().HaveCount(6);
            cells[1].Bounds.Width.Should().BeApproximately(customer, 0.01f, "the flexible column holds what the others and the table's border left");
            foreach (var (cell, column) in cells.Select((cell, column) => (cell, column)))
            {
                foreach (var text in frame.In(cell).Where(text => text.Shown.Width > 0))
                {
                    text.Shown.Left.Should().BeGreaterThanOrEqualTo(cell.Bounds.Left - 0.01f, $"\"{text.Text}\" starts in its column");
                    text.Shown.Right.Should().BeLessThanOrEqualTo(cell.Bounds.Right + 0.01f, $"\"{text.Text}\" ends in its column");
                }
                // A column that holds its content cuts nothing, and one of no width shows nothing.
                if (column != 1 || customer > 400) frame.In(cell).Where(text => text.Shown != text.Whole).Should().BeEmpty();
                else if (customer == 0) frame.In(cell).Where(text => text.Shown.Width > 0).Should().BeEmpty();
            }
        }
        frame.In(frame.Rows[0][1]).Select(text => text.Text).Should().Equal("CUSTOMER");
        frame.In(frame.Rows[1][1]).Select(text => text.Text).Should().Contain(["Constantinople Trading", "#3841"]);
    }

    /// <summary>A cell aligned to its end whose content does not fit starts at the cell's start, as any line that overflows
    /// does (#2596), so what is cut is the content's end and its first digits show.</summary>
    [Fact]
    public void AnAmountWiderThanItsColumn_StartsInItAndIsCutAtItsEnd()
    {
        var table = new DataTable([new("Customer", GridTrack.Flex()), new("Amount", GridTrack.Fixed(48), TextAlignment.End)],
            [new DataRow("a", [new Text("Ana"), new Text("$12,480.00", maxLines: 1)])]);

        var frame = Draw(Open(table, 300));

        var cell = frame.Rows[1][1].Bounds;
        cell.Width.Should().Be(48);
        var amount = frame.In(frame.Rows[1][1]).Should().ContainSingle().Subject;
        amount.Whole.Left.Should().Be(cell.Left + Space.S3, "it starts where the cell's inset ends");
        amount.Whole.Right.Should().BeGreaterThan(cell.Right, "and it is wider than its column");
        amount.Shown.Right.Should().Be(cell.Right);
    }

    [Fact]
    public void AMenuOpenedInACell_IsDrawnWhole_PastTheCellAndTheTable()
    {
        var menu = new Menu(new Text("More"), [new MenuItem("Duplicate this row"), new MenuItem("Move to the archive")], _ => { });
        var table = new DataTable([new("Customer", GridTrack.Flex()), new("More", GridTrack.Fixed(80))],
            [new DataRow("a", [new Text("Ana"), menu])]);
        var open = Open(table, 400);
        var cell = Draw(open).Rows[1][1].Bounds;

        open.Host.PressDown(cell.X + Space.S3 + 4, cell.Center.Y);
        open.Host.PressUp(cell.X + Space.S3 + 4, cell.Center.Y);
        var frame = Draw(open, 2000);

        var items = frame.Texts.Where(text => text.Text is "Duplicate this row" or "Move to the archive").ToList();
        items.Should().HaveCount(2, "the press opened the menu");
        items.Should().OnlyContain(text => text.Shown == text.Whole, "a panel is a layer of its own, that no box cuts");
        items.Should().OnlyContain(text => text.Whole.Top > cell.Bottom || text.Whole.Left < cell.Left, "and it stands past its cell");
    }

    [Fact]
    public void TheRingOfAFocusedButton_IsDrawnWholeInItsCell()
    {
        var table = new DataTable([new("Pay", GridTrack.Fixed(90)), new("Rest", GridTrack.Flex())],
            [new DataRow("a", [new Button("Pay", Variant.Primary, SizeVariant.Small, () => { }), new Text("Ana")])]);
        var open = Open(table, 400);
        var before = Draw(open).Commands;
        open.Host.FocusNext().Should().BeTrue();

        var frame = Draw(open, 2000);

        var cell = frame.Rows[1][0].Bounds;
        var ring = frame.Commands.Where(command => command.Kind == DrawCommandKind.StrokeRRect && !before.Contains(command)).ToList();
        ring.Should().HaveCount(2, "the ring is a gap and a line around it");
        foreach (var line in ring)
        {
            line.Clip!.Value.Rect.Should().Be(cell, "the cell cuts what it holds");
            var reach = line.Shape.Rect.Inflate(line.StrokeWidth / 2);
            reach.Intersect(cell).Should().Be(reach, "and the cell's inset leaves the ring its room");
        }
    }

    /// <summary>The selection column's checkboxes keep the whole target a finger is given, which is taller than a heading.</summary>
    [Fact]
    public void TheHeadersCheckbox_KeepsItsWholeTouchTarget()
    {
        var open = Open(PaymentsTable(), 980);
        var root = open.Host.RenderFrame(new DisplayListBuilder(), 0);
        var heading = Walk(root.Root).First(node => node.Source is Grid).Children[0].Bounds;

        var target = root.HitRegions.First(region => region.Bounds.Contains(heading.Center)).Bounds;

        heading.Height.Should().BeLessThan(Touch.MinTarget);
        target.Height.Should().Be(Touch.MinTarget);
        target.Width.Should().BeGreaterThanOrEqualTo(heading.Width);
    }
}
