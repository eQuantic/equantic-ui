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
/// The selected segment is a raised thumb over a recessed track — the same Surface/SurfaceSubtle
/// pairing a Card uses, so selection reads as elevation rather than as a colour the user must learn.
/// Segments share the width equally, so the thumb never resizes as the choice moves.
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
    /// thumb, the track, the press), and the segment's text stays its accessible name. Null draws the text.
    /// </summary>
    public Func<int, VisualNode>? SegmentBuilder { get; init; }

    /// <summary>The control's size, or null for the theme's (<see cref="ControlsTheme.DefaultSize"/>), and
    /// <see cref="SizeVariant.Medium"/> where no theme states one.</summary>
    public SizeVariant? Size { get; }
    public bool Disabled { get; }

    /// <summary>Fills the available width; otherwise the control hugs its widest segment.</summary>
    public bool Stretch { get; }

    public override VisualNode Build(ComponentContext context)
    {
        var theme = context.Theme;
        // The instance's style over the theme's Segmented slot, then its control ladder, then the component's own (§3.10).
        // The segment's label and the track's corners are the size's look (#2570).
        var (slot, size, height, look) = ControlMetrics.Segmented(context, Size, Style);
        var inset = theme.Spacing.Resolve(slot?.Inset ?? 3f);   // the track's lip around the thumb
        var trackCorners = ControlMetrics.Corners(context, look, size);
        var labelType = ControlMetrics.LabelType(context, look, size);

        // A Hug track cannot distribute flex, so the inner row and the segments hug with it —
        // Fill inside Hug collapses to nothing, taking the whole control with it.
        var row = new Row(gap: 0)
        {
            Width = Stretch ? SizeValue.Fill : SizeValue.Hug,
            Height = SizeValue.Fill,
            Cross = CrossAlign.Stretch,
        };
        for (var i = 0; i < Segments.Count; i++)
        {
            var index = i;
            var selected = index == SelectedIndex;

            // Centring needs slack, and only a filling segment has any — a hugging segment centres
            // its label by construction, through its own symmetric padding.
            var label = new Row(gap: 0)
            {
                Width = Stretch ? SizeValue.Fill : SizeValue.Hug,
                Height = SizeValue.Fill,
                Main = MainAlign.Center,
                Cross = CrossAlign.Center,
            };
            // The developer's content, when they drew it; the segment's text otherwise.
            if (SegmentBuilder is { } builder)
                label.Add(builder(index));
            else
                label.Add(new Text(Segments[index], TypeRole.Label,
                    selected ? theme.TextPrimary : theme.TextSecondary, maxLines: 1,
                    transition: TransitionSpec.Of(StyleChannels.Colors, Motion.Press))
                {
                    StyleOverride = labelType,
                });

            var segment = new Box(new BoxStyle
            {
                Width = Stretch ? SizeValue.Fill : SizeValue.Hug,
                Height = SizeValue.Fill,
                Padding = Stretch ? default : EdgeInsets.Symmetric(ControlMetrics.PaddingX(context, size, slot?.Controls), 0),
                Background = selected ? slot?.ThumbFill ?? theme.Surface : null,
                // The colour the segment's text takes, handed to a builder's content that names none.
                Foreground = selected ? theme.TextPrimary : theme.TextSecondary,
                CornerRadius = trackCorners.Deflate(inset),
                Elevation = selected ? slot?.ThumbElevation ?? 1 : 0,
                Transition = TransitionSpec.Of(StyleChannels.Colors | StyleChannels.Shadow, Motion.Press),
            }, label);

            var press = new Pressable(segment, Disabled || selected ? null : () => OnChanged?.Invoke(index),
                disabled: Disabled,
                label: Segments[index],
                role: PressableRole.Radio,
                selected: selected);

            row.Add(Stretch ? new Flexible(press, 1) : press);
        }

        var track = new Box(new BoxStyle
        {
            Width = Stretch ? SizeValue.Fill : SizeValue.Hug,
            Height = height,
            Padding = EdgeInsets.All(inset),
            Background = slot?.TrackFill ?? theme.SurfaceSubtle,
            CornerRadius = trackCorners,
            Border = new Border(slot?.TrackBorderWidth ?? 0f, slot?.TrackBorderColor ?? theme.BorderStrong),
            Opacity = Disabled ? theme.DisabledOpacity : 1f,
        }, row);

        // ONE Tab stop for the whole control, arrows move the choice and WRAP at the ends — the
        // native <input type=radio> group is the twin, and it wraps. (A Menu doesn't: its twin,
        // the platform menu, stops at the edges.)
        if (Disabled || OnChanged is null || Segments.Count == 0) return track;
        var count = Segments.Count;
        return new Adjustable(track,
            direction => OnChanged.Invoke((SelectedIndex + direction + count) % count),
            role: AdjustableRole.Radiogroup);
    }
}
