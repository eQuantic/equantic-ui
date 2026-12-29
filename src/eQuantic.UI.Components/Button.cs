using System;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Components;

/// <summary>
/// The design system's Button (spec A12) — authored ONCE against the abstract vocabulary: a
/// <see cref="Pressable"/> wrapping a token-styled <see cref="Box"/> with a centered
/// <see cref="Row"/> around its <see cref="Child"/>. Realizes as DOM+CSS on web and Photon pixels on native from this single
/// definition. Renders in 2–3 draws exactly as the spec budgets.
///
/// The kind a button is (filled, tonal, outlined, quiet, a link) is data: the recipe its slot states for its
/// <see cref="Variant"/> (<see cref="ButtonTheme.Container"/>, <see cref="ButtonTheme.Default"/>), and the button decides
/// nothing by the variant itself. What it builds is the anatomy: its ladder's height, padding and radius, its row, its label.
/// </summary>
public sealed class Button : StatelessComponent
{
    /// <summary>Every knob is a constructor argument, which the factory mirrors (#2143).</summary>
    public Button(VisualNode child, Variant variant = Variant.Primary, SizeVariant size = SizeVariant.Medium,
        Action? onPressed = null, ButtonTheme? style = null, VisualNode? leading = null, bool disabled = false,
        bool expand = false, bool loading = false)
    {
        Child = child;
        Leading = leading;
        Variant = variant;
        Size = size;
        OnPressed = onPressed;
        Style = style;
        Disabled = disabled;
        Expand = expand;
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
    /// slot: a member left null is the slot's, and one the slot leaves null is <see cref="ButtonTheme.Default"/>'s. A style
    /// that states a variant's whole look (<c>VariantStyles.Every</c>) draws the button as another kind.
    /// </summary>
    public ButtonTheme? Style { get; init; }

    /// <summary>Disabled = the recipe's disabled look, or the theme's disabled opacity over its fill, ink and outline (spec §01), and presses swallowed.</summary>
    public bool Disabled { get; }

    /// <summary>Fills the parent row instead of hugging the label (checkout CTAs, spec A12).</summary>
    public bool Expand { get; }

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
        // Three layers, the nearest first: the button's own style, the theme's Button slot, and the SDK's own button, which
        // states the ten kinds as recipes in roles of the theme in effect (#2568). Each member is read through them, and the
        // tables of kinds for the one kind drawn: a build that merged the whole slots merged ten looks it never drew. Then
        // the control ladder, which ControlMetrics reads from the button's own rungs ahead of the theme's (§3.10).
        var slot = theme.Button;
        var own = ButtonTheme.Default;
        var ladder = ControlsTheme.Merge(own.Controls, ControlsTheme.Merge(slot?.Controls, Style?.Controls));
        var height = ControlMetrics.Height(context, Size, ladder);
        var padX = ControlMetrics.PaddingX(context, Size, ladder);
        var gap = ControlMetrics.Gap(context, Size, ladder);
        var labelSize = ControlMetrics.LabelSize(context, Size, ladder);
        var iconSize = ControlMetrics.Icon(context, Size, ladder);
        // Shape is theme-driven (Material overrides the ladder): XLarge rides Large, the rest Medium,
        // unless a slot names the button's radius.
        var radius = ControlMetrics.Radius(context, Size, ladder,
            theme.Shape(Size == SizeVariant.XLarge ? ShapeScale.Large : ShapeScale.Medium));

        // What the kind IS (its fill or none, its outline or none, what a hover and a press paint, its ink, its label's
        // type) is the recipe the slot states for the variant: this decides nothing by the variant. The label is set in the
        // look's type at the size the ladder gives, on the typographic line box (1.25), as the spec's size table has it
        // (13/15/16/17, spec A8). Until a rung of the ladder is a whole type (#2570) the type states everything but the size.
        var look = VariantStyles.LookOf(own.Container, slot?.Container, Variant);
        if (Style?.Container is { } mine) look = PartStyle.Merge(look, mine.Of(Variant))!;
        // A recipe that names a role and no type is the role's type under this theme, at that size too.
        var labelType = look.Type;
        if (labelType is null && look.Role is { } role) labelType = theme.Type(role);
        if (labelType is { } typed)
        {
            // One that grows by a table keeps the table's own line boxes, which the size moves with it (#343).
            var sized = typed.WithSize(labelSize);
            if (typed.Scaling.Kind != TypeScalingKind.Stops)
                sized = sized with { LineHeight = MathF.Round(labelSize * 1.25f * 2f) / 2f };
            look = look with { Type = sized };
        }

        // What leads the label has a look of its own where a layer states one (#2602): read as the container's is.
        var lead = VariantStyles.LookOf(own.Icon, slot?.Icon, Variant);
        if (Style?.Icon is { } myIcon) lead = PartStyle.Merge(lead, myIcon.Of(Variant))!;
        var inert = Disabled || Loading;

        var content = new Row(gap: gap)
        {
            Height = SizeValue.Fill,
            Main = MainAlign.Center,
            Cross = CrossAlign.Center,
        };
        // The spinner takes no colour: it is drawn in the box's ink, as a leading icon is. Where the icon's look states
        // anything, what leads is drawn in a box of that look, which the control's states reach.
        var leading = Loading ? new Spinner(lead.IconSize ?? iconSize) : Leading;
        if (leading is not null)
            content.Add(lead.StatesNothing() ? leading : new Box(lead.ApplyTo(new BoxStyle(), theme, Variant, inert), leading));
        content.Add(Child);

        // The box states what the component is: the ladder's height, padding, gap and radius, the minimum width, whether it
        // fills its row, one line (never two, spec A12) and the icon size. The look is laid over it, and the container
        // states the label's role and type with the colour for whatever the child is (#1607): a string or a bare Text is
        // drawn as the label always was, and an Icon in it at the size the leading icon takes.
        var container = new Box(look.ApplyTo(new BoxStyle
        {
            Height = height,
            Width = Expand ? SizeValue.Fill : SizeValue.Hug,
            MinWidth = Style?.MinWidth ?? slot?.MinWidth ?? own.MinWidth ?? Sizing.ButtonMinWidth,
            Padding = EdgeInsets.Symmetric(padX, 0),
            CornerRadius = new CornerRadii(radius),
            Content = new ContentStyle { MaxLines = 1, IconSize = iconSize },
        }, theme, Variant, inert), content);

        return new Pressable(container, inert ? null : OnPressed,
            // No Label: the button is named by the words of its child, as both targets name a control
            // that states none, so a child of the developer's own still names it (#1607).
            disabled: inert);
    }
}
