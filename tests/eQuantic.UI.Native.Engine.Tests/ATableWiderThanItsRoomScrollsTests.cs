using eQuantic.UI.Components;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Engine;
using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;
using FluentAssertions;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// A <see cref="DataTable"/> wider than its room scrolls sideways on Photon, its headings and its rows together (#2722), as
/// <c>tests/e2e/tests/wide-table.spec.ts</c> proves it in a browser.
/// </summary>
public class ATableWiderThanItsRoomScrollsTests
{
    /// <summary>The dashboard's payments columns: 500 of known width, a selection column of 44, a border of 1 on each side, and a
    /// flexible column of 64 at least, which is 610.</summary>
    private static readonly DataColumn[] Payments =
    [
        new("Customer", GridTrack.Flex(), Sortable: true),
        new("Method", GridTrack.Fixed(120)),
        new("Date", GridTrack.Fixed(120), Sortable: true),
        new("Status", GridTrack.Fixed(120), Sortable: true),
        new("Amount", GridTrack.Fixed(140), TextAlignment.End, Sortable: true),
    ];

    private static DataRow Payment(int row, VisualNode? last = null) => new($"{row}",
        [new Text($"Customer {row}"), new Text("Card"), new Text("12 Jul 2026"), new Text("Paid"), last ?? new Text("$80.00")]);

    private static DataTable PaymentsTable(int rows = 3, Func<int, VisualNode>? last = null, Action<int, float>? onResized = null,
        TableTheme? style = null) =>
        new(Payments, Enumerable.Range(0, rows).Select(row => Payment(row, last?.Invoke(row))).ToArray())
        {
            OnSort = _ => { },
            Selection = new HashSet<string>(),
            OnToggleRow = _ => { },
            OnToggleAll = () => { },
            OnColumnResized = onResized,
            Style = style,
        };

    private static PhotonHost Open(VisualNode root, float width, float height = 600)
    {
        var host = new PhotonHost(root, PhotonTheme.Instance, TestSettings.Light, width, height) { SmoothScroll = false };
        host.RenderFrame(new DisplayListBuilder(), 0);
        return host;
    }

    private static LayoutNode Draw(PhotonHost host, float at = 16) => host.RenderFrame(new DisplayListBuilder(), at).Root;

    private static IEnumerable<LayoutNode> Walk(LayoutNode node) => node.Children.SelectMany(Walk).Prepend(node);

    private static LayoutNode View(LayoutNode root) =>
        Walk(root).First(node => node.Source is ScrollView { Axis: ScrollAxis.Horizontal });

    /// <summary>How far the table is scrolled from its start.</summary>
    private static float Across(LayoutNode root) => View(root).Bounds.X - View(root).Children[0].Bounds.X;

    /// <summary>The cells of the header and of each row.</summary>
    private static List<LayoutNode[]> Rows(LayoutNode root) =>
        Walk(root).Where(node => node.Source is Grid).Select(row => row.Children.ToArray()).ToList();

    [Theory]
    [InlineData(314, 610, 64)]
    [InlineData(424, 610, 64)]
    [InlineData(600, 610, 64)]
    [InlineData(624, 624, 78)]
    [InlineData(980, 980, 434)]
    public void TheTable_IsItsRoomOrItsLeastWidth_AndScrollsTheRest(float room, float table, float customer)
    {
        var host = Open(PaymentsTable(), room);
        var root = Draw(host);

        View(root).Bounds.Width.Should().Be(room, "the view is the room");
        View(root).Children[0].Bounds.Width.Should().Be(table);
        View(root).ScrollRange.Should().Be(table - room);
        Across(root).Should().Be(0, "it starts at its start");
        Rows(root).Should().HaveCount(4).And.OnlyContain(cells => cells[1].Bounds.Width == customer);

        host.ScrollBy(100, 100, 5000, 0);
        root = Draw(host, 32);

        Across(root).Should().Be(table - room);
        Rows(root).Should().OnlyContain(cells => cells[5].Bounds.Right == room - 1, "the last column ends at the border inside the edge");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(100)]
    [InlineData(5000)]
    public void EachHeading_StandsOverItsColumn_HoweverFarTheTableIsScrolled(float across)
    {
        var host = Open(PaymentsTable(), 314);
        if (across > 0) host.ScrollBy(100, 100, across, 0).Should().BeTrue();

        var rows = Rows(Draw(host));

        Across(Draw(host)).Should().Be(MathF.Min(across, 296));
        foreach (var cells in rows.Skip(1))
        {
            cells.Select(cell => (cell.Bounds.Left, cell.Bounds.Right)).Should()
                .Equal(rows[0].Select(heading => (heading.Bounds.Left, heading.Bounds.Right)));
        }
    }

