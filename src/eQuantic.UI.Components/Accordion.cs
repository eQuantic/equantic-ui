using System.Collections.Generic;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Components;

/// <summary>One <see cref="Accordion"/> section: a title row and the content it expands to.</summary>
/// <param name="Title">What the section's header shows: its words, or a node of the developer's own (#1615), Flutter's
/// <c>ExpansionTile.title</c>. A <c>string</c> converts to a node, and a <see cref="Text"/> that names nothing is drawn
/// in the label role. The header is named by the words inside it, on both targets.</param>
public sealed record AccordionItem(VisualNode Title)
{
    public VisualNode? Content { get; init; }
}

/// <summary>
/// The design system's Accordion (wave 3b): stacked sections whose 48dp header rows toggle their
/// content — the chevron flips, open sections show on the line-height grid, hairline dividers
/// between sections (the List convention). Open state is INTERNAL (like Menu): single-open by
/// default, <see cref="Multiple"/> keeps independent sections.
/// v1 fences: height animation (expand rides the state-transition system later), controlled mode,
/// disabled sections.
/// </summary>
public sealed class Accordion : StatefulComponent
{
    private int _openSingle = -1;
    private readonly HashSet<int> _openMulti = new();

    public Accordion(IReadOnlyList<AccordionItem> items, int openIndex = -1, ListTheme? style = null)
    {
        Items = items;
        _openSingle = openIndex;
        Style = style;
    }

    public IReadOnlyList<AccordionItem> Items { get; private set; }
    /// <summary>Backed by a field, so <see cref="AdoptConfig"/> can carry it: this instance is kept
    /// across the parent's rebuilds, and an <c>init</c> accessor cannot be written from there.</summary>
    public bool Multiple { get => _multiple; init => _multiple = value; }
    private bool _multiple;

    /// <summary>
    /// This accordion's own style, member by member ahead of the theme's <see cref="IAppTheme.List"/> slot: a member
    /// left null is the slot's, and one the slot leaves null is the default. The dividers between its sections
    /// take it too.
    /// </summary>
    public ListTheme? Style { get; private set; }

    public override void AdoptConfig(UiComponent next)
    {
        if (next is not Accordion fresh) return;
        Items = fresh.Items;
        _multiple = fresh.Multiple;
        Style = fresh.Style;
    }

    private bool IsOpen(int index) => Multiple ? _openMulti.Contains(index) : _openSingle == index;

    private void Toggle(int index)
    {
        SetState(() =>
        {
            if (Multiple)
            {
                if (!_openMulti.Add(index)) _openMulti.Remove(index);
            }
            else
            {
                _openSingle = _openSingle == index ? -1 : index;
            }
        });
    }

    public override VisualNode Build(ComponentContext context)
    {
        var theme = context.Theme;
        // The accordion's own style over the theme's List slot (§3.10).
        var slot = ListTheme.Merge(theme.List, Style);
        var paddingX = slot?.SectionPaddingX ?? Space.S3;
        var column = new Column(gap: 0, width: SizeValue.Fill);

        for (var i = 0; i < Items.Count; i++)
        {
            var item = Items[i];
            var index = i;
            var open = IsOpen(i);

            var header = new Row(gap: slot?.HeaderGap ?? Space.S2,
                cross: CrossAlign.Center,
                width: SizeValue.Fill,
                height: SizeValue.Fill);
            // The header's look, stated on the box around the title for whatever it is (#1615).
            header.Add(new Box(new BoxStyle { Content = new ContentStyle { Role = TypeRole.Label } }, item.Title));
            header.Add(new Flexible(new Spacer()));
            header.Add(new Icon(open ? Icons.ChevronUp : Icons.ChevronDown, slot?.ChevronSize ?? IconSize.Sm,
                slot?.ChevronColor ?? theme.TextSecondary));

            column.Add(new Pressable(new Box(new BoxStyle
            {
                Height = slot?.HeaderHeight ?? Sizing.Height(SizeVariant.Large),
                Width = SizeValue.Fill,
                Padding = EdgeInsets.Symmetric(paddingX, 0),
                Hover = new StyleDiff { Background = slot?.QuietFill ?? theme.SurfaceSubtle },
            }, header), () => Toggle(index),
                // The chevron is paint; this is the answer a screen reader gets.
                expanded: open));

            if (open && item.Content is { } content)
            {
                column.Add(new Box(new BoxStyle
                {
                    Width = SizeValue.Fill,
                    Padding = new EdgeInsets(paddingX, 0, paddingX, slot?.SectionPaddingBottom ?? Space.S3),
                }, content));
            }

            if (i < Items.Count - 1) column.Add(new Divider(style: Style));
        }

        return column;
    }
}
