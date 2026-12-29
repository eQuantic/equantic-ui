namespace eQuantic.UI.Primitives;

/// <summary>
/// The whole look of one part of a component, at rest and in each state, as one value (#2568): its padding, fill, ink,
/// border, shape, size, elevation, opacity, shadows, the type and the icon size of what it holds, its transition, and what a hover, a
/// focus, a press and the disabled condition change, each of those four a <see cref="PartDiff"/>. Every member is optional:
/// a member left null is the next step of the slot order, <see cref="Merge"/> lays one look over another member by member,
/// and <see cref="ApplyTo"/> lays a look over the box a component built.
/// <para>
/// The names and types mirror <see cref="BoxStyle"/>, <see cref="ContentStyle"/> and <see cref="StyleDiff"/>, with a colour
/// as a <see cref="ThemeColor"/>, a fill as a <see cref="ThemeBrush"/> and a diff as a <see cref="PartDiff"/>, which <c>PartStyleMirrorTests</c> holds by
/// reflection: a member of those that a part look does not carry is a line of its baseline with its reason, and one added
/// later fails there until it is mirrored or given a line. The content look is flat, where <c>BoxStyle</c> nests a
/// <see cref="ContentStyle"/>, because two of that record's members are not a look: a line limit and an alignment are
/// what the component is.
/// </para>
/// <para>
/// <em>How does Flutter solve it?</em> A <c>ButtonStyle</c>: twenty-five nullable members, sixteen of them a function from
/// the set of states to a value, laid over a widget's defaults member by member. This one is data, so it crosses to the
/// browser and a census can read it, and its states are four members rather than a function per member.
/// </para>
/// </summary>
public sealed record PartStyle
{
    /// <summary>The padding of the part's box.</summary>
    public EdgeInsets? Padding { get; init; }

    /// <summary>The part's fill.</summary>
    public ThemeBrush? Background { get; init; }

    /// <summary>The ink of the text and icons inside the part that name none.</summary>
    public ThemeColor? Foreground { get; init; }

    /// <summary>The part's border, its sides' colours by role (<see cref="BoxStyle.Border"/>). A look that states one
    /// replaces the one beneath it whole.</summary>
    public ThemeBorder? Border { get; init; }

    /// <summary>The part's corners, of its own. Wins over <see cref="Shape"/>.</summary>
    public CornerRadii? CornerRadius { get; init; }

    /// <summary>The part's corners as a step of the theme's shape scale, read with <see cref="IAppTheme.Shape"/>.</summary>
    public ShapeScale? Shape { get; init; }

    /// <summary>The width of the part's box (<see cref="BoxStyle.Width"/>), which a state's width replaces (#2569).
    /// </summary>
    public SizeValue? Width { get; init; }

    /// <summary>The narrowest the part's box is drawn (<see cref="BoxStyle.MinWidth"/>), which holds whatever its parent
    /// offers, as a box's minimum does: Material's text field states 280.</summary>
    public float? MinWidth { get; init; }

    /// <summary>The height of the part's box (<see cref="BoxStyle.Height"/>), as <see cref="Width"/> is its width.
    /// </summary>
    public SizeValue? Height { get; init; }

    /// <summary>The part's elevation level.</summary>
    public int? Elevation { get; init; }

    /// <summary>The part's opacity.</summary>
    public float? Opacity { get; init; }

    /// <summary>The part's own shadows by role, the first on top (<see cref="BoxStyle.Shadows"/>). A look that states a
    /// list replaces the one beneath it whole, an empty one with no shadow.</summary>
    public IReadOnlyList<ThemeShadow>? Shadows { get; init; }

    /// <summary>The role a <see cref="Text"/> inside the part that names none is set in.</summary>
    public TypeRole? Role { get; init; }

    /// <summary>The type style a <see cref="Text"/> that names none takes, over <see cref="Role"/>'s.</summary>
    public TypeStyle? Type { get; init; }

    /// <summary>The size an <see cref="Icon"/> inside the part that names none takes.</summary>
    public float? IconSize { get; init; }

    /// <summary>How a change of the part's look glides. Laid over the one beneath it by channel
    /// (<see cref="TransitionSpec.Merge"/>), where every other member replaces it: a look that states
    /// <see cref="TransitionSpec.Snap"/> before its own entries leaves nothing of what was beneath.</summary>
    public TransitionSpec? Transition { get; init; }

