using System;
using System.Collections.Generic;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Components;

/// <summary>
/// The design system's ListItem (spec B2): leading (Icon Md 24 / Avatar 40 / none) · content
/// (title 15/500 + subtitle 13) · trailing (Caption meta / any node — chevron, Switch, Checkbox).
/// Padding X S4, slot gap S3, min heights 52 / 68 / 88 for one, two and three lines. Title
/// truncates before the trailing meta moves — the A2 contract. Pressable when
/// <see cref="OnPressed"/> is set (SurfaceSubtle pressed fill).
/// </summary>
public sealed class ListItem : StatelessComponent
{
    /// <summary>Every knob is a constructor argument, which the factory mirrors (#2145).</summary>
    public ListItem(VisualNode title, VisualNode? subtitle = null, Action? onPressed = null, ListTheme? style = null,
        VisualNode? leading = null, VisualNode? trailing = null, float leadingWidth = 24, int subtitleLines = 1,
        bool selected = false, bool disabled = false)
    {
        Title = title;
        Subtitle = subtitle;
        OnPressed = onPressed;
        Style = style;
        Leading = leading;
        Trailing = trailing;
        LeadingWidth = leadingWidth;
        SubtitleLines = subtitleLines;
        Selected = selected;
        Disabled = disabled;
    }

    /// <summary>
    /// What the row shows as its title: its words, or a node of the developer's own (#1615), Flutter's
    /// <c>ListTile.title</c>. A <c>string</c> converts to a node, and a <see cref="Text"/> that names nothing is drawn in
    /// the row's title style, on one line, in the title colour.
    /// </summary>
    public VisualNode Title { get; }

    /// <summary>
    /// What the row shows under its title (#1615), Flutter's <c>ListTile.subtitle</c>: a <see cref="Text"/> that names
    /// nothing is drawn as a caption on the lines <see cref="SubtitleLines"/> allows, in the subtitle colour.
    /// </summary>
    public VisualNode? Subtitle { get; }
    public Action? OnPressed { get; }
    public bool Disabled { get; }

    /// <summary>Leading slot — Icon Md 24 or Avatar 40 by convention.</summary>
    public VisualNode? Leading { get; }

    /// <summary>
    /// How wide the <see cref="Leading"/> slot is (dp), which is what puts the divider below this row
    /// under its TEXT rather than across its icon — the handoff's B2 rule, 16 + leading + gap.
    /// <para>
    /// Only needed for a slot the app BUILT ITSELF. The two conventional ones answer for themselves:
    /// an <see cref="Icon"/> carries its size and an <see cref="Avatar"/> its tier, and the row reads
    /// them. Defaulting a 40dp avatar to the 24dp icon figure is a hairline 16dp short of where it
    /// belongs — which is precisely what the gallery golden caught, so the number is derived where it
    /// can be and asked for only where it cannot.
    /// </para>
    /// </summary>
    public float LeadingWidth { get; }

    /// <summary>Trailing slot — Caption meta, chevron Icon, Switch or Checkbox.</summary>
    public VisualNode? Trailing { get; }

    /// <summary>
    /// This row is the DESTINATION the user is on — a drawer's nav list, a list-detail's chosen
    /// item. It tints the row and states it as <c>aria-current="page"</c> (the selected trait on the
    /// mobiles), because selection that lives only in a fill colour is invisible to assistive tech.
    /// <para>
    /// Only meaningful with <see cref="OnPressed"/>: an inert row is not somewhere you can be.
    /// </para>
    /// <para>
    /// FENCE — the handoff's B2 draws a line this does not yet cross. A NAVIGATION is a landmark of
    /// destinations stating <c>aria-current="page"</c> (B4), which is what this is; a SELECTABLE list
    /// is a <c>listbox</c> of <c>option</c> rows stating <c>aria-selected</c>, and one tab stop for
    /// the whole thing (↑/↓ move, Space toggles, Home/End jump). The second contract is not offered
    /// here on purpose: the roving stop belongs to the CONTAINER, and until <see cref="List"/>
    /// composes it, an <c>option</c> row would leave the tab order with nothing to put it back —
    /// a knob that breaks the keyboard is worse than a missing one.
    /// </para>
    /// </summary>
    public bool Selected { get; }

