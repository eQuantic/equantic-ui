using eQuantic.UI.Primitives;

namespace eQuantic.UI.Web;

/// <summary>
/// A fill as a CSS background (#1937, #2528): the colour at the bottom as <c>background-color</c> and every
/// layer above it, in CSS's order, where the FIRST layer is on top. So the layers are written from the last to the
/// first, the reverse of the order Photon paints them in, and a box stacks its fill the same on both targets. The
/// runtime's twin is <c>backgroundLayers</c> in lowering/styles.ts.
/// <para>
/// Each list is written only when one of its entries is not CSS's default, and then in full, padded
/// with the default for every other layer, because CSS repeats a short list from its start. The size
/// list is written whenever the fill has artwork.
/// </para>
/// <para>
/// CSS clips <c>background-color</c> as it clips the bottom image, so a bottom colour whose clip differs from the
/// layer above it is written as an image of its own (<see cref="Blending"/> finds it there).
/// </para>
/// </summary>
internal sealed class BackgroundLayers
{
    private readonly List<BackgroundLayer> _layers = [];
    private readonly bool _sized;
    private readonly string _colorClip = BackgroundLayer.DefaultClip;
    private readonly string? _imageColor;

    /// <param name="fill">The box's, container's or text's fill.</param>
    /// <param name="theme">The theme a drawing tile reads its ink from.</param>
    /// <param name="bordered">Whether the box draws a border.</param>
    /// <param name="prefix">The letter of the custom properties of an image that varies.</param>
    public BackgroundLayers(Brush? fill, IAppTheme theme, bool bordered, string prefix = "p")
    {
        if (fill is null) return;
        IReadOnlyList<Brush> layers = fill is LayeredBrush layered ? layered.Layers : [fill];
        var first = 0;
        if (layers[0] is SolidBrush bottom && (layers.Count == 1 || layers[1].ClipTo == bottom.ClipTo))
        {
            Color = TokenCss.Value(bottom.Color);
            _colorClip = BrushLayers.Area(bottom.ClipTo);
            first = 1;
        }
        else if (layers[0] is SolidBrush clipped)
        {
            _imageColor = TokenCss.Value(clipped.Color);
        }
        var painter = new BrushLayers(theme, Variants, prefix, bordered);
        var index = layers.Skip(first).Count(layer => layer is not SolidBrush);
        for (var i = layers.Count - 1; i >= first; i--)
        {
            if (layers[i] is not SolidBrush) index--;
            _layers.AddRange(layers[i].Accept(painter, index));
        }
        _sized = layers.Any(layer => layer is Pattern) || _layers.Any(layer => layer.Size != BackgroundLayer.DefaultSize);
    }

    /// <summary>The colour under every image, or null when the fill's bottom is not a colour.</summary>
    public string? Color { get; }

    /// <summary>The per-element inputs of a layer whose image differs by mode or contrast: one custom
    /// property per variant, which stays inline on the element (<see cref="HtmlStyle.CustomProperties"/>).</summary>
    public Dictionary<string, string> Variants { get; } = new(StringComparer.Ordinal);

    public string? Images => _layers.Count == 0 ? null : string.Join(", ", _layers.Select(layer => layer.Image));

    public string? Sizes => _sized ? Every(layer => layer.Size) : null;

    public string? Repeats => List(layer => layer.Repeat, BackgroundLayer.DefaultRepeat);

    public string? Positions => List(layer => layer.Position, BackgroundLayer.DefaultPosition);

    public string? Origins => List(layer => layer.Origin, BackgroundLayer.DefaultOrigin);

    public string? Clips => _layers.Count == 0
        ? _colorClip != BackgroundLayer.DefaultClip ? _colorClip : null
        : List(layer => layer.Clip, BackgroundLayer.DefaultClip);

    public string? Attachments => List(layer => layer.Attachment, BackgroundLayer.DefaultAttachment);

    /// <summary>
    /// What a state writes so this fill replaces the box's others, at rest and in every state, whichever of their rules
    /// applies beside it: its colour, or <c>transparent</c>, and its images with every list. A fill with no image
    /// layer writes <c>background-image: none</c> only where one of <paramref name="others"/> has an image to clear,
    /// and its clip only where it or one of them states one: a box whose fills are all solids writes neither.
    /// </summary>
    public IEnumerable<(string Property, string Value)> Replacing(IReadOnlyList<BackgroundLayers> others)
    {
        yield return ("background-color", Color ?? "transparent");
        foreach (var (name, value) in Variants) yield return (name, value);
        if (_layers.Count == 0)
        {
            if (others.Any(other => other.Images is not null))
                yield return ("background-image", "none");
            if (_colorClip != BackgroundLayer.DefaultClip || others.Any(other => other.Clips is not null))
            {
                yield return ("-webkit-background-clip", _colorClip);
                yield return ("background-clip", _colorClip);
            }
            yield break;
        }
        yield return ("background-image", Images!);
        yield return ("background-size", Every(layer => layer.Size));
        yield return ("background-repeat", Every(layer => layer.Repeat));
        yield return ("background-position", Every(layer => layer.Position));
        yield return ("background-origin", Every(layer => layer.Origin));
        yield return ("-webkit-background-clip", Every(layer => layer.Clip));
        yield return ("background-clip", Every(layer => layer.Clip));
        yield return ("background-attachment", Every(layer => layer.Attachment));
    }

    /// <summary>
    /// The declaration that puts <paramref name="blend"/> of the fill's bottom colour where that colour is written: the
    /// <c>background-color</c>, blended from <c>transparent</c> where the bottom is no colour, or, for a colour clipped
    /// otherwise than the layer above it, the images with the bottom one painting the blend.
    /// </summary>
    public (string Property, string Value) Blending(Func<string, string> blend) => _imageColor is { } under
        ? ("background-image", string.Join(", ",
            _layers.SkipLast(1).Select(layer => layer.Image).Append(BrushLayers.ColorImage(blend(under)))))
        : ("background-color", blend(Color ?? "transparent"));

    /// <summary>Writes the colour, every list and the variants into <paramref name="style"/>.</summary>
    public void WriteInto(HtmlStyle style)
    {
        style.BackgroundColor = Color;
        style.BackgroundImage = Images;
        style.BackgroundSize = Sizes;
        style.BackgroundRepeat = Repeats;
        style.BackgroundPosition = Positions;
        style.BackgroundOrigin = Origins;
        style.BackgroundClip = Clips;
        style.BackgroundAttachment = Attachments;
        if (Variants.Count == 0) return;
        style.CustomProperties ??= new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var (name, value) in Variants) style.CustomProperties[name] = value;
    }

    private string Every(Func<BackgroundLayer, string> entry) => string.Join(", ", _layers.Select(entry));

    private string? List(Func<BackgroundLayer, string> entry, string standard) =>
        _layers.Any(layer => entry(layer) != standard) ? Every(entry) : null;
}
