using eQuantic.UI.Components;
using eQuantic.UI.Primitives;

namespace eQuantic.Samples;

/// <summary>
/// What a control's state reaches (#2569, #2602): Material 3's switch composed of the vocabulary, a handle that is 16,
/// 24 selected and 28 while pressed; a button whose corners morph from full to 8 under a press; and a field of several
/// nodes inside a <c>Control</c>, whose label, box and line follow the entry's focus, beside a button that is a
/// part of it and one that is a control of its own. The same controls are pictured with <c>Simulated</c>. A button at
/// each of the five sizes stands between them (#2570), its corners morphing under a press where the theme states it.
/// The catalog's own checkbox and switch, their parts stated, stand under them (#2998).
/// <para>
/// One file, compiled into both samples: the dashboard's <c>/control-states</c> page and the Studio's gallery.
/// </para>
/// </summary>
[Page("/control-states", Title = "Control states — eQuantic Console")]
public sealed class ControlStatesScreen : StatefulComponent
{
    /// <summary>The screen's one level-1 heading.</summary>
    public const string Title = "Control states";

    private bool _on;
    private bool _locked;
    private string _email = "";
    private string _name = "";
    private string _city = "Lisbon";

    public override VisualNode Build(ComponentContext context)
    {
        var theme = context.Theme;
        var primary = theme.Colors(Variant.Primary);
        return Column(gap: Space.S4, children:
        [
            Text(Title, TypeRole.Heading, headingLevel: 1),
            Row(gap: Space.S4, cross: CrossAlign.Center, children:
            [
                ComposedSwitch(theme, primary, "Sync", _on, () => SetState(() => _on = !_on)),
                Simulated(SimulatedState.Pressed, ComposedSwitch(theme, primary, "Pictured pressed", _on, () => { })),
            ]),
            Row(gap: Space.S3, cross: CrossAlign.Center, children:
            [
                Morph(primary, "Morph"),
                Simulated(SimulatedState.Pressed, Morph(primary, "Pictured pressed")),
            ]),
            // A button at each of the five sizes (#2570), as the theme in effect states each one's look.
            Row(gap: Space.S3, cross: CrossAlign.Center, children:
            [
                Button("Extra small", size: SizeVariant.XSmall, onPressed: () => { }),
                Button("Small", size: SizeVariant.Small, onPressed: () => { }),
                Button("Medium", size: SizeVariant.Medium, onPressed: () => { }),
                Button("Large", size: SizeVariant.Large, onPressed: () => { }),
                Button("Extra large", size: SizeVariant.XLarge, onPressed: () => { }),
            ]),
            // The catalog's checkbox and switch with their parts stated (#2998): a state layer of 40 about the box, and
            // a handle that grows under a press.
            Row(gap: Space.S6, cross: CrossAlign.Center, children:
            [
                Checkbox(_on, () => SetState(() => _on = !_on), "Layered", Layered),
                Switch(_on, () => SetState(() => _on = !_on), Dragged, label: "Dragged"),
            ]),
            Field(theme, primary),
            // A label that follows whether its field holds text (#3010), one empty and one the server sends a value in.
            Floating(theme, primary, "Name", _name, value => SetState(() => _name = value)),
            Floating(theme, primary, "City", _city, value => SetState(() => _city = value)),
            Simulated(SimulatedState.Focused, Field(theme, primary)),
            Button(_locked ? "Unlock the field" : "Lock the field", Variant.Outline,
                onPressed: () => SetState(() => _locked = !_locked)),
        ]);
    }

    private static SelectionControlsTheme Layered => new()
    {
        Checkbox = new()
        {
            Rest = new()
            {
                StateLayer = new PartStyle
                {
                    Width = 40,
                    Height = 40,
                    Shape = ShapeScale.Full,
                    Hover = new PartDiff { Background = ThemeColor.Of(ColorRole.Base, Variant.Primary).WithOpacity(0.08f) },
                },
            },
        },
    };

    private static SelectionControlsTheme Dragged => new()
    {
        Switch = new() { Rest = new() { Handle = new PartStyle { Pressed = new PartDiff { Width = 30, Height = 30 } } } },
    };

