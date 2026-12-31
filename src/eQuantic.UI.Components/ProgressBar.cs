using System;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Components;

/// <summary>
/// The design system's ProgressBar (spec B14), filling the row's width. Its track, its indicator and
/// its stop, at each size, its anatomy and its sweep are the progress slot's
/// (<see cref="ProgressTheme"/>); the component writes no look of its own. Determinate fill realizes
/// as flex weights (round(value·1000) vs the remainder) — the same leftover-by-weight math on both
/// realizers, no percent sizing needed. <c>null</c> value = INDETERMINATE (spec: a 30% segment
/// sweeping -35%..105% of the track, on the slot's <see cref="ProgressTheme.Sweep"/>, transform-only
/// — LoopMotion inside a clipping track). STATEFUL for the B14 value-transition contract: the
/// positional reconciler retains the instance across the app's controlled re-renders, and
/// <see cref="AdoptConfig"/> compares each fresh value against the current one — forward changes
/// animate Base 200ms standard (web: a generated flex-grow transition; native joins with the
/// transition animator), REGRESSIONS SNAP (honesty over smoothness, spec B14).
/// </summary>
public sealed class ProgressBar : StatefulComponent
{
    /// <summary>Indeterminate sweep geometry (spec B14): the 30%-of-track segment sweeps fully
    /// across, off-screen left (-35%) to off-screen right (105%).</summary>
    private const float SweepFromX = -0.35f;
    private const float SweepToX = 1.05f;

    private bool _snapNext;

    public ProgressBar(float? value = null, Variant variant = Variant.Primary, ProgressTheme? style = null,
        SizeVariant? size = null)
    {
        Value = value;
        Variant = variant;
        Style = style;
        Size = size;
    }

    /// <summary>Progress 0..1 (clamped); <c>null</c> = indeterminate.</summary>
    public float? Value { get; private set; }

    public Variant Variant { get; private set; }

    /// <summary>
    /// This bar's own style, member by member ahead of the theme's <see cref="IAppTheme.Progress"/> slot:
    /// a member left null is the slot's, and one the slot leaves null is the default. Adopted with the
    /// rest of the configuration, since this instance is retained across its parent's builds.
    /// </summary>
    public ProgressTheme? Style { get; private set; }

    /// <summary>
    /// The bar's size (<see cref="ProgressTheme.BarSizes"/>); null takes the slot's
    /// <see cref="ProgressSizes.DefaultSize"/>, then the theme's <see cref="ControlsTheme.DefaultSize"/>,
    /// then <see cref="SizeVariant.Medium"/>.
    /// </summary>
    public SizeVariant? Size { get; private set; }

    /// <summary>
    /// What the progress is FOR, announced by assistive tech — "Uploading", "Storage used". Spec B14
    /// asks for role=progressbar, and a role with no name announces "progress bar" and nothing about
    /// which one, on a screen that may hold several.
    /// <para>
    /// Backed by a FIELD so <see cref="AdoptConfig"/> can copy it. This component is retained across
    /// the app's rebuilds, and <c>UiComponent.AdoptConfig</c>'s contract is to copy the fresh
    /// CONFIGURATION — constructor AND init props. An `init` accessor cannot be written from there,
    /// so a plain auto-property would silently keep the first parent build's value forever: the bar
    /// would go on announcing a name the screen has since changed.
    /// </para>
    /// </summary>
    public string Label { get => _label; init => _label = value; }

    /// <summary>
    /// The progress IN WORDS, when the ratio is not what a person would say — "3 of 7 files",
    /// "2 minutes left". Null announces the number against its range, which a reader renders as a
    /// percentage by itself and is right for a bare ratio.
    /// </summary>
    public string? ValueText { get => _valueText; init => _valueText = value; }

    private string _label = "";
    private string? _valueText;

    public override void AdoptConfig(UiComponent next)
    {
        if (next is not ProgressBar fresh) return;
        // Forward-only (spec B14): a lower incoming value marks the NEXT build to snap.
        _snapNext = fresh.Value is { } incoming && Value is { } current && incoming < current;
        Value = fresh.Value;
        Variant = fresh.Variant;
        Style = fresh.Style;
        // The rest of the configuration too, or a parent that renames the bar keeps announcing the
        // old name: this instance is RETAINED, so what Build reads is whatever was adopted here.
        _label = fresh.Label;
        _valueText = fresh.ValueText;
        Size = fresh.Size;
    }

