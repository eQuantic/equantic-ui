namespace eQuantic.UI.Primitives;

/// <summary>
/// The Image node (spec A11): a picture in a box that is known before the file is read, with a fit mode,
/// per-corner radius clipping and alt text (empty = decorative).
/// <para>
/// The box follows from the two sizes and the aspect (#682): both given, they are the box and the fit draws the
/// picture in it; one given, the other is that size over or times the aspect; neither, the source's own size in dp,
/// its height its width over the aspect. The aspect is <see cref="AspectRatio"/> when declared, else the one the
/// source states (<see cref="ImageSource"/>). A fill with nothing to fill derives as an axis left out does. Layout
/// never waits for the file, and an image whose box needs an aspect nobody states is refused where it is built.
/// </para>
/// v1 fences: NineSlice, the loading/error states and the decode crossfade join with the asset
/// and animation systems.
/// </summary>
public sealed class Image : VisualNode
{
    public sealed override string NodeKind => "image";

    /// <summary>
    /// Every knob is a parameter the <c>Image</c> factory mirrors, so a screen writes
    /// <c>Image(src, 320, 200, focalPoint: new(0.3f, 0.4f))</c> and never an initializer (#2147). A focal point
    /// left out is the centre.
    /// </summary>
    /// <param name="source">The picture: an address, or an <see cref="ImageSource"/> that states its size.</param>
    /// <param name="width">
    /// The box's width: dp (a number converts), <see cref="SizeValue.Fill"/> for the width its parent offers, or
    /// left out, to follow from the height and the aspect.
    /// </param>
    /// <param name="height">The box's height, as <paramref name="width"/>.</param>
    /// <param name="fit">How the picture fills a box of another shape than its own.</param>
    /// <param name="label">What assistive tech announces; empty for decorative.</param>
    /// <param name="darkSource">The artwork of dark mode, drawn in the light one's box.</param>
    /// <param name="cornerRadius">The radius the box is clipped by.</param>
    /// <param name="focalPoint">The point of the picture its box is held by; the centre when left out.</param>
    /// <param name="zoom">How much closer than its fit the picture is drawn.</param>
    /// <param name="aspectRatio">The box's width over its height, 0 for none declared.</param>
    /// <exception cref="ArgumentOutOfRangeException">A size or a ratio below zero or not finite, a focal point outside
    /// 0..1 on an axis, or a zoom below 1 or not finite.</exception>
    /// <exception cref="ArgumentException">A box that needs an aspect or a size nobody states, or a dark artwork of
    /// another shape than the light one in a box read from them.</exception>
    public Image(ImageSource source, SizeValue width = default, SizeValue height = default,
        ImageFit fit = ImageFit.Cover, string label = "", ImageSource? darkSource = null,
        CornerRadii cornerRadius = default, Point? focalPoint = null, float zoom = 1, float aspectRatio = 0)
    {
        ArgumentNullException.ThrowIfNull(source);
        Source = source;
        Width = Sized(width, nameof(width));
        Height = Sized(height, nameof(height));
        Fit = fit;
        Label = label;
        DarkSource = darkSource;
        CornerRadius = cornerRadius;
        if (!(aspectRatio >= 0) || float.IsInfinity(aspectRatio))
            throw new ArgumentOutOfRangeException(nameof(aspectRatio), aspectRatio,
                "An aspect ratio is a width over a height, zero or more and finite; 0 declares none.");
        AspectRatio = aspectRatio;
        var focal = focalPoint ?? new Point(0.5f, 0.5f);
        if (!(focal.X is >= 0 and <= 1) || !(focal.Y is >= 0 and <= 1))
            throw new ArgumentOutOfRangeException(nameof(focalPoint), focal,
                "A focal point is a fraction of the picture on each axis, from 0 to 1.");
        if (!(zoom >= 1) || float.IsInfinity(zoom))
            throw new ArgumentOutOfRangeException(nameof(zoom), zoom,
                "A zoom draws the picture at its fit (1) or closer, never farther.");
        FocalPoint = focal;
        Zoom = zoom;
        RequireABox(source, width, height);
        RequireOneShape(source, width, height);
    }

    public ImageSource Source { get; }

