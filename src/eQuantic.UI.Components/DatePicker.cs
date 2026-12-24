using System;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Components;

/// <summary>
/// A date, picked (design system C15). The <see cref="Calendar"/> in an anchored dialog panel,
/// behind a field that shows what is chosen — the pointer tier of the spec.
/// <para>
/// The TYPED row is not a fallback in the apologetic sense: it is the field itself, always
/// present, always the first thing Tab reaches. C15 requires it for keyboard and switch users and
/// says it stays required once the calendar ships, which is the right call for a second reason —
/// typing 17/07 is faster than paging a grid, and a date far from today (a birthday) is painful
/// any other way.
/// </para>
/// <para>
/// What the spec asks for and this does not do yet: range mode, and the year grid a title tap
/// opens. Both are the Calendar's to grow; this wrapper would not change shape for either.
/// </para>
/// </summary>
public sealed class DatePicker : StatefulComponent
{
    private bool _open;

    /// <summary>What the reader has TYPED, while they are typing it. Null means the field shows
    /// the selection instead — the two are separate because a half-typed date is not a date, and
    /// reformatting under the cursor is the thing every date field gets wrong.</summary>
    private string? _typing;

    /// <summary>The day this picker last reported through <see cref="OnChanged"/>, until its parent
    /// draws it again: what that drawing should hand back (#1780).</summary>
    private DateOnly? _reported;

    public DatePicker(DateOnly? selected = null, Action<DateOnly>? onChanged = null,
        DateOnly? min = null, DateOnly? max = null, VisualNode? title = null,
        InputTheme? style = null, CalendarTheme? calendarStyle = null, DayOfWeek? firstDayOfWeek = null,
        string? semanticLabel = null, bool titleHidden = false, bool disabled = false, FocusNode? focusNode = null,
        bool autofocus = false)
    {
        Selected = selected;
        OnChanged = onChanged;
        Min = min;
        Max = max;
        Title = title;
        SemanticLabel = semanticLabel;
        Style = style;
        CalendarStyle = calendarStyle;
        FirstDayOfWeek = firstDayOfWeek;
        TitleHidden = titleHidden;
        Disabled = disabled;
        FocusNode = focusNode;
        Autofocus = autofocus;
    }

    public DateOnly? Selected { get; private set; }
    public Action<DateOnly>? OnChanged { get; private set; }
    public DateOnly? Min { get; private set; }
    public DateOnly? Max { get; private set; }
    /// <summary>What is drawn above the field, naming it through its part: <see cref="TextInput.Title"/>.</summary>
    public VisualNode? Title { get; private set; }

    /// <summary>The field's name when it is not the title's words, never drawn: <see cref="TextInput.SemanticLabel"/>.</summary>
    public string? SemanticLabel { get; private set; }

    /// <summary>The field's own look, handed to the <see cref="TextInput"/> it draws.</summary>
    public InputTheme? Style { get; private set; }

    /// <summary>The look of the panel it opens and of the calendar in it, laid over the theme's
    /// <see cref="IAppTheme.Calendar"/> slot with <see cref="CalendarTheme.Merge"/>.</summary>
    public CalendarTheme? CalendarStyle { get; private set; }

    /// <summary>The day the calendar's weeks start on, or null for the culture's
    /// (<see cref="Calendar.FirstDayOfWeek"/>).</summary>
    public DayOfWeek? FirstDayOfWeek { get; private set; }

    /// <summary>Whether the picker takes no input, drawn as the theme draws a disabled field
    /// (<see cref="TextInput.Disabled"/>).</summary>
    public bool Disabled { get; private set; }

    /// <summary>The node that holds the field's focus, or null for one kept at the field's place:
    /// <see cref="TextInput.FocusNode"/>.</summary>
    public FocusNode? FocusNode { get; private set; }

    /// <summary>Whether the field takes the keyboard when it first appears: <see cref="TextInput.Autofocus"/>.</summary>
    public bool Autofocus { get; private set; }

    /// <summary>Whether the title is left out of the drawing for a form that lays its labels out itself; the
    /// field is then named by <see cref="SemanticLabel"/> (<see cref="TextInput.TitleHidden"/>).</summary>
    public bool TitleHidden { get; private set; }

    /// <summary>A half of a picker that says the notice for the whole (<see cref="DateTimePicker"/>), so
    /// this one says none: the halves only follow the whole, and the page made one mistake (#1780).</summary>
    internal bool Composed { get => _composed; init => _composed = value; }
    private bool _composed;