    /// <summary>The table is as tall as its rows, whatever the column around it has: none is hidden, and nothing after the table is
    /// pushed further.</summary>
    [Theory]
    [InlineData(314, 900)]
    [InlineData(314, 200)]
    [InlineData(980, 900)]
    [InlineData(980, 200)]
    public void TheTable_IsAsTallAsItsRows_InATallerAndInAShorterRoom(float room, float height)
    {
        var page = new Column(gap: 0) { Width = SizeValue.Fill, Height = SizeValue.Fixed(height) };
        page.Add(PaymentsTable(rows: 10));
        page.Add(new Box(new BoxStyle { Width = SizeValue.Fill, Height = 20 }));

        var root = Draw(Open(page, room, 1000));

        Rows(root).Should().HaveCount(11);
        View(root).Bounds.Height.Should().BeApproximately(View(root).Children[0].Bounds.Height, 0.01f, "the view holds every row");
        // The row, by its key, and not its cells: a row has a height of its own, and its cells can be shorter.
        var last = Walk(root).Single(node => node.Source is Box { Key: "9" });
        last.Bounds.Bottom.Should().BeApproximately(View(root).Bounds.Bottom, 0.01f, "the view ends where the last row does");
    }

    /// <summary>What a table shows when it has no rows stands in the room, and only the headings scroll.</summary>
    [Fact]
    public void TheMessageOfATableWithNoRows_KeepsTheRoomsWidth()
    {
        var message = new Box(new BoxStyle { Width = SizeValue.Fill, Height = 80 }, new Text("No payments yet"));
        var table = new DataTable(Payments, []) { Empty = message };

        var host = Open(table, 314);
        host.ScrollBy(100, 10, 5000, 0);
        var root = Draw(host);

        var shown = Walk(root).Single(node => node.Source == message);
        (shown.Bounds.X, shown.Bounds.Width).Should().Be((0f, 314f));
        shown.Bounds.Top.Should().Be(View(root).Bounds.Bottom);
        Across(root).Should().Be(566 - 314, "the headings are 500, the flexible column's 64 and the border");
    }

    [Fact]
    public void AFlexibleColumn_IsItsMinWidthAtLeast_AndTheOtherSharesTheRest()
    {
        var table = new DataTable([new("Name", GridTrack.Flex(), MinWidth: 200), new("Note", GridTrack.Flex())],
            [new DataRow("a", [new Text("Ana"), new Text("Paid")])]) { Style = new TableTheme { BorderWidth = 0 } };

        var root = Draw(Open(table, 300));

        Rows(root).Should().OnlyContain(cells => cells[0].Bounds.Width == 200 && cells[1].Bounds.Width == 100);
        View(root).ScrollRange.Should().Be(0);
    }

    [Fact]
    public void AFlexibleColumn_OfNoMinimum_ShrinksToNothing_AndTheTableDoesNotScrollForIt()
    {
        var table = new DataTable([new("Name", GridTrack.Flex(), MinWidth: 0), new("Note", GridTrack.Fixed(300))],
            [new DataRow("a", [new Text("Ana"), new Text("Paid")])]) { Style = new TableTheme { BorderWidth = 0 } };

        var root = Draw(Open(table, 300));

        Rows(root).Should().OnlyContain(cells => cells[0].Bounds.Width == 0 && cells[1].Bounds.Width == 300);
        View(root).ScrollRange.Should().Be(0);
    }

    /// <summary>What the keyboard reaches past the edge comes into view, and the first heading again on the way back.</summary>
    [Fact]
    public void TheFocus_BringsAControlOfTheLastColumnIntoView_AndTheFirstHeadingBack()
    {
        var pay = new Button("Pay", Variant.Primary, SizeVariant.Small, () => { });
        var host = Open(PaymentsTable(rows: 1, last: _ => pay), 314);
        static LayoutNode ItsText(LayoutNode root) => Walk(root).First(node => node.Source is Text { Content: "Pay" });
        ItsText(Draw(host)).Bounds.Left.Should().BeGreaterThan(314, "the button starts out of sight");

        // The checkbox of every row, the four headings that sort, the row's checkbox, and the button.
        for (var stop = 0; stop < 7; stop++) host.FocusNext().Should().BeTrue();
        var root = Draw(host, 32);

        ItsText(root).Bounds.Right.Should().BeLessThan(314);
        ItsText(root).Bounds.Left.Should().BeGreaterThan(0);

        for (var stop = 0; stop < 5; stop++) host.FocusPrevious().Should().BeTrue();
        root = Draw(host, 48);

        Rows(root)[0][1].Bounds.Left.Should().BeGreaterThanOrEqualTo(0, "the customers' heading holds the focus");
        Rows(root)[0][1].Bounds.Right.Should().BeLessThanOrEqualTo(314);
    }

