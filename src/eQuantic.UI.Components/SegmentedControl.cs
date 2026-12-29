using System;
using System.Collections.Generic;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Components;

/// <summary>
/// A single choice out of two to five, all of them VISIBLE (spec B9) — the difference from a Select,
/// which hides its options until asked. Use it when the options are short, fixed and worth comparing
/// at a glance ("All · Income · Expenses"); past five segments the labels stop fitting and the
/// control becomes a Select. CONTROLLED: the caller owns <see cref="SelectedIndex"/>.
/// <para>
/// Every look is its theme's (<see cref="SegmentedTheme"/>): a thumb raised over a track, joined
/// segments with their outer corners round, or connected buttons are values of one slot. A label that
/// does not fit does what the slot's <see cref="SegmentedTheme.Overflow"/> says. With
/// <see cref="Stretch"/> the segments share the width equally, so the selected one never resizes as the
/// choice moves.
/// </para>
/// </summary>
public sealed class SegmentedControl : StatelessComponent
{
    /// <summary>Every knob is a constructor argument, which the factory mirrors (#2143).</summary>
    public SegmentedControl(IReadOnlyList<string> segments, int selectedIndex,
        Action<int>? onChanged = null, SegmentedTheme? style = null, Func<int, VisualNode>? segmentBuilder = null,
        bool stretch = true, SizeVariant? size = null, bool disabled = false)
    {
        Segments = segments;
        SelectedIndex = selectedIndex;
        OnChanged = onChanged;
        Style = style;
        SegmentBuilder = segmentBuilder;
        Stretch = stretch;
        Size = size;
        Disabled = disabled;
    }

    public IReadOnlyList<string> Segments { get; init; }
    public int SelectedIndex { get; init; }
    public Action<int>? OnChanged { get; init; }

    /// <summary>This control's own look, laid over the theme's <see cref="IAppTheme.Segmented"/> slot with
    /// <see cref="SegmentedTheme.Merge"/>: a member it sets wins, one it leaves null is the theme's.</summary>
    public SegmentedTheme? Style { get; init; }

    /// <summary>
    /// Draws a segment's CONTENT, by its index in <see cref="Segments"/>. The control keeps the chrome (the
    /// segment, the track, the press, the selected mark), and the segment's text stays its accessible name. Null
    /// draws the text.
    /// </summary>
    public Func<int, VisualNode>? SegmentBuilder { get; init; }

    /// <summary>The control's size, or null for the theme's (<see cref="ControlsTheme.DefaultSize"/>), and
    /// <see cref="SizeVariant.Medium"/> where no theme states one.</summary>
    public SizeVariant? Size { get; }
    public bool Disabled { get; }

    /// <summary>Fills the available width; otherwise the control hugs its segments.</summary>
    public bool Stretch { get; }

    public override VisualNode Build(ComponentContext context)
    {
        var theme = context.Theme;
        // The instance's style over the theme's Segmented slot, over the SDK's own recipes (§3.10). The track's
        // corners are the size's look (#2570).
        var (slot, size, height, look) = ControlMetrics.Segmented(context, Size, Style);
        var overflow = slot.Overflow ?? SegmentedOverflow.Truncate;
        var trackLook = slot.Track ?? new PartStyle();
        var track = trackLook.ApplyTo(new BoxStyle
        {
            Width = Stretch ? SizeValue.Fill : SizeValue.Hug,
            // A hugging control is no wider than what holds it.
            MaxWidth = Stretch ? SizeValue.Hug : SizeValue.Fill,
            // Lines and broken labels grow the track; one line of cut labels is the control's height.
            Height = overflow == SegmentedOverflow.Truncate ? height : SizeValue.Hug,
            MinHeight = overflow == SegmentedOverflow.Truncate ? 0 : height,
            CornerRadius = ControlMetrics.Corners(context, look, size),
        }, theme, disabled: Disabled);
        var inner = height - track.Padding.Vertical;

        // A Hug track cannot distribute flex, so the inner row and the segments hug with it —
        // Fill inside Hug collapses to nothing, taking the whole control with it.
        var row = new Row(gap: slot.Gap ?? 0)
        {
            Width = Stretch ? SizeValue.Fill : SizeValue.Hug,
            Height = overflow == SegmentedOverflow.Truncate ? SizeValue.Fill : SizeValue.Hug,
            Cross = overflow == SegmentedOverflow.BreakLabel ? CrossAlign.Center : CrossAlign.Stretch,
            Wrap = overflow == SegmentedOverflow.Wrap,
            RunGap = slot.RunGap,
        };
        var resting = ControlMetrics.Sized(context, size, Style, static layer => layer.Segment);
        var outline = slot.Controls?.OutlineWidth?.Of(size);
        for (var i = 0; i < Segments.Count; i++)
        {
            var index = i;
            var selected = index == SelectedIndex;
            var part = SegmentLook(resting, slot, index, selected);
            if (outline is { } wide) part = part.WithOutlineWidth(wide);
            var segment = part.ApplyTo(new BoxStyle
            {
                Width = Stretch ? SizeValue.Fill : SizeValue.Hug,
                MaxWidth = Stretch ? SizeValue.Hug : SizeValue.Fill,
                Height = overflow == SegmentedOverflow.Truncate ? SizeValue.Fill
                    : overflow == SegmentedOverflow.Wrap ? inner : SizeValue.Hug,
                MinHeight = overflow == SegmentedOverflow.BreakLabel ? inner : 0,
                // A segment that shares the width of one line of cut labels keeps no padding of its own.
                Padding = Stretch && overflow == SegmentedOverflow.Truncate
                    ? default
                    : EdgeInsets.Symmetric(ControlMetrics.PaddingX(context, size, slot.Controls), 0),
                CornerRadius = track.CornerRadius.Deflate(track.Padding.Start),
            }, theme, disabled: Disabled);

            var mark = slot.SelectedGlyph is { } glyph ? Mark(theme, slot.SelectedMark, glyph, selected,
                ControlMetrics.Gap(context, size, slot.Controls)) : null;
            var content = Content(context, segment, part, size, index, overflow, inner - segment.Padding.Vertical, mark);

            var press = new Pressable(new Box(segment, content), Disabled || selected ? null : () => OnChanged?.Invoke(index),
                disabled: Disabled,
                label: Segments[index],
                role: PressableRole.Radio,
                selected: selected);

            // Wrapped segments start from their labels and share what their line has left. A hugging segment takes no
            // share, and gives width back where its line has too little.
            row.Add(new Flexible(press, Stretch ? 1 : 0, keepsContent: overflow == SegmentedOverflow.Wrap));
        }

        var drawn = new Box(track, row);

        // ONE Tab stop for the whole control, arrows move the choice and WRAP at the ends — the
        // native <input type=radio> group is the twin, and it wraps. (A Menu doesn't: its twin,
        // the platform menu, stops at the edges.)
        if (Disabled || OnChanged is null || Segments.Count == 0) return drawn;
        var count = Segments.Count;
        return new Adjustable(drawn,
            direction => OnChanged.Invoke((SelectedIndex + direction + count) % count),
            role: AdjustableRole.Radiogroup);
    }

