using eQuantic.UI.Components;
using eQuantic.UI.Web;
using eQuantic.UI.Primitives;
using Microsoft.Extensions.DependencyInjection;
using static eQuantic.UI.Components.UI;
using static eQuantic.UI.Spreadsheets.SpreadsheetsUI;

namespace eQuantic.UI.Web.Tests;

/// <summary>Every API the 0.2.0-preview.13 wiki pages claim, compiled. Nothing else compiles the
/// wiki, so this is what keeps it from rotting in silence.</summary>
public class WikiClaimsCompile
{
    private interface IDocs { Task<string?> FindAsync(string? slug, CancellationToken ct); }

    private sealed class DocPage : Primitives.StatelessComponent, IServerPrefetch
    {
        private string? _doc;

        [ServerOnly]
        public async Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken)
            => _doc = await services.GetRequiredService<IDocs>()
                .FindAsync(services.GetRequiredService<RouteValues>().Param("slug"), cancellationToken);

        public override VisualNode Build(ComponentContext context)
        {
            _ = context.Route.Param("slug");
            _ = context.Route.Query("page");
            return Text(_doc ?? "Not found", TypeRole.Heading);
        }
    }

    private sealed class LiveRates(INetworkStatus status) : Primitives.StatefulComponent
    {
        private IDisposable? _subscription;
        private NetworkState _network;

        protected override void OnMount() =>
            _subscription = status.Subscribe(state => SetState(() => _network = state));

        protected override void OnUnmount() => _subscription?.Dispose();

        public override VisualNode Build(ComponentContext context) =>
            Text(_network.Online ? "online" : "offline", TypeRole.BodyM);
    }

    // ServerEvents.md (#291): a component hearing a typed topic, as the page writes it.
    private sealed record RoomMessage(string Author, string Text, long Sequence);

    private static class Topics
    {
        public static ServerTopic<RoomMessage> Room(string id) => new($"room:{id}");
    }

    private sealed class RoomScreen(IServerEvents? events) : Primitives.StatefulComponent
    {
        private readonly List<RoomMessage> _messages = [];
        private IDisposable? _room;
        private IDisposable? _connection;
        private ServerConnectionState _state;
        private bool _refused;

        protected override void OnMount()
        {
            _room = events?.Subscribe(Topics.Room("lobby"),
                message => SetState(() => _messages.Add(message)),
                refusal => SetState(() => _refused = true));
            _connection = events?.OnConnectionChanged(connection => SetState(() => _state = connection.State));
        }

        protected override void OnUnmount()
        {
            _room?.Dispose();
            _connection?.Dispose();
        }

        public override VisualNode Build(ComponentContext context) => _refused
            ? Text("This room is not open to you.", TypeRole.BodyM)
            : Column(gap: Space.S2, children: [
                Text(_state == ServerConnectionState.Connected ? "Live" : "Catching up", TypeRole.Caption),
                .. _messages.Select(message => Text(message.Text, TypeRole.BodyM)),
            ]);
    }

    private sealed class ProfilePage(IPhotoLibrary photos) : Primitives.StatefulComponent
    {
        public override VisualNode Build(ComponentContext context) =>
            photos.IsAvailable
                ? Button(child: "Choose a picture", onPressed: () => { })
                : Text("No library here", TypeRole.BodyM);
    }

    /// <summary>DesignSystem (0.2.0-preview.61): a size that follows the window.</summary>
    [Fact]
    public void AFluidSize_Compiles()
    {
        var display = TypeStyle.OfSize(40, FontWeight.Bold, 0f, TypeScaling.Platform).WithFluidSize(34, 4.2f, 54);
        _ = Text("Escolha o seu distrito.", styleOverride: display, headingLevel: 1);
    }

    /// <summary>Icons and Components (0.2.0-preview.61): a drawing at its column's width, a
    /// child placed by fraction and shifted by its own size, and an auto-filling grid.</summary>
    [Fact]
    public void TheLayoutThatFollowsItsBox_Compiles()
    {
        var mark = new VectorDrawing(0, 0, 3, 1, []);
        var tooltip = Text("Lisboa", TypeRole.Label);

        _ = new Drawing(mark, SizeValue.Fill, label: "eQuantic");
        _ = Positioned(tooltip, top: -16, startFraction: 0.5f, topFraction: 0.25f, shiftX: -0.5f, shiftY: -1f);
        _ = Grid([GridTrack.AutoFill(210)], gap: 10, width: SizeValue.Fill, children: [tooltip]);
    }

    /// <summary>Components, "An embedded page: WebFrame" (#1228): a payment provider's checkout,
    /// handed the payment so that it offers the device's wallet.</summary>
    [Fact]
    public void TheEmbeddedCheckout_Compiles()
    {
        _ = WebFrame(WebContent.Url("https://checkout.example.com/pay"), "Payment",
            sandbox: WebSandbox.Scripts | WebSandbox.SameOrigin | WebSandbox.Forms | WebSandbox.Popups
                | WebSandbox.Payment);
    }

    /// <summary>Components, "CustomScrollView and SliverList" (#2065): two lists in one scroll view, one of
    /// a fixed extent and one of an extent by item, and an app's own sliver.</summary>
    [Fact]
    public void TheScrollViewOfSlivers_Compiles()
    {
        VisualNode RowFor(int i) => Text($"Row {i}");
        VisualNode SectionFor(int i) => Text($"Section {i}");

        _ = CustomScrollView(
            slivers:
            [
                new SliverList(count: 5_000, itemBuilder: i => RowFor(i), itemExtent: 44),
                new SliverList(count: 800, itemBuilder: i => SectionFor(i),
                    itemExtentBuilder: i => i % 10 == 0 ? 64 : 40),
                new Banner(),
            ],
            width: SizeValue.Fill,
            height: SizeValue.Fill,
            cacheExtent: 250);
    }

    private sealed class Banner : Sliver
    {
        private const float Extent = 120;

        public override SliverGeometry Layout(SliverConstraints constraints, SliverContext context) =>
            new(ScrollExtent: Extent,
                PaintExtent: Math.Clamp(Extent - constraints.ScrollOffset, 0, constraints.RemainingPaintExtent),
                FirstBuilt: 0, LastBuilt: 0);

        public override VisualNode Build(SliverConstraints constraints, SliverContext context) =>
            Box(new BoxStyle { Width = SizeValue.Fill, Height = SizeValue.Fixed(Extent) }, Text("Welcome"));
    }

    private sealed record Species(string Name);

    private sealed record Family(string Name, IReadOnlyList<Species> Species);

    /// <summary>Components, "Headers that pin and collapse" (#1558): the developer's code of the proposal, an app bar
    /// that collapses into its toolbar over a cover and a section per family, its header pinned under the bar; and the
    /// header that collapses on its own, a flexible space in each of its modes, and what each refuses where it is
    /// written.</summary>
    [Fact]
    public void TheHeadersThatPinAndCollapse_Compile()
    {
        VisualNode SectionTitle(string name) => Text(name, TypeRole.Label);
        VisualNode SpeciesRow(Species species) => Text(species.Name, TypeRole.BodyM);
        IReadOnlyList<Family> families = [new("Herons", [new("Grey heron"), new("Purple heron")])];

        _ = CustomScrollView(slivers:
        [
            new SliverAppBar(
                title: "Field guide",
                actions: [IconButton(Icon(Icons.Search), "Search")],
                flexibleSpace: new FlexibleSpaceBar(background: Image("/guide/cover.jpg", width: 1200, height: 400)),
                expandedHeight: 200,
                pinned: true),
            .. families.Select(family => new SliverMainAxisGroup(
            [
                new SliverPersistentHeader(SectionTitle(family.Name), maxExtent: 40, pinned: true),
                new SliverList(family.Species.Count, i => SpeciesRow(family.Species[i]), itemExtent: 56),
            ])),
        ]);

        // A header that collapses by itself, and one that scrolls away once collapsed.
        var theme = PhotonTheme.Instance;
        _ = new SliverPersistentHeader(
            Box(new BoxStyle { Background = theme.Surface, Collapsed = new StyleDiff { Elevation = 2 } }, SectionTitle("Herons")),
            maxExtent: 96, minExtent: 48, pinned: true);
        _ = new SliverPersistentHeader(SectionTitle("Herons"), maxExtent: 96, minExtent: 48);

        // The flexible space in each of its modes, and the scale of the title while the bar is expanded.
        foreach (var mode in new[] { CollapseMode.Parallax, CollapseMode.Pin, CollapseMode.None })
            _ = new SliverAppBar(Text("Field guide"), flexibleSpace: new FlexibleSpaceBar(
                background: Image("/guide/cover.jpg", width: 1200, height: 400), collapseMode: mode, expandedTitleScale: 2),
                expandedHeight: 200);
        _ = new SliverAppBar(Text("Field guide"), leading: IconButton(Icon(Icons.ChevronLeft), "Back"),
            style: new NavigationTheme { AppBarHeight = 64 });

        // What each refuses where it is written.
        Assert.Throws<ArgumentOutOfRangeException>(() => new SliverPersistentHeader(Text("x"), maxExtent: 40, minExtent: 56));
        Assert.Throws<ArgumentOutOfRangeException>(() => new FlexibleSpaceBar(expandedTitleScale: 0.5f));
    }

    /// <summary>Components, "An app's own sliver", and Upgrading's "The sliver protocol takes a context" (#1558): a
    /// sliver that reads the theme beside its constraints, and one that holds others and hands the context down.</summary>
    private sealed class ThemedBanner : Sliver
    {
        public override SliverGeometry Layout(SliverConstraints constraints, SliverContext context) =>
            new(ScrollExtent: 120,
                PaintExtent: Math.Clamp(120 - constraints.ScrollOffset, 0, constraints.RemainingPaintExtent),
                FirstBuilt: 0, LastBuilt: 0);

        public override VisualNode Build(SliverConstraints constraints, SliverContext context) =>
            Box(new BoxStyle { Width = SizeValue.Fill, Height = SizeValue.Fixed(120), Background = context.Theme.Surface },
                Text("Welcome"));
    }

    private sealed class Framed(Sliver inner) : Sliver
    {
        public override SliverGeometry Layout(SliverConstraints constraints, SliverContext context) =>
            inner.Layout(constraints, context);

        public override VisualNode Build(SliverConstraints constraints, SliverContext context) =>
            Box(new BoxStyle { Padding = EdgeInsets.All(8) }, inner.Build(constraints, context));
    }

    [Fact]
    public void AnOwnSliverThatReadsItsContext_Compiles()
    {
        var context = new SliverContext(PhotonTheme.Instance);
        var constraints = new SliverConstraints(ScrollOffset: 0, Overlap: 56, RemainingPaintExtent: 600,
            RemainingCacheExtent: 850, ViewportExtent: 600, CacheExtent: 250, CrossAxisExtent: 400);
        var geometry = new Framed(new ThemedBanner()).Layout(constraints, context);
        _ = new SliverGeometry(120, 120, 0, 0, MaxScrollObstructionExtent: 56);
        _ = geometry.Inner;
        _ = new Framed(new ThemedBanner()).Build(constraints, context);
    }

    private sealed record Photo(string Name);

    /// <summary>Lists and data, "SliverGrid" (#2066): a delegate of the app's own, as the page writes it.</summary>
    private sealed class ByBreakpoint : SliverGridDelegate
    {
        public override SliverGridLayout GetLayout(SliverConstraints constraints, SliverContext context)
        {
            var columns = constraints.CrossAxisExtent < 600 ? 2 : 4;
            var tile = Math.Max(0, constraints.CrossAxisExtent - 8 * (columns - 1)) / columns;
            return new SliverGridLayout(columns, MainAxisStride: tile + 8, CrossAxisStride: tile + 8,
                ChildMainAxisExtent: tile, ChildCrossAxisExtent: tile);
        }
    }

    /// <summary>Lists and data, "SliverGrid" (#2066): a list then a grid of the maximum-extent delegate, a grid of a fixed
    /// count, a delegate of the app's own, the page's 630-point case, and what each refuses where it is written.</summary>
    [Fact]
    public void TheGridSliver_Compiles()
    {
        IReadOnlyList<Photo> recent = [new("Dunes")];
        IReadOnlyList<Photo> photos = [new("Dunes"), new("Harbour")];
        IReadOnlyList<string> icons = ["home", "search"];
        VisualNode RecentRow(Photo photo) => Text(photo.Name);
        VisualNode PhotoTile(Photo photo) => Text(photo.Name);
        VisualNode IconTile(string icon) => Text(icon);

        _ = CustomScrollView(
            slivers:
            [
                new SliverList(count: recent.Count, itemBuilder: i => RecentRow(recent[i]), itemExtent: 56),
                new SliverGrid(photos.Count,
                    new SliverGridDelegateWithMaxCrossAxisExtent(maxCrossAxisExtent: 200, mainAxisSpacing: 8,
                        crossAxisSpacing: 8, childAspectRatio: 4f / 3),
                    i => PhotoTile(photos[i])),
            ],
            width: SizeValue.Fill,
            height: SizeValue.Fill);
        _ = new SliverGrid(icons.Count,
            new SliverGridDelegateWithFixedCrossAxisCount(crossAxisCount: 3, mainAxisSpacing: 8, crossAxisSpacing: 8),
            i => IconTile(icons[i]));

        var context = new SliverContext(PhotonTheme.Instance);
        SliverConstraints Across(float width) => new(0, 0, 600, 850, 600, 250, CrossAxisExtent: width);
        Assert.Equal(2, new ByBreakpoint().GetLayout(Across(400), context).CrossAxisCount);
        var at630 = new SliverGridDelegateWithMaxCrossAxisExtent(200, crossAxisSpacing: 10).GetLayout(Across(630), context);
        Assert.Equal((4, 150f), (at630.CrossAxisCount, at630.ChildCrossAxisExtent));

        Assert.Throws<ArgumentOutOfRangeException>(() => new SliverGridDelegateWithFixedCrossAxisCount(0));
        Assert.Throws<ArgumentOutOfRangeException>(() => new SliverGridDelegateWithMaxCrossAxisExtent(0));
        Assert.Throws<ArgumentOutOfRangeException>(() => new SliverGridDelegateWithFixedCrossAxisCount(3, mainAxisSpacing: -1));
        Assert.Throws<ArgumentOutOfRangeException>(() => new SliverGridDelegateWithFixedCrossAxisCount(3, childAspectRatio: 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => new SliverGrid(-1, new SliverGridDelegateWithFixedCrossAxisCount(3), _ => Text("x")));
    }

    private sealed record Note(string Title, string Body);

    /// <summary>Lists and data, "A sliver of your own that holds several" (#2067): one of two shown, each at a place of its
    /// own.</summary>
    private sealed class Either(bool first, Sliver one, Sliver other) : Sliver
    {
        private Sliver Shown => first ? one : other;
        private int Index => first ? 0 : 1;

        public override SliverGeometry Layout(SliverConstraints constraints, SliverContext context) =>
            Shown.Layout(constraints, context.At(Index, Shown));

        public override VisualNode Build(SliverConstraints constraints, SliverContext context) =>
            Shown.Build(constraints, context.At(Index, Shown));
    }

    /// <summary>Layout, "Knowing how big something was laid out" and "Holding what is read while something above it grows"
    /// (#2067): the page's two components, as it writes them.</summary>
    private sealed class MeasuredClaims(Note article, IReadOnlyList<string> older, IReadOnlyList<string> recent) : StatefulComponent
    {
        private bool _long;
        private float _above;

        public override VisualNode Build(ComponentContext context) => Column(children: [Article(), Chat()]);

        private VisualNode Article() =>
            Column(gap: Space.S2, children:
            [
                Text(_long ? "A long read" : "A short read", TypeRole.Label),
                Measured(Text(article.Body), size => SetState(() => _long = size.Height > 1200)),
            ]);

        private VisualNode Chat() =>
            ScrollView(
                Column(children:
                [
                    Measured(Column(children: [.. older.Select(Bubble)]), size => SetState(() => _above = size.Height)),
                    Column(children: [.. recent.Select(Bubble)]),
                ]),
                height: SizeValue.Fill,
                offsetCorrection: _above);

        private static VisualNode Bubble(string message) => Text(message);
    }

    /// <summary>Lists and data, "SliverToBoxAdapter", and Layout, "Measured" (#2067): the page's examples, and a box never
    /// measured, which counts nothing.</summary>
    [Fact]
    public void TheBoxSliverAndMeasured_Compile()
    {
        IReadOnlyList<string> waypoints = ["Shelter"];
        IReadOnlyList<string> sightings = ["Heron"];
        var note = new Note("Note from the ridge", "Fog until nine");
        VisualNode WaypointRow(string name) => Text(name);
        VisualNode SightingRow(string name) => Text(name);

        _ = CustomScrollView(
            slivers:
            [
                new SliverList(count: waypoints.Count, itemBuilder: i => WaypointRow(waypoints[i]), itemExtent: 56),
                new SliverToBoxAdapter(Column(gap: Space.S3, children: [Text(note.Title, TypeRole.Title), Text(note.Body)])),
                new SliverList(count: sightings.Count, itemBuilder: i => SightingRow(sightings[i]), itemExtent: 40),
            ],
            width: SizeValue.Fill,
            height: SizeValue.Fill);

        var context = new SliverContext(PhotonTheme.Instance);
        var constraints = new SliverConstraints(0, 0, 600, 850, 600, 250, CrossAxisExtent: 400);
        var either = new Either(first: true, new SliverToBoxAdapter(Text("One")), new SliverToBoxAdapter(Text("Other")));
        Assert.Equal(0f, either.Layout(constraints, context).ScrollExtent);
        _ = either.Build(constraints, context);
        _ = new MeasuredClaims(note, older: [], recent: ["Hello"]);
    }

    /// <summary>Upgrading, "ScrollView.OnViewportChanged reports the viewport's Size" and "SliverConstraints takes
    /// CrossAxisExtent" (#2066): the handler reads an extent of the size, and the constraints take the extent last.</summary>
    [Fact]
    public void TheViewportsSizeAndTheCrossAxisExtent_Compile()
    {
        var height = 0f;
        var view = new ScrollView(Text("x")) { OnViewportChanged = viewport => height = viewport.Height };
        view.OnViewportChanged!(new Size(320, 480));
        Assert.Equal(480, height);

        float offset = 0, overlap = 0, paint = 600, remainingCache = 850, viewportExtent = 600, cacheExtent = 250, crossAxisExtent = 400;
        var constraints = new SliverConstraints(offset, overlap, paint, remainingCache, viewportExtent, cacheExtent, crossAxisExtent);
        Assert.Equal(400, constraints.CrossAxisExtent);
    }

    /// <summary>Styling, "A box that follows its header's collapse" (#1558): a look declared for a collapsed header, the
    /// header that publishes it, and the two members a collapse refuses.</summary>
    [Fact]
    public void TheCollapsedLook_Compiles()
    {
        var theme = PhotonTheme.Instance;
        var cover = Text("cover", TypeRole.Display);
        _ = new Pinned(
            Box(new BoxStyle
            {
                Height = SizeValue.Fixed(200),
                Background = theme.Surface,
                Collapsed = new StyleDiff { Elevation = 2 },
            }, Box(new BoxStyle
            {
                Collapsed = new StyleDiff { Opacity = 0, Transform = Transform2D.Translate(0, 108) },
            }, cover)),
            offset: 0)
        {
            CollapseExtent = 144,
        };

        Assert.Throws<ArgumentException>(() => new BoxStyle
        {
            Border = new Border(1, default), Collapsed = new StyleDiff { Border = new Border(2, default) },
        });
        Assert.Throws<ArgumentException>(() => new BoxStyle { Collapsed = new StyleDiff { Background = Brush.Linear(GradientDirection.ToRight, default(ColorToken), default(ColorToken)) } });
        Assert.Throws<ArgumentOutOfRangeException>(() => new Pinned(cover) { CollapseExtent = -1 });
    }

    /// <summary>Upgrading, "AppBar.Scrolled is gone" (#1558): a bar that followed the scroll by a flag now follows its
    /// header, and a bar that collapses is a sliver.</summary>
    [Fact]
    public void TheAppBarThatFollowsItsHeader_Compiles()
    {
        _ = Pinned(AppBar(Text("Inbox")));                                  // was new AppBar("Inbox") { Scrolled = scrolled }
        _ = new SliverAppBar(title: Text("Inbox"), pinned: true);
    }

    /// <summary>Components, "One title names the screen" (#2675): the level a list-detail starts at, and the one a bar
    /// beside the bar that names the screen takes.</summary>
    [Fact]
    public void TheLevelOfABarsTitle_Compiles()
    {
        string? subject = null;
        _ = ListDetail(() => Text("The list"), () => Text("The message"), listTitle: () => "Inbox", title: () => subject, headingLevel: 2);
        _ = AppBar("Message", headingLevel: 2);

        Assert.Throws<ArgumentOutOfRangeException>(() => AppBar("Message", headingLevel: 7));
    }

    // Components, "Talking to the framed page" (#2078): an editor that frames the site it edits hears
    // which text was tapped there, and tells the frame to read its texts again after a save.
    private sealed class SiteEditor : Primitives.StatefulComponent
    {
        private FramePost? _refresh;
        private string _editing = "";

        private void Selected(FrameMessage message)
        {
            if (message.Kind == "select") SetState(() => _editing = message.Data);   // "text:Home_Title"
        }

        private void Saved() => SetState(() =>
            _refresh = new FramePost((_refresh?.Version ?? 0) + 1, "refresh", _editing));

        public override VisualNode Build(ComponentContext context) =>
            WebFrame(WebContent.Url("https://site.example.com/?preview=ticket"), "The site",
                sandbox: WebSandbox.Scripts | WebSandbox.SameOrigin,
                onMessage: Selected, post: _refresh);
    }

    // The framed page's side: the same channel through the capability, read in OnMount.
    private sealed class EditableHome(IFrameHost host) : Primitives.StatefulComponent
    {
        private IDisposable? _messages;
        private bool _editing;
        private int _reads;

        protected override void OnMount()
        {
            _messages = host.Subscribe(message =>
            {
                if (message.Kind == "refresh") SetState(() => _reads++);
            });
            SetState(() => _editing = host.IsFramed);
        }

        protected override void OnUnmount() => _messages?.Dispose();

        private void Tapped(string key) => host.Post("select", $"text:{key}");

        public override VisualNode Build(ComponentContext context) =>
            _editing ? Button("Edit the title", onPressed: () => Tapped("Home_Title")) : Text("Home", TypeRole.Heading);
    }

    /// <summary>Components, "Talking to the framed page" (#2078): both sides, and the origins the app
    /// allows in Program.cs.</summary>
    [Fact]
    public void TheFrameChannel_Compiles()
    {
        _ = new SiteEditor();
        _ = new EditableHome(null!);
        _ = (Func<eQuantic.UI.Server.UIOptions, eQuantic.UI.Server.UIOptions>)(ui =>
            ui.AllowFrameHostOrigins("https://backoffice.example.com"));
    }

    /// <summary>TableView (#982): Excel's sheet behind a pinned header row and column, a mark, and a
    /// request that reveals the last row.</summary>
    [Fact]
    public void TheTableView_Compiles()
    {
        var theme = PhotonTheme.Instance;
        var version = 1;

        _ = TableView(
            rows: new eQuantic.UI.Components.UniformTableSpans(1_048_576 + 1, 28),
            columns: new eQuantic.UI.Components.SparseTableSpans(16_384 + 1, 96, new Dictionary<int, double> { [0] = 48, [3] = 180 }),
            cellBuilder: (row, column) => Text(row == 0 ? $"{column}" : $"{row}:{column}", TypeRole.Caption),
            pinnedRows: 1,
            pinnedColumns: 1,
            width: SizeValue.Fill,
            height: SizeValue.Fill,
            marks: [TableViewCell(row: 4, column: 2, Box(new BoxStyle { Border = new Border(2, theme.FocusRing), }),
                mark: true, rows: 3, columns: 2)],
            request: new TableScrollRequest(version) { Reveal = new TableRange(1_048_575, 0) },
            label: "Sheet");
    }

    /// <summary>TableView read as a grid (#1081): its headers, the selection and the current cell.</summary>
    [Fact]
    public void TheTableViewAsAGrid_Compiles()
    {
        var rows = new eQuantic.UI.Components.UniformTableSpans(1_048_576 + 1, 28);
        var columns = new eQuantic.UI.Components.UniformTableSpans(16_384 + 1, 96);
        VisualNode? Cell(int row, int column) => Text($"{row}:{column}", TypeRole.Caption);

        _ = TableView(rows, columns, Cell,
            pinnedRows: 1,
            pinnedColumns: 1,
            label: "Ledger",
            role: TableRole.Grid,
            cellRole: (row, column) => row == 0 ? TableCellRole.ColumnHeader
                : column == 0 ? TableCellRole.RowHeader
                : TableCellRole.Cell,
            selected: (row, column) => column == 2 && row >= 2 && row <= 4,
            current: new TableRange(3, 2));
    }

    /// <summary>Spreadsheet (#995): a sheet the viewport builds lazily on both axes, and the theme's
    /// sheet slot naming two of its colours.</summary>
    [Fact]
    public void TheSpreadsheet_Compiles()
    {
        var ledger = new eQuantic.UI.Sheet.SheetController(rows: 100_000, cols: 100);
        ledger.Document.SetCell(new eQuantic.UI.Sheet.CellRef(0, 0), "Ledger");

        _ = Spreadsheet(ledger, height: SizeValue.Fill);
        _ = Ledger(PhotonTheme.Instance);

        // In an app's theme: `public SheetTheme? Sheet => Ledger(this);`
        static SheetTheme Ledger(IAppTheme theme) => new()
        {
            Gridline = theme.BorderStrong,
            RangeFill = theme.FocusRing.WithOpacity(0.12f),
        };
    }

    [Fact]
    public void TheDeclarativeSnippets_Compile()
    {
        var theme = PhotonTheme.Instance;

        _ = Row(gap: Space.S3, main: MainAlign.SpaceBetween, cross: CrossAlign.Start,
            children: [Text("a", TypeRole.BodyM)]);
        _ = Column(gap: Space.S2, wrap: true, runGap: Space.S4, children: [Text("b", TypeRole.BodyM)]);
        _ = Text("42", TypeRole.Display, align: TextAlignment.Center, tabular: true);
        _ = Column(Space.S3, children: [Text("c", TypeRole.BodyM)]);

        _ = new BoxStyle
        {
            Border = Border.Only(BorderSides.Top, 1, theme.Border),
        };
        _ = new BoxStyle
        {
            Border = Border.Only(BorderSides.Start, 3, theme.Colors(Variant.Primary).Base),
        };

        // The claims added for preview.15–18.
        _ = new TextRun("Build()", Mono: true) { StyleOverride = TypeStyle.OfSize(13.5f, FontWeight.Regular, 0f, TypeScaling.Platform) };
        _ = Simulated(SimulatedState.Hovered | SimulatedState.Pressed, Text("x", TypeRole.BodyM));
        _ = InFlow(Text("x", TypeRole.BodyM));
        _ = InView(Text("Heading", TypeRole.Heading), visible => { _ = visible; });
        _ = new InView(Text("x", TypeRole.BodyM), _ => { }) { Threshold = 0.9f };
        var corner = new Stack();
        corner.Add(new Positioned(Text("x", TypeRole.BodyM), top: 0, end: 0));

        _ = new DocPage();
        _ = new LiveRates(null!);
        _ = new ProfilePage(null!);

        // DesignSystem, "Naming a typeface" (preview.51). Both halves, because the page shows both:
        // a theme naming its faces, and a node naming one for itself.
        IAppTheme brand = new BrandTheme(PhotonTheme.Instance);
        _ = brand.MonoFamily;
        _ = brand.Type(TypeRole.Heading).Family;
        _ = new Text("git log", TypeRole.Caption) { Mono = true };
        _ = new Text("git log", TypeRole.Caption)
        {
            StyleOverride = brand.Type(TypeRole.Caption) with { Family = new("Fira Code"), Mono = true },
        };

        // DesignSystem, "Shipping a typeface" (preview.66): a theme naming a family its catalog ships,
        // and a library declaring the files of its own.
        _ = new ShippedTheme(PhotonTheme.Instance).TextFamily;
        _ = Roboto.Files;

        // Styling, "A state changes any member of the style" (preview.60): the card that lifts and
        // deepens its glow on hover, the hover that keeps a resting rotation, and the one that
        // undoes it.
        var glow = theme.Colors(Variant.Primary).Base;
        _ = Box(new BoxStyle
        {
            Background = theme.Surface,
            Elevation = 1,
            Shadows = [new ShadowSpec(0, 12, 30, -12, glow)],
            Transition = new TransitionSpec(StyleChannels.Transform | StyleChannels.Shadow),
            Hover = new StyleDiff
            {
                Transform = Transform2D.Translate(0, -2),
                Elevation = 3,
                Shadows = [new ShadowSpec(0, 16, 36, -12, glow)],
            },
        }, Text("content", TypeRole.BodyM));
        _ = new StyleDiff { Transform = Transform2D.Rotate(2).WithTranslate(0, -2) };
        _ = new StyleDiff { Transform = Transform2D.Scale(1) };

        // Styling, "A control's press and focus" (preview.61): a control that presses in and takes a
        // focus border from the keyboard.
        Action save = () => { };
        _ = Pressable(Box(new BoxStyle
        {
            Background = theme.Surface,
            Elevation = 2,
            Transition = new TransitionSpec(StyleChannels.Transform, Motion.BaseMs),
            Pressed = new StyleDiff { Transform = Transform2D.Scale(0.985f) },
            Focus = new StyleDiff { Border = new Border(2, theme.FocusRing), },
        }, Text("label", TypeRole.BodyM)), onPressed: save);

        // Styling, "A header the content scrolls under" (preview.61): a floating header that frosts,
        // raises and draws its bottom hairline once the page scrolls under it.
        var header = Text("header", TypeRole.BodyM);
        _ = new Pinned(header)
        {
            Float = true,
            ScrolledStyle = new StyleDiff
            {
                Background = theme.Surface,
                Elevation = 2,
                Border = Border.Only(BorderSides.Bottom, 1, theme.Border),
                BackdropBlur = 24,
            },
            Transition = new TransitionSpec(StyleChannels.Colors | StyleChannels.Shadow),
        };
        _ = Primitives.Pinned.ScrolledThreshold;

        // Styling, "What is inside a header that scrolls" (preview.70): a large badge that gives way to
        // a small mark with the name once the page scrolls, both inside the one link.
        var badge = Text("F", TypeRole.Display);
        var markAndName = Text("Francine", TypeRole.Label);
        var glide = new TransitionSpec(StyleChannels.Opacity | StyleChannels.Transform, Motion.BaseMs);
        _ = Pinned(Link("/", Stack(Alignment.CenterStart, children: [
            Box(new BoxStyle
            {
                Transition = glide,
                Scrolled = new StyleDiff { Opacity = 0, Transform = Transform2D.Scale(0.6f) },
            }, badge),
            Box(new BoxStyle
            {
                Opacity = 0,
                Transition = glide,
                Scrolled = new StyleDiff { Opacity = 1 },
            }, markAndName),
        ]), label: "Home"));

        // WriteOnceComponents, "A weight of zero takes no share" (preview.61, #680): a picture that
        // starts at 540 and never grows, beside text that takes the rest.
        var story = new Row(gap: Space.S6) { Wrap = true, Width = SizeValue.Fill };
        story.Add(Flexible(Text("picture", TypeRole.BodyM), flex: 0, basis: 540));
        story.Add(Flexible(Text("story", TypeRole.BodyM), flex: 1, basis: 380));

        // EmailRealizer, the welcome email, whole (#684, #694).
        _ = new WelcomeEmail("Edgar");
    }

    /// <summary>Security, "A page that requires authorization" (preview.61): a page that only the
    /// backoffice may open, which says so itself.</summary>
    [Page("/backoffice/queue")]
    [Primitives.Authorize(Policy = "Backoffice")]
    private sealed class VerificationQueuePage : Primitives.StatefulComponent, IServerPrefetch
    {
        public Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken) => Task.CompletedTask;

        public override VisualNode Build(ComponentContext context) => Text("queue", TypeRole.BodyM);
    }

    /// <summary>Components, "A subtree is heard as one, or not at all" (preview.69, #1567): a switch heard as
    /// its row, and the initials an avatar draws, which a reader passes over.</summary>
    private sealed class SubtreeReadingPage : Primitives.StatefulComponent
    {
        private bool _on;

        private void Toggle() => SetState(() => _on = !_on);

        public override VisualNode Build(ComponentContext context) => Column(children:
        [
            MergeSemantics(Row(children: [Text("Wi-Fi"), Switch(_on, Toggle)])),
            Row(children: [ExcludeSemantics(Avatar("JD")), Text("Jane Doe")]),
        ]);
    }

    /// <summary>Components, "A part names or describes what it stands beside" (preview.74, #1916): a dialog named
    /// by a title of its own, described by its message, and a field named and described by the lines beside it.</summary>
    private sealed class NamingPartsPage : Primitives.StatefulComponent
    {
        private string _email = "";

        private void SetEmail(string value) => SetState(() => _email = value);

        public override VisualNode Build(ComponentContext context) => Column(children:
        [
            Overlay(Column(children:
            [
                LabelPart(Row(children: [Icon(Icons.Warning), "Delete file?"])),
                DescriptionPart("It cannot be undone."),
            ])),
            Column(children: [LabelPart("Email"), TextEntry(_email, SetEmail), DescriptionPart("We never share it.")]),
        ]);
    }

    /// <summary>Components, "A part takes a name of its own" (preview.80, #1935): a rating drawn as glyphs, and an
    /// avatar with its status, each one picture named by its author.</summary>
    private sealed class NamedPartPage : Primitives.StatelessComponent
    {
        public override VisualNode Build(ComponentContext context) => Column(children:
        [
            Semantics(Row(children: [Icon(Icons.Heart), Icon(Icons.Heart), Icon(Icons.Heart)]), "Rated 3 of 5"),
            Semantics(Row(children: [Avatar("JD"), Icon(Icons.CheckCircle)]), "Jane Doe, online"),
        ]);
    }

    /// <summary>Components, "ContextTarget and ContextMenu: a menu asked for anywhere" (preview.69, #1531): a
    /// file's card with its menu, and the blocks it is made of for a panel of another look.</summary>
    private sealed class FileMenuPage : Primitives.StatefulComponent
    {
        private sealed record File(string Name);

        private readonly File file = new("README.md");
        private Point? _at;
        private bool _open;

        private static VisualNode FileCard(File file) => Text(file.Name, TypeRole.BodyM);

        private static void Run(File file, int index) { }

        public override VisualNode Build(ComponentContext context) =>
            ContextMenu(
                FileCard(file),
                [new MenuItem("Rename"), new MenuItem("Delete") { Destructive = true }],
                index => Run(file, index));

        /// <summary>The blocks under it: a target under an anchored panel opened at the request's point.</summary>
        public VisualNode OwnPanel(VisualNode panel) =>
            new Anchored(ContextTarget(FileCard(file), request => SetState(() => (_at, _open) = (request.At, true))), panel,
                at: _at,
                open: _open,
                onDismiss: () => SetState(() => _open = false));
    }

    /// <summary>Components, "Sortable: lists a pointer puts in order" (preview.69, #1535): a board's column.</summary>
    private sealed class BoardColumnPage : Primitives.StatefulComponent
    {
        private readonly List<(string Id, string Title)> _cards = [("c1", "Draw the tree")];
        private SortDrop? _landing;

        private void Move(string item, string to, int index) { }

        public override VisualNode Build(ComponentContext context) =>
            Sortable(
                Column(gap: Space.S2, children: [.. _cards.Select(card => SortableItem(Text(card.Title, TypeRole.BodyM), card.Id))]),
                id: "todo",
                onDropped: drop => SetState(() => Move(drop.Item, drop.To, drop.Index)),
                group: "board",
                onHovered: drop => SetState(() => _landing = drop),
                accepts: drop => !drop.Item.StartsWith("locked", StringComparison.Ordinal));
    }

    /// <summary>Components, "Sortable", the words are the list's (#1564): a column that says the keyboard's steps
    /// in the app's own words.</summary>
    private sealed class OwnWordsColumnPage : Primitives.StatefulComponent
    {
        private readonly List<(string Id, string Title)> _cards = [("c1", "Draw the tree")];

        private void Move(string item, string to, int index) { }

        public override VisualNode Build(ComponentContext context) =>
            Sortable(
                Column(gap: Space.S2, children: [.. _cards.Select(card => SortableItem(Text(card.Title, TypeRole.BodyM), card.Id))]),
                id: "todo",
                onDropped: drop => SetState(() => Move(drop.Item, drop.To, drop.Index)),
                label: "To do",
                announcements: new SortAnnouncements(
                    Instructions: "Space picks the card up, the arrows move it, Space drops it.",
                    PickedUp: "{0} lifted from {3}.",
                    Moved: "{0}: slot {1} of {2}.",
                    MovedInto: "{0} on top of {1}.",
                    Refused: "{0} cannot go there.",
                    Dropped: "{0} placed in {3}, slot {1}.",
                    DroppedInto: "{0} placed on {1}.",
                    PutBack: "{0} is back where it was."));
    }

    /// <summary>Components, "DropZone: a block lands where it is dropped" (#2117): a day of a week whose events move to
    /// another time and another day, each step said in the app's words.</summary>
    private sealed class WeekDayPage : Primitives.StatefulComponent
    {
        private sealed record Event(string Id, string Title, float Top);
        private sealed record Day(string Id, string Name, List<Event> Events);

        private readonly Day day = new("monday", "Monday", [new("dentist", "Dentist", 48)]);
        private ZoneDrop? _landing;

        private static VisualNode EventCard(Event e) => Text(e.Title, TypeRole.Caption);
        private static string TimeAt(float y) => y.ToString(System.Globalization.CultureInfo.InvariantCulture);
        private void Move(string item, string to, float top) { }

        public override VisualNode Build(ComponentContext context) =>
            DropZone(
                Stack(height: 480, children: [.. day.Events.Select(e => Positioned(DragItem(EventCard(e), e.Id, name: e.Title), top: e.Top, start: 0))]),
                id: day.Id,
                onDropped: drop => SetState(() => Move(drop.Item, drop.To, drop.Position.Y)),
                group: "week",
                step: new Size(0, 24),
                onHovered: drop => SetState(() => _landing = drop),
                accepts: drop => drop.To != "sunday",
                describes: drop => $"{drop.To}, {TimeAt(drop.Position.Y)}",
                label: day.Name);
    }

    /// <summary>Components, "DataTable: columns a person orders and sizes" (#1538): a table whose page keeps the
    /// order a person leaves its columns in and the widths they give them.</summary>
    private sealed class OrderedColumnsPage : Primitives.StatefulComponent
    {
        private readonly DataColumn[] _columns = [new("Name", GridTrack.Flex()), new("Size", GridTrack.Fixed(120))];
        private IReadOnlyList<int>? _order;

        public override VisualNode Build(ComponentContext context) =>
            new DataTable(_columns, [])
            {
                ColumnOrder = _order,
                OnColumnsReordered = order => SetState(() => _order = order),
                OnColumnResized = (column, width) => SetState(() =>
                    _columns[column] = _columns[column] with { Track = GridTrack.Fixed(width) }),
            };
    }

    /// <summary>Components, "Sortable", the look is the theme's (#1602): a theme's look of a carried card, and a
    /// column's own laid over it.</summary>
    private sealed class StyledColumnPage : Primitives.StatefulComponent
    {
        private readonly List<(string Id, string Title)> _cards = [("c1", "Draw the tree")];

        private void Move(string item, string to, int index) { }

        internal static eQuantic.UI.Server.UIOptions Configure(eQuantic.UI.Server.UIOptions ui) =>
            ui.UseTheme(PhotonTheme.Instance.With(sortable: new SortableTheme { CopyElevation = 5, MaxLean = 6 }));

        public override VisualNode Build(ComponentContext context) =>
            Sortable(
                Column(gap: Space.S2, children: [.. _cards.Select(card => SortableItem(Text(card.Title, TypeRole.BodyM), card.Id))]),
                id: "done",
                onDropped: drop => SetState(() => Move(drop.Item, drop.To, drop.Index)),
                style: new SortableTheme { LiftedOpacity = 0.25f, MaxLean = 0 });
    }

    /// <summary>Components, "Sortable", depths (#1594): an outline whose rows have depths, and the depth a drop lands
    /// at.</summary>
    private sealed class OutlinePage : Primitives.StatefulComponent
    {
        private sealed record OutlineRow(string Id, string Title, int Depth);

        private readonly List<OutlineRow> rows = [new("intro", "Introduction", 0), new("why", "Why", 1)];

        private static VisualNode Line(OutlineRow row) => Text(row.Title, TypeRole.BodyM);

        private void Move(string item, int index, int? depth) { }

        public override VisualNode Build(ComponentContext context) =>
            Sortable(
                Column(children: [.. rows.Select(row => SortableItem(Line(row), row.Id, depth: row.Depth))]),
                id: "outline",
                onDropped: drop => SetState(() => Move(drop.Item, drop.Index, drop.Depth)),
                nests: true,
                indent: 24);
    }

    /// <summary>Components, "TreeView: a tree the keyboard walks" (preview.69, #1530): a repository's
    /// files, the top folder from the server and every folder below it loaded as it opens.</summary>
    private sealed class FilesPage : Primitives.StatefulComponent
    {
        private sealed record Entry(string Path, string Name, bool IsDirectory);

        private readonly List<Entry> Top = [];
        private string? _open;

        private Task<List<Entry>> ListFolder(string path) => Task.FromResult(new List<Entry>());

        private TreeNode Node(Entry entry) => new(entry.Path, entry.Name)
        {
            Icon = entry.IsDirectory ? Icons.Menu : Icons.Copy,
            IsLeaf = !entry.IsDirectory,
        };

        public override VisualNode Build(ComponentContext context) =>
            TreeView(
                roots: Top.Select(entry => new TreeNode(entry.Path, entry.Name)
                {
                    Icon = entry.IsDirectory ? Icons.Menu : Icons.Copy,
                    IsLeaf = !entry.IsDirectory,
                }).ToList(),
                selectedKey: _open,
                onPressed: node => SetState(() => _open = node.Key),
                loadChildren: async folder => (await ListFolder(folder.Key)).Select(Node).ToList(),
                label: "Repository",
                height: SizeValue.Fill);

        /// <summary>The vocabulary under it, for a composite of an app's own.</summary>
        public static VisualNode OwnComposite() =>
            new Navigable(_ => { }, [
                new Pressable(Text("src", TypeRole.BodyM), () => { },
                    role: PressableRole.TreeItem,
                    expanded: false,
                    treePlace: new TreePlace(Level: 1, PositionInSet: 1, SizeOfSet: 1)),
            ], role: NavigableRole.Tree, onTextSearch: _ => { });
    }

    /// <summary>
    /// The EmailRealizer page's welcome email, as the page writes it, with an address standing in
    /// for its generated <c>Assets.Logo</c>. Its logo gave a width and no height (#684), and its
    /// button was a <c>Button</c> with an <c>href</c> the factory does not have, which an email
    /// refuses anyway because a Button is a Pressable (#694): the bulletproof button is a Link
    /// around a painted Box.
    /// </summary>
    private sealed class WelcomeEmail(string name) : Primitives.StatelessComponent
    {
        public override VisualNode Build(ComponentContext context) =>
            Column(gap: Space.S4, children: [
                Image("https://cdn.example.com/logo.png", width: 132, height: 26),
                Text($"Welcome, {name}", TypeRole.Heading),
                Link("https://example.com/confirm", Box(new BoxStyle
                {
                    Background = context.Theme.Colors(Variant.Primary).Base,
                    Padding = EdgeInsets.Symmetric(Space.S4, Space.S2),
                }, Text("Confirm your address", TypeRole.Label, context.Theme.Colors(Variant.Primary).OnBase))),
            ]);
    }

    /// <summary>The theme the DesignSystem page shows, whose body is elided there as "the rest
    /// delegates to inner" — written out here so the lines that are NOT elided compile.</summary>
    private sealed class BrandTheme(IAppTheme inner) : IAppTheme
    {
        public FontFamily? TextFamily => new("IBM Plex Sans");
        public FontFamily? MonoFamily => new("JetBrains Mono");
        public TypeStyle Type(TypeRole role) => role is TypeRole.Display or TypeRole.Heading
            ? inner.Type(role) with { Family = new("Newsreader") }
            : inner.Type(role);

        public ColorToken Background => inner.Background;
        public ColorToken Surface => inner.Surface;
        public ColorToken SurfaceSubtle => inner.SurfaceSubtle;
        public ColorToken SurfaceHighlight => inner.SurfaceHighlight;
        public ColorToken Border => inner.Border;
        public ColorToken BorderStrong => inner.BorderStrong;
        public ColorToken TextPrimary => inner.TextPrimary;
        public ColorToken TextSecondary => inner.TextSecondary;
        public ColorToken TextMuted => inner.TextMuted;
        public ColorToken TextInverse => inner.TextInverse;
        public ColorToken FocusRing => inner.FocusRing;
        public ColorToken LinkColor => inner.LinkColor;
        public ColorToken Scrim => inner.Scrim;
        public float DisabledOpacity => inner.DisabledOpacity;
        public VariantColors Colors(Variant variant) => inner.Colors(variant);
        public IReadOnlyList<ShadowSpec> Elevation(int level) => inner.Elevation(level);
        public float Shape(ShapeScale scale) => inner.Shape(scale);
    }

    /// <summary>What the SDK writes for an app with the files of one family under its Assets folder,
    /// which the "Shipping a typeface" theme names.</summary>
    private static class Fonts
    {
        public static FontFamily AtkinsonHyperlegibleNext { get; } = new("Atkinson Hyperlegible Next",
            new FontFile("Acme.App", "eQuantic.UI.Fonts/AtkinsonHyperlegibleNext-Variable.ttf", 200, 800));
    }

    /// <summary>The "Shipping a typeface" theme, its elided body written out.</summary>
    private sealed class ShippedTheme(IAppTheme inner) : IAppTheme
    {
        public FontFamily? TextFamily => Fonts.AtkinsonHyperlegibleNext;

        public ColorToken Background => inner.Background;
        public ColorToken Surface => inner.Surface;
        public ColorToken SurfaceSubtle => inner.SurfaceSubtle;
        public ColorToken SurfaceHighlight => inner.SurfaceHighlight;
        public ColorToken Border => inner.Border;
        public ColorToken BorderStrong => inner.BorderStrong;
        public ColorToken TextPrimary => inner.TextPrimary;
        public ColorToken TextSecondary => inner.TextSecondary;
        public ColorToken TextMuted => inner.TextMuted;
        public ColorToken TextInverse => inner.TextInverse;
        public ColorToken FocusRing => inner.FocusRing;
        public ColorToken LinkColor => inner.LinkColor;
        public ColorToken Scrim => inner.Scrim;
        public float DisabledOpacity => inner.DisabledOpacity;
        public VariantColors Colors(Variant variant) => inner.Colors(variant);
        public TypeStyle Type(TypeRole role) => inner.Type(role);
        public IReadOnlyList<ShadowSpec> Elevation(int level) => inner.Elevation(level);
        public float Shape(ShapeScale scale) => inner.Shape(scale);
    }

    /// <summary>The library's family the "Shipping a typeface" page declares, as it is written there.</summary>
    public static FontFamily Roboto { get; } = new("Roboto",
        new FontFile("Acme.Theme", "Fonts/Roboto-Variable.ttf", 100, 900),
        new FontFile("Acme.Theme", "Fonts/Roboto-Italic-Variable.ttf", 100, 900, Italic: true));

    /// <summary>The relying party the Capabilities page's passkey sign-in calls: a Web Authentication
    /// library writes the options and verifies the answer.</summary>
    private static class RelyingParty
    {
        public static Task<string> RequestOptionsAsync() => Task.FromResult("{}");

        public static Task<bool> VerifyAsync(string credential) => Task.FromResult(credential.Length > 0);
    }

    /// <summary>Capabilities, "Passkeys" (preview.65): a sign-in that asks for the options when the
    /// screen opens and starts the ceremony first thing in the press, as the page writes it.</summary>
    [Page("/sign-in")]
    private sealed class SignInPage(IPasskeys? passkeys = null) : Primitives.StatefulComponent
    {
        private string? _options;
        private string _said = "";

        // Asked for when the screen opens, so the press can start the ceremony at once.
        protected override void OnMount() => _ = Prepare();

        [ServerAction]
        public Task<string> BeginSignIn() => RelyingParty.RequestOptionsAsync();   // your Web Authentication library

        [ServerAction]
        public Task<bool> FinishSignIn(string credential) => RelyingParty.VerifyAsync(credential);

        private async Task Prepare()
        {
            if (passkeys is not { IsAvailable: true }) return;
            var options = await BeginSignIn();
            SetState(() => _options = options);
        }

        private async Task SignIn()
        {
            if (passkeys is null || _options is not { } options) return;
            var result = await passkeys.AuthenticateAsync(options);   // the first thing the press does
            var signedIn = result.Outcome == PasskeyOutcome.Succeeded && await FinishSignIn(result.Credential!);
            var next = await BeginSignIn();
            SetState(() =>
            {
                _said = signedIn ? "Welcome back." : "Not signed in.";
                _options = next;
            });
        }

        public override VisualNode Build(ComponentContext context) =>
            Column(gap: Space.S3, children: [
                Button("Sign in with a passkey", onPressed: () => _ = SignIn()),
                Text(_said, TypeRole.BodyM),
            ]);
    }

    // Capabilities.md, "Choosing files" (#1213): a picker beside a drop area, both answering PickedFiles.
    private sealed class ImportCard(IFilePicker? picker) : Primitives.StatefulComponent
    {
        private static readonly FileFilter[] Sheets = [new FileFilter("Spreadsheets", "csv")];
        private bool _over;
        private string _status = "Nothing imported yet";

        public override VisualNode Build(ComponentContext context) =>
            DropTarget(
                Column(gap: Space.S3, children: [
                    Text(_over ? "Release to import" : _status, TypeRole.BodyM),
                    Button("Choose a file", onPressed: Choose),
                ]),
                onDropped: files => _ = Import(files[0]),
                onDragOverChanged: over => SetState(() => _over = over));

        private async void Choose()
        {
            if (picker is not null && await picker.PickFileAsync(Sheets) is { } file)
                await Import(file);
        }

        private async Task Import(PickedFile file)
        {
            var text = await file.ReadAllTextAsync();
            SetState(() => _status = $"{file.Name}: {text.Split('\n').Length} rows");
        }
    }

    // Capabilities.md, "Saving a file the page made" (#1022): codes made in the page, offered as a file.
    private sealed class RecoveryCodes(IFileSaver? saver, ITextClipboard? clipboard) : Primitives.StatefulComponent
    {
        private const string Codes = "7KQ2-M9XD\nP4TN-8WCE\nH6JB-2RZF\n";
        private string _said = "";

        public override VisualNode Build(ComponentContext context) =>
            Column(gap: Space.S3, children: [
                Text(Codes, TypeRole.BodyL),
                Row(gap: Space.S3, children: [
                    Button("Download .txt", onPressed: () => _ = Download()),
                    Button("Copy all", Variant.Outline, onPressed: () => clipboard?.Write(Codes)),
                ]),
                Text(_said, TypeRole.BodyM),
            ]);

        private async Task Download()
        {
            if (saver is null) return;
            var outcome = await saver.SaveTextAsync("recovery-codes.txt", Codes);
            SetState(() => _said = outcome == FileSaveOutcome.Cancelled ? "Nothing was saved." : "Saved.");
        }
    }

    // Styling.md, "A colour the text inside inherits" (#614): a label and its arrow brighten together.
    private static Pressable ReadTheDocs(IAppTheme theme, Action open) =>
        Pressable(Box(new BoxStyle
        {
            Background = theme.Surface,
            Foreground = theme.TextSecondary,
            Hover = new StyleDiff { Foreground = theme.TextPrimary },
        }, Row(gap: Space.S2, children: [
            Text("Read the docs", TypeRole.Label),
            Icon(Icons.ChevronRight, 16),
        ])), onPressed: open);

    // Uploads.md (#1215): the policy the page and the server both read, a page that takes files with
    // FileUpload and receives them in its Server Action, and a component drawn over IUploads.
    private static class Uploads
    {
        public static readonly UploadPolicy Models = new("models",
            filters: [new FileFilter("3D models", "stl", "obj", "3mf")],
            maxSize: 250 * 1024 * 1024);
    }

    [Page("/models")]
    private sealed class ModelsScreen : Primitives.StatefulComponent
    {
        private string _saved = "";

        [ServerAction]
        public async Task<string> SaveModel(UploadedFile model)
        {
            await using var content = await model.OpenRead();
            // … store it where the app keeps its data …
            await model.Delete();
            return model.Name;
        }

        public override VisualNode Build(ComponentContext context) =>
            Column(gap: Space.S4, children: [
                FileUpload(Uploads.Models, onCompleted: model => _ = Save(model)),
                Text(_saved, TypeRole.BodyM),
            ]);

        private async Task Save(UploadedFile model)
        {
            var name = await SaveModel(model);
            SetState(() => _saved = $"Saved {name}");
        }
    }

    private sealed class ModelButton(IFilePicker? picker, IUploads? uploads) : Primitives.StatefulComponent
    {
        private Upload? _upload;
        private IDisposable? _changes;

        protected override void OnUnmount() => _changes?.Dispose();

        public override VisualNode Build(ComponentContext context) => _upload switch
        {
            null => Button("Send a model", onPressed: () => _ = Choose()),
            { State: UploadState.Failed } failed => Text(failed.Refusal is { } refusal
                ? SdkStrings.UploadRefused(failed.Policy, refusal)
                : failed.Error ?? "", TypeRole.BodyM),
            { State: UploadState.Completed } => Text("Sent", TypeRole.BodyM),
            var sending => ProgressBar((float)sending.Sent / sending.Size, label: "Sending the model"),
        };

        private async Task Choose()
        {
            if (picker is null || uploads is null) return;
            if (await picker.PickFileAsync(Uploads.Models.Filters) is not { } file) return;
            var upload = uploads.Start(file, Uploads.Models);
            _changes?.Dispose();
            _changes = upload.Subscribe(_ => SetState(() => { }));
            SetState(() => _upload = upload);
        }
    }

    /// <summary>Uploads' "Waiting for an upload's end": the file is one step of what the page does (#3388).</summary>
    private sealed class OrderPage(IUploads uploads, Func<UploadedFile, Task> saveModel)
    {
        private Task SaveModel(UploadedFile model) => saveModel(model);

        public async Task Order(PickedFile file)
        {
            var upload = uploads.Start(file, Uploads.Models);
            if (await upload.WaitForEndAsync() is { } model) await SaveModel(model);
        }
    }

    /// <summary>ServerIntegration's UseLayout: a layout takes the page as its one constructor
    /// parameter, keeps its own state, and reads the location the page is shown at.</summary>
    private sealed class ConsoleLayout(VisualNode body) : Primitives.StatefulComponent
    {
        private bool _navOpen;

        public override VisualNode Build(ComponentContext context) =>
            Column(children: [
                Button(_navOpen ? "Close menu" : "Menu", Variant.Secondary,
                    onPressed: () => SetState(() => _navOpen = !_navOpen)),
                Text($"You are at {Navigator.Of(context).Location}", TypeRole.Label),
                body,
            ]);
    }

    /// <summary>The declaration ServerIntegration shows, which refuses a layout that cannot take the page.</summary>
    private static void DeclaresTheLayout(eQuantic.UI.Server.UIOptions options) => options.UseLayout<ConsoleLayout>();

    /// <summary>DesignSystem's "A component's own style", Components' "A radio group's options take a
    /// builder", and Upgrading's calls that name what moved (#1606).</summary>
    private static VisualNode OwnStylesAndOptionBuilder(bool accepted, Action onChanged, IReadOnlyList<string> plans,
        IReadOnlyList<string> prices, int selected, Action<int> onPicked, bool on, float value, Action<float> onSlid) =>
        Column(children: [
            Button("Delete", Variant.Outline, style: new ButtonTheme { Container = new() { Outline = new() { Border = new ThemeBorder(2, ColorRole.BorderStrong) } }, MinWidth = 120 }),
            Checkbox(accepted, onChanged, "I agree",
                style: new SelectionControlsTheme { Box = new DensityPair { Comfortable = 24 } }),
            RadioGroup(plans, selected, onPicked,
                optionBuilder: i => Row(gap: Space.S2, children: [Text(plans[i]), Text(prices[i], TypeRole.Caption)])),
            Switch(on, onChanged, label: "Dark mode"),
            Slider(value, onSlid, min: 0, max: 10),
            ProgressBar(value, Variant.Primary, label: "Uploading"),
            Checkbox(on, onChanged, "Remember me", disabled: true),
        ]);

    /// <summary>DesignSystem's "A component's own style" for dialogs, Components' "A menu's items take a builder",
    /// and Upgrading's call that names what moved (#1612).</summary>
    private static VisualNode DialogStyleAndItemBuilder(DialogAction[] actions, VisualNode trigger, VisualNode child,
        IReadOnlyList<MenuItem> items, IReadOnlyList<string> shortcuts, Action<int> onSelect) =>
        Column(children: [
            Dialog("Delete the report?", "It goes for good.", actions, style: new ModalTheme { DialogMaxWidth = 480 }),
            Menu(trigger, items, onSelect,
                itemBuilder: i => Row(gap: Space.S2, children: [Text(items[i].Label), Text(shortcuts[i], TypeRole.Caption)])),
            ContextMenu(child, items, onSelect, enabled: false),
        ]);

    /// <summary>Components' "A button's, a field's or an action's icon is the app's own node", and Upgrading's calls for
    /// it (#2091).</summary>
    private static VisualNode GlyphSlotsTakeTheAppsNode(Action create, Action toggle, string phone, Action<string> onChanged,
        VisualNode row, Action archive) =>
        Column(children: [
            Button("New invoice", onPressed: create, leading: Icon(Icons.Plus)),
            IconButton(Icon(Icons.Heart), "Favourite", onPressed: toggle, selectedIcon: Icon(Icons.HeartFilled)),
            TextInput(phone, onChanged, "Phone", leading: Row(gap: 4, children: [Text("+55")])),
            TextInput(phone, onChanged, "Email", leading: Icon(Icons.Mail)),
            CultureSwitcher([new CultureOption("en", "English")], icon: Icon(Icons.Search)),
            new SwipeableRow(row, actionTitle: "Archive", Icon(Icons.Check), onAction: archive),
        ]);

    /// <summary>Components' "A list row, a section or an action shows the app's own content", and Upgrading's call that
    /// names what moved (#1615).</summary>
    private static VisualNode ListsShowTheAppsOwnContent(Action open, VisualNode details, VisualNode row, Action archive) =>
        Column(children: [
            ListItem(Row(gap: Space.S1, children: [Text("Inbox"), Badge(3)]), "3 new", onPressed: open),
            new Accordion([new AccordionItem(Row(gap: Space.S2, children: [Icon(Icons.Info), Text("Shipping")])) { Content = details }]),
            new SwipeableRow(row, actionTitle: "Archive", Icon(Icons.Check), onAction: archive),
        ]);

    /// <summary>Components' "A style of your own for lists, cards and tables", and Upgrading's calls for it (#1614).</summary>
    private static VisualNode ListsCardsAndTablesOwnStyles(IReadOnlyList<ListItem> rows, ColorToken brand, VisualNode body,
        IReadOnlyList<string> columns, IReadOnlyList<IReadOnlyList<string>> cells, IReadOnlyList<DataColumn> dataColumns,
        IReadOnlyList<DataRow> dataRows) =>
        Column(children: [
            ListItem("Inbox", "3 new", style: new ListTheme { ItemHeight = 60 }),
            new List(rows, style: new ListTheme { DividerColor = brand }),
            Card(body, CardKind.Outlined, style: new CardTheme { BorderWidth = 2 }),
            new Table(columns, cells, cellBuilder: (r, c) => c == 1 ? Icon(Icons.Check) : Text(cells[r][c])),
            new DataTable(dataColumns, dataRows,
                headerBuilder: i => Row(gap: 4, children: [Icon(Icons.Info), Text(dataColumns[i].Header)])),
            new DataTable(dataColumns, dataRows, headerBuilder: i => Text(dataColumns[i].Header)),
        ]);

    /// <summary>Components' "A button, a chip or a check shows the app's own content", and Upgrading's calls that name
    /// what moved (#1607).</summary>
    private static VisualNode TheDevelopersOwnContent(bool on, Action onChanged, IReadOnlyList<string> plans,
        int selected, Action<int> onPicked, Action create, Action toggle) =>
        Column(children: [
            Button(Row(gap: Space.S2, children: [Icon(Icons.Plus), Text("New invoice")]), onPressed: create),
            Chip("Ana", onPressed: toggle, avatar: Icon(Icons.Person)),
            RadioGroup(plans, selected, onPicked, title: Row(gap: Space.S1, children: [Icon(Icons.Info), Text("Plan")])),
            Button(child: "Pay"),
            Chip(child: "Income"),
            Checkbox(on, onChanged, title: "Remember me"),
            RadioGroup(plans, selected, onPicked, title: "Plan"),
        ]);

    /// <summary>Localization's right-to-left section (#1568, #1569): a subtree that reads the other way, a
    /// glyph that turns with the direction, and a glyph of the app's own that says it points somewhere.</summary>
    private sealed class BackLink(string snippet) : Primitives.StatelessComponent
    {
        public override VisualNode Build(ComponentContext context)
        {
            var back = Icons.ChevronLeft;
            var own = new IconGlyph("back", "M15 6l-6 6 6 6", IconGlyphStyle.Stroke, MatchTextDirection: true);
            return Column(children: [
                Icon(back, 16),
                Icon(own, 16),
                Directionality(TextDirection.LeftToRight, new CodeBlock(snippet, "csharp")),
            ]);
        }
    }
    /// <summary>WriteOnceComponents' "A value that animates: AnimatedBuilder" (#1559): a ring drawn from a value on its
    /// way to the progress, over a canvas.</summary>
    private static VisualNode ARingThatFollowsItsProgress(double progress) =>
        AnimatedBuilder(progress, shown => Row(gap: Space.S3, cross: CrossAlign.Center, children: [
            Canvas(painter => DrawRing(painter, shown), width: 96, height: 96),
            Text($"{(int)(shown * 100)}%", TypeRole.Title),
        ]), motion: Motion.Enter, from: 0);

    private static void DrawRing(ICanvasPainter painter, double shown)
    {
        var center = new Point(48, 48);
        var start = -(float)Math.PI / 2;
        painter.FillAnnularSector(center, 36, 46, start, start + (2 * (float)Math.PI * (float)shown), new ColorToken(Color.FromRgb(0x10, 0x90, 0xF0)));
    }

}
