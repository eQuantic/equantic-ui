using System;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Components;

/// <summary>
/// What the selection controls share in reading their slot (<see cref="SelectionControlsTheme"/>): the layers, the one
/// order their sets are laid in, and the state layer placed about a mark.
/// </summary>
internal static class SelectionParts
{
    /// <summary>A control's record in each layer, the nearest last: the SDK's own (where the theme's slot is not it), the
    /// theme's slot's and the instance's style's.</summary>
    public static TRecord?[] Layers<TRecord>(IAppTheme theme, SelectionControlsTheme? style,
        Func<SelectionControlsTheme, TRecord?> of) where TRecord : class
    {
        var slot = theme.SelectionControls;
        var own = SelectionControlsTheme.Default;
        return
        [
            ReferenceEquals(slot, own) ? null : of(own),
            slot is null ? null : of(slot),
            style is null ? null : of(style),
        ];
    }

    /// <summary>
    /// The one order a control lays its sets in: each layer's set at rest and then, on a compact target, its compact one, so
    /// a nearer layer's look at rest stands over a farther one's compact look; then each condition the control is in, in the
    /// order its record declares them, the combination last, each across the layers. A condition the control is not in is
    /// passed as null.
    /// </summary>
    public static TParts? Lay<TRecord, TParts>(TRecord?[] layers, bool compact, Func<TRecord, TParts?> rest,
        Func<TRecord, TParts?> dense, Func<TParts?, TParts?, TParts?> merge, params Func<TRecord, TParts?>?[] conditions)
        where TRecord : class where TParts : class
    {
        TParts? laid = null;
        foreach (var layer in layers)
        {
            if (layer is null) continue;
            laid = merge(laid, rest(layer));
            if (compact) laid = merge(laid, dense(layer));
        }
        foreach (var condition in conditions)
        {
            if (condition is null) continue;
            foreach (var layer in layers)
                if (layer is not null) laid = merge(laid, condition(layer));
        }
        return laid;
    }

    /// <summary>Whether an applied look states more than a glyph or a run of text draws by itself, its ink and its type,
    /// in the condition it was applied for, so it needs a box.</summary>
    public static bool NeedsABox(BoxStyle applied) => applied with { Foreground = null, Content = null } != new BoxStyle();

    /// <summary>
    /// <paramref name="mark"/> with its state layer over it: a box of the look's size, centred on the mark and positioned
    /// in a stack with it, so it takes no room. It covers the mark, as Compose's indication draws after its content, and a
    /// positioned child declared after its sibling is painted over it on both targets. A look that states nothing adds
    /// nothing.
    /// </summary>
    public static VisualNode Around(VisualNode mark, float width, float height, PartStyle? layer, IAppTheme theme,
        bool disabled)
    {
        if (layer is null || layer.StatesNothing()) return mark;
        var drawn = layer.ApplyTo(new BoxStyle(), theme, Variant.Primary, disabled);
        var stack = new Stack();
        stack.Add(mark);
        stack.Add(new Positioned(new Box(drawn),
            top: (height - drawn.Height.Value) / 2, start: (width - drawn.Width.Value) / 2));
        return stack;
    }
}
