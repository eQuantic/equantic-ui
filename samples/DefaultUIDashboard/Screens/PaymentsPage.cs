using eQuantic.UI.Components;
using eQuantic.UI.Primitives;

namespace eQuantic.Console;

/// <summary>
/// eQUANTIC CONSOLE — the payments screen, and the web counterpart of the macOS Studio. It exercises
/// what the browser has and a phone does not: hover on rows and controls, dense pointer-sized
/// controls, sortable headings, popover menus, pagination, multi-column layout.
/// <para>
/// Everything underneath is the shared layer. The bar chart is plain rounded rects — the one chart
/// shape inside the mobile engine's fence — so this card ports to Photon unchanged.
/// </para>
/// </summary>
[Page("/", Title = "Payments — eQuantic Console")]
public sealed class PaymentsPage : StatefulComponent
{
    private DateRange _range = DateRange.Month;
    private bool _sandbox = true;
    private int _sortColumn = 3;
    private SortDirection _sortDirection = SortDirection.Descending;
    private readonly HashSet<string> _selected = ["#3841"];
    private int _page = 1;
    private int _activityTab;
    private int _schedule;
    private bool _receipts = true;
    private int _account;

    // What the payout card would SAVE, and what it last saved — Cancel is the difference between
    // the two, which is the only definition of Cancel that is not a lie.
    private (int Schedule, bool Receipts, int Account) _savedPayout = (0, true, 0);
    private string? _payoutNotice;

    private bool _pendingOnly = true;
    private string _query = "";
    private bool _palette;
    private bool _newPayment;
    private string? _notice;

    public override VisualNode Build(ComponentContext context)
    {
        var theme = context.Theme;

        // The console's frame is the app's layout (ConsoleLayout), which lights this screen as the
        // root route and names it in the breadcrumb, so the screen is its content alone.
        var content = new Column(gap: Space.S4) { Width = SizeValue.Fill };
        content.Add(Actions(theme));
        // Every affordance in this screen ANSWERS; the ones whose answer is a sentence say it here.
        if (_notice is { } notice)
            content.Add(new Banner(Variant.Info, notice, onDismiss: () => SetState(() => _notice = null)));
        content.Add(Header(theme));
        content.Add(Kpis(theme));
        content.Add(ChartAndActivity(theme));
        content.Add(TableCard(theme));
        content.Add(Footer(theme));

        // A dialog is a LAYER: it lays out against the viewport, above the frame and the page, so the
        // content carries it last when it is up and nothing before it moves.
        var layer = _palette ? Palette(theme) : _newPayment ? NewPaymentDialog(theme) : null;
        if (layer is not null) content.Add(layer);

        // ⌘K opens the palette from anywhere on the screen, as its entry point says it does.
        return Shortcut(content, KeyChord.Command("k"), () => SetState(() => _palette = true));
    }

    private static readonly string[] ExportFormats = ["CSV", "JSON", "PDF"];
    private static readonly string[] ScheduleNames = ["Daily", "Weekly", "Manual"];
    private static readonly string[] AccountNames = ["Checking ··· 4821", "Savings ··· 1190"];

    /// <summary>The rows the search's query leaves standing — id or customer, case-insensitive.</summary>
    private IReadOnlyList<Payment> Visible()
    {
        IEnumerable<Payment> rows = ConsoleData.Payments;
        if (!string.IsNullOrWhiteSpace(_query))
        {
            var needle = _query.Trim();
            rows = rows.Where(payment =>
                payment.Customer.Contains(needle, StringComparison.OrdinalIgnoreCase)
                || payment.Id.Contains(needle, StringComparison.OrdinalIgnoreCase));
        }
        return rows.ToArray();
    }

    private VisualNode Palette(IAppTheme theme) =>
        new Dialog("Search the workspace",
            "Type a payment id, a customer, or a command. ⌘K opens this from anywhere on the screen.",
            [new DialogAction("Close", () => SetState(() => _palette = false), Variant.Secondary)],
            dismissible: true, onDismiss: () => SetState(() => _palette = false));

