using System;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Components;

/// <summary>
/// The design system's Button (spec A12) — authored ONCE against the abstract vocabulary: a
/// <see cref="Pressable"/> wrapping a token-styled <see cref="Box"/> with a centered
/// <see cref="Row"/> around its <see cref="Child"/>. Realizes as DOM+CSS on web and Photon pixels on native from this single
/// definition. Renders in 2–3 draws exactly as the spec budgets.
///
/// v1 (pre-interaction-system): the PRESSED/FOCUSED visuals are framework interaction states — they
/// swap tokens on the realized tree (fill → Pressed, focus double-ring) when the gesture/focus system
/// lands; this component authors the rest state. Loading (spinner, frozen width) joins with the
/// animation slice.
/// </summary>
public sealed class Button : StatelessComponent
{
    /// <summary>Every knob is a constructor argument, which the factory mirrors (#2143).</summary>
    public Button(VisualNode child, Variant variant = Variant.Primary, SizeVariant size = SizeVariant.Medium,
        Action? onPressed = null, ButtonTheme? style = null, VisualNode? leading = null, bool disabled = false,
        bool expand = false, bool initialFocus = false, bool loading = false)
    {
        Child = child;
        Leading = leading;
        Variant = variant;
        Size = size;
        OnPressed = onPressed;
        Style = style;
        Disabled = disabled;
        Expand = expand;
        InitialFocus = initialFocus;
        Loading = loading;
    }

    /// <summary>
    /// What the button shows: its words, or a node of the developer's own (#1607). A <c>string</c> converts to a
    /// node, and a <see cref="Text"/> that names nothing is drawn in the button's label style, on one line, in the
    /// variant's colour. The button is named by the words inside it, on both targets.
    /// </summary>
    public VisualNode Child { get; init; }
    public Variant Variant { get; init; }
    public SizeVariant Size { get; init; }
    public Action? OnPressed { get; init; }

    /// <summary>
    /// This button's own style, member by member ahead of the theme's <see cref="IAppTheme.Button"/>
    /// slot: a member left null is the slot's, and one the slot leaves null is the default.
    /// </summary>
    public ButtonTheme? Style { get; init; }

    /// <summary>Disabled = the 38% opacity group over the resolved style (spec §01) + presses swallowed.</summary>
    public bool Disabled { get; }

    /// <summary>Fills the parent row instead of hugging the label (checkout CTAs, spec A12).</summary>
    public bool Expand { get; }

    /// <summary>When a focus trap opens around this button, the INITIAL focus lands here — §10's
    /// rule for a confirm dialog: the SAFE action takes it, so Enter on reflex cancels.</summary>
    public bool InitialFocus { get; }

    /// <summary>
    /// What leads the label (spec A12's icon and label form): <c>Icon(Icons.Plus)</c>, or a node of the developer's own
    /// (#2091). It is drawn in the row whose box states the button's icon size and the label's colour, so an
    /// <see cref="Icon"/> that names neither is drawn as the leading glyph always was, and one that names its own keeps
    /// it. A loading button shows its spinner here instead.
    /// </summary>
    public VisualNode? Leading { get; }

    /// <summary>
    /// WORK IN FLIGHT: a spinner takes the leading slot and presses are swallowed, while the LABEL
    /// stays put — a button that swaps its text for "Loading…" changes width mid-click and moves the
    /// thing the user is aiming at. The button reads disabled to assistive tech for the duration,
    /// which is the truth: it cannot be actioned. The 400ms spinner appear delay (spec B15) keeps a
    /// fast round-trip from flashing.
    /// </summary>
    public bool Loading { get; }

