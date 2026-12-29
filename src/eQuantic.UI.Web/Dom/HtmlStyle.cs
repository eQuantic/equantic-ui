using System.Collections.Generic;
using System.Linq;

namespace eQuantic.UI.Web;

/// <summary>
/// Inline CSS styles with type-safe properties
/// </summary>
[Primitives.RuntimeProvided]
public class HtmlStyle
{
    #region Layout

    public Display? Display { get; set; }
    public Position? Position { get; set; }
    public string? Top { get; set; }
    public string? Right { get; set; }
    public string? Bottom { get; set; }
    public string? Left { get; set; }

    /// <summary>`inset-inline-start`: the offset from the side the text starts on, left under
    /// <c>ltr</c> and right under <c>rtl</c>.</summary>
    public string? InsetInlineStart { get; set; }

    /// <summary>`inset-inline-end`: the offset from the side the text ends on.</summary>
    public string? InsetInlineEnd { get; set; }

    public string? ZIndex { get; set; }

    #endregion

    #region Flexbox

    public FlexDirection? FlexDirection { get; set; }
    public FlexWrap? FlexWrap { get; set; }
    public JustifyContent? JustifyContent { get; set; }
    public AlignItem? AlignItems { get; set; }
    public AlignItem? AlignContent { get; set; }
    public string? Gap { get; set; }
    public string? Flex { get; set; }
    public string? FlexGrow { get; set; }
    public string? FlexShrink { get; set; }
    public string? AlignSelf { get; set; }

    #endregion

    #region Grid

    public string? GridTemplateColumns { get; set; }
    public string? GridTemplateRows { get; set; }
    public string? GridColumn { get; set; }
    public string? GridRow { get; set; }
    public GridFlow? GridAutoFlow { get; set; }
    public JustifyContent? JustifyItems { get; set; }
    public string? JustifySelf { get; set; }

    #endregion

    #region Sizing

    public string? Width { get; set; }
    public string? Height { get; set; }
    public string? AspectRatio { get; set; }
    public string? MinWidth { get; set; }
    public string? MinHeight { get; set; }
    public string? MaxWidth { get; set; }
    public string? MaxHeight { get; set; }

    #endregion

    #region Spacing

    public string? Margin { get; set; }
    public string? MarginTop { get; set; }
    public string? MarginRight { get; set; }
    public string? MarginBottom { get; set; }
    public string? MarginLeft { get; set; }

    public string? Padding { get; set; }
    public string? PaddingTop { get; set; }
    public string? PaddingRight { get; set; }
    public string? PaddingBottom { get; set; }
    public string? PaddingLeft { get; set; }

    /// <summary>`padding-block`: the top and the bottom, as one or two lengths.</summary>
    public string? PaddingBlock { get; set; }

    /// <summary>`padding-inline`: the start and the end, which mirror under <c>rtl</c>.</summary>
    public string? PaddingInline { get; set; }

    #endregion

    #region Background

    public string? Background { get; set; }
    public string? BackgroundColor { get; set; }
    public string? BackgroundImage { get; set; }
    public string? BackgroundSize { get; set; }
    public string? BackgroundPosition { get; set; }

    /// <summary>`background-repeat`: how each layer's image repeats, per axis.</summary>
    public string? BackgroundRepeat { get; set; }

    /// <summary>`background-origin`: the box each layer's image is placed in.</summary>
    public string? BackgroundOrigin { get; set; }

    /// <summary>`background-attachment`: whether each layer scrolls with the element or stays fixed
    /// against the viewport.</summary>
    public string? BackgroundAttachment { get; set; }

    /// <summary>`background-clip` — `text` paints the background through the glyphs (gradient text).
    /// The `-webkit-` twin is emitted alongside it: Safari still requires the prefix.</summary>
    public string? BackgroundClip { get; set; }

    /// <summary>`-webkit-text-fill-color` — set to `transparent` so the clipped background shows
    /// through. Prefixed-only by specification; there is no unprefixed equivalent.</summary>
    public string? WebkitTextFillColor { get; set; }

    public string? Filter { get; set; }

    #endregion

    #region Border

    public string? Border { get; set; }
    public string? BorderWidth { get; set; }

    /// <summary>`border-block-width`: the top's and the bottom's widths.</summary>
    public string? BorderBlockWidth { get; set; }