    private VisualNode NewPaymentDialog(IAppTheme theme) =>
        new Dialog("New payment",
            "A charge is created in SANDBOX while sandbox mode is on — no real money moves.",
            [new DialogAction("Cancel", () => SetState(() => _newPayment = false), Variant.Secondary),
             new DialogAction("Create", () => SetState(() =>
             {
                 _newPayment = false;
                 _notice = "Sandbox payment created — it will appear in the next sync.";
             }))],
            dismissible: true, onDismiss: () => SetState(() => _newPayment = false));

    // ---- Actions ---------------------------------------------------------------------------

    /// <summary>
    /// What this screen does, across its top: the search that narrows the table, the palette, the
    /// sandbox switch and the primary action. They sat in the frame's toolbar and sidebar while every
    /// screen drew its own frame. The frame is the app's layout now, which outlives the screen, and
    /// all four change THIS screen's state, so the screen draws them. Narrow, the search is the
    /// palette's (the fastest way in IS the advertised one) and the primary action keeps its place as
    /// a filled icon.
    /// <para>
    /// The wide row needs about 840dp of its own, and the page has that only from a 1120dp window,
    /// beside the docked sidebar and inside the page's gutters. At the window class's own threshold
    /// (840) the row was 576dp wide and pushed "New payment" off its edge, so it switches where the
    /// row fits, as the header and the KPI grid below switch where they fit.
    /// </para>
    /// </summary>
    private VisualNode Actions(IAppTheme theme) =>
        new AdaptiveNode(
            Row(gap: Space.S2, width: SizeValue.Fill, children: [
                IconButton(Icon(Icons.Search), "Search the workspace", IconButtonKind.Standard,
                    SizeVariant.Small, onPressed: () => SetState(() => _palette = true)),
                Flexible(Sandbox(theme), 1),
                IconButton(Icon(Icons.Plus), "New payment", IconButtonKind.Filled, SizeVariant.Small,
                    onPressed: () => SetState(() => _newPayment = true)),
            ]),
            expanded: Row(gap: Space.S2, width: SizeValue.Fill, children: [
                Box(new BoxStyle { Width = 240 },
                    SearchField(_query, query => SetState(() => { _query = query; _page = 1; }),
                        placeholder: "Search payments…")),
                PaletteEntry(theme),
                Spacer(),
                Sandbox(theme),
                new Button("New payment", Variant.Primary, SizeVariant.Small, leading: new Icon(Icons.Plus))
                {
                    OnPressed = () => SetState(() => _newPayment = true),
                },
            ]))
        { ExpandedFrom = 1120 };

    /// <summary>
    /// The palette's ENTRY POINT, not a field: it opens the command palette, and it shows the
    /// shortcut that names the same thing, because the fastest way in is the one that gets advertised.
    /// </summary>
    private VisualNode PaletteEntry(IAppTheme theme) =>
        // Fill the box's content height so the row truly centers within the 32dp frame: a hugging
        // row sits at the TOP of a fixed-height Box on both targets (the same contract SearchField
        // and SegmentedControl state in the library).
        Pressable(Box(new BoxStyle
        {
            Width = 200,
            Height = Sizing.Height(SizeVariant.Small),
            Padding = EdgeInsets.Symmetric(Space.S2, 0),
            Background = theme.SurfaceSubtle,
            CornerRadius = new CornerRadii(Sizing.Radius(SizeVariant.Small)),
            Hover = new StyleDiff { Background = theme.Border },
            Transition = TransitionSpec.Of(StyleChannels.Colors, Motion.Press),
        },
        Row(gap: Space.S2, width: SizeValue.Fill, height: SizeValue.Fill, children: [
            Icon(Icons.Search, IconSize.Sm, theme.TextMuted),
            Flexible(Text("Search workspace", TypeRole.Caption, theme.TextMuted, maxLines: 1), 1),
            Text("⌘K", TypeRole.Caption, theme.TextMuted, maxLines: 1, mono: true),
        ])),
        () => SetState(() => _palette = true), label: "Search the workspace, command K");