    public override VisualNode Build(ComponentContext context)
    {
        var theme = context.Theme;
        var colors = theme.Colors(Variant);
        // The button's own style over the theme's Button slot, then its control ladder, then the
        // component's own (§3.10): the ladder through ControlMetrics, which reads the button's own
        // rungs ahead of the theme's.
        var slot = ButtonTheme.Merge(theme.Button, Style);
        var ladder = slot?.Controls;
        var height = ControlMetrics.Height(context, Size, ladder);
        var padX = ControlMetrics.PaddingX(context, Size, ladder);
        var gap = ControlMetrics.Gap(context, Size, ladder);
        var labelSize = ControlMetrics.LabelSize(context, Size, ladder);
        var iconSize = ControlMetrics.Icon(context, Size, ladder);
        // Shape is theme-driven (Material overrides the ladder): XLarge rides Large, the rest Medium,
        // unless a slot names the button's radius.
        var radius = ControlMetrics.Radius(context, Size, ladder,
            theme.Shape(Size == SizeVariant.XLarge ? ShapeScale.Large : ShapeScale.Medium));

        // Link is an inline-text control: no fill ever, minimal padding (spec A12).
        if (Variant == Variant.Link) padX = slot?.LinkPaddingX ?? 6;
        ColorToken? fill = Variant is Variant.Outline or Variant.Ghost or Variant.Link ? null : colors.Base;
        var textColor = colors.OnBase;

        var borderWidth = Variant == Variant.Outline ? slot?.OutlineWidth ?? 1f : 0f;
        var borderColor = slot?.OutlineColor ?? theme.BorderStrong;
        var quietFill = slot?.QuietFill ?? theme.SurfaceSubtle;

        var inert = Disabled || Loading;
        if (inert)
        {
            var opacity = theme.DisabledOpacity;
            if (fill is { } filled) fill = filled.WithOpacity(opacity);
            textColor = textColor.WithOpacity(opacity);
            borderColor = borderColor.WithOpacity(opacity);
        }

        // The label's look comes from the spec's size table (13/15/16/17 · 600) — a system override, not
        // a free-form size (spec A8). Single line, ellipsis — never two lines (spec A12). The container
        // states it, with the colour, for whatever the child is (#1607): a string or a bare Text is drawn
        // as the label always was, and an Icon in it at the size the leading icon takes.
        var look = new ContentStyle
        {
            Role = TypeRole.Label,
            Type = TypeStyle.OfSize(labelSize, slot?.LabelWeight ?? FontWeight.SemiBold, slot?.LabelTracking ?? 0.1f),
            MaxLines = 1,
            IconSize = iconSize,
        };

        var content = new Row(gap: gap)
        {
            Height = SizeValue.Fill,
            Main = MainAlign.Center,
            Cross = CrossAlign.Center,
        };
        if (Loading) content.Add(new Spinner(iconSize, textColor));
        else if (Leading is { } leading) content.Add(leading);
        content.Add(Child);

        // Pressed (§01/A12): filled variants swap Base→Pressed on the same rrect; Outline/Ghost gain
        // a SurfaceSubtle fill while pressed. (Link's pressed TEXT swap joins with rich text.)
        ColorToken? pressedFill = Variant switch
        {
            Variant.Link => null,
            Variant.Outline or Variant.Ghost => quietFill,
            _ => colors.Pressed,
        };

        // Hover (§10, pointer-only — both realizers keep it off touch): filled variants sit on
        // the Base→Pressed midpoint, quiet ones on the fill Pressed already uses. Link's hover is
        // an underline, which joins when the style diff grows a text channel.
        ColorToken? hoverFill = Variant switch
        {
            Variant.Link => null,
            Variant.Outline or Variant.Ghost => quietFill,
            _ => colors.Hover,
        };

        var container = new Box(new BoxStyle
        {
            Height = height,
            Width = Expand ? SizeValue.Fill : SizeValue.Hug,
            MinWidth = slot?.MinWidth ?? Sizing.ButtonMinWidth,
            Padding = EdgeInsets.Symmetric(padX, 0),
            Background = fill,
            CornerRadius = new CornerRadii(radius),
            BorderWidth = borderWidth,
            BorderColor = borderColor,
            Foreground = textColor,
            Content = look,
            Hover = inert || hoverFill is null ? null : new StyleDiff { Background = hoverFill },
            Pressed = inert || pressedFill is null ? null : new StyleDiff { Background = pressedFill },
        }, content);

        return new Pressable(container, inert ? null : OnPressed,
            disabled: inert,
            // No Label: the button is named by the words of its child, as both targets name a control
            // that states none, so a child of the developer's own still names it (#1607).
            initialFocus: InitialFocus);
    }
}