    /// <summary>What the pointer over the part changes.</summary>
    public PartDiff? Hover { get; init; }

    /// <summary>What keyboard focus on the part's control changes.</summary>
    public PartDiff? Focus { get; init; }

    /// <summary>What a press on the part's control changes.</summary>
    public PartDiff? Pressed { get; init; }

    /// <summary>What a populated control changes (<see cref="BoxStyle.Populated"/>): a label that rises once its field
    /// holds text (#3010). A disabled control still shows it, in the disabled condition's colours.</summary>
    public PartDiff? Populated { get; init; }

    /// <summary>The colour of the caret of an entry inside the part (<see cref="ContentStyle.Caret"/>).</summary>
    public ThemeColor? Caret { get; init; }

    /// <summary>
    /// What the disabled condition changes. A condition, not a state the part is in: a disabled control has no hover, no
    /// focus and no press, so this is laid over the look at rest and the three are left out. A look that states none is
    /// dimmed as every control is, its fill, ink and border colours at <see cref="IAppTheme.DisabledOpacity"/>.
    /// </summary>
    public PartDiff? Disabled { get; init; }

    private static readonly PartStyle Nothing = new();

    /// <summary>Whether the look states no member at all, so a component draws the part as it does without one.</summary>
    public bool StatesNothing() => this == Nothing;

    /// <summary>
    /// <paramref name="over"/>'s members laid over <paramref name="under"/>'s: what <paramref name="over"/> names wins, what
    /// it leaves null is <paramref name="under"/>'s, and each of the four diffs merges member by member in turn, so a look
    /// that restates one thing keeps the rest. A type rides the role it was written for, as
    /// <see cref="ContentStyle.Merge"/> has it, and corners ride the step they win over: a look that names a
    /// <see cref="Shape"/> and no <see cref="CornerRadius"/> drops the corners beneath it. Null when both are.
    /// </summary>
    public static PartStyle? Merge(PartStyle? under, PartStyle? over) =>
        under is null ? over : over is null ? under : new PartStyle
        {
            Padding = over.Padding ?? under.Padding,
            Background = over.Background ?? under.Background,
            Foreground = over.Foreground ?? under.Foreground,
            Border = over.Border ?? under.Border,
            // Corners of its own win over a step of the scale WITHIN a look, so a nearer look that names a step must not
            // inherit the corners a look beneath it states: the farther layer would draw the shape.
            CornerRadius = PartDiff.NearerCorners(under.CornerRadius, over.CornerRadius, over.Shape),
            Shape = over.Shape ?? under.Shape,
            MinWidth = over.MinWidth ?? under.MinWidth,
            Width = over.Width ?? under.Width,
            Height = over.Height ?? under.Height,
            Elevation = over.Elevation ?? under.Elevation,
            Opacity = over.Opacity ?? under.Opacity,
            Shadows = over.Shadows ?? under.Shadows,
            Role = over.Role ?? under.Role,
            // A style rides the role it was written for: a look that names a role without a style must not inherit a
            // style cut for the role under it.
            Type = over.Type ?? (over.Role is null ? under.Type : null),
            IconSize = over.IconSize ?? under.IconSize,
            Caret = over.Caret ?? under.Caret,
            Transition = TransitionSpec.Merge(under.Transition, over.Transition),
            Hover = PartDiff.Merge(under.Hover, over.Hover),
            Focus = PartDiff.Merge(under.Focus, over.Focus),
            Pressed = PartDiff.Merge(under.Pressed, over.Pressed),
            Populated = PartDiff.Merge(under.Populated, over.Populated),
            Disabled = PartDiff.Merge(under.Disabled, over.Disabled),
        };

    /// <summary>
    /// One member of a table of looks (<see cref="VariantStyles"/>, <see cref="SizeStyles"/> and the tables of kinds) after
    /// a merge, where the nearest layer wins whole: what the layer beneath states for it, then what the layer over states for
    /// every member, then what that layer states for it. Read with the merged <c>All</c> beneath it, the look is the same as
    /// the four layers laid in order. Where the layer beneath states nothing for the member, the layer over's own stands, its
    /// <c>All</c> reaching it through the merged one.
    /// </summary>
    internal static PartStyle? Layered(PartStyle? beneath, PartStyle? overAll, PartStyle? overOwn) =>
        Merge(beneath is null ? null : Merge(beneath, overAll), overOwn);