    /// <summary>
    /// The one switch that changes what every figure on this screen MEANS, so it says what it does:
    /// "no real money moves" is the only wording that stops a costly mistake.
    /// </summary>
    private VisualNode Sandbox(IAppTheme theme)
    {
        var warning = theme.Colors(Variant.Warning);
        return Box(new BoxStyle
        {
            Height = Sizing.Height(SizeVariant.Small),
            Padding = EdgeInsets.Symmetric(Space.S2, 0),
            Background = _sandbox ? warning.Subtle : theme.SurfaceSubtle,
            CornerRadius = new CornerRadii(Sizing.Radius(SizeVariant.Small)),
            Transition = TransitionSpec.Of(StyleChannels.Colors, Motion.State),
        },
        Row(gap: Space.S2, height: SizeValue.Fill, children: [
            Switch(_sandbox, () => SetState(() => _sandbox = !_sandbox), label: "Sandbox mode"),
            Text(_sandbox ? "Sandbox: no real money moves" : "Sandbox off", TypeRole.Caption,
                _sandbox ? warning.OnSubtle : theme.TextMuted, maxLines: 1),
        ]));
    }

    // ---- Header ----------------------------------------------------------------------------

    // Title, range and export share one line only when the line is wide enough to share — at
    // compact the title keeps its size and the controls take the next line, instead of everyone
    // truncating a little (each branch builds its own nodes; AdaptiveNode's contract).
    private VisualNode Header(IAppTheme theme) =>
        new AdaptiveNode(HeaderStacked(theme), null, HeaderRow(theme)) { ExpandedFrom = 640 };

    private VisualNode HeaderRow(IAppTheme theme)
    {
        var row = new Row(gap: Space.S3) { Width = SizeValue.Fill, Cross = CrossAlign.Center };
        row.Add(new Flexible(HeaderTitle(theme), 1));
        row.Add(RangeControl());
        row.Add(ExportMenu());
        return row;
    }

    private VisualNode HeaderStacked(IAppTheme theme)
    {
        var controls = new Row(gap: Space.S3) { Width = SizeValue.Fill, Cross = CrossAlign.Center };
        // The share pushes the export to the end, and the row in it keeps the control as wide as its options (#2590).
        var range = new Row();
        range.Add(RangeControl());
        controls.Add(new Flexible(range, 1));
        controls.Add(ExportMenu());

        var column = new Column(gap: Space.S3) { Width = SizeValue.Fill };
        column.Add(HeaderTitle(theme));
        column.Add(controls);
        return column;
    }

    private VisualNode HeaderTitle(IAppTheme theme)
    {
        var title = new Column(gap: 2);
        title.Add(new Text("Payments", TypeRole.Heading, theme.TextPrimary, maxLines: 1));
        title.Add(new Text($"{Visible().Count} transactions · {ConsoleData.LabelOf(_range)}", TypeRole.BodyM,
            theme.TextMuted, maxLines: 1));
        return title;
    }

    private VisualNode RangeControl() =>
        new SegmentedControl(["7d", "30d", "90d"], (int)_range,
            i => SetState(() => _range = (DateRange)i),
            size: SizeVariant.Small,
            stretch: false);

    private VisualNode ExportMenu() =>
        new Menu(
            new Button("Export", Variant.Outline, SizeVariant.Small, leading: new Icon(Icons.ChevronDown)),
            [new MenuItem("Export as CSV"), new MenuItem("Export as JSON"), new MenuItem("Export as PDF")],
            index => SetState(() => _notice =
                $"{ExportFormats[index]} export queued for {Visible().Count} rows."),
            placement: AnchorPlacement.BottomEnd);

    // ---- KPIs ------------------------------------------------------------------------------

    private VisualNode Kpis(IAppTheme theme)
    {
        // Four across only when the window can afford it — 2×2 otherwise. Each branch builds its
        // own cards: the web mounts EVERY branch and shows the one the width calls for, so a shared
        // node instance in two branches would be one child with two parents.
        return new AdaptiveNode(KpiGrid(theme, columns: 2), null, KpiGrid(theme, columns: 4))
        {
            ExpandedFrom = 1024,
        };
    }