    public override void AdoptConfig(UiComponent next)
    {
        if (next is not DatePicker fresh) return;

        // A picker shows the date it is HANDED. Drawn again with none, after it reported one, its field
        // empties while the page keeps the day underneath: `new DatePicker(null, ChooseDay)` lived three
        // slices in an app before anyone saw it. Said in development, as React says it of a component
        // that turns uncontrolled. A page that keeps the day without drawing the picker again and then
        // clears it on purpose reads the same from here, and hears the notice too: the picker cannot
        // see the page's intent, only what it reported and what it is handed.
        if (_reported is { } said && fresh.Selected is null && !Composed)
            DevelopmentNotices.Say($"A DatePicker reported {said:d} through onChanged and was drawn again with no date, "
                + "so its field emptied: a picker shows the date it is handed. Hand it back the day onChanged reports.");
        _reported = null;

        // What the reader typed outlives a re-render — it has to, or a parent that rebuilds on
        // every keystroke erases the word being written. What it must NOT outlive is the app
        // moving the value somewhere else: the buffer wins in Build, so a stale one shows
        // yesterday's text over today's date.
        //
        // The test is whether the buffer still SAYS the incoming value, not whether the value
        // moved. Every parseable keystroke is reported, so the app hands most of them straight
        // back — and clearing on movement alone would reformat the field under the cursor,
        // turning "7/1" into "07/01/2026" mid-word.
        if (_typing is { } buffer && Parse(buffer) != fresh.Selected) _typing = null;

        Selected = fresh.Selected;
        OnChanged = fresh.OnChanged;
        Min = fresh.Min;
        Max = fresh.Max;
        Title = fresh.Title;
        SemanticLabel = fresh.SemanticLabel;
        Style = fresh.Style;
        CalendarStyle = fresh.CalendarStyle;
        FirstDayOfWeek = fresh.FirstDayOfWeek;
        Disabled = fresh.Disabled;
        FocusNode = fresh.FocusNode;
        Autofocus = fresh.Autofocus;
        TitleHidden = fresh.TitleHidden;
        _composed = fresh.Composed;
    }

    public override VisualNode Build(ComponentContext context)
    {
        var theme = context.Theme;
        var shown = _typing ?? (Selected is { } value ? Format(value) : "");

        // What the reader typed is either a date or it is not. Saying so under the field is the
        // whole reason the typed row can be trusted as the primary path rather than an escape.
        var invalid = _typing is { Length: > 0 } typed && Parse(typed) is null;

        // The instance's calendar style over the theme's Calendar slot, then the component's own (§3.10). The
        // calendar in the panel is handed the style and merges it over the theme's the same way.
        var slot = CalendarTheme.Merge(theme.Calendar, CalendarStyle);
        var panel = new Box(new BoxStyle
        {
            Background = slot?.PanelFill ?? theme.Surface,
            CornerRadius = new CornerRadii(slot?.PanelRadius ?? theme.Shape(ShapeScale.Medium)),
            BorderWidth = slot?.PanelBorderWidth ?? 1,
            BorderColor = slot?.PanelBorderColor ?? theme.Border,
            Elevation = slot?.PanelElevation ?? 2,
            Padding = EdgeInsets.All(slot?.PanelPadding ?? Space.S3),
        }, new Calendar(Selected, Pick, Min, Max, CalendarStyle, FirstDayOfWeek));

        // The opener is the ICON, and the field around it stays a field. Pressing the whole row
        // would be friendlier to a mouse, but on the web it makes a <button> that contains the
        // <input> — content HTML forbids, and browsers resolve by breaking the typing the C15
        // spec calls the required path for keyboard and switch users. So the calendar hangs off
        // a button of its own: the input is tabbed to and typed into, the button is tabbed to and
        // pressed, and the calendar opens from where the glyph already was.
        //
        // WHERE it opens depends on the window. From a medium window up, in a panel anchored under the
        // field. In a compact one, a phone's, in a sheet that rises from the bottom edge: a panel hung
        // under a field there covers the page around it and sits where a thumb reaches last, and the
        // sheet is the surface the platforms open a picker in at that size (#2020). The arms differ
        // only by the opener's surroundings, and the browser holds one of them once the page has
        // hydrated (#1783), so the calendar is never open twice.
        var opener = new AdaptiveNode(SheetOpener(theme, slot), medium: DockedOpener(theme, slot, panel));

        return new TextInput(shown, Type, Title,
            placeholder: SdkStrings.DateFormatHint,
            error: invalid ? SdkStrings.DateFormatHint : null,
            trailing: Disabled ? null : opener, style: Style, semanticLabel: SemanticLabel,
            disabled: Disabled, autofocus: Autofocus, focusNode: FocusNode)
        {
            TitleHidden = TitleHidden,
        };
    }

    /// <summary>The calendar glyph that opens and closes the calendar, in either arm.</summary>
    private Pressable OpenerGlyph(IAppTheme theme, CalendarTheme? slot) =>
        new(new Icon(Icons.Calendar, slot?.OpenerIconSize ?? IconSize.Dense, slot?.OpenerColor ?? theme.TextSecondary),
            Toggle)
        {
            Label = SdkStrings.ChooseDate,
            Expanded = _open,
        };