    /// <summary>
    /// This look with its outline drawn <paramref name="width"/> wide: its <see cref="Border"/>, and the border of its
    /// <see cref="Hover"/>, <see cref="Focus"/>, <see cref="Pressed"/>, <see cref="Populated"/> and <see cref="Disabled"/>,
    /// each through <see cref="ThemeBorder.WithWidth"/>. A look that states no border is itself.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">A width below zero or not a number, naming <c>Width</c>.</exception>
    public PartStyle WithOutlineWidth(float width)
    {
        // Refused by a look that states no border too, as a side with no width refuses it.
        _ = new BorderSide(width, default);
        return this with
        {
            Border = Border?.WithWidth(width),
            Hover = Widened(Hover, width),
            Focus = Widened(Focus, width),
            Pressed = Widened(Pressed, width),
            Populated = Widened(Populated, width),
            Disabled = Widened(Disabled, width),
        };
    }

    private static PartDiff? Widened(PartDiff? diff, float width) =>
        diff?.Border is { } border ? diff with { Border = border.WithWidth(width) } : diff;

    /// <summary>
    /// The box a component built with this look laid over it: every member the look states set on the box, colours read
    /// from <paramref name="theme"/> for <paramref name="variant"/>, the type, role and icon size merged into the box's
    /// <see cref="BoxStyle.Content"/>, and the three diffs resolved into <see cref="StyleDiff"/>s. A member the look leaves
    /// null keeps the box's, so the component states the anatomy and the numbers of its ladder, and the look is laid over
    /// them: the slot order of <c>docs/ELEMENT-TREE-PLAN.md</c> §3.10 in one call. It runs before either realizer, so the
    /// web and Photon draw the same box.
    /// <para>
    /// With <paramref name="disabled"/>, the look's <see cref="Disabled"/> diff is laid over the look at rest, or, where it
    /// states none, the fill, ink and border colours are taken at <see cref="IAppTheme.DisabledOpacity"/>; and no hover, focus or
    /// pressed look is applied either way.
    /// </para>
    /// </summary>
    public BoxStyle ApplyTo(BoxStyle box, IAppTheme theme, Variant variant = Variant.Primary, bool disabled = false)
    {
        var background = Background;
        var foreground = Foreground;
        var border = Border;
        var elevation = Elevation;
        var opacity = Opacity;
        var shadows = Shadows;
        var cornerRadius = CornerRadius;
        var shape = Shape;
        var width = Width;
        var height = Height;
        var (role, type) = (Role, Type);
        var transition = Transition;
        if (disabled)
        {
            if (Disabled is { } dimmed)
            {
                background = dimmed.Background ?? background;
                foreground = dimmed.Foreground ?? foreground;
                border = dimmed.Border ?? border;
                elevation = dimmed.Elevation ?? elevation;
                opacity = dimmed.Opacity ?? opacity;
                shadows = dimmed.Shadows ?? shadows;
                // The condition's corners, of its own or a step, replace the look's, whichever way the look states them.
                if (dimmed.CornerRadius is not null || dimmed.Shape is not null)
                    (cornerRadius, shape) = (dimmed.CornerRadius, dimmed.Shape);
                if (dimmed.Width is { } dimmedWidth) width = dimmedWidth;
                if (dimmed.Height is { } dimmedHeight) height = dimmedHeight;
                // A style rides the role it was written for, as Merge has it.
                if (dimmed.Role is not null || dimmed.Type is not null) (role, type) = (dimmed.Role ?? role, dimmed.Type);
                transition = TransitionSpec.Merge(transition, dimmed.Transition);
            }
            else
            {
                var dim = theme.DisabledOpacity;
                background = background?.WithOpacity(dim);
                foreground = foreground?.WithOpacity(dim);
                border = border?.WithOpacity(dim);
            }
        }

        var corners = cornerRadius ?? (shape is { } step ? new CornerRadii(theme.Shape(step)) : box.CornerRadius);
        var content = role is null && type is null && IconSize is null && Caret is null
            ? box.Content
            : ContentStyle.Merge(box.Content, new ContentStyle
            {
                Role = role, Type = type, IconSize = IconSize, Caret = Caret?.Resolve(theme, variant),
            });
        return box with
        {
            Padding = Padding ?? box.Padding,
            Background = background is { } fill ? fill.Resolve(theme, variant) : box.Background,
            Foreground = foreground is { } ink ? ink.Resolve(theme, variant) : box.Foreground,
            // The gap for a child that sits on the border is the box's anatomy (#3011), and a look only draws the line.
            Border = border is { } outline ? outline.Resolve(theme, variant) with { Cutout = box.Border.Cutout } : box.Border,
            CornerRadius = corners,
            MinWidth = MinWidth ?? box.MinWidth,
            Width = width ?? box.Width,
            Height = height ?? box.Height,
            Elevation = elevation ?? box.Elevation,
            Opacity = opacity ?? box.Opacity,
            Shadows = ThemeShadow.Resolve(shadows, theme, variant) ?? box.Shadows,
            Content = content,
            Transition = TransitionSpec.Merge(box.Transition, transition),
            Hover = disabled ? box.Hover : Applied(Hover, box.Hover, box.Border, theme, variant),
            Focus = disabled ? box.Focus : Applied(Focus, box.Focus, box.Border, theme, variant),
            Pressed = disabled ? box.Pressed : Applied(Pressed, box.Pressed, box.Border, theme, variant),
            // A condition of the field's text and not an interaction, so a disabled control shows it too.
            Populated = Applied(disabled ? Dimmed(Populated, theme) : Populated, box.Populated, box.Border, theme, variant),
        };
    }

