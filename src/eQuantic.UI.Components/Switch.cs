using System;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Components;

/// <summary>
/// The design system's Switch (spec B12), CONTROLLED: a track, a handle and a state layer, the parts of its slot
/// (<see cref="SwitchTheme"/>), off and on, realized through Stack + Positioned, the handle placed by its centre.
/// The effect is immediate — a Switch never needs a Save button. The thumb DRAGS as well as taps:
/// a switch that only takes taps feels dead under a thumb that is already sliding. The limits are
/// signed by state — off travels forward, on travels back — so the reported offset is always the
/// distance from where the thumb is sitting, and a drag that ends where it began changes nothing.
/// Fence: the slide/crossfade motion between the two ends joins the animation system.
/// </summary>
public sealed class Switch : StatelessComponent
{
    public Switch(bool on, Action? onChanged = null, SelectionControlsTheme? style = null)
    {
        On = on;
        OnChanged = onChanged;
        Style = style;
    }

    public bool On { get; init; }
    public Action? OnChanged { get; init; }
    public bool Disabled { get; init; }

    /// <summary>What this switch is FOR — "Dark mode", "Notifications" — which is the accessible
    /// name. The on/off STATE is announced by the role's own attribute, so it never goes here.
    /// Null is acceptable when a visible Text beside the switch labels it for sighted users too,
    /// though pointing both at the same words is better.</summary>
    public string? Label { get; init; }

    /// <summary>
    /// This switch's own style, member by member ahead of the theme's <see cref="IAppTheme.SelectionControls"/>
    /// slot: a member left null is the slot's, and one the slot leaves null is the default.
    /// </summary>
    public SelectionControlsTheme? Style { get; init; }

    public override VisualNode Build(ComponentContext context)
    {
        var theme = context.Theme;
        var layers = SelectionParts.Layers(theme, Style, slot => slot.Switch);
        var parts = SelectionParts.Lay(layers, context.Density == Density.Compact,
            set => set.Rest, set => set.Compact, SwitchParts.Merge,
            On ? set => set.Selected : null);

        var track = (parts?.Track ?? new PartStyle()).ApplyTo(new BoxStyle(), theme, Variant.Primary, Disabled);
        var handle = (parts?.Handle ?? new PartStyle()).ApplyTo(new BoxStyle(), theme, Variant.Primary, Disabled);
        var width = track.Width.Value;
        var height = track.Height.Value;
        // The handle rests with its centre half the track's height from the end, whatever its size, and travels the
        // track's width less its height.
        var side = (height - handle.Width.Value) / 2;
        var top = (height - handle.Height.Value) / 2;
        var travel = width - height;

        var thumb = SelectionParts.Around(new Box(handle), handle.Width.Value, handle.Height.Value,
            parts?.StateLayer, theme, Disabled);
        VisualNode draggableThumb = Disabled ? thumb : new Draggable(thumb, offset => Release(offset, travel),
            axis: DragAxis.Horizontal,
            // Signed by state, so the thumb never drags off the end it is already resting against.
            min: On ? -travel : 0,
            max: On ? 0 : travel);

        // The track's size, which the handle is anchored in: a line that stretches the switch widens a stack with none.
        var stack = new Stack { Width = width, Height = height };
        stack.Add(new Box(track));
        stack.Add(On
            ? new Positioned(draggableThumb, top: top, end: side)
            : new Positioned(draggableThumb, top: top, start: side));

        // The STATE goes in aria-checked (role: switch), never in the name — "On, switch" said the
        // same thing twice, and the name changing with the state read as a different control. What
        // remains for the name is what the switch IS FOR, which only the caller knows.
        return new Pressable(stack, Disabled ? null : OnChanged)
        {
            Disabled = Disabled,
            Role = PressableRole.Switch,
            Selected = On,
            Label = Label,
        };
    }

    /// <summary>Past half the slack the switch flips; short of it the thumb returns and nothing
    /// changed — which is why the caller hears about a CHANGE, not about every release.</summary>
    private void Release(float offset, float travel)
    {
        var next = On ? offset > -travel / 2 : offset >= travel / 2;
        if (next != On) OnChanged?.Invoke();
    }
}