    /// <summary>`border-inline-width`: the start's and the end's widths, which mirror under <c>rtl</c>.</summary>
    public string? BorderInlineWidth { get; set; }

    public string? BorderStyle { get; set; }

    /// <summary>`border-block-style`: the top's and the bottom's lines.</summary>
    public string? BorderBlockStyle { get; set; }

    /// <summary>`border-inline-style`: the start's and the end's lines, which mirror under <c>rtl</c>.</summary>
    public string? BorderInlineStyle { get; set; }

    public string? BorderColor { get; set; }

    /// <summary>`border-block-color`: the top's and the bottom's colours.</summary>
    public string? BorderBlockColor { get; set; }

    /// <summary>`border-inline-color`: the start's and the end's colours, which mirror under <c>rtl</c>.</summary>
    public string? BorderInlineColor { get; set; }

    public string? BorderRadius { get; set; }

    #endregion

    public string? ObjectFit { get; set; }

    /// <summary>CSS custom properties (<c>--name: value</c>), emitted AFTER every ordered property —
    /// per-element inputs for generated-stylesheet mechanics (e.g. the pressed-state swap).</summary>
    public Dictionary<string, string>? CustomProperties { get; set; }
    public string? ObjectPosition { get; set; }

    /// <summary>
    /// The CSS <c>contain</c>: <c>size</c> on an image whose box must take no extent from the picture, so that it does
    /// not move when the file arrives (#682).
    /// </summary>
    public string? Contain { get; set; }

    /// <summary>
    /// The CSS <c>contain-intrinsic-size</c>: the size a contained image stands in for its picture with, where nothing
    /// else states one (#682).
    /// </summary>
    public string? ContainIntrinsicSize { get; set; }

    #region Typography

    public string? Color { get; set; }
    public string? FontFamily { get; set; }

    /// <summary>Figure style — <c>tabular-nums</c> keeps digits on a fixed advance.</summary>
    public string? FontVariantNumeric { get; set; }
    public string? FontSize { get; set; }
    public string? FontWeight { get; set; }
    public string? FontStyle { get; set; }
    public string? LineHeight { get; set; }
    public TextAlign? TextAlign { get; set; }
    public string? TextDecoration { get; set; }
    public string? TextTransform { get; set; }
    public string? LetterSpacing { get; set; }

    #endregion

    #region Effects

    public string? BoxShadow { get; set; }

    /// <summary>Emitted as BOTH <c>backdrop-filter</c> and <c>-webkit-backdrop-filter</c> — Safari
    /// still requires the prefix, and the atomizer dedupes each declaration independently.</summary>
    public string? BackdropFilter { get; set; }

    /// <summary>Multi-line clamp: the axis the legacy flexbox lays out on (`vertical`).</summary>
    public string? WebkitBoxOrient { get; set; }

    /// <summary>Multi-line clamp: how many lines survive before the ellipsis.</summary>
    public string? WebkitLineClamp { get; set; }

    /// <summary>The CSS <c>overflow-clip-margin</c>: how far past the element's box what overflows it is still drawn, where
    /// <see cref="Overflow"/> is <c>clip</c>.</summary>
    public string? OverflowClipMargin { get; set; }

    public string? Opacity { get; set; }
    public string? Visibility { get; set; }
    public string? PointerEvents { get; set; }

    /// <summary>
    /// Whether the element keeps its descendants' stacking in a context of its own —
    /// <c>isolate</c> on a code surface's child, so a layer the child raised stays under the caret
    /// painted after it.
    /// </summary>
    public string? Isolation { get; set; }

    /// <summary>The focus ring the element draws for itself — <c>none</c> on a surface that draws
    /// its own, which is what an editor and a grid do.</summary>
    public string? Outline { get; set; }

    /// <summary>`outline-offset`: how far outside the edge an outline is drawn, negative inside it.</summary>
    public string? OutlineOffset { get; set; }

    /// <summary>
    /// Whether a drag over this element selects TEXT. A surface with a selection of its own says
    /// <c>none</c>, or the browser's native sweep paints over the one the component is drawing —
    /// measured on the sheet, where a drag extends the cell band and the blue fought it.
    /// <para>Emitted with the <c>-webkit-</c> prefix beside it, which Safari still requires.</para>
    /// </summary>
    public string? UserSelect { get; set; }