    private VisualNode KpiGrid(IAppTheme theme, int columns)
    {
        var grid = new Grid(GridTrack.Repeat(columns, GridTrack.Flex()), gap: Space.S3)
        {
            Width = SizeValue.Fill,
        };
        grid.Add(Kpi(theme, $"Volume · {ConsoleData.LabelOf(_range)}", ConsoleData.VolumeOf(_range),
            Chip(theme, "▲ 12,4%", Variant.Success), "vs prev."));
        grid.Add(Kpi(theme, "Success rate", "98,2%",
            new Box(new BoxStyle { Width = SizeValue.Fill }, new ProgressBar(0.982f, Variant.Success,
                label: "Settlement progress")), null));
        grid.Add(Kpi(theme, "Pending review", "7", Chip(theme, "3 over 24h", Variant.Warning), null));
        grid.Add(Kpi(theme, "Disputes", "2", Chip(theme, "R$ 1.840 at risk", Variant.Destructive), null));
        return grid;
    }

    private static VisualNode Kpi(IAppTheme theme, string label, string value, VisualNode footer,
        string? note)
    {
        var head = new Row(gap: Space.S2) { Width = SizeValue.Fill, Cross = CrossAlign.Center };
        head.Add(new Flexible(new Text(label, TypeRole.Caption, theme.TextMuted, maxLines: 1), 1));

        var foot = new Row(gap: Space.S2) { Width = SizeValue.Fill, Cross = CrossAlign.Center };
        foot.Add(footer);
        if (note is not null) foot.Add(new Text(note, TypeRole.Caption, theme.TextMuted, maxLines: 1));

        var column = new Column(gap: Space.S2) { Width = SizeValue.Fill };
        column.Add(head);
        column.Add(new Text(value, TypeRole.Title, theme.TextPrimary, maxLines: 1) { Tabular = true });
        column.Add(foot);

        return new Card(new Box(new BoxStyle
        {
            Width = SizeValue.Fill,
            Padding = EdgeInsets.All(Space.S4),
        }, column))
        {
            Width = SizeValue.Fill,
        };
    }

    /// <summary>A tinted delta pill — the same Subtle/OnSubtle pair every status uses.</summary>
    private static VisualNode Chip(IAppTheme theme, string text, Variant variant)
    {
        var colors = theme.Colors(variant);
        return new Box(new BoxStyle
        {
            Padding = EdgeInsets.Symmetric(Space.S2, 2),
            Background = colors.Subtle,
            CornerRadius = new CornerRadii(Radius.Sm),
        }, new Text(text, TypeRole.Caption, colors.OnSubtle, maxLines: 1));
    }

    // ---- Chart + activity ------------------------------------------------------------------

    private VisualNode ChartAndActivity(IAppTheme theme)
    {
        // Side by side needs real width; below the threshold the two cards stack.
        var stacked = new Column(gap: Space.S3) { Width = SizeValue.Fill };
        stacked.Add(Chart(theme));
        stacked.Add(Activity(theme));

        var grid = new Grid([GridTrack.Flex(1.55f), GridTrack.Flex()], gap: Space.S3)
        {
            Width = SizeValue.Fill,
        };
        grid.Add(Chart(theme));
        grid.Add(Activity(theme));

        return new AdaptiveNode(stacked, null, grid) { ExpandedFrom = 1024 };
    }

