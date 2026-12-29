using System;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Components;

/// <summary>
/// A moment: the date and the time of day, as the two controls that already answer each half.
/// <para>
/// It COMPOSES rather than reimplements, and that is the whole design. A combined picker that
/// grew its own grid and its own list would be a third keyboard to get right and a third place
/// for the date arithmetic to drift; here the calendar's arrows and the list's options are the
/// ones already tested, and this owns exactly one thing — that the two halves make one value.
/// </para>
/// <para>
/// A moment needs both halves before it is a moment, so nothing is reported until both are in.
/// Picking a date first and a time second is the order people work in, and either can be
/// re-picked afterwards without losing the other.
/// </para>
/// </summary>
public sealed class DateTimePicker : StatefulComponent
{
    private DateOnly? _date;
    private TimeOnly? _time;

    public DateTimePicker(DateTime? selected = null, Action<DateTime>? onChanged = null,
        DateTime? min = null, DateTime? max = null, int stepMinutes = 30,
        VisualNode? dateTitle = null, VisualNode? timeTitle = null, InputTheme? style = null,
        CalendarTheme? calendarStyle = null, DayOfWeek? firstDayOfWeek = null, string? dateSemanticLabel = null,
        string? timeSemanticLabel = null, bool titleHidden = false, bool disabled = false,
        FocusNode? focusNode = null, bool autofocus = false)
    {
        Selected = selected;
        OnChanged = onChanged;
        Min = min;
        Max = max;
        StepMinutes = stepMinutes;
        DateTitle = dateTitle;
        TimeTitle = timeTitle;
        DateSemanticLabel = dateSemanticLabel;
        TimeSemanticLabel = timeSemanticLabel;
        Style = style;
        CalendarStyle = calendarStyle;
        FirstDayOfWeek = firstDayOfWeek;
        TitleHidden = titleHidden;
        Disabled = disabled;
        _focusNode = focusNode;
        _autofocus = autofocus;
        _date = selected is { } value ? DateOnly.FromDateTime(value) : null;
        _time = selected is { } moment ? TimeOnly.FromDateTime(moment) : null;
    }

    public DateTime? Selected { get; private set; }
    public Action<DateTime>? OnChanged { get; private set; }
    public DateTime? Min { get; private set; }
    public DateTime? Max { get; private set; }
    public int StepMinutes { get; private set; }
    /// <summary>What is drawn above the date, naming it through its part (<see cref="DatePicker.Title"/>).</summary>
    public VisualNode? DateTitle { get; private set; }

    /// <summary>What is drawn above the time, naming it through its part (<see cref="TimePicker.Title"/>).</summary>
    public VisualNode? TimeTitle { get; private set; }

    /// <summary>The date's name when it is not its title's words, never drawn (<see cref="DatePicker.SemanticLabel"/>).</summary>
    public string? DateSemanticLabel { get; private set; }

    /// <summary>The time's name, never drawn; null names it by the SDK's word for choosing a time
    /// (<see cref="TimePicker.SemanticLabel"/>).</summary>
    public string? TimeSemanticLabel { get; private set; }

    /// <summary>The look of both fields, handed to the <see cref="DatePicker"/> and the <see cref="TimePicker"/>.</summary>
    public InputTheme? Style { get; private set; }

    /// <summary>The look of the calendar's panel, handed to the <see cref="DatePicker"/>.</summary>
    public CalendarTheme? CalendarStyle { get; private set; }

    /// <summary>The day the calendar's weeks start on, or null for the culture's, handed to the
    /// <see cref="DatePicker"/>.</summary>
    public DayOfWeek? FirstDayOfWeek { get; private set; }

    /// <summary>Whether the picker takes no input, drawn as the theme draws a disabled field
    /// (<see cref="TextInput.Disabled"/>).</summary>
    public bool Disabled { get; private set; }

    /// <summary>The node of the <see cref="Focus"/> around the two fields (#1900), or null: a request puts the keyboard in
    /// the date, and the node has the focus while the date or the time does.</summary>
    private FocusNode? _focusNode;

    /// <summary>Whether the date takes the keyboard when the picker first appears.</summary>
    private bool _autofocus;