    /// <summary>
    /// The populated diff as a disabled control shows it: the diff lies over the resting look, so a colour it states would
    /// undo the disabled one. A member both state is the condition's, the corners and the type each as one member however
    /// they are stated; where the look states no condition,
    /// its colours are dimmed as the look's are.
    /// </summary>
    private PartDiff? Dimmed(PartDiff? populated, IAppTheme theme)
    {
        if (populated is null) return null;
        if (Disabled is { } stated)
        {
            var cornered = (populated.CornerRadius is not null || populated.Shape is not null)
                && (stated.CornerRadius is not null || stated.Shape is not null) ? stated : populated;
            var lettered = (populated.Role is not null || populated.Type is not null)
                && (stated.Role is not null || stated.Type is not null) ? stated : populated;
            return populated with
            {
                Background = populated.Background is null ? null : stated.Background ?? populated.Background,
                Foreground = populated.Foreground is null ? null : stated.Foreground ?? populated.Foreground,
                Border = populated.Border is null ? null : stated.Border ?? populated.Border,
                Elevation = populated.Elevation is null ? null : stated.Elevation ?? populated.Elevation,
                Opacity = populated.Opacity is null ? null : stated.Opacity ?? populated.Opacity,
                Shadows = populated.Shadows is null ? null : stated.Shadows ?? populated.Shadows,
                CornerRadius = cornered.CornerRadius,
                Shape = cornered.Shape,
                Width = populated.Width is null ? null : stated.Width ?? populated.Width,
                Height = populated.Height is null ? null : stated.Height ?? populated.Height,
                Role = lettered.Role,
                Type = lettered.Type,
                Transition = populated.Transition is null ? null : TransitionSpec.Merge(populated.Transition, stated.Transition),
            };
        }
        var dim = theme.DisabledOpacity;
        return populated with
        {
            Background = populated.Background?.WithOpacity(dim),
            Foreground = populated.Foreground?.WithOpacity(dim),
            Border = populated.Border?.WithOpacity(dim),
        };
    }

    /// <summary>
    /// The state's diff resolved, or the box's own where the look states none or states nothing. A border it draws keeps the
    /// gap the box states in that state, or else the one it states at rest (#3011). The motion into the state is laid over the
    /// box's own by channel, as every transition is, and a look that states nothing but a motion keeps what the box's state
    /// changes.
    /// </summary>
    private static StyleDiff? Applied(PartDiff? diff, StyleDiff? own, Border atRest, IAppTheme theme, Variant variant)
    {
        var resolved = diff?.Resolve(theme, variant);
        if (resolved is null || resolved.IsEmpty) return own;
        if (resolved.Border is { } line && (own?.Border ?? atRest).Cutout)
            resolved = resolved with { Border = line with { Cutout = true } };
        if (own is null) return resolved;
        var motion = TransitionSpec.Merge(own.Transition, resolved.Transition);
        return resolved with { Transition = null } is { IsEmpty: true }
            ? own with { Transition = motion }
            : resolved with { Transition = motion };
    }
}