    /// <summary>
    /// Volume by day, drawn as stacked rounded rects — the ONE chart shape inside the mobile
    /// engine's fence, so this card ports to Photon unchanged. Each day is a column of two flex
    /// weights, which is what makes the proportion survive any width.
    /// </summary>
    private VisualNode Chart(IAppTheme theme)
    {
        var primary = theme.Colors(Variant.Primary).Base;
        var success = theme.Colors(Variant.Success).Base;

        var bars = new Row(gap: Space.S2)
        {
            Width = SizeValue.Fill,
            Height = 150,
            Cross = CrossAlign.Stretch,
        };
        foreach (var day in ConsoleData.Volume)
        {
            var stack = new Column(gap: 2) { Height = SizeValue.Fill };
            stack.Add(new Flexible(new Box(new BoxStyle()), Weight(1 - day.Pix - day.Card)));
            stack.Add(new Flexible(Bar(success, top: true), Weight(day.Pix)));
            stack.Add(new Flexible(Bar(primary, top: false), Weight(day.Card)));
            bars.Add(new Flexible(stack, 1));
        }

        var axis = new Row(gap: Space.S2) { Width = SizeValue.Fill };
        foreach (var day in ConsoleData.Volume)
        {
            axis.Add(new Flexible(new Text(day.Label, TypeRole.Caption, theme.TextMuted, maxLines: 1)
            {
                Align = TextAlignment.Center,
                Mono = true,
                Tabular = true,
            }, 1));
        }

        var legend = new Row(gap: Space.S3) { Cross = CrossAlign.Center };
        legend.Add(LegendKey(theme, primary, "Card"));
        legend.Add(LegendKey(theme, success, "PIX"));

        var head = new Row(gap: Space.S3) { Width = SizeValue.Fill, Cross = CrossAlign.Center };
        var titles = new Column(gap: 0);
        titles.Add(new Text("Volume by day", TypeRole.Label, theme.TextPrimary, maxLines: 1));
        titles.Add(new Text($"{ConsoleData.LabelOf(_range)} · settled payments", TypeRole.Caption,
            theme.TextMuted, maxLines: 1));
        head.Add(new Flexible(titles, 1));
        head.Add(legend);

        var column = new Column(gap: Space.S4) { Width = SizeValue.Fill };
        column.Add(head);
        column.Add(bars);
        column.Add(axis);
        column.Add(new Divider());
        column.Add(new Text(
            "Bars are plain rounded rects — the one chart shape that stays inside the mobile engine "
            + "fence, so this card ports to Photon unchanged.",
            TypeRole.Caption, theme.TextMuted, maxLines: 3));

        return new Card(new Box(new BoxStyle
        {
            Width = SizeValue.Fill,
            Padding = EdgeInsets.All(Space.S4),
        }, column))
        {
            Width = SizeValue.Fill,
        };
    }

    /// <summary>Flex weights are integers, so a fraction of the chart's height becomes per-mille.</summary>
    private static int Weight(float fraction) => Math.Max(1, (int)MathF.Round(fraction * 1000));

    private static VisualNode Bar(ColorToken fill, bool top) =>
        new Box(new BoxStyle
        {
            Width = SizeValue.Fill,
            Height = SizeValue.Fill,
            Background = fill,
            CornerRadius = top ? new CornerRadii(5, 5, 0, 0) : new CornerRadii(0, 0, 5, 5),
        });

    private static VisualNode LegendKey(IAppTheme theme, ColorToken fill, string label)
    {
        var row = new Row(gap: 5) { Cross = CrossAlign.Center };
        row.Add(new Box(new BoxStyle
        {
            Width = 9,
            Height = 9,
            Background = fill,
            CornerRadius = new CornerRadii(3),
        }));
        row.Add(new Text(label, TypeRole.Caption, theme.TextMuted, maxLines: 1));
        return row;
    }

    private VisualNode Activity(IAppTheme theme)
    {
        var head = new Row(gap: Space.S2) { Width = SizeValue.Fill, Cross = CrossAlign.Center };
        head.Add(new Flexible(new Text("Activity", TypeRole.Label, theme.TextPrimary, maxLines: 1), 1));
        // The ledger screen IS the log this card summarises — 10 000 entries, virtualized.
        head.Add(new Link("/rows", new Text("View log", TypeRole.Caption, theme.LinkColor, maxLines: 1)));

        var feed = new Column(gap: Space.S3) { Width = SizeValue.Fill };
        foreach (var entry in ConsoleData.Activity) feed.Add(ActivityRow(theme, entry));

        var column = new Column(gap: Space.S3) { Width = SizeValue.Fill };
        column.Add(head);
        column.Add(new Tabs(["All", "Mine", "System"], _activityTab,
            i => SetState(() => _activityTab = i)));
        column.Add(feed);
        column.Add(new Banner(Variant.Info, "Sandbox events are excluded from this feed."));

        return new Card(new Box(new BoxStyle
        {
            Width = SizeValue.Fill,
            Padding = EdgeInsets.All(Space.S4),
        }, column))
        {
            Width = SizeValue.Fill,
        };
    }

