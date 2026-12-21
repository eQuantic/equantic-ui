using System;
using System.Collections.Generic;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Components;

/// <summary>
/// A time of day, picked from a LIST. No grid: an hour board would be a two-dimensional answer to
/// a one-dimensional question, and the survey behind this track said so before a line was written
/// — a time is a sequence, and a sequence is what the vocabulary already had.
/// <para>
/// The step is the app's, because it is a product decision and not a detail: a booking form wants
/// 30 minutes, an alarm wants 1, and offering 1440 options to someone choosing a meeting slot is
/// the same mistake as offering 24.
/// </para>
/// </summary>
public sealed class TimePicker : StatefulComponent
{
    private bool _open;
    private int _highlight;

    public TimePicker(TimeOnly? selected = null, Action<TimeOnly>? onChanged = null,
        int stepMinutes = 30, TimeOnly? min = null, TimeOnly? max = null, VisualNode? title = null,
        InputTheme? style = null, string? semanticLabel = null)
    {
        Selected = selected;
        OnChanged = onChanged;
        StepMinutes = Step(stepMinutes);
        Min = min;
        Max = max;
        Title = title;
        SemanticLabel = semanticLabel;
        Style = style;
    }

    public TimeOnly? Selected { get; private set; }
    public Action<TimeOnly>? OnChanged { get; private set; }
    public int StepMinutes { get; private set; }
    public TimeOnly? Min { get; private set; }
    public TimeOnly? Max { get; private set; }
    /// <summary>
    /// What is drawn above the picker, in the label role and the secondary colour when it names neither, as a
    /// field's title is (<see cref="TextInput.Title"/>), and what names the picker's combobox through its part (#2061).
    /// </summary>
    public VisualNode? Title { get; private set; }

    /// <summary>The picker's name when it is not the title's words, never drawn; with neither, the SDK's word for
    /// choosing a time names it.</summary>
    public string? SemanticLabel { get; private set; }

    /// <summary>This picker's own look, laid over the theme's <see cref="IAppTheme.Input"/> slot with
    /// <see cref="InputTheme.Merge"/>: a member it sets wins, one it leaves null is the theme's.</summary>
    public InputTheme? Style { get; private set; }

    /// <summary>Backed by a field, so <see cref="AdoptConfig"/> can carry it: this instance is kept
    /// across the parent's rebuilds, and an <c>init</c> accessor cannot be written from there.</summary>
    public bool Disabled { get => _disabled; init => _disabled = value; }
    private bool _disabled;

    /// <summary>The time this picker last reported, until its parent draws it again (#1780).</summary>
    private TimeOnly? _reported;

    /// <summary>A half of a picker that says the notice for the whole (<see cref="DateTimePicker"/>), so
    /// this one says none: the halves only follow the whole, and the page made one mistake (#1780).</summary>
    internal bool Composed { get => _composed; init => _composed = value; }
    private bool _composed;

    public override void AdoptConfig(UiComponent next)
    {
        if (next is not TimePicker fresh) return;
        // Drawn again with no time after it reported one, it shows none while the page keeps the time
        // (DatePicker says why this is said).
        if (_reported is { } said && fresh.Selected is null && !Composed)
            DevelopmentNotices.Say($"A TimePicker reported {said:t} through onChanged and was drawn again with no time, "
                + "so its field emptied: a picker shows the time it is handed. Hand it back the time onChanged reports.");
        _reported = null;
        Selected = fresh.Selected;
        OnChanged = fresh.OnChanged;
        StepMinutes = Step(fresh.StepMinutes);
        Min = fresh.Min;
        Max = fresh.Max;
        Title = fresh.Title;
        SemanticLabel = fresh.SemanticLabel;
        Style = fresh.Style;
        _disabled = fresh.Disabled;
        _composed = fresh.Composed;
    }

    /// <summary>The step both doors agree on — the constructor's and the adopt's. A step under a
    /// minute is not a step: the slot walk would stand still, and the guard that stops it from
    /// standing still forever would leave the list holding one option.</summary>
    private static int Step(int minutes) => minutes < 1 ? 1 : minutes;