    /// <summary>
    /// How much room an in-page link's target keeps above itself when the browser scrolls to it.
    /// Without it a target under a sticky header arrives hidden behind the header — the link works
    /// and still looks broken.
    /// </summary>
    public string? ScrollMarginTop { get; set; }

    /// <summary>How the user may resize the box (a multi-line entry: <c>vertical</c>).</summary>
    public string? Resize { get; set; }
    /// <summary>The text caret's colour, which the box hands down to the fields inside it.</summary>
    public string? CaretColor { get; set; }
    public string? Cursor { get; set; }
    public string? Overflow { get; set; }
    public string? OverflowX { get; set; }
    public string? OverflowY { get; set; }

    /// <summary>
    /// Whether the browser may move the scroll offset to keep what is on screen in place when the
    /// content above it changes — <c>none</c> on every scroll view, whose offset changes only because
    /// someone changed it, as on Photon.
    /// </summary>
    public string? OverflowAnchor { get; set; }

    /// <summary>
    /// Which gestures the browser may take for itself over the element — <c>none</c> on a table
    /// viewport, whose own scroll answers a finger, so the page does not pan or zoom under it.
    /// </summary>
    public string? TouchAction { get; set; }
    public string? Transition { get; set; }
    public string? Transform { get; set; }

    /// <summary>The CSS <c>transform-origin</c>: the point a <see cref="Transform"/> scales and turns around.</summary>
    public string? TransformOrigin { get; set; }

    /// <summary>
    /// The individual <c>translate</c> property, which CSS applies TOGETHER with
    /// <see cref="Transform"/> rather than in its place. A draggable's offset rides it, so the box it
    /// moves keeps its own transform and its hover's (#511).
    /// </summary>
    public string? Translate { get; set; }

    /// <summary>
    /// The individual <c>scale</c> property, which CSS applies TOGETHER with <see cref="Transform"/>
    /// rather than in its place, as <see cref="Translate"/> does. A glyph that matches the text
    /// direction is turned by it (<c>scale: var(--eq-inline, 1) 1</c>), so a transform an author or a
    /// parent writes on the same element still applies.
    /// </summary>
    public string? Scale { get; set; }

    /// <summary>
    /// The CSS <c>mask-image</c>: the gradient whose alpha multiplies the element and what it holds (#1938). The
    /// unprefixed property alone, which iOS Safari 26.5 and 27.0 draw as the prefixed one is (measured), and which
    /// cuts what overflows the element's border box and changes no hit test.
    /// </summary>
    public string? MaskImage { get; set; }
    public string? Animation { get; set; }
    public string? AnimationDelay { get; set; }
    public string? WhiteSpace { get; set; }
    public string? TextOverflow { get; set; }
    public string? BoxSizing { get; set; }

    public string? PlaceItems { get; set; }

    public string? GridArea { get; set; }

    #endregion