    private static VisualNode ActivityRow(IAppTheme theme, ActivityEntry entry)
    {
        var colors = theme.Colors(entry.Tone);

        var badge = new Box(new BoxStyle
        {
            Width = 30,
            Height = 30,
            Background = colors.Subtle,
            CornerRadius = new CornerRadii(theme.Shape(ShapeScale.Full)),
        }, new Icon(entry.Icon, IconSize.Sm, colors.OnSubtle).Centered());

        var text = new Column(gap: 1) { Width = SizeValue.Fill };
        text.Add(new Text($"{entry.Text} {entry.Detail}", TypeRole.Caption, theme.TextPrimary,
            maxLines: 2));
        text.Add(new Text(entry.When, TypeRole.Caption, theme.TextMuted, maxLines: 1));

        var row = new Row(gap: Space.S3) { Width = SizeValue.Fill, Cross = CrossAlign.Start };
        row.Add(badge);
        row.Add(new Flexible(text, 1));
        return row;
    }

    // ---- Table -----------------------------------------------------------------------------

    // The columns a person may reorder and, but for the customer's, which takes what the others leave,
    // resize (#1538): the page keeps the order and the widths the table reports, as Space's list does. On a
    // narrow window the customer's keeps the room of a whole name, and the table scrolls sideways (#2722).
    private readonly DataColumn[] _columns =
    [
        new("Customer", GridTrack.Flex(), Sortable: true, MinWidth: 200),
        new("Method", GridTrack.Fixed(120)),
        new("Date", GridTrack.Fixed(120), Sortable: true),
        new("Status", GridTrack.Fixed(120), Sortable: true),
        new("Amount", GridTrack.Fixed(140), TextAlignment.End, Sortable: true),
    ];

    private IReadOnlyList<int>? _columnOrder;

    private VisualNode TableCard(IAppTheme theme)
    {
        var head = new Row(gap: Space.S2) { Width = SizeValue.Fill, Cross = CrossAlign.Center };
        head.Add(new Text("Recent payments", TypeRole.Label, theme.TextPrimary, maxLines: 1));
        head.Add(Chip(theme, $"{Visible().Count}", Variant.Secondary));
        head.Add(new Spacer(1));
        head.Add(new Chip("Status: Pending", ChipKind.Filter, _pendingOnly,
            onPressed: () => SetState(() => { _pendingOnly = !_pendingOnly; _page = 1; }),
            onRemove: _pendingOnly ? () => SetState(() => { _pendingOnly = false; _page = 1; }) : null));
        head.Add(new Chip("Jul 11 – 17", ChipKind.Filter, _range == DateRange.Week,
            onPressed: () => SetState(() => _range = _range == DateRange.Week ? DateRange.Month : DateRange.Week)));
        head.Add(new Chip("More filters", ChipKind.Filter,
            onPressed: () => SetState(() => _notice = "Advanced filters live in the full console.")));

        var visible = Visible();
        var table = new DataTable(_columns, visible.Select(RowOf).ToArray())
        {
            SortColumn = _sortColumn,
            SortDirection = _sortDirection,
            OnSort = OnSort,
            ColumnOrder = _columnOrder,
            OnColumnsReordered = order => SetState(() => _columnOrder = order),
            OnColumnResized = (column, width) => SetState(() =>
                _columns[column] = _columns[column] with { Track = GridTrack.Fixed(width) }),
            Selection = _selected,
            OnToggleRow = row => SetState(() =>
            {
                if (!_selected.Add(row.Key)) _selected.Remove(row.Key);
            }),
            OnToggleAll = () => SetState(() =>
            {
                if (_selected.Count > 0) _selected.Clear();
                else foreach (var payment in Visible()) _selected.Add(payment.Id);
            }),
            PendingRows = 1,
        };

        var foot = new Row(gap: Space.S3) { Width = SizeValue.Fill, Cross = CrossAlign.Center };
        foot.Add(new Flexible(new Text($"{_selected.Count} of {Visible().Count} selected", TypeRole.Caption,
            theme.TextMuted, maxLines: 1) { Tabular = true }, 1));
        foot.Add(new Pagination(70, _page, page => SetState(() => _page = page)));

        var column = new Column(gap: 0) { Width = SizeValue.Fill };
        column.Add(new Box(new BoxStyle
        {
            Width = SizeValue.Fill,
            Padding = EdgeInsets.All(Space.S4),
        }, head));
        column.Add(table);
        column.Add(new Box(new BoxStyle
        {
            Width = SizeValue.Fill,
            Padding = EdgeInsets.All(Space.S4),
        }, foot));

        return new Card(column) { Width = SizeValue.Fill };
    }