    /// <summary>A segment's look, in the slot's order: <see cref="SegmentedTheme.Segment"/> and the look of its size
    /// (<paramref name="resting"/>), its place, then <see cref="SegmentedTheme.Selected"/>.</summary>
    private PartStyle SegmentLook(PartStyle resting, SegmentedTheme slot, int index, bool selected)
    {
        var place = Segments.Count == 1 ? slot.Only
            : index == 0 ? slot.First
            : index == Segments.Count - 1 ? slot.Last
            : null;
        var part = PartStyle.Merge(resting, place);
        if (selected) part = PartStyle.Merge(part, slot.Selected);
        return part!;
    }

    /// <summary>The developer's content, when they drew it; the segment's text otherwise, in the ink and the type the
    /// segment's look resolved.</summary>
    private VisualNode Content(ComponentContext context, BoxStyle segment, PartStyle part, SizeVariant size, int index,
        SegmentedOverflow overflow, float room, VisualNode? mark)
    {
        // Centring needs slack, and only a filling segment has any — a hugging segment centres
        // its label by construction, through its own symmetric padding.
        var label = new Row(gap: 0)
        {
            Width = Stretch ? SizeValue.Fill : SizeValue.Hug,
            Height = overflow == SegmentedOverflow.BreakLabel ? SizeValue.Hug : SizeValue.Fill,
            Main = MainAlign.Center,
            Cross = CrossAlign.Center,
        };
        // A label that breaks grows its segment, and is centred in what room the segment keeps at least.
        if (overflow == SegmentedOverflow.BreakLabel) label.Add(new Box(new BoxStyle { Width = 0, Height = room }));
        if (mark is not null) label.Add(mark);
        if (SegmentBuilder is { } builder)
        {
            label.Add(builder(index));
            return label;
        }

        // A state that recolours the segment recolours its text too, which an ink named here would not let it do.
        label.Add(new Text(Segments[index], TypeRole.Label, ControlMetrics.Recolours(segment) ? null : segment.Foreground,
            maxLines: overflow == SegmentedOverflow.BreakLabel ? null : 1,
            align: overflow == SegmentedOverflow.BreakLabel ? TextAlignment.Start : null,
            // The text changes its ink as the segment changes its colours; the segment's other channels are its box's.
            transition: segment.Transition is { } change ? change with { Channels = change.Channels & StyleChannels.Colors } : null)
        {
            StyleOverride = ControlMetrics.LabelType(context, part, size),
        });
        return label;
    }

    /// <summary>The mark before a segment's content: a box every segment holds, nothing wide until its segment is the
    /// selected one, so the content is centred alone or with its mark and the width glides where the look says.</summary>
    private static VisualNode Mark(IAppTheme theme, PartStyle? look, IconGlyph glyph, bool selected, float gap)
    {
        var applied = (look ?? new PartStyle()).ApplyTo(new BoxStyle(), theme);
        var size = applied.Content?.IconSize ?? IconSize.Dense;
        return new Box(new BoxStyle
        {
            // The glyph and its gap to the content: the look's end padding, else the size's gap between a glyph and a label.
            Width = selected ? size + (look?.Padding?.End ?? gap) : 0,
            Height = size,
            Clip = true,
            Transition = applied.Transition,
        }, new Icon(glyph, size, applied.Foreground));
    }
}
