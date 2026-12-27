using System;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Components;

/// <summary>
/// The design system's list-detail pane (spec B4's third shape): a list beside a detail on a wide
/// window, one pane at a time on a phone. Mail, settings trees, file browsers and inboxes are all
/// this, and it is the one layout where a phone and a tablet genuinely disagree about what should be
/// on screen at all.
/// <para>
/// The app owns the DATA: it hands over how to BUILD the list and, when something is chosen, the
/// detail. This owns the ADAPTIVE RULE, which is the part every app was about to write again — and
/// would have written twice, because the two widths look like two different screens and are not.
/// </para>
/// <para>
/// Builders and not nodes, because the web mounts BOTH shapes at once and lets CSS show one. A node
/// handed to both was one component instance mounted twice — one state driving two copies, a
/// selection drawn in the hidden one — so each shape builds its own panes, the way Flutter builds
/// only the branch the width calls for. What must survive crossing <see cref="TwoPaneFrom"/> belongs
/// to the app, and the part that matters most already does: WHICH item is chosen. A pane's own state
/// (how far its list is scrolled, a draft in its detail) is each shape's own. The panes' titles are
/// builders for the same reason: each is drawn in both shapes, so a title of the app's own (a count
/// that updates, a logo) is built once per shape and never one instance mounted twice.
/// </para>
/// <para>
/// <b>Compact</b> (narrower than <see cref="TwoPaneFrom"/>): the list IS the screen while
/// <see cref="Detail"/> is null, and the detail replaces it once there is one, with a back
/// affordance when <see cref="OnBack"/> is given. <b>Wide</b>: both panes, always — the list at
/// <see cref="ListWidth"/>, a hairline, and the detail (or <see cref="Placeholder"/>) filling the
/// rest. Nothing here listens for a resize: it is one <see cref="AdaptiveNode"/>, so the web emits
/// both trees behind build-time media queries and Photon lays out the one that fits.
/// </para>
/// <para>
/// The FIRST component in the catalog that is itself adaptive, and deliberately so: an app should
/// not have to know the vocabulary of window size classes to get this layout right.
/// </para>
/// <para>
/// The COMPACT pane swap is a navigation and not just a re-layout, so the detail answers BACK:
/// besides the visible back affordance, it binds Escape to <see cref="OnBack"/>, which is the key a
/// desktop closes a layer with and the one a phone's back gesture runs (Android's shell sends back
/// there). The binding lives in the compact arm only, so on a wide window, where both panes are on
/// screen and there is nowhere to go back to, Escape is left to whatever else wants it.
/// </para>
/// <para>
/// v1 fence: keyboard focus stays where it was rather than moving into the pane that just arrived
/// (the vocabulary has no target-neutral "focus this subtree" yet — <c>Autofocus</c> is a field's
/// property).
/// </para>
/// </summary>
public sealed class ListDetail : StatelessComponent
{
    /// <summary>Every knob is a constructor argument, which the factory mirrors (#2145).</summary>
    /// <exception cref="ArgumentOutOfRangeException">A <paramref name="headingLevel"/> outside 1 to 6.</exception>
    public ListDetail(Func<VisualNode> list, Func<VisualNode>? detail = null, Action? onBack = null,
        Func<VisualNode?>? listTitle = null, Func<VisualNode?>? title = null, ListTheme? style = null,
        VisualNode? placeholder = null, float listWidth = 360, float twoPaneFrom = WindowSizeClasses.ExpandedMinDp,
        int headingLevel = 1)
    {
        List = list;
        Detail = detail;
        OnBack = onBack;
        ListTitle = listTitle;
        Title = title;
        Style = style;
        Placeholder = placeholder;
        ListWidth = listWidth;
        TwoPaneFrom = twoPaneFrom;
        HeadingLevel = NavigationToolbar.Level(headingLevel);
    }

    /// <summary>Builds the list pane — usually a <see cref="ScrollView"/> of <see cref="ListItem"/>s,
    /// with the chosen one marked <see cref="ListItem.Selected"/> so it says so to a screen reader and
    /// not only to the eye. Called once per shape that shows the list, and each call must return a
    /// NEW tree.</summary>
    public Func<VisualNode> List { get; }

    /// <summary>
    /// Builds the chosen item's pane, or null for "nothing chosen". On a phone that is a PLACE — null
    /// means the list is the screen — and on a wide window it is only an absence, filled by
    /// <see cref="Placeholder"/>. Called once per shape, like <see cref="List"/>.
    /// </summary>
    public Func<VisualNode>? Detail { get; }

    /// <summary>Un-chooses, which on a phone is going back. Null draws no back affordance, for a
    /// layout that never leaves the list (a wide-only console, a permanently chosen first row).</summary>
    public Action? OnBack { get; }

    /// <summary>
    /// Builds the detail's title, handed to the bar of the detail pane as its title: beside the back
    /// affordance on a phone, above the detail on a wide window. Any node, so a string reads as it did
    /// (<c>title: () =&gt; "Message"</c>) and a glyph beside the words, a count or a logo is the title
    /// too, drawn in the bar's title type and heard as one heading (<see cref="HeadingLevel"/>). Called once
    /// per shape that shows the detail's PANE, and each call must return a NEW tree. The wide shape always shows that pane,
    /// so the builder also runs while nothing is chosen, over the <see cref="Placeholder"/>, and answers for
    /// it: <c>title: () =&gt; open?.Title</c>. In each shape it runs after the pane's own builder, so it may say what
    /// that one found. Null, or a builder that returns nothing, draws no bar, for a detail that carries its own header.
    /// </summary>
    public Func<VisualNode?>? Title { get; }