    /// <summary>
    /// Pressing the sorted column flips it; pressing another takes it over, descending, because the
    /// first thing anyone wants from a new column is its largest values.
    /// </summary>
    private void OnSort(int column) => SetState(() =>
    {
        if (column == _sortColumn)
        {
            _sortDirection = _sortDirection == SortDirection.Ascending
                ? SortDirection.Descending
                : SortDirection.Ascending;
            return;
        }

        _sortColumn = column;
        _sortDirection = SortDirection.Descending;
    });

    private DataRow RowOf(Payment payment)
    {
        var theme = PhotonTheme.Instance;

        var identity = new Column(gap: 0);
        identity.Add(new Text(payment.Customer, TypeRole.Caption, theme.TextPrimary, maxLines: 1));
        identity.Add(new Text(payment.Id, TypeRole.Caption, theme.TextMuted, maxLines: 1)
        {
            Mono = true,
        });

        var customer = new Row(gap: Space.S2) { Cross = CrossAlign.Center };
        customer.Add(new Avatar(payment.Initials, SizeVariant.Small, payment.Customer));
        customer.Add(identity);

        var method = new Row(gap: 6) { Cross = CrossAlign.Center };
        method.Add(new Icon(ConsoleData.MethodIcon(payment.Method), IconSize.Sm, theme.TextMuted));
        method.Add(new Text(ConsoleData.MethodLabel(payment.Method), TypeRole.Caption,
            theme.TextSecondary, maxLines: 1));

        return new DataRow(payment.Id, [
            customer,
            method,
            new Text(payment.Date, TypeRole.Caption, theme.TextSecondary, maxLines: 1),
            StatusPill(theme, payment.Status),
            new Text(payment.Amount, TypeRole.Caption, theme.TextPrimary, maxLines: 1)
            {
                Mono = true,
                Tabular = true,
            },
        ]);
    }

    /// <summary>Status carries a DOT as well as a tint — colour alone is not a status.</summary>
    private static VisualNode StatusPill(IAppTheme theme, PaymentStatus status)
    {
        var colors = theme.Colors(ConsoleData.StatusTone(status));

        var row = new Row(gap: 5) { Cross = CrossAlign.Center };
        row.Add(new Box(new BoxStyle
        {
            Width = 6,
            Height = 6,
            Background = colors.Base,
            CornerRadius = new CornerRadii(theme.Shape(ShapeScale.Full)),
        }));
        row.Add(new Text(ConsoleData.StatusLabel(status), TypeRole.Caption, colors.OnSubtle,
            maxLines: 1));

        return new Box(new BoxStyle
        {
            Padding = EdgeInsets.Symmetric(Space.S2, 2),
            Background = colors.Subtle,
            CornerRadius = new CornerRadii(Radius.Sm),
        }, row);
    }

    // ---- Footer ----------------------------------------------------------------------------

    private VisualNode Footer(IAppTheme theme)
    {
        var grid = new Grid(GridTrack.Repeat(2, GridTrack.Flex()), gap: Space.S3)
        {
            Width = SizeValue.Fill,
        };
        grid.Add(PayoutSettings(theme));
        grid.Add(Explainer(theme));
        return grid;
    }