    /// <summary>
    /// The style's REGULAR declarations as ordered (property, value) pairs — the seam the web
    /// realizer's StyleAtomizer consumes (each pair becomes one deduplicated atomic class).
    /// Custom properties are deliberately NOT included: they are per-element inputs (tier 3 of the
    /// style pipeline) and stay inline; read them from <see cref="CustomProperties"/>. The atomizer
    /// reads the theme's two face variables there too, and makes classes of them (#2300).
    /// </summary>
    public IReadOnlyList<KeyValuePair<string, string>> EnumerateDeclarations()
    {
        var properties = new List<KeyValuePair<string, string>>();

        AddProperty(properties, "display", Display);
        AddProperty(properties, "position", Position);
        AddProperty(properties, "top", Top);
        AddProperty(properties, "right", Right);
        AddProperty(properties, "bottom", Bottom);
        AddProperty(properties, "left", Left);
        AddProperty(properties, "inset-inline-start", InsetInlineStart);
        AddProperty(properties, "inset-inline-end", InsetInlineEnd);
        AddProperty(properties, "place-items", PlaceItems);
        AddProperty(properties, "grid-area", GridArea);
        AddProperty(properties, "z-index", ZIndex);

        AddProperty(properties, "flex-direction", FlexDirection);
        AddProperty(properties, "flex-wrap", FlexWrap);
        AddProperty(properties, "justify-content", JustifyContent);
        AddProperty(properties, "align-items", AlignItems);
        AddProperty(properties, "align-content", AlignContent);
        AddProperty(properties, "gap", Gap);
        AddProperty(properties, "flex", Flex);
        AddProperty(properties, "flex-grow", FlexGrow);
        AddProperty(properties, "flex-shrink", FlexShrink);
        AddProperty(properties, "align-self", AlignSelf);

        AddProperty(properties, "grid-template-columns", GridTemplateColumns);
        AddProperty(properties, "grid-template-rows", GridTemplateRows);
        AddProperty(properties, "grid-column", GridColumn);
        AddProperty(properties, "grid-row", GridRow);
        AddProperty(properties, "grid-auto-flow", GridAutoFlow);
        AddProperty(properties, "justify-items", JustifyItems);
        AddProperty(properties, "justify-self", JustifySelf);

        AddProperty(properties, "width", Width);
        AddProperty(properties, "height", Height);
        AddProperty(properties, "min-width", MinWidth);
        AddProperty(properties, "min-height", MinHeight);
        AddProperty(properties, "max-width", MaxWidth);
        AddProperty(properties, "max-height", MaxHeight);
        AddProperty(properties, "aspect-ratio", AspectRatio);

        AddProperty(properties, "margin", Margin);
        AddProperty(properties, "margin-top", MarginTop);
        AddProperty(properties, "margin-right", MarginRight);
        AddProperty(properties, "margin-bottom", MarginBottom);
        AddProperty(properties, "margin-left", MarginLeft);

        AddProperty(properties, "padding", Padding);
        AddProperty(properties, "padding-top", PaddingTop);
        AddProperty(properties, "padding-right", PaddingRight);
        AddProperty(properties, "padding-bottom", PaddingBottom);
        AddProperty(properties, "padding-left", PaddingLeft);
        AddProperty(properties, "padding-block", PaddingBlock);
        AddProperty(properties, "padding-inline", PaddingInline);

        AddProperty(properties, "background", Background);
        AddProperty(properties, "background-color", BackgroundColor);
        AddProperty(properties, "background-image", BackgroundImage);
        AddProperty(properties, "background-size", BackgroundSize);
        AddProperty(properties, "background-position", BackgroundPosition);
        AddProperty(properties, "background-repeat", BackgroundRepeat);
        AddProperty(properties, "background-origin", BackgroundOrigin);
        AddProperty(properties, "-webkit-background-clip", BackgroundClip);
        AddProperty(properties, "background-clip", BackgroundClip);
        AddProperty(properties, "background-attachment", BackgroundAttachment);
        AddProperty(properties, "-webkit-text-fill-color", WebkitTextFillColor);
        AddProperty(properties, "filter", Filter);

        AddProperty(properties, "border", Border);
        AddProperty(properties, "border-width", BorderWidth);
        AddProperty(properties, "border-block-width", BorderBlockWidth);
        AddProperty(properties, "border-inline-width", BorderInlineWidth);
        AddProperty(properties, "border-style", BorderStyle);
        AddProperty(properties, "border-block-style", BorderBlockStyle);
        AddProperty(properties, "border-inline-style", BorderInlineStyle);
        AddProperty(properties, "border-color", BorderColor);
        AddProperty(properties, "border-block-color", BorderBlockColor);
        AddProperty(properties, "border-inline-color", BorderInlineColor);
        AddProperty(properties, "border-radius", BorderRadius);

        AddProperty(properties, "object-fit", ObjectFit);
        AddProperty(properties, "object-position", ObjectPosition);
        AddProperty(properties, "contain", Contain);
        AddProperty(properties, "contain-intrinsic-size", ContainIntrinsicSize);

        AddProperty(properties, "color", Color);
        AddProperty(properties, "font-family", FontFamily);
        AddProperty(properties, "font-variant-numeric", FontVariantNumeric);
        AddProperty(properties, "font-size", FontSize);
        AddProperty(properties, "font-weight", FontWeight);
        AddProperty(properties, "font-style", FontStyle);
        AddProperty(properties, "line-height", LineHeight);
        AddProperty(properties, "text-align", TextAlign);
        AddProperty(properties, "text-decoration", TextDecoration);
        AddProperty(properties, "text-transform", TextTransform);
        AddProperty(properties, "letter-spacing", LetterSpacing);

        AddProperty(properties, "box-shadow", BoxShadow);
        AddProperty(properties, "-webkit-box-orient", WebkitBoxOrient);
        AddProperty(properties, "-webkit-line-clamp", WebkitLineClamp);
        AddProperty(properties, "opacity", Opacity);
        AddProperty(properties, "mask-image", MaskImage);
        AddProperty(properties, "visibility", Visibility);
        AddProperty(properties, "pointer-events", PointerEvents);
        AddProperty(properties, "isolation", Isolation);
        AddProperty(properties, "overflow-anchor", OverflowAnchor);
        AddProperty(properties, "touch-action", TouchAction);
        AddProperty(properties, "outline", Outline);
        AddProperty(properties, "outline-offset", OutlineOffset);
        AddProperty(properties, "user-select", UserSelect);
        AddProperty(properties, "-webkit-user-select", UserSelect);
        AddProperty(properties, "scroll-margin-top", ScrollMarginTop);
        AddProperty(properties, "resize", Resize);
        AddProperty(properties, "caret-color", CaretColor);
        AddProperty(properties, "backdrop-filter", BackdropFilter);
        AddProperty(properties, "-webkit-backdrop-filter", BackdropFilter);
        AddProperty(properties, "cursor", Cursor);
        AddProperty(properties, "overflow", Overflow);
        AddProperty(properties, "overflow-x", OverflowX);
        AddProperty(properties, "overflow-y", OverflowY);
        AddProperty(properties, "overflow-clip-margin", OverflowClipMargin);
        AddProperty(properties, "transition", Transition);
        AddProperty(properties, "transform", Transform);
        AddProperty(properties, "transform-origin", TransformOrigin);
        AddProperty(properties, "translate", Translate);
        AddProperty(properties, "scale", Scale);
        AddProperty(properties, "animation", Animation);
        AddProperty(properties, "animation-delay", AnimationDelay);
        AddProperty(properties, "white-space", WhiteSpace);
        AddProperty(properties, "text-overflow", TextOverflow);
        AddProperty(properties, "box-sizing", BoxSizing);

        return properties;
    }

