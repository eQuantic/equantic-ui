using System;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Components;

/// <summary>
/// A bounded numeric field driven by two buttons (spec B14), CONTROLLED: the caller owns
/// <see cref="Value"/> and applies <see cref="OnChanged"/>. The frame is a control of
/// <see cref="Size"/> — height and label come from the theme's control ladder, so a Stepper
/// lines up with the TextInput beside it. The value reads in TABULAR figures: incrementing must not
/// make the row jiggle. An end of the range disables its button rather than clamping silently, so
/// the limit is visible before it is hit.
/// </summary>
public sealed class Stepper : StatelessComponent
{
    /// <summary>Every knob is a constructor argument, which the factory mirrors (#2144).</summary>
    public Stepper(int value, Action<int>? onChanged = null, SegmentedTheme? style = null, int min = int.MinValue,
        int max = int.MaxValue, int step = 1, SizeVariant? size = null, bool disabled = false,
        string suffix = "", string label = "")
    {
        Value = value;
        OnChanged = onChanged;
        Style = style;
        Min = min;
        Max = max;
        Step = step;
        Size = size;
        Disabled = disabled;
        Suffix = suffix;
        Label = label;
    }

    public int Value { get; init; }
    public Action<int>? OnChanged { get; init; }

    /// <summary>This control's own look, laid over the theme's <see cref="IAppTheme.Segmented"/> slot with
    /// <see cref="SegmentedTheme.Merge"/>: a member it sets wins, one it leaves null is the theme's.</summary>
    public SegmentedTheme? Style { get; init; }

    public int Min { get; }
    public int Max { get; }
    public int Step { get; }
    /// <summary>The control's size, or null for the theme's (<see cref="ControlsTheme.DefaultSize"/>), and
    /// <see cref="SizeVariant.Medium"/> where no theme states one.</summary>
    public SizeVariant? Size { get; }
    public bool Disabled { get; }

    /// <summary>Rendered after the number ("2 GB", "3×") — part of the value, not a separate label.</summary>
    public string Suffix { get; }

    /// <summary>Announced by the control; the number alone says nothing about what it counts.</summary>
    public string Label { get; }

    /// <summary>
    /// What a screen reader announces for one of the two buttons. With a Label it names the thing
    /// being stepped ("Increase quantity"); WITHOUT one it is the verb alone, because
    /// <c>$"Increase {Label}"</c> on an empty Label announces "Increase " — a trailing space, and
    /// a name that says what the button does to nothing in particular.
    /// </summary>
    private string Action(string verb) => Label.Length == 0 ? verb : $"{verb} {Label}";

    public override VisualNode Build(ComponentContext context)
    {
        var theme = context.Theme;
        // The instance's style over the theme's Segmented slot, over the SDK's own recipes (§3.10). The value's type and
        // the frame's corners are the size's look (#2570).
        var (slot, size, height, look) = ControlMetrics.Segmented(context, Size, Style);
        var parts = slot.Stepper ?? new StepperParts();
        var button = parts.Button ?? new PartStyle();
        // The glyphs and the value take what the size says of content, and the frame its box.
        var glyph = ControlMetrics.Sized(context, size, Style, static layer => layer.Stepper?.Button).IconSize ?? IconSize.Dense;
        var canDecrement = !Disabled && Value - Step >= Min;
        var canIncrement = !Disabled && Value + Step <= Max;

        var row = new Row(gap: 0) { Height = SizeValue.Fill, Cross = CrossAlign.Center };
        row.Add(Arm(theme, button, Icons.Minus, glyph, height, canDecrement,
            () => OnChanged?.Invoke(Value - Step), Action("Decrease")));

        // The value HUGS between the arms with a floor, rather than flexing: a Flexible here makes
        // the whole control greedy, and a Stepper next to a label ate the label's row.
        var reading = new Row(gap: 0)
        {
            Height = SizeValue.Fill,
            Main = MainAlign.Center,
            Cross = CrossAlign.Center,
        };
        var value = parts.Value ?? new PartStyle();
        var drawn = value.ApplyTo(new BoxStyle { MinWidth = height, Height = SizeValue.Fill }, theme, disabled: Disabled);
        var recolours = ControlMetrics.Recolours(drawn);
        reading.Add(new Text($"{Value}{Suffix}", TypeRole.Label, recolours ? null : drawn.Foreground, maxLines: 1)
        {
            Align = TextAlignment.Center,
            Tabular = true,
            StyleOverride = ControlMetrics.LabelType(context,
                ControlMetrics.Sized(context, size, Style, static layer => layer.Stepper?.Value), size),
        });
        row.Add(new Box(recolours ? drawn : drawn with { Foreground = null, Content = null }, reading));

        row.Add(Arm(theme, button, Icons.Plus, glyph, height, canIncrement,
            () => OnChanged?.Invoke(Value + Step), Action("Increase")));

        var container = ControlMetrics.Sized(context, size, Style, static layer => layer.Stepper?.Container);
        if (slot.Controls?.OutlineWidth?.Of(size) is { } wide) container = container.WithOutlineWidth(wide);
        var frame = container.ApplyTo(new BoxStyle
        {
            Width = SizeValue.Hug,
            Height = height,
            CornerRadius = ControlMetrics.Corners(context, look, size),
        }, theme, disabled: Disabled);
        return new Box(frame, row);
    }

    /// <summary>One end of the control: a square press target the full height of the frame.</summary>
    private static VisualNode Arm(IAppTheme theme, PartStyle look, Icons icon, float glyph, float height, bool enabled,
        Action onPressed, string label)
    {
        var drawn = look.ApplyTo(new BoxStyle { Width = height, Height = SizeValue.Fill }, theme, disabled: !enabled);
        var recolours = ControlMetrics.Recolours(drawn);
        var centered = new Row(gap: 0)
        {
            Width = SizeValue.Fill,
            Height = SizeValue.Fill,
            Main = MainAlign.Center,
            Cross = CrossAlign.Center,
        };
        centered.Add(new Icon(icon, glyph, recolours ? null : drawn.Foreground));

        var box = new Box(recolours ? drawn : drawn with { Foreground = null, Content = null }, centered);

        return new Pressable(box, enabled ? onPressed : null, disabled: !enabled, label: label);
    }
}
