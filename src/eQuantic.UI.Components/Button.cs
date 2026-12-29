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
    public Button(VisualNode child, Variant variant = Variant.Primary, SizeVariant? size = null,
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
    /// <summary>The button's size, or null for the theme's (<see cref="ControlsTheme.DefaultSize"/>), and
    /// <see cref="SizeVariant.Medium"/> where no theme states one.</summary>
    public SizeVariant? Size { get; init; }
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
        // Five layers, the nearest first: the button's own style, the theme's Button slot, the theme's control ladder, the
        // SDK's own button and Sizing (#2570). The SDK's own states the ten kinds as recipes in roles of the theme in effect
        // (#2568). Each member is read through them, and the tables of kinds and of sizes for the one kind and size drawn: a
        // build that merged the whole slots merged looks it never drew. A theme whose slot IS the SDK's own has it laid once,
        // at the slot's place.
        var slot = theme.Button;
        var own = ButtonTheme.Default;
        var floor = ReferenceEquals(slot, own) ? null : own;
        var ladder = ControlsTheme.Merge(slot?.Controls, Style?.Controls);
        var size = Size ?? ControlMetrics.DefaultSize(context, SizeVariant.Medium, ladder, floor?.Controls);
        var height = ControlMetrics.Height(context, size, ladder, floor?.Controls);
        var padX = ControlMetrics.PaddingX(context, size, ladder, floor?.Controls);
        var gap = ControlMetrics.Gap(context, size, ladder, floor?.Controls);
        var outline = ControlMetrics.OutlineWidth(context, size, ladder, floor?.Controls);

        // What the button looks like (its fill or none, its outline or none, its shape, its label's type, what a hover and a
        // press change) is data: within each layer the look of the size and then of the kind, each layer over the one
        // beneath. This decides nothing by the variant or the size.
        PartStyle? laid = null;
        if (floor is not null) laid = Laid(context, size, floor.Controls, floor.Container, laid);
        laid = ControlMetrics.Laid(context, size, theme.Controls, laid);
        laid = Laid(context, size, slot?.Controls, slot?.Container, laid);
        laid = Laid(context, size, Style?.Controls, Style?.Container, laid);
        var look = laid ?? new PartStyle();
        // The one number read after the look: a width has no colour to be drawn in before the kind is known.
        if (outline is { } wide) look = look.WithOutlineWidth(wide);
        var iconSize = look.IconSize ?? Sizing.Icon(size);

        // What leads the label has a look of its own where a layer states one (#2602): read as the container's kinds are.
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

        // The box states what the component is: the ladder's height, padding and gap, the minimum width, whether it
        // fills its row and one line (never two, spec A12). The look is laid over it, and the container
        // states the label's role and type with the colour for whatever the child is (#1607): a string or a bare Text is
        // drawn as the label always was, and an Icon in it at the size the leading icon takes.
        var container = new Box(look.ApplyTo(new BoxStyle
        {
            Height = height,
            Width = Expand ? SizeValue.Fill : SizeValue.Hug,
            MinWidth = Style?.MinWidth ?? slot?.MinWidth ?? own.MinWidth ?? Sizing.ButtonMinWidth,
            Padding = EdgeInsets.Symmetric(padX, 0),
            Content = new ContentStyle { MaxLines = 1, IconSize = iconSize },
        }, theme, Variant, inert), content);

        return new Pressable(container, inert ? null : OnPressed,
            // No Label: the button is named by the words of its child, as both targets name a control
            // that states none, so a child of the developer's own still names it (#1607).
            disabled: inert);
    }

    /// <summary>One layer of the look laid over <paramref name="under"/>: its ladder's look of the size, then its look of
    /// the kind, so a kind's member beats a size's of the same layer and a nearer layer beats both of a farther one.</summary>
    private PartStyle? Laid(ComponentContext context, SizeVariant size, ControlsTheme? ladder, VariantStyles? kinds,
        PartStyle? under)
    {
        var look = ControlMetrics.Laid(context, size, ladder, under);
        return kinds is null ? look : PartStyle.Merge(look, kinds.Of(Variant));
    }
}