    public override VisualNode Build(ComponentContext context)
    {
        var theme = context.Theme;
        // The bar's own style over the progress slot over the SDK's (docs/ELEMENT-TREE-PLAN.md §3.10), each
        // layer's parts and then its size's, which the merge of the three holds.
        var slot = ProgressTheme.Merge(ProgressTheme.Merge(ProgressTheme.Default, theme.Progress), Style)!;
        var size = Size ?? slot.BarSizes?.DefaultSize ?? theme.Controls?.DefaultSize ?? SizeVariant.Medium;
        var parts = ProgressParts.Merge(
            new ProgressParts { Track = slot.Track, Indicator = slot.Indicator, Stop = slot.Stop },
            slot.BarSizes?.Of(size))!;
        var trackLook = parts.Track ?? new PartStyle();
        var track = trackLook.ApplyTo(new BoxStyle { Width = SizeValue.Fill }, theme, Variant);
        // The indicator is as high as the track, unless its own look states a height.
        var indicator = (parts.Indicator ?? new PartStyle()).ApplyTo(new BoxStyle { Height = track.Height }, theme,
            Variant);

        if (Value is { } value)
        {
            var animate = !_snapNext;
            _snapNext = false;
            var clamped = Math.Clamp(value, 0f, 1f);
            var filledWeight = (int)MathF.Round(clamped * 1000);
            var remaining = slot.TrackExtent == ProgressTrack.Remaining;
            // A row holds a size, a fill and corners. A whole track whose look states more is a box around it.
            var boxed = !remaining
                && track with
                {
                    Width = SizeValue.Hug,
                    Height = SizeValue.Hug,
                    Background = null,
                    CornerRadius = CornerRadii.Zero,
                } != new BoxStyle();

            var row = new Row(gap: remaining ? slot.TrackGap ?? 0 : 0)
            {
                Width = boxed ? SizeValue.Fill : track.Width,
                Height = boxed ? SizeValue.Fill : track.Height,
                Background = boxed || remaining ? null : track.Background,
                CornerRadius = boxed || remaining ? CornerRadii.Zero : track.CornerRadius,
            };
            if (filledWeight > 0)
            {
                row.Add(new Flexible(new Box(indicator), filledWeight) { AnimateChanges = animate });
            }
            if (filledWeight < 1000)
            {
                // B14: the counterweight animates WITH the fill — constant denominator, so the
                // visible ratio glides instead of jumping when only one side moved.
                var rest = 1000 - filledWeight;
                if (remaining)
                {
                    // What remains of the track, its padding left to what it holds at the end of the bar.
                    row.Add(new Flexible(new Box(track with { Width = SizeValue.Hug, Padding = default }), rest)
                    {
                        AnimateChanges = animate,
                    });
                }
                else
                {
                    row.Add(new Spacer(rest) { AnimateChanges = animate });
                }
            }

            VisualNode bar = row;
            if (boxed) bar = new Box(track, row);
            if (parts.Stop is { } stop && !stop.StatesNothing())
                bar = WithStop(bar, stop.ApplyTo(new BoxStyle(), theme, Variant), track);

            // Spec B14: role=progressbar with the value it holds — the value the bar IS DRAWN FROM,
            // not the caller's, because an announcement that disagreed with the pixels would
            // describe a different control. That is `filledWeight`, NOT `clamped`: the weights
            // quantize to a thousandth, so 0.4504 paints 450/550 — the bar is at 0.45 and saying
            // 0.4504 is the same defect one decimal place further down. The range is 0..1 by this
            // component's own definition of Value, so it is stated rather than guessed at.
            return new Progress(bar)
            {
                Label = Label,
                Value = new RangeValue(filledWeight / 1000f, 0, 1),
                ValueText = ValueText,
            };
        }

        // Indeterminate: a full-width layer holds the 30% segment by flex weight; LoopMotion sweeps
        // the LAYER (own-width fractions == track fractions), and the track Box clips the overflow.
        // The track is whole under both anatomies: the segment moves by a transform, and a track cut
        // around it would need a second motion.
        var segment = new Row(gap: 0) { Width = SizeValue.Fill, Height = track.Height };
        segment.Add(new Flexible(new Box(indicator), 300));
        segment.Add(new Spacer(700));
        var sweep = slot.Sweep!.Value;

        // Indeterminate keeps the ROLE and carries no NUMBER — ARIA's own rule, and the honest one:
        // the bar is saying that something is happening, which is all it knows. It keeps its words.
        return new Progress(new Box(track with { Clip = true },
            new LoopMotion(segment, LoopEffect.SlideX, SweepFromX, SweepToX, sweep.DurationMs,
                sweep.Curve == Curve.Linear ? null : sweep.Curve)))
        {
            Label = Label,
            // THE WORDS SURVIVE THE MISSING NUMBER (#243). They used to ride inside the RangeValue,
            // so this branch — which has no RangeValue by definition — dropped them silently:
            // `new ProgressBar { Label = "Syncing", ValueText = "Estimating time remaining" }`
            // announced "Syncing" and nothing else, on BOTH realizers. That is the case where a
            // spoken description is most useful, because there is no number to fall back on.
            ValueText = ValueText,
        };
    }

    /// <summary>
    /// <paramref name="bar"/> with its stop at its end, inset by the track's padding. It lies over the whole bar rather
    /// than on what remains of the track, which may be shorter than the stop.
    /// </summary>
    private static VisualNode WithStop(VisualNode bar, BoxStyle stop, BoxStyle track)
    {
        var end = new Row(gap: 0)
        {
            Width = SizeValue.Fill,
            Height = track.Height,
            Main = MainAlign.End,
            Cross = CrossAlign.Center,
            Padding = track.Padding,
        };
        end.Add(new Box(stop));
        var stack = new Stack { Width = SizeValue.Fill };
        stack.Add(bar);
        stack.Add(new Positioned(end, top: 0, start: 0, end: 0));
        return stack;
    }
}