    public override VisualNode Build(ComponentContext context)
    {
        var named = !string.IsNullOrWhiteSpace(SemanticLabel);
        var title = TextInput.Drawn(Title);
        var theme = context.Theme;
        // The instance's style over the theme's Input slot, then its control ladder, then the component's own (§3.10): the field
        // and each row of its panel share the padding and the gap, and a row is the field's height
        // unless the slot names its own.
        var input = InputTheme.Merge(theme.Input, Style);
        var height = ControlMetrics.Height(context, SizeVariant.Medium, input?.Controls);
        var paddingX = input?.PickerPaddingX ?? Space.S3;
        var gap = input?.PickerGap ?? Space.S2;
        var radius = input?.Radius ?? theme.Shape(ShapeScale.Medium);
        var borderWidth = input?.BorderWidth ?? 1;
        var rowHeight = input?.PanelRowHeight ?? height;
        // A closed panel is never realized — the web target returns before it, and the native one
        // does not paint it — so the rows are built only when they will be seen. At a one-minute
        // step that is 1440 rows, each with its own closure, skipped on every render until the
        // field is pressed.
        var open = _open && !Disabled;
        var times = open ? Slots() : [];
        // The highlight as the LIST can honour it. Two ways it drifts out of range: a range with
        // nothing in it (Min past Max) offers no slots at all, and an app that narrows the range
        // or widens the step while the panel is up can leave the index past the end. Either way
        // the trigger would name an option that does not exist, and an aria-activedescendant
        // pointing at nothing is worse for a screen reader than none at all.
        var highlight = times.Count > 0 ? Math.Min(_highlight, times.Count - 1) : -1;

        var field = new Row(gap: gap) { Cross = CrossAlign.Center, Width = SizeValue.Fill, Height = SizeValue.Fill };
        field.Add(new Icon(Icons.Clock, input?.IconSize ?? IconSize.Dense, theme.TextMuted));
        field.Add(new Text(Selected is { } value ? Format(value) : SdkStrings.ChooseTime,
            TypeRole.BodyM, Selected is null ? theme.TextMuted : theme.TextPrimary, maxLines: 1));
        field.Add(new Flexible(new Spacer()));
        field.Add(new Icon(Icons.ChevronDown, IconSize.Sm, theme.TextSecondary));

        var box = new Box(new BoxStyle
        {
            Height = height,
            Width = SizeValue.Fill,
            Padding = EdgeInsets.Symmetric(paddingX, 0),
            Background = input?.Fill ?? theme.Surface,
            CornerRadius = new CornerRadii(radius),
            BorderWidth = borderWidth,
            BorderColor = input?.BorderColor ?? theme.BorderStrong,
            Opacity = Disabled ? theme.DisabledOpacity : null,
            Hover = Disabled ? null : new StyleDiff { BorderColor = theme.Colors(Variant.Primary).Base },
        }, field);

        var list = new Column(gap: 0) { Width = SizeValue.Fill };
        for (var i = 0; i < times.Count; i++)
        {
            var slot = times[i];
            var picked = Selected == slot;
            // The keyboard's row wears the hover coat — one visual language for "you are here",
            // whichever hand is steering. Same rule the Select keeps.
            var highlighted = i == highlight;
            var row = new Row(gap: gap) { Cross = CrossAlign.Center, Width = SizeValue.Fill, Height = SizeValue.Fill };
            row.Add(new Text(Format(slot), TypeRole.BodyM,
                picked ? theme.Colors(Variant.Primary).OnSubtle : theme.TextPrimary, maxLines: 1));

            list.Add(new Pressable(new Box(new BoxStyle
            {
                Height = rowHeight,
                Padding = EdgeInsets.Symmetric(paddingX, 0),
                Width = SizeValue.Fill,
                Background = picked ? theme.Colors(Variant.Primary).Subtle
                    : highlighted ? theme.SurfaceSubtle : null,
                Hover = picked ? null : new StyleDiff { Background = theme.SurfaceSubtle },
            }, row), () => Pick(slot))
            {
                // One of a list, PICKED — the same word a Select's rows use, because this is one.
                Role = PressableRole.Option,
                Selected = picked,
            });
        }

        var panel = new Box(new BoxStyle
        {
            Background = theme.Surface,
            CornerRadius = new CornerRadii(radius),
            BorderWidth = borderWidth,
            BorderColor = input?.PanelBorderColor ?? theme.Border,
            Elevation = input?.PanelElevation ?? 2,
            Padding = EdgeInsets.Symmetric(0, Space.S1),
            // A day of half-hours is 48 rows; the panel scrolls rather than growing past the page.
            Height = SizeValue.Fixed(PanelHeight),
            Clip = true,
        }, new ScrollView(list));

        VisualNode picker = new Anchored(
            // Disabled, still the combobox, saying so, as the Select's field is.
            new Pressable(box, Disabled ? null : Toggle)
            {
                Disabled = Disabled,
                // Its semantic label names it, or else its drawn title through its part, or else the SDK's word (#2061).
                Label = named ? SemanticLabel : title is null ? SdkStrings.ChooseTime : null,
                Expanded = _open && !Disabled,
            },
            panel,
            open: open,
            onDismiss: Close,
            matchAnchorWidth: true,
            panelRole: AnchorPanelRole.Listbox,
            // The half of the combobox pattern a painted highlight cannot supply: the options are
            // reachable by pointer only until the trigger SAYS which one the keyboard is on.
            activeIndex: open ? highlight : -1);

        // The keyboard, exactly while the panel is up — a closed picker owns no keys at all.
        // Without this a keyboard user could open the list and then not move in it: the rows are
        // tabindex=-1 by the listbox pattern, which is the whole reason the highlight travels on
        // aria-activedescendant instead. The chords stay around the tree whether the panel is up or
        // not, enabled while it is, so opening moves nothing in it and the focus stays on the
        // trigger (#567).
        var moving = open && highlight >= 0;
        picker = new Shortcut(picker, KeyChord.Escape, Close, enabled: open);
        picker = new Shortcut(picker, KeyChord.ArrowDown,
            () => SetState(() => _highlight = Math.Min(times.Count - 1, highlight + 1)), enabled: moving);
        picker = new Shortcut(picker, KeyChord.ArrowUp,
            () => SetState(() => _highlight = Math.Max(0, highlight - 1)), enabled: moving);
        picker = new Shortcut(picker, KeyChord.Enter, () => Pick(times[highlight]), enabled: moving);
        if (title is null) return picker;

        // The title above the picker, in a field's look and at a field's gap, naming the combobox through its part as a
        // field's title names its entry, the two in one column, unless a semantic label names it (#2061).
        var column = new Column(gap: 0) { Width = SizeValue.Fill };
        var drawn = new Box(new BoxStyle
        {
            Foreground = theme.TextSecondary,
            Content = new ContentStyle { Role = input?.LabelRole ?? TypeRole.Label },
            Padding = new EdgeInsets(0, 0, 0, input?.LabelGap ?? 6),
        }, title);
        column.Add(named ? drawn : new LabelPart(drawn));
        column.Add(picker);
        return column;
    }