    /// <summary>The edge that resizes a column is a stop of the keyboard, and past the table's edge it comes into view as a control does.</summary>
    [Fact]
    public void TheFocus_BringsAColumnsHandlePastTheEdgeIntoView()
    {
        var resized = new List<int>();
        var host = Open(PaymentsTable(rows: 1, onResized: (column, _) => resized.Add(column)), 314);
        static LayoutNode Handle(LayoutNode root) =>
            Walk(root).First(node => node.Source is Adjustable edge && edge.Label == SdkStrings.ResizeColumn("Amount"));

        // The checkbox of every row, the four headings that sort, the four handles, and the row's checkbox, back at the start.
        for (var stop = 0; stop < 10; stop++) host.FocusNext().Should().BeTrue();
        Handle(Draw(host, 32)).Bounds.Left.Should().BeGreaterThan(314, "the last column's handle starts out of sight");

        host.FocusPrevious().Should().BeTrue();
        var handle = Handle(Draw(host, 48)).Bounds;

        handle.Left.Should().BeGreaterThan(0);
        handle.Right.Should().BeLessThanOrEqualTo(314);
        host.KeyDown("ArrowRight").Should().BeTrue();
        resized.Should().Equal([4], "the focus is on that handle, and an arrow steps its column");
    }

    /// <summary>Photon lays the page out in every frame, so a table measured twice is a frame twice as long: 16 ms where 200 rows
    /// took 8, with the Mac's own text. Its width is known before anything is measured, scrolled or not. The rows here state a
    /// least height under what their cells draw, since a box that its least height grows measures its content again by itself.</summary>
    [Theory]
    [InlineData(314)]
    [InlineData(980)]
    public void TheView_MeasuresEachCellsTextOnce(float room)
    {
        var measurer = new Recorder();
        var table = PaymentsTable(rows: 5, style: new TableTheme { DataRowHeight = 1 });

        LayoutEngine.Layout(table, room, 900, new LayoutContext(PhotonTheme.Instance, measurer));

        for (var row = 0; row < 5; row++)
            measurer.Measured.Count(text => text == $"Customer {row}").Should().Be(1, $"the customer of row {row}");
    }

    /// <summary>A cell its row's least height grows is measured again at that height, and no more than that: a row of words, which
    /// the row used to measure again whole, and the words beside a cell taller than the least height (#2824).</summary>
    [Theory]
    [InlineData(null)]
    [InlineData(80)]
    public void ARowsLeastHeight_MeasuresEachCellsTextTwiceAtMost(int? tallest)
    {
        var measurer = new Recorder();
        var table = PaymentsTable(rows: 5,
            last: tallest is { } height ? _ => new Box(new BoxStyle { Width = 40, Height = height }) : null);

        LayoutEngine.Layout(table, 980, 900, new LayoutContext(PhotonTheme.Instance, measurer));

        for (var row = 0; row < 5; row++)
            measurer.Measured.Count(text => text == $"Customer {row}").Should().BeInRange(1, 2, $"the customer of row {row}");
    }

    /// <summary>A column as wide as its content can ask for more than the least width the table counts for it. The table is then as
    /// wide as that, and its last column is reached.</summary>
    [Fact]
    public void AnAutomaticColumn_WiderThanItsMinimum_LeavesTheLastOneInReach()
    {
        var note = new Box(new BoxStyle { Width = 500, Height = 20 });
        var table = new DataTable(
            [new("Name", GridTrack.Flex()), new("Note", GridTrack.Auto), new("Amount", GridTrack.Fixed(140))],
            [new DataRow("0", [new Text("Ana"), note, new Text("$80.00")])]);

        var root = Draw(Open(table, 314));

        var end = Rows(root)[1][^1].Bounds.Right;
        end.Should().BeGreaterThan(640, "the note alone takes 500");
        View(root).ScrollRange.Should().BeGreaterThanOrEqualTo(end - 314);
    }

    private sealed class Recorder : ITextMeasurer
    {
        public List<string> Measured { get; } = [];

        public TextMeasurement Measure(string content, TypeStyle style, TypeScale typeScale, float maxWidth, int maxLines)
        {
            Measured.Add(content);
            return ApproximateTextMeasurer.Instance.Measure(content, style, typeScale, maxWidth, maxLines);
        }
    }