    /// <summary>A medium window and up: the calendar in a panel anchored under the end of the field.</summary>
    private VisualNode DockedOpener(IAppTheme theme, CalendarTheme? slot, VisualNode panel)
    {
        VisualNode opener = new Anchored(OpenerGlyph(theme, slot), panel,
            open: _open && !Disabled,
            onDismiss: Close,
            // Under the END of the field, where the opener is: hung from the opener's start, the calendar grew
            // past the field's end and out of the viewport at every width, on a field that spans its column (#1933).
            placement: AnchorPlacement.BottomEnd,
            // A DIALOG, not a listbox: the calendar owns its own keyboard, so focus moves INTO the
            // panel rather than being driven from the field the way a combobox drives its list.
            panelRole: AnchorPanelRole.Dialog);

        // Esc closes while the panel is up, and it wraps the OPENER because that is what the
        // panel's lifetime belongs to — putting it outside the field would also put a key
        // listener around an input for as long as the calendar is open. Around the opener whether
        // the panel is up or not, and enabled while it is, so opening moves nothing in the tree and
        // the keyboard focus stays where it was (#567).
        return new Shortcut(opener, KeyChord.Escape, Close, enabled: _open && !Disabled);
    }

    /// <summary>
    /// A compact window: the calendar in a <see cref="BottomSheet"/>, centred in its width. The sheet
    /// binds Esc and its scrim closes it, and its layer gives the focus back to the opener when it goes.
    /// The glyph stays first in the row whether the sheet is up or not, so opening it moves nothing the
    /// focus is on (#567).
    /// </summary>
    private VisualNode SheetOpener(IAppTheme theme, CalendarTheme? slot)
    {
        var opener = new Row(gap: 0);
        opener.Add(OpenerGlyph(theme, slot));
        if (!_open || Disabled) return opener;

        var centred = new Row(gap: 0) { Width = SizeValue.Fill, Main = MainAlign.Center };
        centred.Add(new Calendar(Selected, Pick, Min, Max, CalendarStyle, FirstDayOfWeek));
        // The calendar style's fill reaches the sheet as it reaches the panel; its radius, border, elevation and
        // padding shape the anchored panel, and the sheet keeps the theme's (IAppTheme.Modal).
        opener.Add(new BottomSheet(centred, Close, label: SdkStrings.ChooseDate) { Fill = slot?.PanelFill });
        return opener;
    }

    /// <summary>A day chosen in the grid: commit it, close, and let the field show it again.</summary>
    private void Pick(DateOnly day)
    {
        // Remembered only when someone hears it: a picker with no handler reported nothing.
        if (OnChanged is not null) _reported = day;
        OnChanged?.Invoke(day);
        SetState(() =>
        {
            _open = false;
            _typing = null;
        });
    }

    /// <summary>
    /// A keystroke in the field. It commits the moment what is there IS a date, so a reader who
    /// types the whole thing never has to press anything else.
    /// <para>
    /// That means INTERMEDIATE commits: typing 7/17/2026 passes through "7/1", which .NET parses
    /// as the 1st and this reports. The alternative is committing on blur or Enter, which asks
    /// for a second action on every date and is the thing the typed row exists to avoid. The
    /// values are transient and the last one is the one the reader meant — but an app that reacts
    /// EXPENSIVELY to a date (a query per change) should debounce, and that is worth knowing here
    /// rather than discovering in a network tab.
    /// </para></summary>
    private void Type(string text)
    {
        var parsed = Parse(text);
        if (parsed is { } day && InRange(day))
        {
            if (OnChanged is not null) _reported = day;
            OnChanged?.Invoke(day);
        }
        SetState(() => _typing = text);
    }

    private void Toggle() => SetState(() => _open = !_open);

    private void Close() => SetState(() => _open = false);

    private bool InRange(DateOnly day) =>
        (Min is not { } min || day >= min) && (Max is not { } max || day <= max);

    /// <summary>The date as the culture writes it — the short pattern, which is what the reader
    /// will type back. Written as an INTERPOLATION with a format: a compat type's `ToString("d")`
    /// reaches the runtime class's own `toString`, which takes no format, while a hole with a
    /// specifier reaches the formatter that knows the culture's patterns.</summary>
    private static string Format(DateOnly day) => $"{day:d}";

    /// <summary>What the reader typed, as a date, or null while it is not one yet. The culture's
    /// own short pattern decides — 07/17 is July in en-US and nothing at all in pt-BR, and
    /// guessing between them would silently pick the wrong month twelve times a year.</summary>
    private static DateOnly? Parse(string text) => DateOnly.TryParse(text, out var day) ? day : null;
}
