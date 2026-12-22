using System;
using System.Collections.Generic;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Components;

/// <summary>
/// The design system's RadioGroup (spec B13), CONTROLLED: a group always has exactly one value —
/// selection moves, never clears. Radio = 22dp circle: 2dp BorderStrong; selected = 2dp Primary
/// ring + 10dp Primary dot (two rrect draws). Each row is a full-width target, min 44 tall,
/// gap 12. ONE Tab stop for the whole group — the <see cref="Adjustable"/> wrapper — and the
/// arrows walk the choice with wrap-around, exactly the native <c>&lt;input type=radio&gt;</c>
/// contract; each row is a <c>role="radio"</c> with its checked-ness stated, out of the tab
/// order, still pressable by pointer. v1 fences: the dot scale motion joins the animation
/// system; <c>aria-activedescendant</c> joins the shared id machinery.
/// </summary>
public sealed class RadioGroup : StatelessComponent
{
    public RadioGroup(IReadOnlyList<string> options, int selected, Action<int>? onChanged = null,
        VisualNode? title = null, Func<int, VisualNode>? optionBuilder = null, SelectionControlsTheme? style = null)
    {
        Options = options;
        Selected = selected;
        OnChanged = onChanged;
        Title = title;
        OptionBuilder = optionBuilder;
        Style = style;
    }

    /// <summary>The options' names: each one's accessible name, and what it shows when no
    /// <see cref="OptionBuilder"/> draws it.</summary>
    public IReadOnlyList<string> Options { get; init; }
    public int Selected { get; init; }
    public Action<int>? OnChanged { get; init; }

    /// <summary>
    /// The group's heading, drawn above the options: its words, or a node of the developer's own (#1607). A
    /// <c>string</c> converts to a node, and a <see cref="Text"/> that names nothing is drawn in
    /// <see cref="TypeRole.Caption"/> on one line, in the muted colour. It names the group, as a field's label names
    /// the field: the heading is the part beside the group (#1916).
    /// </summary>
    public VisualNode? Title { get; init; }

    public bool Disabled { get; init; }

    /// <summary>
    /// Draws what an option shows, by its index, beside the ring the group keeps: an icon and a line
    /// of help, a price beside the name. The option's name in <see cref="Options"/> stays its accessible
    /// name, and the content takes the option's colour where it names none. Null draws the name.
    /// </summary>
    public Func<int, VisualNode>? OptionBuilder { get; init; }

    /// <summary>
    /// This group's own style, member by member ahead of the theme's
    /// <see cref="IAppTheme.SelectionControls"/> slot: a member left null is the slot's, and one the slot
    /// leaves null is the default.
    /// </summary>
    public SelectionControlsTheme? Style { get; init; }

    public override VisualNode Build(ComponentContext context)
    {
        var theme = context.Theme;
        var primary = theme.Colors(Variant.Primary);
        // The group's own style over the theme's Selection slot, then the component's own (§3.10); the
        // ring and its dot vary by density alone.
        var slot = SelectionControlsTheme.Merge(theme.SelectionControls, Style);
        var side = ControlMetrics.AtDensity(slot?.RadioSize, context.Density)
            ?? ControlMetrics.AtDensity(slot?.Box, context.Density)
            ?? Sizing.SelectionBox(context.Density);
        var dot = ControlMetrics.AtDensity(slot?.RadioDot, context.Density) ?? Sizing.RadioDot(context.Density);

        var options = new Column(gap: Space.S1) { Width = SizeValue.Fill };
        for (var i = 0; i < Options.Count; i++)
        {
            var isSelected = i == Selected;
            var index = i;

            var circleContent = isSelected
                ? new Box(new BoxStyle
                {
                    Width = dot,
                    Height = dot,
                    Background = primary.Base,
                    CornerRadius = new CornerRadii(theme.Shape(ShapeScale.Full)),
                }).Centered()
                : null;

            var circle = new Box(new BoxStyle
            {
                Width = side,
                Height = side,
                CornerRadius = new CornerRadii(theme.Shape(ShapeScale.Full)),
                BorderWidth = slot?.BorderWidth ?? 2f,
                BorderColor = isSelected ? primary.Base : slot?.BorderColor ?? theme.BorderStrong,
            }, circleContent);

            var row = new Row(gap: slot?.LabelGap ?? Space.S3)
            {
                Cross = CrossAlign.Center,
                Width = SizeValue.Fill,
                Height = slot?.RadioRowHeight ?? 44,
            };
            row.Add(circle);
            var textColor = Disabled ? theme.TextMuted : theme.TextPrimary;
            // The builder draws the content and the group keeps the chrome: the ring, the row's target
            // and its name. The content takes the option's colour from the box around it.
            row.Add(OptionBuilder is { } build
                ? new Box(new BoxStyle { Foreground = textColor }, build(index))
                : new Text(Options[i], TypeRole.BodyM, textColor, maxLines: 1));

            // The selected row presses to nothing, exactly as a native radio does — and each row
            // states what it is: a radio, checked or not, outside the tab order (the group is
            // the Tab stop).
            options.Add(new Pressable(row,
                Disabled || OnChanged is null || isSelected ? null : () => OnChanged(index))
            {
                Disabled = Disabled,
                Label = Options[i],
                Role = PressableRole.Radio,
                Selected = isSelected,
            });
        }

        // The group is ONE Tab stop and the arrows move the choice, wrapping at the ends — the
        // native radio group contract, and the same mechanism the SegmentedControl rides.
        VisualNode group = options;
        var isGroup = false;
        if (!Disabled && OnChanged is { } changed && Options.Count > 0)
        {
            isGroup = true;
            var count = Options.Count;
            group = new Adjustable(options,
                direction => changed((Selected + direction + count) % count))
            {
                Role = AdjustableRole.Radiogroup,
                // No Label: the heading beside the group names it, through its part, on both targets (#1607).
            };
        }

        var column = new Column(gap: Space.S1) { Width = SizeValue.Fill };
        if (Title is { } title)
        {
            // The heading's look, which the box states for whatever the title is: a string or a bare Text is drawn
            // as the label always was.
            var look = new BoxStyle
            {
                Foreground = theme.TextMuted,
                Content = new ContentStyle { Role = TypeRole.Caption, MaxLines = 1 },
            };
            // The heading names the radio group through its part, and only a radio group: a disabled one, one nothing
            // changes or one with no options is none, and the part would reach the group around it as a second
            // heading. It is then drawn and read where it stands, as the text it always was.
            var heading = new Box(look, title);
            column.Add(isGroup ? new LabelPart(heading) : heading);
        }
        column.Add(group);
        return column;
    }
}