    /// <summary>A track of 52 by 32 and its handle, which a press grows about its own centre.</summary>
    private static VisualNode ComposedSwitch(IAppTheme theme, VariantColors primary, string label, bool on, Action toggle)
    {
        var size = on ? 24 : 16;
        var inset = on ? 4 : 8;
        var handle = Box(new BoxStyle
        {
            Width = size,
            Height = size,
            CornerRadius = new CornerRadii(Radius.Full),
            Background = on ? primary.OnBase : theme.BorderStrong,
            Transition = new TransitionSpec(StyleChannels.Colors | StyleChannels.Size, Motion.FastMs),
            Hover = new StyleDiff { Background = on ? primary.Subtle : theme.TextSecondary },
            Pressed = new StyleDiff { Width = 28, Height = 28 },
        });
        var track = Box(new BoxStyle
        {
            Width = 52,
            Height = 32,
            Padding = EdgeInsets.Symmetric(inset, 0),
            CornerRadius = new CornerRadii(Radius.Full),
            Background = on ? primary.Base : theme.SurfaceSubtle,
        }, Row(main: on ? MainAlign.End : MainAlign.Start, cross: CrossAlign.Center, width: SizeValue.Fill,
            height: SizeValue.Fill, children: [handle]));
        return Pressable(track, onPressed: toggle, label: label, role: PressableRole.Switch, selected: on);
    }

    /// <summary>A button whose full corners turn to 8 under a press, gliding beside its fill.</summary>
    private static VisualNode Morph(VariantColors primary, string label) =>
        Pressable(Box(new BoxStyle
        {
            Height = 40,
            Padding = EdgeInsets.Symmetric(Space.S5, 0),
            CornerRadius = new CornerRadii(Radius.Full),
            Background = primary.Base,
            Foreground = primary.OnBase,
            Transition = new TransitionSpec(StyleChannels.Colors | StyleChannels.Size, Motion.FastMs),
            Pressed = new StyleDiff { CornerRadius = new CornerRadii(8) },
        }, Row(cross: CrossAlign.Center, height: SizeValue.Fill, children: [Text(label, TypeRole.Label)])),
            onPressed: () => { });

    /// <summary>A field whose label is set as the text goes while it is empty, and small and in the accent once it holds
    /// text, gliding from one to the other. Nothing of the app's watches the entry.</summary>
    private static VisualNode Floating(IAppTheme theme, VariantColors primary, string label, string value,
        Action<string> changed) =>
        Control(Box(new BoxStyle
        {
            Width = 320,
            Padding = EdgeInsets.Symmetric(Space.S3, Space.S2),
            Border = new Border(1, theme.Border),
            CornerRadius = new CornerRadii(Radius.Md),
            // A field that holds text has a line of its own, which the hover and the focus still lie over.
            Populated = new StyleDiff { Border = new Border(1, theme.BorderStrong) },
            Hover = new StyleDiff { Border = new Border(1, theme.TextPrimary) },
            Focus = new StyleDiff { Border = new Border(1, primary.Base) },
        }, Column(children:
        [
            Box(new BoxStyle
            {
                Foreground = theme.TextSecondary,
                Content = new ContentStyle { Role = TypeRole.BodyL },
                Transition = new TransitionSpec(StyleChannels.Colors | StyleChannels.Size, Motion.BaseMs),
                Populated = new StyleDiff { Type = theme.Type(TypeRole.Caption), Foreground = primary.Base },
            }, Text(label)),
            TextEntry(value, changed, label: label),
        ])));

    /// <summary>A field of several nodes: its label, its box and its line follow the field.</summary>
    private VisualNode Field(IAppTheme theme, VariantColors primary) =>
        Control(disabled: _locked, child: Column(gap: Space.S1, children:
        [
            Box(new BoxStyle
            {
                Foreground = theme.TextSecondary,
                Focus = new StyleDiff { Foreground = primary.Base },
            }, Text("Email", TypeRole.Label)),
            Box(new BoxStyle
            {
                Width = 320,
                Height = 40,
                Padding = EdgeInsets.Symmetric(Space.S3, 0),
                CornerRadius = new CornerRadii(Radius.Md),
                Border = new Border(1, theme.Border),
                Hover = new StyleDiff { Border = new Border(1, theme.BorderStrong) },
                Focus = new StyleDiff { Border = new Border(1, primary.Base) },
                Pressed = new StyleDiff { Border = new Border(1, primary.Base) },
            }, Row(gap: Space.S2, cross: CrossAlign.Center, width: SizeValue.Fill, height: SizeValue.Fill, children:
            [
                Flexible(TextEntry(_email, value => SetState(() => _email = value), label: "Email", disabled: _locked)),
                // A part of the field: pressing it presses the field.
                Pressable(Box(new BoxStyle { Pressed = new StyleDiff { Opacity = 0.5f } }, Icon(Icons.Close)),
                    onPressed: () => SetState(() => _email = ""), label: "Clear"),
                // A control of its own: its focus and its press are not the field's.
                Control(IconButton(Icon(Icons.Search), "Look up", onPressed: () => { })),
            ])),
            Box(new BoxStyle
            {
                Foreground = theme.TextSecondary,
                Focus = new StyleDiff { Foreground = primary.Base },
            }, Text("We write to it once.", TypeRole.Caption)),
        ]));
}