    /// <summary>
    /// Lines the SUBTITLE may take — 1 (a 68dp row) or 2 (the handoff's 88dp three-line row, for
    /// settings copy that needs a second sentence of context). The title is always one line: it
    /// truncates before the trailing meta moves, which is the A2 contract.
    /// </summary>
    public int SubtitleLines { get; }

    /// <summary>
    /// This row's own style, member by member ahead of the theme's <see cref="IAppTheme.List"/> slot (which a
    /// <see cref="List"/> with a style of its own lays its style over): a member left null is the slot's, and one
    /// the slot leaves null is the default.
    /// </summary>
    public ListTheme? Style { get; }

    /// <summary>The row's own minimum height — 52 / 68 / 88 for one, two and three lines, or the
    /// theme's List slot's.</summary>
    private float MinHeight(ListTheme? slot) => Subtitle is null
        ? slot?.ItemHeight ?? 52
        : SubtitleLines >= 2 ? slot?.ThreeLineItemHeight ?? 88 : slot?.TwoLineItemHeight ?? 68;

    /// <summary>Where this row's TEXT starts, and so where the divider under it begins: the row's own
    /// padding, plus the leading slot and the gap after it when there is one. Read from the row's style over the
    /// theme's List slot, as the row's own padding and gap are, so the two never disagree.</summary>
    internal float ContentInset(IAppTheme theme)
    {
        var slot = ListTheme.Merge(theme.List, Style);
        var padding = theme.Spacing.Resolve(slot?.ItemPaddingX ?? Space.S4);
        return Leading is null ? padding
            : padding + SlotWidth(Leading, LeadingWidth, theme) + theme.Spacing.Resolve(slot?.ItemGap ?? Space.S3);
    }

    /// <summary>The leading slot's width, DERIVED for the two conventional slots and taken on trust
    /// for anything else. A component that can read the number should not ask for it. An icon that
    /// names no size is 24 here: the row states no <see cref="ContentStyle.IconSize"/> of its own, and
    /// <see cref="Icon.SizeUnder"/> is the realizers' (it stays on the server).</summary>
    private static float SlotWidth(VisualNode leading, float declared, IAppTheme theme) => leading switch
    {
        Icon icon => icon.Size ?? 24,
        Avatar avatar => avatar.SideIn(theme),
        _ => declared,
    };

