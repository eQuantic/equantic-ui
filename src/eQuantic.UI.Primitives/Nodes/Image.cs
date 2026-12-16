namespace eQuantic.UI.Primitives;

/// <summary>Image fit modes (spec A11).</summary>
public enum ImageFit : byte
{
    /// <summary>Letterboxed inside the slot, whole source visible.</summary>
    Contain = 0,
    /// <summary>Center-crop fill (the default for photos).</summary>
    Cover = 1,
    /// <summary>Distorting fill — reserved for art that tolerates it.</summary>
    Stretch = 2,
}

/// <summary>
/// The Image node (spec A11): an EXPLICITLY sized slot (layout can never infer extent from an
/// undecoded source), fit mode, per-corner radius clipping, and alt text (empty = decorative).
/// v1 fences: NineSlice, the loading/error states and the decode crossfade join with the asset
/// and animation systems; the NATIVE realizer renders a SurfaceSubtle placeholder box under the
/// radius until the engine gains texture upload (the documented text-bars degradation pattern).
/// </summary>
public sealed class Image : VisualNode
{
    public sealed override string NodeKind => "image";

    /// <summary>
    /// Every knob is a parameter the <c>Image</c> factory mirrors, so a screen writes
    /// <c>Image(src, 320, 200, focalPoint: new(0.3f, 0.4f))</c> and never an initializer (#2147). A focal point
    /// left out is the centre.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">A focal point outside 0..1 on an axis, or a zoom below 1 or not
    /// finite.</exception>
    public Image(string source, float width, float height, ImageFit fit = ImageFit.Cover, string label = "",
        string? darkSource = null, CornerRadii cornerRadius = default, Point? focalPoint = null, float zoom = 1)
    {
        Source = source;
        Width = width;
        Height = height;
        Fit = fit;
        Label = label;
        DarkSource = darkSource;
        CornerRadius = cornerRadius;
        var focal = focalPoint ?? new Point(0.5f, 0.5f);
        if (!(focal.X is >= 0 and <= 1) || !(focal.Y is >= 0 and <= 1))
            throw new ArgumentOutOfRangeException(nameof(focalPoint), focal,
                "A focal point is a fraction of the picture on each axis, from 0 to 1.");
        if (!(zoom >= 1) || float.IsInfinity(zoom))
            throw new ArgumentOutOfRangeException(nameof(zoom), zoom,
                "A zoom draws the picture at its fit (1) or closer, never farther.");
        FocalPoint = focal;
        Zoom = zoom;
    }

    public string Source { get; }

    /// <summary>
    /// The artwork for DARK mode, when one image cannot serve both — a wordmark drawn in ink for
    /// light surfaces and in white for dark ones. Colors solve this with a
    /// <see cref="ColorToken"/> pair; artwork cannot, so the pair lives here and the realizer
    /// resolves it the same way: no branch in app code, no mode question asked.
    /// <para>Null = one image serves both, which is the common case (photos, avatars).</para>
    /// </summary>
    public string? DarkSource { get; }
    public float Width { get; }
    public float Height { get; }
    public ImageFit Fit { get; init; }

    /// <summary>Empty string = decorative (per HTML semantics).</summary>
    public string Label { get; init; }

    /// <summary>Radius token clips via rrect — per-corner allowed (spec A11).</summary>
    public CornerRadii CornerRadius { get; }

    /// <summary>
    /// The point of the picture its box is held by, as fractions of the picture from its top-left
    /// corner (0..1 on each axis): the point of the picture at that fraction stands at the same fraction
    /// of the box, so a photograph cropped by <see cref="ImageFit.Cover"/> keeps its subject in the frame
    /// wherever it sits (#1785). The centre, the default, is the crop the fit makes on its own.
    /// <para>
    /// The rule needs nothing of the picture but the fit, which the browser knows before the picture has
    /// loaded: it is the one a page lays out in CSS, and Photon computes it the same way. It is Flutter's
    /// <c>Image.alignment</c> given as a <c>FractionalOffset</c>.
    /// </para>
    /// </summary>
    public Point FocalPoint { get; }

    /// <summary>
    /// How much closer than its fit the picture is drawn, around <see cref="FocalPoint"/>: 1, the default,
    /// is the fit itself, and 1.5 draws it half as large again. The focal point keeps its place in the
    /// box, so a zoomed picture still fills the frame and never shows past its own edge (#1785).
    /// </summary>
    public float Zoom { get; }

    public sealed override TResult Accept<TState, TResult>(
        IVisualNodeVisitor<TState, TResult> visitor, TState state) => visitor.Visit(this, state);
}
