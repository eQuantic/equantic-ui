using eQuantic.UI.Primitives;

namespace eQuantic.UI.Web;

/// <summary>
/// What a box's states write when their diffs state a border (#712), over the border it has at rest. The room a box
/// keeps is its resting border's, so a state's border never moves the content: CSS's border takes room, so a state takes
/// the difference from the padding, and where the padding and the room together are narrower than the state's side, the
/// rest of that side is drawn as an <c>inset</c> shadow, over the background and under the content as Photon draws it.
/// Which of the two a box needs is a fact of all its states together, since a rule written by one state outranks the one
/// of another: where one of them moves the padding, draws with a shadow or draws with an outline, every one that states a
/// border writes the padding and the widths, the shadow, and the outline it does not draw. What a state draws is then the same
/// whichever state under it is in force too.
/// The TypeScript twin is <c>StateBorders</c> in lowering/borders.ts.
/// </summary>
internal readonly struct StateBorders
{
    private readonly CssBorder _resting;
    private readonly EdgeInsets _own;
    // Whether CSS draws a border at rest or in a state, which a state that draws none takes away.
    private readonly bool _bordered;

    internal StateBorders(in BoxStyle style)
    {
        _resting = new CssBorder(style.Border);
        _own = style.Padding;
        var moves = false;
        var insets = false;
        var sides = false;
        var outlined = _resting.IsOutline;
        var bordered = _resting.Widths != EdgeInsets.Zero;
        foreach (var diff in (ReadOnlySpan<StyleDiff?>)[style.Hover, style.Focus, style.Pressed, style.Scrolled, style.Populated])
        {
            if (diff?.Border is not { } border) continue;
            outlined |= new CssBorder(border).IsOutline;
            moves |= PaddingUnder(border) != _resting.Padding(_own);
            bordered |= WidthsUnder(border) != EdgeInsets.Zero;
            var excess = ExcessOf(border);
            if (excess == EdgeInsets.Zero) continue;
            insets = true;
            sides |= !IsSpread(excess, border);
        }
        HoldsPadding = moves;
        SlotLayers = insets ? (sides ? 4 : 1) : 0;
        HasOutline = outlined;
        _bordered = bordered;
    }

    /// <summary>Whether a state changes the widths CSS's border takes, and with them the padding, so every state that states
    /// a border writes both.</summary>
    internal bool HoldsPadding { get; }

    /// <summary>
    /// How many layers the slot the inset sides are drawn in holds (<see cref="TokenCss.BorderSlot"/>): none where no state
    /// draws a part of its border with an inset shadow, one where each such state's sides are one spread, else one a side.
    /// It is the same in every state of the box, so that CSS glides between them, and every state that states a border
    /// writes the slot, blank where it needs none.
    /// </summary>
    internal int SlotLayers { get; }

    /// <summary>Whether a state of the box states a border, without which no state draws one with a shadow.</summary>
    internal static bool StatesABorder(in BoxStyle style) =>
        (style.Hover?.Border ?? style.Focus?.Border ?? style.Pressed?.Border ?? style.Scrolled?.Border
            ?? style.Populated?.Border) is not null;

    /// <summary>Whether the box draws a border with an outline at rest or in a state.</summary>
    internal bool HasOutline { get; }

    /// <summary>The widths CSS's border takes under <paramref name="state"/>: the state's where the padding and the room
    /// hold them, the resting CSS border's where they do not, or where the state draws an outline or nothing.</summary>
    internal EdgeInsets WidthsUnder(Border state)
    {
        var resting = _resting.Widths;
        if (state.IsNone || new CssBorder(state).IsOutline) return resting;
        var room = _resting.Border.Room;
        return new EdgeInsets(
            state.Start.Width <= _own.Start + room.Start ? state.Start.Width : resting.Start,
            state.Top.Width <= _own.Top + room.Top ? state.Top.Width : resting.Top,
            state.End.Width <= _own.End + room.End ? state.End.Width : resting.End,
            state.Bottom.Width <= _own.Bottom + room.Bottom ? state.Bottom.Width : resting.Bottom);
    }

    /// <summary>The declarations of <paramref name="state"/>'s border, and of the padding that holds the content where
    /// one of the box's states moves it.</summary>
    internal IEnumerable<(string Property, string Value)> Declarations(Border state)
    {
        var css = new CssBorder(state);
        if (state.IsNone || css.IsOutline)
        {
            // The resting CSS border keeps its width, which is the content's place, and draws nothing under the state.
            if (HoldsPadding)
                foreach (var declaration in CssBorder.Wide(_resting.Widths, collapse: true)) yield return declaration;
            if (_resting.Widths != EdgeInsets.Zero) yield return ("border-color", "transparent");
            if (css.IsOutline)
                foreach (var declaration in css.Declarations()) yield return declaration;
        }
        else
        {
            var widths = WidthsUnder(state);
            if (widths == EdgeInsets.Zero && _bordered) yield return ("border-width", "0");
            else
            {
                var drawn = new Border(
                    Widened(state.Start, widths.Start), Widened(state.Top, widths.Top),
                    Widened(state.End, widths.End), Widened(state.Bottom, widths.Bottom));
                foreach (var declaration in new CssBorder(drawn).Declarations()) yield return declaration;
            }
        }
        if (HasOutline && !css.IsOutline) yield return ("outline", "none");

        if (!HoldsPadding) yield break;
        var padding = PaddingUnder(state);
        if (padding.Start == padding.End)
            yield return ("padding", $"{TokenCss.Px(padding.Top)} {TokenCss.Px(padding.End)} "
                + $"{TokenCss.Px(padding.Bottom)} {TokenCss.Px(padding.Start)}");
        else
        {
            yield return ("padding-block", TokenCss.Pair(TokenCss.Px(padding.Top), TokenCss.Px(padding.Bottom)));
            yield return ("padding-inline", TokenCss.Pair(TokenCss.Px(padding.Start), TokenCss.Px(padding.End)));
        }
    }

    /// <summary>
    /// The layers of the slot under <paramref name="state"/>, and at rest where there is none: <see cref="SlotLayers"/> of
    /// them, the first on top, blank where nothing is drawn. One spread where the four sides need the same, a layer offset
    /// from each side otherwise, the start's and the end's mirrored with the reading direction. A dashed or a dotted side
    /// cannot be drawn so, and is refused. The TypeScript twin is <c>slot</c>.
    /// </summary>
    internal ShadowLayer[] Slot(Border? state)
    {
        var layers = new ShadowLayer[SlotLayers];
        Array.Fill(layers, ShadowLayer.Blank(inner: true));
        if (state is not { } border || SlotLayers == 0) return layers;
        var excess = ExcessOf(border);
        if (excess == EdgeInsets.Zero) return layers;
        foreach (var (width, side) in (ReadOnlySpan<(float, BorderSide)>)[(excess.Start, border.Start),
                     (excess.Top, border.Top), (excess.End, border.End), (excess.Bottom, border.Bottom)])
            if (width > 0 && side.Line != BorderLine.Solid)
                throw new InvalidOperationException(
                    "A state's dashed or dotted border is wider than the box's padding and resting border, which the web "
                    + "cannot draw without moving the content: give the box that much padding, or a resting border.");

        if (IsSpread(excess, border))
        {
            layers[0] = Inset(0, 0, excess.Top, border.Top);
            return layers;
        }
        if (excess.Top > 0) layers[0] = Inset(0, excess.Top, 0, border.Top);
        if (excess.End > 0) layers[1] = Inset(-excess.End, 0, 0, border.End);
        if (excess.Bottom > 0) layers[2] = Inset(0, -excess.Bottom, 0, border.Bottom);
        if (excess.Start > 0) layers[3] = Inset(excess.Start, 0, 0, border.Start);
        return layers;
    }

    /// <summary>What the slot's property holds under <paramref name="state"/>, or at rest where there is none. The
    /// TypeScript twin is <c>borderSlotValue</c>.</summary>
    internal string SlotValue(Border? state) => string.Join(", ", Slot(state).Select(layer => layer.Css()));

    /// <summary>Whether <paramref name="excess"/> on the four sides of <paramref name="state"/> is one spread shadow: the
    /// same on each, in one colour.</summary>
    private static bool IsSpread(EdgeInsets excess, Border state) =>
        excess.Top == excess.Bottom && excess.Top == excess.Start && excess.Top == excess.End
        && state.Top.Color == state.Bottom.Color && state.Top.Color == state.Start.Color
        && state.Top.Color == state.End.Color;

    private static ShadowLayer Inset(float x, float y, float spread, BorderSide side) =>
        new(true, x, y, 0, spread, TokenCss.Value(side.Color), Mirrors: true);

    /// <summary>A side of <paramref name="width"/> in <paramref name="side"/>'s colour and line.</summary>
    private static BorderSide Widened(BorderSide side, float width) => new(width, side.Color, side.Line);

    private EdgeInsets PaddingUnder(Border state)
    {
        var room = _resting.Border.Room;
        var widths = WidthsUnder(state);
        return new EdgeInsets(
            _own.Start + room.Start - widths.Start,
            _own.Top + room.Top - widths.Top,
            _own.End + room.End - widths.End,
            _own.Bottom + room.Bottom - widths.Bottom);
    }

    private EdgeInsets ExcessOf(Border state)
    {
        if (state.IsNone || new CssBorder(state).IsOutline) return EdgeInsets.Zero;
        var widths = WidthsUnder(state);
        return new EdgeInsets(
            state.Start.Width - widths.Start,
            state.Top.Width - widths.Top,
            state.End.Width - widths.End,
            state.Bottom.Width - widths.Bottom);
    }
}