    /// <summary>
    /// Convert to CSS string for inline styles
    /// </summary>
    public string ToCssString()
    {
        var properties = EnumerateDeclarations()
            .Select(p => $"{p.Key}: {p.Value}")
            .ToList();

        // Custom properties come LAST — per-element inputs for generated-stylesheet mechanics
        // (e.g. --eq-loop-from); the tail position is part of the hydration cross-pin.
        if (CustomProperties != null)
        {
            foreach (var custom in CustomProperties)
                properties.Add($"{custom.Key}: {custom.Value}");
        }

        return string.Join("; ", properties);
    }

    private static void AddProperty(List<KeyValuePair<string, string>> properties, string name, object? value)
    {
        if (value == null) return;

        string cssValue;
        if (value is Enum)
        {
            // Enum member names (e.g. SpaceBetween) map to lowercase, hyphenated CSS keywords.
            cssValue = value.ToString()!.ToLowerInvariant()
                .Replace("flexstart", "flex-start")
                .Replace("safecenter", "safe center")
                .Replace("safeflexend", "safe flex-end")
                .Replace("flexend", "flex-end")
                .Replace("inlineblock", "inline-block")
                .Replace("inlineflex", "inline-flex")
                .Replace("inlinegrid", "inline-grid")
                .Replace("spacebetween", "space-between")
                .Replace("spacearound", "space-around")
                .Replace("spaceevenly", "space-evenly")
                .Replace("rowreverse", "row-reverse")
                .Replace("columnreverse", "column-reverse")
                .Replace("wrapreverse", "wrap-reverse")
                .Replace("rowdense", "row dense")
                .Replace("columndense", "column dense")
                .Replace("webkitbox", "-webkit-box");
        }
        else
        {
            // Arbitrary values — URLs, data: URIs, base64, custom properties — are
            // case-sensitive and must be preserved verbatim (never lowercased).
            cssValue = value.ToString()!;
        }

        properties.Add(new KeyValuePair<string, string>(name, cssValue));
    }
}