    /// <summary>Whether both titles are left out of the drawing for a form that lays its labels out itself; the
    /// date is then named by <see cref="DateSemanticLabel"/> and the time by <see cref="TimeSemanticLabel"/>
    /// (<see cref="TextInput.TitleHidden"/>).</summary>
    public bool TitleHidden { get; private set; }

    /// <summary>The moment this picker last reported, until its parent draws it again (#1780).</summary>
    private DateTime? _reported;

    public override void AdoptConfig(UiComponent next)
    {
        if (next is not DateTimePicker fresh) return;
        // Drawn again with no moment after it reported one, both halves empty while the page keeps the
        // moment (DatePicker says why this is said).
        if (_reported is { } said && fresh.Selected is null)
            DevelopmentNotices.Say($"A DateTimePicker reported {said:g} through onChanged and was drawn again with no moment, "
                + "so its fields emptied: a picker shows the moment it is handed. Hand it back the moment onChanged reports.");
        _reported = null;
        // NULL is a value the app can hand down, so the comparison includes it: a parent that
        // clears the moment is moving it as surely as one that changes it, and a picker still
        // showing yesterday's halves after a Clear button is the bug that reads as "it ignored me".
        var moved = fresh.Selected != Selected;
        Selected = fresh.Selected;
        OnChanged = fresh.OnChanged;
        Min = fresh.Min;
        Max = fresh.Max;
        StepMinutes = fresh.StepMinutes;
        DateTitle = fresh.DateTitle;
        TimeTitle = fresh.TimeTitle;
        DateSemanticLabel = fresh.DateSemanticLabel;
        TimeSemanticLabel = fresh.TimeSemanticLabel;
        Style = fresh.Style;
        CalendarStyle = fresh.CalendarStyle;
        FirstDayOfWeek = fresh.FirstDayOfWeek;
        Disabled = fresh.Disabled;
        TitleHidden = fresh.TitleHidden;
        _focusNode = fresh._focusNode;
        _autofocus = fresh._autofocus;
        // The app moved the moment, so both halves follow it — the same rule the Calendar keeps
        // for its view, and for the same reason: a control that ignores the value it was handed
        // looks broken long before anyone calls it wrong.
        if (moved)
        {
            _date = Selected is { } value ? DateOnly.FromDateTime(value) : null;
            _time = Selected is { } moment ? TimeOnly.FromDateTime(moment) : null;
        }
    }

    public override VisualNode Build(ComponentContext context)
    {
        var row = new Row(gap: Space.S3) { Cross = CrossAlign.Start, Width = SizeValue.Fill };
        // The halves share the row, so neither holds the least width a field states on its own.
        var half = InputTheme.Merge(new InputTheme { Rest = new FieldParts { Container = new PartStyle { MinWidth = 0 } } }, Style);
        row.Add(new Flexible(new DatePicker(_date, PickDate,
            Min is { } lower ? DateOnly.FromDateTime(lower) : null,
            Max is { } upper ? DateOnly.FromDateTime(upper) : null,
            DateTitle, half, CalendarStyle, FirstDayOfWeek, DateSemanticLabel,
            titleHidden: TitleHidden,
            disabled: Disabled)
        { Composed = true }));
        row.Add(new Flexible(new TimePicker(_time, PickTime, StepMinutes, title: TitleHidden ? null : TimeTitle,
            style: half, semanticLabel: TimeSemanticLabel,
            disabled: Disabled)
        { Composed = true }));
        return new Focus(row, _focusNode, _autofocus);
    }

    private void PickDate(DateOnly day)
    {
        SetState(() => _date = day);
        Report();
    }

    private void PickTime(TimeOnly time)
    {
        SetState(() => _time = time);
        Report();
    }

    /// <summary>Both halves, or nothing: half a moment is not a value an app can store.</summary>
    private void Report()
    {
        if (_date is not { } day || _time is not { } time) return;
        var moment = day.ToDateTime(time);
        // The bounds are on the MOMENT, not on its halves — 17 July is inside a range that ends at
        // 17 July 09:00 only until the time says otherwise, which is exactly the case a
        // date-only check would wave through.
        if (Min is { } min && moment < min) return;
        if (Max is { } max && moment > max) return;
        Selected = moment;
        if (OnChanged is not null) _reported = moment;
        OnChanged?.Invoke(moment);
    }
}