    public override VisualNode Build(ComponentContext context)
    {
        var theme = context.Theme;
        // The row's own style over the theme's List slot (§3.10).
        var slot = ListTheme.Merge(theme.List, Style);
        var quietFill = slot?.QuietFill ?? theme.SurfaceSubtle;

        var content = new Column(gap: slot?.TextGap ?? 2);
        // The title's and the subtitle's looks, each stated on the box around it for whatever it is (#1615): a
        // string or a bare Text is drawn as it always was, and a node of the developer's own keeps its own.
        content.Add(new Box(new BoxStyle
        {
            Foreground = slot?.TitleColor ?? theme.TextPrimary,
            Content = new ContentStyle
            {
                Role = TypeRole.BodyM,
                Type = new TypeStyle(slot?.TitleSize ?? 15, slot?.TitleLineHeight ?? 20,
                    slot?.TitleWeight ?? FontWeight.Medium, 0, TypeScaling.Linear(1, 1.3f)),
                MaxLines = 1,
            },
        }, Title));
        if (Subtitle is { } subtitle)
        {
            content.Add(new Box(new BoxStyle
            {
                Foreground = slot?.SubtitleColor ?? theme.TextSecondary,
                Content = new ContentStyle { Role = TypeRole.Caption, MaxLines = SubtitleLines >= 2 ? 2 : 1 },
            }, subtitle));
        }

        // As tall as the row's least height, so what it draws stands in the row's middle (B2, #3108).
        var row = new Row(gap: slot?.ItemGap ?? Space.S3)
        {
            Width = SizeValue.Fill,
            Height = SizeValue.Fill,
            Cross = CrossAlign.Center,
            Padding = EdgeInsets.Symmetric(slot?.ItemPaddingX ?? Space.S4, slot?.ItemPaddingY ?? Space.S2),
        };
        if (Leading is { } leading) row.Add(leading);
        row.Add(new Flexible(content));
        if (Trailing is { } trailing) row.Add(trailing);

        var body = new Box(new BoxStyle
        {
            Width = SizeValue.Fill,
            MinHeight = MinHeight(slot),
            Background = Selected ? theme.Colors(Variant.Primary).Subtle : null,
            // §10, pointer-only (both realizers keep it off touch): an interactive row washes under
            // the cursor. Every sibling row-like surface already did this — Menu, Table, DataTable,
            // Accordion — and a list was the one that did not.
            //
            // NOT on a selected row: its fill IS the state, and washing it to SurfaceSubtle would
            // erase the selection for exactly as long as the pointer sits on it.
            Hover = OnPressed is null || Selected
                ? null
                : new StyleDiff { Background = quietFill },
            // Pressed for the same rows and the same reason: a press that washed a selected row to
            // SurfaceSubtle erased the selection for as long as the finger stayed down (#616). A
            // disabled row shows none because its control is disabled.
            Pressed = OnPressed is null || Selected
                ? null
                : new StyleDiff { Background = quietFill },
        }, row);

        return OnPressed is null
            ? body
            : new Pressable(body, Disabled ? null : OnPressed,
                disabled: Disabled,
                // No Label: the row is named by the words of its title and its subtitle, as both targets name a
                // control that states none, and as Flutter's ListTile merges them (#1615).
                // Stated only when the row IS one: a plain list row that announced "not current"
                // for every entry would be noise on every list in the app.
                role: Selected ? PressableRole.Destination : PressableRole.Button,
                selected: Selected ? true : null);
    }
}

/// <summary>
/// The design system's List (spec B2): ListItems separated by leading-inset dividers — the LIST owns
/// its dividers (hand-placed Dividers between items fail review, spec A7), and insets each one to
/// where the row ABOVE starts its text, so a hairline never cuts across an icon.
/// <para>
/// v1 fences: recycling/virtualization joins the List engine work (this renders bounded item sets),
/// and a SELECTABLE list is still a row of individual tab stops rather than B2's one-stop listbox —
/// see <see cref="ListItem.Selected"/> for why that fence is where it is.
/// </para>
/// </summary>
public sealed class List : StatelessComponent
{
    public List(IReadOnlyList<ListItem> items, bool dividers = true, ListTheme? style = null)
    {
        Items = items;
        Dividers = dividers;
        Style = style;
    }

    public IReadOnlyList<ListItem> Items { get; init; }
    public bool Dividers { get; init; }

    /// <summary>
    /// This list's own style, member by member ahead of the theme's <see cref="IAppTheme.List"/> slot, for every row
    /// and divider it holds: a row's own <see cref="ListItem.Style"/> is laid over it in turn, so a row still wins.
    /// </summary>
    public ListTheme? Style { get; init; }

    public override VisualNode Build(ComponentContext context)
    {
        // The rows are the developer's components, each reading the List slot where it stands, so the list's
        // style reaches them as a theme for the subtree (docs/ELEMENT-TREE-PLAN.md §3.10): the slot with the
        // list's style laid over it. With none, the list builds no theme, and its tree is the plain one.
        var theme = Style is null
            ? context.Theme
            : context.Theme.With(list: ListTheme.Merge(context.Theme.List, Style));
        var column = new Column(gap: 0) { Width = SizeValue.Fill };
        for (var i = 0; i < Items.Count; i++)
        {
            column.Add(Items[i]);
            // The row ABOVE decides: the hairline continues that row's text edge.
            if (Dividers && i < Items.Count - 1)
                column.Add(new Divider(DividerInset.Leading) { LeadingInset = Items[i].ContentInset(theme) });
        }
        return Style is null ? column : new Theme(theme, column);
    }
}
