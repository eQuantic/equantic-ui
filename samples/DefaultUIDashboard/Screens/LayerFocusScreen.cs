using eQuantic.UI.Components;
using eQuantic.UI.Primitives;
// The SDK puts the factories in scope in every file of an app. Named here as well because Photon's tests compile this
// file outside the SDK (LayerMotionHostTests).
using static eQuantic.UI.Components.UI;

namespace eQuantic.Console;

/// <summary>
/// Layers that open and close with a motion, and where the keyboard is while they do (#2913). Command+K, or its button,
/// opens a search whose field has <c>autofocus</c> and is not the layer's first control, so what is typed after the keys
/// goes into it. "Filter" opens a layer that asks for nothing and starts on its first control. "Label" opens a panel
/// anchored to it, whose field asks each time the panel opens. All three stay mounted while they are closed, which is
/// what lets them fade out, and Escape closes each.
/// <para>
/// The browser runs it (<c>tests/e2e/tests/layer-motion.spec.ts</c>) and Photon does (<c>LayerMotionHostTests</c>), by the
/// same keys.
/// </para>
/// </summary>
[Page("/focus/layers", Title = "Layers and focus — eQuantic Console")]
public sealed class LayerFocusScreen : StatefulComponent
{
    private static readonly TransitionSpec Fade = new(StyleChannels.Opacity, Motion.SlowMs);

    private string _query = "";
    private string _label = "";
    private bool _searching;
    private bool _filtering;
    private bool _labelling;

    public override VisualNode Build(ComponentContext context)
    {
        var theme = context.Theme;
        VisualNode page = Box(new BoxStyle
        {
            Width = SizeValue.Fill,
            Height = SizeValue.Fill,
            Background = theme.Background,
            Padding = EdgeInsets.All(Space.S6),
        },
        Column(gap: Space.S4, children: [
            Text("Layers and focus", TypeRole.Heading, theme.TextPrimary),
            Text("Each layer fades in and out. The keyboard is in it as it opens, and back on what opened it as it closes.",
                TypeRole.BodyM, theme.TextSecondary),
            Row(gap: Space.S2, children: [
                Button("Search", Variant.Secondary, onPressed: () => SetState(() => _searching = true)),
                Button("Filter", Variant.Secondary, onPressed: () => SetState(() => _filtering = true)),
                Anchored(
                    Button("Label", Variant.Secondary, onPressed: () => SetState(() => _labelling = true)),
                    Panel(theme, Focus(TextInput(_label, value => SetState(() => _label = value), "Label's text"),
                        autofocus: true)),
                    open: _labelling, onDismiss: () => SetState(() => _labelling = false),
                    panelRole: AnchorPanelRole.Dialog, motion: Fade),
            ]),
        ]));
        page = Shortcut(page, KeyChord.Command("k"), () => SetState(() => _searching = true));

        return Stack(width: SizeValue.Fill, height: SizeValue.Fill, children: [
            page,
            Layer(theme, "Search the console", _searching, () => SetState(() => _searching = false), [
                Button("Close the search", Variant.Ghost, onPressed: () => SetState(() => _searching = false)),
                TextInput(_query, value => SetState(() => _query = value), "Words", autofocus: _searching),
            ]),
            Layer(theme, "Filter the console", _filtering, () => SetState(() => _filtering = false), [
                Button("Apply", onPressed: () => SetState(() => _filtering = false)),
                Button("Clear", Variant.Ghost, onPressed: () => SetState(() => _filtering = false)),
            ]),
        ]);
    }

    private static VisualNode Layer(IAppTheme theme, string label, bool open, Action close, VisualNode[] controls) =>
        Overlay(Shortcut(Panel(theme, Column(gap: Space.S3, children: controls)), KeyChord.Escape, close, focusScoped: true),
            label: label, open: open, motion: Fade);

    private static VisualNode Panel(IAppTheme theme, VisualNode child) =>
        Box(new BoxStyle { Width = 320, Background = theme.Surface, Padding = EdgeInsets.All(Space.S4) }, child);
}
