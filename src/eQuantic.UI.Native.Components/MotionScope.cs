using eQuantic.UI.Native.Engine;
using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Components;

/// <summary>The frame clock for loop motion: offsets resolve as a PURE function of
/// <see cref="TimeMs"/> (deterministic frames — goldens pin a fixed t). Reduce Motion (spec §06)
/// replaces movement statically: the child renders at rest and the frame reports no active
/// motion, so the host stops burning frames.</summary>
/// <para>Top-level rather than nested since S6: the emit pass moved out of <see cref="PhotonRealizer"/>
/// into <c>EmitVisitor</c>, and this is that pass's clock. It is the realizer that hands one over,
/// not the realizer that reads it.</para>
internal sealed class MotionScope
{
    public MotionScope(double timeMs, bool reduced)
    {
        TimeMs = timeMs;
        Reduced = reduced;
    }

    public double TimeMs { get; }
    public bool Reduced { get; }

    /// <summary>Wave 3: anchored panels position against the viewport (Top/End placements).</summary>
    public float ViewportW { get; init; }
    public float ViewportH { get; init; }

    /// <summary>The part of the layout the window shows: the whole viewport, moved down by how far the host draws the
    /// screen above where it is laid out, for a field to clear the keyboard. What a surface offers and explains is placed
    /// inside it (#1024).</summary>
    public Rect InSight { get; init; }

    /// <summary>What the layout measured the frame's text with: a field of several lines breaks what it draws with it, a
    /// composition in flight included, which no layout measured.</summary>
    public Framework.ITextMeasurer TextMeasurer { get; init; } = Framework.ApproximateTextMeasurer.Instance;

    /// <summary>W4: the platform text service + per-host raster cache (null = placeholder bars).</summary>
    public Framework.ITextRasterizer? TextRasterizer { get; init; }
    public TextRasterCache? TextCache { get; init; }
    public Framework.IImageLoader? ImageLoader { get; init; }
    public DecodedImageCache? ImageCache { get; init; }

    /// <summary>W4: the platform icon service + per-host raster cache (null = disc placeholder).</summary>
    public Framework.IIconRasterizer? IconRasterizer { get; init; }
    public IconRasterCache? IconCache { get; init; }

    /// <summary>The host's cache of the tiles a box's patterns composite (#1937); null = the shared one.</summary>
    public PatternTileCache? PatternCache { get; init; }

    /// <summary>The host's cache of the stop textures its opacity masks draw with (#1938); null = the shared one.</summary>
    public OpacityStopCache? StopCache { get; init; }

    /// <summary>
    /// The transform the frame's root is drawn under, the render scale and what the host lays over it:
    /// what maps the window, the root's own box, into the device. A window-attached pattern is placed in the
    /// window mapped from here into the box's own space (#1937), so a scroll, which moves the box and not
    /// the window, leaves its tiles where they were.
    /// </summary>
    public Matrix2D Root { get; init; } = Matrix2D.Identity;

    /// <summary>The window, in device space: what <see cref="Shows"/> asks a picture's box to meet. Null for what is drawn
    /// apart from the frame, a carried item's copy or a Hero's picture, which is moved once it is drawn and is drawn
    /// whole.</summary>
    public Rect? Surface { get; init; }

    public float RenderScale { get; init; } = 1f;
    public TypeScale TypeScale { get; init; } = TypeScale.None;
    public bool Active { get; set; }

    /// <summary>The host's presence clock — the emit pass snapshots each live presence subtree's
    /// commands onto its position (the exit replay source). Null = no exit machinery (layout-only
    /// tests).</summary>
    public PresenceClock? Presences { get; init; }
    /// <summary>The host's flights (#1561): the paint walk says where each <see cref="Hero"/> is drawn. Null draws every
    /// Hero in place, as a tree drawn once and a picture are.</summary>
    public HeroClock? Heroes { get; init; }

    /// <summary>Spec S6 at PAINT time: the same clock layout uses for flex weights, so a box's
    /// colours, opacity, transform and shadow glide under its own <c>Transition</c>.</summary>
    public TransitionClock? Transitions { get; init; }

    /// <summary>
    /// <paramref name="source"/> decoded by the host's image loader, once per source while it is kept
    /// (<see cref="ImageCache"/>): what an <see cref="Image"/> draws and an <see cref="ImagePattern"/> tiles, so a source
    /// both use is decoded once. Null with no loader, or where the loader could not decode it. Asked only for what
    /// <see cref="Shows"/>, for a picture asked for counts as drawn by this frame and is kept.
    /// </summary>
    public TextureData? Decoded(string source)
    {
        if (ImageLoader is not { } loader) return null;
        return ImageCache is { } cache ? cache.Get(loader, source) : DecodedImageCache.Decode(loader, source);
    }

    /// <summary>
    /// Whether any of <paramref name="box"/> can be seen in the window, inside the clips around it (#3421). The walk
    /// paints a scrolled page whole, what stands past the window's edge included, and a picture there is neither decoded
    /// nor drawn: a page of photographs would hold every one of them, and count each as drawn at every frame.
    /// </summary>
    public bool Shows(DisplayListBuilder builder, in Rect box) => Surface is not { } surface || builder.Reaches(box, surface);

    /// <summary>
    /// This clock without the clocks that REMEMBER (presences, transitions and flights), for a subtree drawn a second
    /// time as a picture: a sortable item's copy (#1537). Its paint would otherwise become the subtree's
    /// exit snapshot, and its resting colours a transition the subtree glides toward and back every frame.
    /// </summary>
    public MotionScope Still() => new(TimeMs, Reduced)
    {
        ViewportW = ViewportW,
        ViewportH = ViewportH,
        TextMeasurer = TextMeasurer,
        TextRasterizer = TextRasterizer,
        TextCache = TextCache,
        ImageLoader = ImageLoader,
        ImageCache = ImageCache,
        IconRasterizer = IconRasterizer,
        IconCache = IconCache,
        PatternCache = PatternCache,
        StopCache = StopCache,
        Root = Root,
        RenderScale = RenderScale,
        TypeScale = TypeScale,
    };
}