    /// <summary>
    /// Builds the list's own title, handed to the bar above the list in both shapes. Any node, like
    /// <see cref="Title"/>, and called once per shape that shows the list, after <see cref="List"/>, each call
    /// returning a NEW tree: <c>listTitle: () =&gt; $"Inbox ({_shown})"</c> says what the list just counted. Null, or a
    /// builder that returns nothing, draws no bar.
    /// </summary>
    public Func<VisualNode?>? ListTitle { get; }

    /// <summary>The list pane's width on a wide window (dp). 360 is the Material two-pane figure and
    /// fits a two-line row without truncating the subtitle.</summary>
    public float ListWidth { get; }

    /// <summary>
    /// What the detail pane shows on a wide window with nothing chosen. An
    /// <see cref="EmptyState"/> by convention: a blank half-screen reads as a bug, and the
    /// alternative — choosing the first row for the app — would fire its handler for a choice the
    /// user did not make. A node rather than a builder: only the wide shape ever shows it.
    /// </summary>
    public VisualNode? Placeholder { get; }

    /// <summary>Where the two panes take over (dp). Defaults to the spec's Expanded class, which is
    /// where a 360dp list still leaves a readable detail beside it; override when the DESIGN
    /// disagrees, exactly as on <see cref="AdaptiveNode.ExpandedFrom"/>.</summary>
    public float TwoPaneFrom { get; }

    /// <summary>
    /// The level of the heading that names this list-detail, 1 to 6: 1, the screen's own, unless something above it names
    /// the screen, as an app's bar over the whole window does. On a phone that is the title of the one pane on screen. On a
    /// wide window it is the list's title, and the detail's is the next level down, since what is open belongs to the list
    /// beside it; with no list title, or one with no words, the detail's keeps this level.
    /// </summary>
    public int HeadingLevel { get; }

    /// <summary>
    /// This list-detail's own style, member by member ahead of the theme's <see cref="IAppTheme.List"/> slot, for
    /// the hairline between its panes and every list the panes hold, as a <see cref="Components.List"/> lays its
    /// style over its rows: a list's or a row's own style is laid over it in turn.
    /// </summary>
    public ListTheme? Style { get; }

    public override VisualNode Build(ComponentContext context)
    {
        // Built per variant, never shared — the app's panes included, which is why they arrive as
        // builders: a node belongs to one tree, and both of these are real trees (the web emits
        // both, Photon lays out one). The titles too: each pane is handed what its title's builder answered for it.
        // A pane is built before its title in each shape, so a title may say what its pane's builder just found.
        static VisualNode Pane(VisualNode body, VisualNode? title, int level, IconButton? leading = null)
        {
            var column = new Column(gap: 0) { Width = SizeValue.Fill, Height = SizeValue.Fill };
            // A builder that returns nothing draws no bar, as a null title did (`() => open?.Subject` for an item
            // with no subject): a bar around nothing would be an empty heading.
            if (title is not null) column.Add(new AppBar(title, leading, headingLevel: level));
            column.Add(new Flexible(body));
            return column;
        }

        IconButton? Back() => OnBack is null
            ? null
            : new IconButton(new Icon(Icons.ChevronLeft), SdkStrings.Back, onPressed: OnBack);

        // Back un-chooses on a phone, so the chosen detail binds the key back runs: Escape on a
        // desktop, the back gesture on Android. Only in the compact arm — wide, Escape is not ours.
        VisualNode WithBack(VisualNode detail) =>
            OnBack is { } goBack ? new Shortcut(detail, KeyChord.Escape, goBack) : detail;

        var compact = Detail is { } chosen
            ? WithBack(Pane(chosen(), Title?.Invoke(), HeadingLevel, Back()))
            : Pane(List(), ListTitle?.Invoke(), HeadingLevel);

        // Both panes are on screen, so one title names it and the other is under that one: the list's, where it has one,
        // and what is open belongs to it. A title with no words draws its bar and is no heading on either target, so it
        // names nothing and the detail's keeps the level.
        var list = List();
        var listTitle = ListTitle?.Invoke();
        var listIsNamed = listTitle is not null && !(listTitle is Text words && string.IsNullOrWhiteSpace(words.PlainContent));
        var detailLevel = listIsNamed ? Math.Min(HeadingLevel + 1, 6) : HeadingLevel;
        var wide = new Row(gap: 0) { Width = SizeValue.Fill, Height = SizeValue.Fill };
        wide.Add(new Box(new BoxStyle { Width = ListWidth, Height = SizeValue.Fill },
            Pane(list, listTitle, HeadingLevel)));
        wide.Add(new Divider(axis: DividerAxis.Vertical));
        // Wide, there is nowhere to go BACK to — both panes are already here, and an affordance that
        // returns you to something you can see is how an adaptive layout reads as broken.
        wide.Add(new Flexible(Pane(Detail is { } open ? open() : Placeholder ?? Nothing(), Title?.Invoke(), detailLevel)));

        VisualNode adaptive = new AdaptiveNode(compact, medium: null, expanded: wide)
        {
            ExpandedFrom = TwoPaneFrom,
        };
        // The panes are the app's, each reading the List slot where it stands, so the style reaches them as a
        // theme for the subtree (docs/ELEMENT-TREE-PLAN.md §3.10). With none, the tree is the plain one.
        return Style is null
            ? adaptive
            : new Theme(context.Theme.With(list: ListTheme.Merge(context.Theme.List, Style)), adaptive);
    }

    /// <summary>The last resort when an app gave no <see cref="Placeholder"/>: still a designed
    /// screen rather than a blank half.</summary>
    private static VisualNode Nothing() => new EmptyState(new Icon(Icons.Info), SdkStrings.NothingSelected);
}