    private VisualNode PayoutSettings(IAppTheme theme)
    {
        var scheduleAndMinimum = new Row(gap: Space.S3) { Width = SizeValue.Fill };

        var schedule = new Column(gap: 5) { Width = SizeValue.Fill };
        schedule.Add(new Text("Schedule", TypeRole.Caption, theme.TextSecondary, maxLines: 1));
        schedule.Add(new SegmentedControl(["Daily", "Weekly", "Manual"], _schedule,
            i => SetState(() => _schedule = i),
            size: SizeVariant.Small));

        var minimum = new Column(gap: 5) { Width = SizeValue.Fill };
        minimum.Add(new Text("Minimum", TypeRole.Caption, theme.TextSecondary, maxLines: 1));
        minimum.Add(new TextInput("R$ 250,00", null, size: SizeVariant.Medium));

        scheduleAndMinimum.Add(new Flexible(schedule, 1));
        scheduleAndMinimum.Add(new Flexible(minimum, 1));

        var receipts = new Row(gap: Space.S3) { Width = SizeValue.Fill, Cross = CrossAlign.Center };
        receipts.Add(new Switch(_receipts, () => SetState(() => _receipts = !_receipts)));
        receipts.Add(new Flexible(new Text("Email me every payout receipt", TypeRole.BodyM,
            theme.TextPrimary, maxLines: 1), 1));

        var actions = new Row(gap: Space.S2) { Width = SizeValue.Fill, Main = MainAlign.End };
        var dirty = (_schedule, _receipts, _account) != _savedPayout;
        actions.Add(new Button("Cancel", Variant.Ghost, SizeVariant.Small, disabled: !dirty)
        {
            OnPressed = () => SetState(() =>
            {
                (_schedule, _receipts, _account) = _savedPayout;
                _payoutNotice = null;
            }),
        });
        actions.Add(new Button("Save changes", Variant.Primary, SizeVariant.Small, disabled: !dirty)
        {
            OnPressed = () => SetState(() =>
            {
                _savedPayout = (_schedule, _receipts, _account);
                _payoutNotice = $"Payouts now run {ScheduleNames[_schedule].ToLowerInvariant()} "
                    + $"to {AccountNames[_account]}.";
            }),
        });

        var column = new Column(gap: Space.S4) { Width = SizeValue.Fill };
        column.Add(new Text("Payout settings", TypeRole.Label, theme.TextPrimary, maxLines: 1));
        column.Add(new Select(["Checking ··· 4821", "Savings ··· 1190"], _account,
            i => SetState(() => _account = i), hint: "Destination account", title: "Payout account"));
        column.Add(scheduleAndMinimum);
        column.Add(receipts);
        if (_payoutNotice is { } saved) column.Add(new Banner(Variant.Success, saved));
        column.Add(actions);

        return new Card(new Box(new BoxStyle
        {
            Width = SizeValue.Fill,
            Height = SizeValue.Fill,
            Padding = EdgeInsets.All(Space.S4),
        }, column))
        {
            Width = SizeValue.Fill,
        };
    }

    /// <summary>What is web-only here, and what is emphatically not.</summary>
    private static VisualNode Explainer(IAppTheme theme)
    {
        var chips = new Row(gap: Space.S2) { Cross = CrossAlign.Center };
        chips.Add(Chip(theme, "Same tokens", Variant.Primary));
        chips.Add(Chip(theme, "Same variants", Variant.Success));
        chips.Add(Chip(theme, "Web anatomy", Variant.Warning));

        var column = new Column(gap: Space.S3) { Width = SizeValue.Fill };
        column.Add(new Text("Web-only affordances in this screen", TypeRole.Label, theme.TextPrimary,
            maxLines: 1));
        column.Add(new Text(
            "Hover on rows and controls · dense pointer-sized controls · sortable headings · "
            + "pagination · keyboard shortcuts · multi-column breakpoints.",
            TypeRole.Caption, theme.TextSecondary, maxLines: 4));
        column.Add(new Divider());
        column.Add(new Text(
            "Everything else — colour, type, spacing, radius, elevation, motion, variant and size "
            + "vocabulary — is the same Layer 1 core the macOS Studio resolves from. Nothing was "
            + "re-derived for the browser: control geometry comes from Sizing, animation from the "
            + "named Motion roles, and the realizer emits light-dark() so this page renders once "
            + "for both themes.",
            TypeRole.Caption, theme.TextSecondary, maxLines: 8));
        column.Add(chips);

        return new Card(new Box(new BoxStyle
        {
            Width = SizeValue.Fill,
            Height = SizeValue.Fill,
            Padding = EdgeInsets.All(Space.S4),
        }, column))
        {
            Width = SizeValue.Fill,
        };
    }
}