    /// <summary>Every slot the step lands on, inside the allowed span.</summary>
    private IReadOnlyList<TimeOnly> Slots()
    {
        var slots = new List<TimeOnly>();
        var first = Min ?? new TimeOnly(0, 0);
        var last = Max ?? new TimeOnly(23, 59);
        for (var at = first; at <= last; at = at.AddMinutes(StepMinutes))
        {
            slots.Add(at);
            // The last step of a day wraps to 00:00, which would loop forever.
            if (at.AddMinutes(StepMinutes) <= at) break;
        }
        return slots;
    }

    private void Pick(TimeOnly time)
    {
        if (OnChanged is not null) _reported = time;
        OnChanged?.Invoke(time);
        SetState(() => _open = false);
    }

    private void Toggle() => SetState(() =>
    {
        _open = !_open;
        // The keyboard starts where the VALUE is: Enter straight away re-commits the current time,
        // and the list opens scrolled to it rather than to midnight.
        if (_open) _highlight = Selected is { } value ? SlotOf(value) : 0;
    });

    /// <summary>Where a time sits among the slots, or the first one when it is not one of them —
    /// a step the app narrowed can leave the current value off the list it now offers.</summary>
    private int SlotOf(TimeOnly value)
    {
        var times = Slots();
        for (var i = 0; i < times.Count; i++)
        {
            if (times[i] == value) return i;
        }
        return 0;
    }

    private void Close() => SetState(() => _open = false);

    /// <summary>The time as the culture writes a short one — 14:30 or 2:30 PM, never both. An
    /// interpolation with a specifier, for the reason DatePicker.Format gives.</summary>
    private static string Format(TimeOnly time) => $"{time:t}";

    private const float PanelHeight = 260;
}