    /// <summary>What the keyboard reaches further down the page comes into view with it: the page goes down to a control of the last
    /// column as the table goes sideways, and both go back to the first heading (#2810).</summary>
    [Fact]
    public void TheFocus_BringsAControlFurtherDownThePageIntoView_AcrossAndDown()
    {
        const int row = 15;
        var table = PaymentsTable(rows: 20, last: at => new Button($"Pay {at}", Variant.Primary, SizeVariant.Small, () => { }));
        var host = Open(new ScrollView(table) { Width = SizeValue.Fill, Height = 600 }, 314);
        static LayoutNode ItsText(LayoutNode root) => Walk(root).First(node => node.Source is Text { Content: "Pay 15" });
        var start = ItsText(Draw(host)).Bounds;
        start.Top.Should().BeGreaterThan(600, "the button starts below the window");
        start.Left.Should().BeGreaterThan(314, "and past its edge");

        // The checkbox of every row, the four headings that sort, and a checkbox and a button in each row down to this one.
        for (var stop = 0; stop < 5 + 2 * (row + 1); stop++) host.FocusNext().Should().BeTrue();
        ShouldBeInTheWindow(ItsText(Draw(host, 32)).Bounds);

        for (var stop = 0; stop < 2 * (row + 1) + 3; stop++) host.FocusPrevious().Should().BeTrue();
        ShouldBeInTheWindow(Rows(Draw(host, 48))[0][1].Bounds);

        static void ShouldBeInTheWindow(Rect bounds)
        {
            bounds.Left.Should().BeGreaterThanOrEqualTo(0);
            bounds.Right.Should().BeLessThanOrEqualTo(314);
            bounds.Top.Should().BeGreaterThanOrEqualTo(0);
            bounds.Bottom.Should().BeLessThanOrEqualTo(600);
        }
    }

    /// <summary>A finger that goes up over the table scrolls the page, and one that goes along it the table (#2809).</summary>
    [Fact]
    public void AFingerOverTheTable_ScrollsThePage_AndOneAlongItTheTable()
    {
        var page = new Column(gap: 0) { Width = SizeValue.Fill };
        page.Add(PaymentsTable());
        page.Add(new Box(new BoxStyle { Width = 100, Height = 900 }));
        var down = 0f;
        var host = Open(new ScrollView(page) { Width = SizeValue.Fill, Height = 600, OnScrolled = offset => down = offset }, 314);

        var root = Draw(host);
        Swipe(0, -30);
        root = Draw(host, 32);
        (down, Across(root)).Should().Be((60, 0));

        Swipe(-20, 0);
        root = Draw(host, 48);
        (down, Across(root)).Should().Be((60, 40));

        void Swipe(float x, float y)
        {
            var at = Rows(root)[^1][1].Bounds.Center;
            host.PressDown(at.X, at.Y, kind: PointerKind.Touch);
            host.PointerMove(at.X + x, at.Y + y, PointerKind.Touch);
            host.PointerMove(at.X + 2 * x, at.Y + 2 * y, PointerKind.Touch);
            host.PressUp(at.X + 2 * x, at.Y + 2 * y, PointerKind.Touch);
        }
    }

    /// <summary>A wheel turned down over the table is the page's, and one turned sideways the table's (#2761).</summary>
    [Fact]
    public void AWheelOverTheTable_ScrollsThePage_AndASidewaysOneTheTable()
    {
        var page = new Column(gap: 0) { Width = SizeValue.Fill };
        page.Add(PaymentsTable());
        page.Add(new Box(new BoxStyle { Width = 100, Height = 900 }));
        var down = 0f;
        var host = Open(new ScrollView(page) { Width = SizeValue.Fill, Height = 600, OnScrolled = offset => down = offset }, 314);
        var customer = Rows(Draw(host))[1][1].Bounds.Center;

        host.ScrollBy(customer.X, customer.Y, 0, 60).Should().BeTrue();
        var root = Draw(host, 32);
        (down, Across(root)).Should().Be((60, 0));

        host.ScrollBy(customer.X, customer.Y, 40, 0).Should().BeTrue();
        root = Draw(host, 48);
        (down, Across(root)).Should().Be((60, 40));
    }

    /// <summary>A finger on a column's handle resizes the column: the handle is the nearer gesture, and the table keeps its place.</summary>
    [Fact]
    public void ADragOnAColumnsHandle_ResizesIt_AndDoesNotScrollTheTable()
    {
        var widths = new List<(int Column, float Width)>();
        var host = Open(PaymentsTable(onResized: (column, width) => widths.Add((column, width))), 314);
        var method = Rows(Draw(host))[0][2].Bounds;

        host.PressDown(method.Right - 3, method.Center.Y, kind: PointerKind.Touch);
        host.PointerMove(method.Right + 17, method.Center.Y, PointerKind.Touch);
        host.PointerMove(method.Right + 27, method.Center.Y, PointerKind.Touch);
        host.PressUp(method.Right + 27, method.Center.Y, PointerKind.Touch);

        widths.Should().NotBeEmpty().And.OnlyContain(change => change.Column == 1);
        widths[^1].Width.Should().BeGreaterThan(120);
        Across(Draw(host)).Should().Be(0);
    }
}