    /// <summary>
    /// The artwork for DARK mode, when one image cannot serve both — a wordmark drawn in ink for
    /// light surfaces and in white for dark ones. Colors solve this with a
    /// <see cref="ColorToken"/> pair; artwork cannot, so the pair lives here and the realizer
    /// resolves it the same way: no branch in app code, no mode question asked. It is drawn in the
    /// box of the light one.
    /// <para>Null = one image serves both, which is the common case (photos, avatars).</para>
    /// </summary>
    public ImageSource? DarkSource { get; }

    /// <summary>The box's width as it was given: dp, a fill, the window less an inset, or left out
    /// (<see cref="SizeValue.Hug"/>).</summary>
    public SizeValue Width { get; }

    /// <summary>The box's height as it was given, as <see cref="Width"/>.</summary>
    public SizeValue Height { get; }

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

    /// <summary>The ratio the image declares, width over height; 0 when the source's own decides.</summary>
    public float AspectRatio { get; }

    /// <summary>The ratio an axis derives with: <see cref="AspectRatio"/> when declared, else the source's own, else 0.</summary>
    public float Aspect => AspectRatio > 0 ? AspectRatio : Source.Aspect;

    /// <summary>The height this image takes at <paramref name="width"/> dp: the given number, or the aspect's, and 0
    /// where no aspect is known.</summary>
    public float HeightAt(float width) =>
        Height.Kind == SizeKind.Fixed ? Height.Value : Aspect > 0 ? width / Aspect : 0;

    /// <summary>The width this image takes at <paramref name="height"/> dp: the given number, or the aspect's, and 0
    /// where no aspect is known.</summary>
    public float WidthAt(float height) =>
        Width.Kind == SizeKind.Fixed ? Width.Value : height * Aspect;

    private static SizeValue Sized(SizeValue value, string parameter) =>
        value.Kind == SizeKind.Fixed && (!(value.Value >= 0) || float.IsInfinity(value.Value))
            ? throw new ArgumentOutOfRangeException(parameter, value.Value, "A size in dp is zero or more, and finite.")
            : value;

    /// <summary>An axis left out follows from the other and the aspect, and both left out from the source's size: where
    /// either is missing, the box could not be laid out before the file arrives.</summary>
    private void RequireABox(ImageSource source, SizeValue width, SizeValue height)
    {
        var widthLeftOut = width.Kind == SizeKind.Hug;
        var heightLeftOut = height.Kind == SizeKind.Hug;
        if (widthLeftOut && heightLeftOut && source.Width <= 0)
            throw new ArgumentException(
                $"The image \"{source.Location}\" has neither a width nor a height, and its source states no size. "
                + "Give it a width or a height, or a source that states its size: a member of Images, or "
                + "new ImageSource(location, width, height).",
                nameof(width));
        if ((widthLeftOut || heightLeftOut) && Aspect <= 0)
        {
            var axis = widthLeftOut ? "width" : "height";
            throw new ArgumentException(
                $"The image \"{source.Location}\" leaves its {axis} out, and nothing states its aspect. "
                + $"Declare an aspectRatio, give the {axis}, or hand it a source that states its size: a member of Images, "
                + "or new ImageSource(location, width, height).",
                "aspectRatio");
        }
    }

    /// <summary>A box read from the sources' own aspects holds one shape: a pair that disagrees would be cropped in one
    /// mode only, the one nobody was looking at.</summary>
    private void RequireOneShape(ImageSource source, SizeValue width, SizeValue height)
    {
        if (AspectRatio > 0 || (width.Kind != SizeKind.Hug && height.Kind != SizeKind.Hug)) return;
        if (DarkSource is not { } dark || source.Aspect <= 0 || dark.Aspect <= 0) return;
        if (MathF.Abs(dark.Aspect - source.Aspect) <= source.Aspect / 100) return;
        throw new ArgumentException(
            $"The dark artwork of \"{source.Location}\" is {dark.Width} by {dark.Height}, and the light one is "
            + $"{source.Width} by {source.Height}: one box cannot hold both without cropping one of them. "
            + "Export the two at one shape, or declare an aspectRatio.",
            "darkSource");
    }

    public sealed override TResult Accept<TState, TResult>(
        IVisualNodeVisitor<TState, TResult> visitor, TState state) => visitor.Visit(this, state);
}
