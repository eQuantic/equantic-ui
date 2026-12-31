using eQuantic.UI.Primitives;
namespace eQuantic.UI.Native.Engine;

public enum DrawCommandKind : byte
{
    /// <summary>Fill the whole surface with <see cref="DrawCommand.Paint"/>'s color (no blending).</summary>
    Clear = 0,

    /// <summary>Fill a rounded rectangle (radius 0 = rect; radius = half-size = circle/pill).</summary>
    FillRRect = 1,

    /// <summary>Stroke a rounded rectangle's edge with a centered band of <see cref="DrawCommand.StrokeWidth"/>.</summary>
    StrokeRRect = 2,

    /// <summary>The §05 analytic rrect shadow — <see cref="DrawCommand.StrokeWidth"/> carries the BLUR;
    /// offset/spread are baked into <see cref="DrawCommand.Shape"/> by the builder.</summary>
    ShadowRRect = 3,

    /// <summary>Begin a GROUP-opacity layer (spec S1): commands until the matching
    /// <see cref="EndLayer"/> composite as ONE surface at <see cref="DrawCommand.StrokeWidth"/>
    /// (the layer ALPHA riding the scalar slot, like blur does for shadows). With a gradient
    /// <see cref="DrawCommand.Paint"/> it is a MASKED layer (#1938): the surface also multiplies by the
    /// gradient's opacity at every point, as <see cref="LayerOpacityMask"/> says. With a
    /// <see cref="DrawCommand.LayerBlur"/> the surface is blurred before it is composited (#2914).</summary>
    BeginLayer = 4,

    /// <summary>Composite the current layer onto the surface below at its alpha.</summary>
    EndLayer = 5,

    /// <summary>W4: fill <see cref="DrawCommand.Shape"/>'s rect sampling the A8 texture
    /// (<see cref="DrawCommand.TextureId"/>) as coverage, tinted by the paint color — text
    /// blocks and (later) images. Nearest sampling: rasters are generated at device scale.</summary>
    Texture = 6,

    /// <summary>
    /// Frosted glass (W3): everything drawn SO FAR, blurred by the dual-Kawase pyramid at
    /// <see cref="DrawCommand.StrokeWidth"/> (device px), composites back INSIDE
    /// <see cref="DrawCommand.Clip"/> — the region rrect, baked to device space by the builder
    /// exactly like a clip. Draw it BEFORE the translucent fill that sits on the glass. FENCE: only
    /// honored at the top level — inside a group-opacity layer the command is skipped (the layer is
    /// isolated from the backdrop; blurring through it needs the layer's own backdrop chain).
    /// </summary>
    BackdropBlur = 7,

    /// <summary>
    /// W1 (docs/DESKTOP-PLAN.md): fill an ANNULAR SECTOR — a ring slice. One more shape in the SDF
    /// family, NOT a path engine. Slot reuse, the flat-command idiom StrokeWidth already set:
    /// <see cref="DrawCommand.Shape"/>.Rect is the bounding square (center + outer radius), and
    /// Radii carries [inner radius, start angle, end angle, corner rounding] — angles in radians,
    /// 0 along +X, increasing toward +Y (y grows down: clockwise on screen).
    /// </summary>
    FillAnnularSector = 8,

    /// <summary>
    /// A tile layer (#1937): <see cref="DrawCommand.Shape"/>'s rect is the area the tiles cover, and
    /// the Rgba8 texture (<see cref="DrawCommand.TextureId"/>) holds ONE tile, repeated over it as
    /// <see cref="DrawCommand.Tiling"/> says, in one draw however many tiles show. Slot reuse, the
    /// idiom <see cref="FillAnnularSector"/> set, so the command costs no byte more than before: the
    /// shape's radii carry the extent and the repeat flags, the paint's two points the origin and the
    /// period, and <see cref="DrawCommand.StrokeWidth"/> the opacity, unquantized, as
    /// <see cref="BeginLayer"/> carries its alpha. The rounded clip is the baked
    /// <see cref="DrawCommand.Clip"/>.
    /// </summary>
    TiledTexture = 9,

    /// <summary>
    /// A border (#712): the band between <see cref="DrawCommand.Shape"/> and the shape inside it by four widths, a
    /// corner's inner curve an ellipse's arc where the two widths that meet there differ, as CSS shapes it. A command
    /// paints the sides that share a colour and a line, the pixel on the seam between two commands a mix of the two, and a
    /// dashed or dotted line runs as <see cref="Sdf.Border"/> says. Slot reuse, the idiom <see cref="FillAnnularSector"/>
    /// set, so the command costs no byte more: the solid paint's two points carry the widths, its end colour the alphas of
    /// the sides painted over this one, and <see cref="DrawCommand.StrokeWidth"/> the sides painted and the line.
    /// </summary>
    Border = 10,
}

/// <summary>
/// An A8 coverage bitmap a draw command samples (W4 text: one raster per Text block, tinted by the
/// command's paint). Referenced by index into the display list's texture table; equality is
/// IDENTITY (the caches reuse instances), never a byte compare.
/// </summary>
public sealed class TextureData
{
    public TextureData(int width, int height, byte[] alpha)
    {
        Width = width;
        Height = height;
        Alpha = alpha;
        Format = TextureFormat.A8;
    }

    private TextureData(int width, int height, byte[] pixels, TextureFormat format)
    {
        Width = width;
        Height = height;
        Alpha = pixels;
        Format = format;
    }

    /// <summary>W4 images: straight sRGB RGBA bytes (4 per pixel) — rasterizers premultiply.</summary>
    public static TextureData Rgba(int width, int height, byte[] rgba) =>
        new(width, height, rgba, TextureFormat.Rgba8);

    /// <summary>
    /// A DATA texture of 32-bit floats, <paramref name="values"/> row by row (#1938): each is four
    /// little-endian bytes in <see cref="Alpha"/>, never decoded, read by the shaders only with <c>Load</c>
    /// and never through a sampler, so no filter can touch a value. What an opacity mask's stops live in.
    /// </summary>
    public static TextureData Floats(int width, int height, ReadOnlySpan<float> values)
    {
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(width, 0);
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(height, 0);
        if (values.Length != width * height)
            throw new ArgumentException($"A {width} × {height} texture holds {width * height} values, not {values.Length}.", nameof(values));
        var bytes = new byte[values.Length * sizeof(float)];
        for (var i = 0; i < values.Length; i++)
            System.Buffers.Binary.BinaryPrimitives.WriteSingleLittleEndian(bytes.AsSpan(i * sizeof(float)), values[i]);
        return new TextureData(width, height, bytes, TextureFormat.R32Float);
    }

    /// <summary>The float at column <paramref name="x"/> of row <paramref name="y"/> of a
    /// <see cref="TextureFormat.R32Float"/> texture, exactly as <see cref="Floats"/> stored it. The engine's own read
    /// (the Reference backend's mask), so internal: a column past the row would read the next row's first value, and
    /// is refused.</summary>
    internal float FloatAt(int x, int y)
    {
        if (Format != TextureFormat.R32Float)
            throw new InvalidOperationException($"A {Format} texture holds no floats.");
        if ((uint)x >= (uint)Width)
            throw new ArgumentOutOfRangeException(nameof(x), x, $"A column of a texture {Width} wide.");
        if ((uint)y >= (uint)Height)
            throw new ArgumentOutOfRangeException(nameof(y), y, $"A row of a texture {Height} high.");
        return System.Buffers.Binary.BinaryPrimitives.ReadSingleLittleEndian(Alpha.AsSpan((y * Width + x) * sizeof(float)));
    }

    public int Width { get; }
    public int Height { get; }

    /// <summary>A8: one coverage byte per pixel. Rgba8: 4 straight-sRGB bytes per pixel.</summary>
    public byte[] Alpha { get; }

    public TextureFormat Format { get; }

    /// <summary>
    /// Bumped after mutating <see cref="Alpha"/> IN PLACE — a live camera writes each frame into
    /// the same instance and increments this, and the renderer re-uploads when the number moved.
    /// Static rasters never touch it. This is what keeps a 30 fps feed in ONE slot of the
    /// renderer's identity-keyed cache, its upload replaced as the number moves, instead of a new
    /// instance per frame for the renderer to upload and then let go.
    /// </summary>
    public int Version { get; set; }
}

/// <summary>How a <see cref="TextureData"/>'s bytes are interpreted.</summary>
public enum TextureFormat : byte
{
    /// <summary>Coverage-only; the draw command's paint is the color (text, icons).</summary>
    A8 = 0,

    /// <summary>Straight sRGB color with alpha (images, color glyphs) — a flat tint gives its opacity and
    /// no colour; a gradient is ignored.</summary>
    Rgba8 = 1,

    /// <summary>
    /// One IEEE 754 single per texel, four little-endian bytes (#1938): DATA, never decoded (no sRGB view, no
    /// normalization) and read only by <c>Load</c>, never through a sampler. An opacity mask's stops, and a
    /// gradient's (<see cref="ColorStops"/>).
    /// </summary>
    R32Float = 2,
}

/// <summary>
/// One flat, heap-free draw command. <see cref="Shape"/> is in LOCAL space; <see cref="Transform"/>
/// maps local → device (baked by the builder from its transform stack, so rasterizers never track
/// state). Radii are pre-normalized by the builder.
/// </summary>
public readonly record struct DrawCommand
{
    public DrawCommandKind Kind { get; init; }
    public RRect Shape { get; init; }
    public Paint Paint { get; init; }
    public float StrokeWidth { get; init; }
    public Matrix2D Transform { get; init; }

    /// <summary>Index into <see cref="DisplayList.Textures"/> for <see cref="DrawCommandKind.Texture"/>,
    /// <see cref="DrawCommandKind.TiledTexture"/> and a masked <see cref="DrawCommandKind.BeginLayer"/>, whose texture
    /// holds the mask's stops (<see cref="OpacityMask"/>); -1 otherwise.</summary>
    public int TextureId { get; init; }

    /// <summary>DEVICE-space rounded-rect clip baked by the builder (like the transform), or null =
    /// unclipped. Rasterizers multiply pixel coverage by the clip's SDF coverage — anti-aliased clip
    /// edges by construction.</summary>
    public RRect? Clip { get; init; }

    /// <summary>Whether a <see cref="DrawCommandKind.Texture"/>'s A8 coverage is text's glyphs, whose edges take
    /// <see cref="GlyphCoverage"/> so text keeps its weight (#1953); an icon's or an artwork's coverage does not.</summary>
    public bool Glyphs { get; init; }

    /// <summary>How a <see cref="DrawCommandKind.TiledTexture"/> repeats its texture, read from the slots
    /// its kind reuses; <c>default</c> for every other kind.</summary>
    public Tiling Tiling => Kind == DrawCommandKind.TiledTexture
        ? new Tiling(Paint.GradientStart, new Size(Paint.GradientEnd.X, Paint.GradientEnd.Y),
            new Size(Shape.Radii.TopLeft, Shape.Radii.TopRight), Shape.Radii.BottomRight > 0, Shape.Radii.BottomLeft > 0)
        : default;

    /// <summary>The shadow a <see cref="DrawCommandKind.ShadowRRect"/> paints (#2482), read from the slots its kind reuses,
    /// its blurred shape derived from <see cref="Shape"/>, the box it is cut against; null for every other kind.</summary>
    public ShadowCast? Shadow => Kind == DrawCommandKind.ShadowRRect
        ? new ShadowCast(Paint.GradientStart, StrokeWidth, Paint.GradientEnd.X, Paint.GradientEnd.Y > 0,
            Sdf.ShadowShape(Shape, Paint.GradientStart, Paint.GradientEnd.X, Paint.GradientEnd.Y > 0),
            MathF.Max(0, -Paint.GradientEnd.Y))
        : null;

    /// <summary>The border a <see cref="DrawCommandKind.Border"/> paints (#712), read from the slots its kind reuses; null
    /// for every other kind.</summary>
    public BorderStroke? Border => Kind == DrawCommandKind.Border
        ? new BorderStroke(
            new ResolvedInsets(Paint.GradientStart.X, Paint.GradientStart.Y, Paint.GradientEnd.X, Paint.GradientEnd.Y),
            (BorderSides)((int)StrokeWidth & 15),
            (BorderLine)((int)StrokeWidth >> 4),
            new ResolvedInsets(Paint.EndColor.R / 255f, Paint.EndColor.G / 255f, Paint.EndColor.B / 255f, Paint.EndColor.A / 255f))
        : null;

    /// <summary>The mask of a <see cref="DrawCommandKind.BeginLayer"/> that carries one (#1938), read from the slots
    /// it reuses; null for every other command, and for a plain group layer, whose paint stays solid.</summary>
    public LayerOpacityMask? OpacityMask => Kind == DrawCommandKind.BeginLayer && Paint.Kind != PaintKind.Solid
        ? new LayerOpacityMask(Shape.Rect, Paint.Kind, Paint.GradientStart, Paint.GradientEnd, StrokeWidth)
        : null;

    /// <summary>How far a <see cref="DrawCommandKind.BeginLayer"/> blurs what it holds (#2914): a Gaussian's standard
    /// deviation in the local space of <see cref="Transform"/>, read from the slot it reuses; 0 for every other command
    /// and for a layer that is not blurred.</summary>
    public float LayerBlur => Kind == DrawCommandKind.BeginLayer && Paint.Kind == PaintKind.Solid ? Shape.Radii.TopLeft : 0;

    /// <summary>This command moved by <paramref name="offset"/>, a matrix in DEVICE space: its transform composed with
    /// it, and what is baked in device pixels taken where it goes, exactly for a translation and a scale. A clip that is
    /// turned is the box around it, as the builder's own is (<see cref="DisplayListBuilder.PushClip"/>).</summary>
    internal DrawCommand MovedBy(in Matrix2D offset)
    {
        var scale = offset.AverageScale();
        return this with
        {
            Transform = Transform * offset,
            Clip = Clip is { } baked ? Moved(baked, offset, scale) : null,
            // A backdrop's blur is baked in device pixels, unlike a shadow's, which its own transform scales.
            StrokeWidth = Kind == DrawCommandKind.BackdropBlur ? StrokeWidth * scale : StrokeWidth,
        };
    }

    /// <summary>A clip baked in device space, where <paramref name="offset"/> takes it.</summary>
    private static RRect Moved(in RRect clip, in Matrix2D offset, float scale)
    {
        var r = clip.Rect;
        // A move alone keeps the clip's size to the bit: its edges are on whole pixels already.
        if (offset is { M11: 1, M12: 0, M21: 0, M22: 1 })
            return clip with { Rect = new Rect(r.X + offset.M31, r.Y + offset.M32, r.Width, r.Height) };
        var radii = clip.Radii;
        return new RRect(offset.TransformBounds(r), new CornerRadii(radii.TopLeft * scale, radii.TopRight * scale,
            radii.BottomRight * scale, radii.BottomLeft * scale));
    }

    /// <summary><see cref="LayerBlur"/> in device pixels along each axis, as large as the pyramid draws.</summary>
    internal (float X, float Y) DeviceBlur
    {
        get
        {
            return (Drawn(LayerBlur * MathF.Sqrt(Transform.M11 * Transform.M11 + Transform.M21 * Transform.M21)),
                Drawn(LayerBlur * MathF.Sqrt(Transform.M12 * Transform.M12 + Transform.M22 * Transform.M22)));

            // A deviation that is not a number blurs nothing.
            static float Drawn(float deviation) => deviation > 0 ? MathF.Min(deviation, BlurKernel.LargestDeviation) : 0;
        }
    }
}

/// <summary>
/// An immutable recorded frame: the flat sequence of draw commands a backend consumes. v1 wraps an
/// array; the arena/struct-of-arrays layout (plan W3) replaces the storage without changing consumers.
/// </summary>
public sealed class DisplayList
{
    private static readonly TextureData[] NoTextures = Array.Empty<TextureData>();
    private readonly DrawCommand[] _commands;
    private readonly TextureData[] _textures;

    internal DisplayList(DrawCommand[] commands, TextureData[]? textures = null)
    {
        _commands = commands;
        _textures = textures ?? NoTextures;
    }

    public ReadOnlySpan<DrawCommand> Commands => _commands;
    public int Count => _commands.Length;

    /// <summary>The frame's texture table (<see cref="DrawCommand.TextureId"/> indexes here).</summary>
    public IReadOnlyList<TextureData> Textures => _textures;

    /// <summary>
    /// Whether anything the layer that begins at command <paramref name="begin"/> draws can reach a pixel of a
    /// surface <paramref name="width"/> by <paramref name="height"/> (#2038). A layer that cannot is drawn by no
    /// renderer: it takes no target and composites nothing, and no pixel changes, because everything it holds
    /// lands outside the surface. A group-opacity layer, a backdrop's and a masked one alike, scrolled below the
    /// fold, costs nothing.
    /// <para>
    /// The answer is CONSERVATIVE, read from the commands as recorded, so a replayed scope answers with the offset
    /// its commands carry. Each command reaches the device bounds of its shape under its transform, widened by its
    /// stroke's half, its shadow's blur (whose falloff ends at three quarters of it) and its edge's anti-aliasing, as
    /// each renderer ramps it, and cut by its clip; a masked layer reaches no further than its own rect does, so one
    /// whose rect misses the surface reaches nothing, whatever it holds. A command whose reach is not a number
    /// reaches everything, and so does any other scope with no end, which no builder makes and the renderers refuse
    /// on their own.
    /// </para>
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="begin"/> is not the index of a
    /// <see cref="DrawCommandKind.BeginLayer"/> of this list.</exception>
    public bool LayerMeetsSurface(int begin, int width, int height)
    {
        var commands = Commands;
        if ((uint)begin >= (uint)commands.Length || commands[begin].Kind != DrawCommandKind.BeginLayer)
            throw new ArgumentOutOfRangeException(nameof(begin), begin, "Not the index of a BeginLayer of this list.");

        if (commands[begin].LayerBlur > 0) return !PaintedBy(begin, width, height, out _, out _).IsEmpty;

        var limit = new Bounds(0, 0, width, height);
        if (commands[begin].OpacityMask is not null)
        {
            limit = limit.Cut(Reach(in commands[begin]));
            if (limit.IsEmpty) return false;
        }

        var depth = 0;
        for (var i = begin; i < commands.Length; i++)
        {
            ref readonly var command = ref commands[i];
            switch (command.Kind)
            {
                // A blurred layer inside this one paints past what it holds, and is cut by its own clip.
                case DrawCommandKind.BeginLayer when i > begin && command.LayerBlur > 0:
                    if (!limit.Cut(ReachOfLayer(i, out i)).IsEmpty) return true;
                    continue;
                case DrawCommandKind.BeginLayer:
                    depth++;
                    continue;
                case DrawCommandKind.EndLayer:
                    if (--depth == 0) return false;
                    continue;
                // Inside a layer both renderers skip a backdrop: it is fenced, and draws nothing there.
                case DrawCommandKind.BackdropBlur:
                    continue;
                case DrawCommandKind.Clear:
                    return true;
                default:
                    if (!limit.Cut(Reach(in command)).IsEmpty) return true;
                    continue;
            }
        }

        return true;
    }

    /// <summary>
    /// The blurred layer that begins at command <paramref name="begin"/>, ready for a target of its own on a surface
    /// <paramref name="width"/> by <paramref name="height"/>, or null when nothing of it, its spread included, reaches the
    /// surface. NORMATIVE: every renderer draws the content it answers, blurs it with its kernel and composites it once
    /// where it stands, at the layer's alpha and through the layer's clip, so a blur is applied before the box's opacity
    /// and before what cuts the box, as CSS orders a <c>filter</c>.
    /// </summary>
    /// <exception cref="ArgumentException">The command at <paramref name="begin"/> begins no blurred layer.</exception>
    public BlurredLayer? BlurredLayerAt(int begin, int width, int height)
    {
        if ((uint)begin >= (uint)_commands.Length || !(_commands[begin].LayerBlur > 0))
            throw new ArgumentException($"No blurred layer begins at command {begin}.", nameof(begin));
        var painted = PaintedBy(begin, width, height, out var spread, out var end);
        if (painted.IsEmpty) return null;

        var (deviationX, deviationY) = _commands[begin].DeviceBlur;
        var kernel = BlurKernel.Gaussian(deviationX, deviationY);
        // Whole halvings, so no level drops a row, and steps large enough that a box that moves keeps its target's size.
        var step = Math.Max(32, 1 << kernel.Levels);
        var (spreadX, spreadY) = SpreadOf(in _commands[begin]);
        var (x, across) = Side(painted.Left, painted.Right, spread.Left, spread.Right, spreadX, step);
        var (y, down) = Side(painted.Top, painted.Bottom, spread.Top, spread.Bottom, spreadY, step);

        var content = new List<DrawCommand>(end - begin - 1);
        var moved = Matrix2D.Translation(-x, -y);
        foreach (ref readonly var command in _commands.AsSpan(begin + 1, end - begin - 1))
        {
            // What lies behind the layer is not in its target, so a backdrop inside it blurs nothing, as in any layer. Left
            // out here, or a renderer that draws the content as a frame of its own would take it for a frame's.
            if (command.Kind != DrawCommandKind.BackdropBlur) content.Add(command.MovedBy(moved));
        }
        return new BlurredLayer(new DisplayList(content.ToArray(), _textures), x, y, across, down, kernel);
    }

    // A Gaussian ends for the eye at three deviations: what is left past them is a seventh of a percent.
    private const float SpreadInDeviations = 3;

    // Every GPU the backends run on takes a target this long.
    private const float LongestTarget = 4096;

    /// <summary>
    /// Where a blurred layer's target begins along one axis and how long it is. It is what the layer paints of the surface
    /// with a spread around it, for a pyramid repeats its target's last row past the edge, and a coarse level's last row is a
    /// block of pixels: a target that ended with what it holds blurred a box beside the window's edge against itself. So a
    /// side of it lies where the spread has ended, or a spread away from every pixel painted. It begins a whole number of
    /// steps from where the layer's own spread begins, so the pyramid's blocks lie on the same pixels of a box whatever cuts
    /// it: they followed the cut, and a box that scrolled under a window's edge shimmered.
    /// </summary>
    private static (int At, int Length) Side(float near, float far, float first, float last, float spread, int step)
    {
        // Past the longest target the room around what is painted is cut short, never what is painted. The whole steps add
        // less than one at each end.
        var room = MathF.Min(spread, MathF.Max(0, (LongestTarget - 2 * step - (far - near)) / 2));
        var at = (int)MathF.Floor(MathF.Max(near - room, first));
        // Past this a pixel is less than a float tells apart, and what holds everything begins nowhere.
        if (MathF.Abs(first) < 1 << 24) at -= (at - (int)MathF.Floor(first)) % step;
        var length = (int)MathF.Ceiling(MathF.Min(far + room, last)) - at;
        return (at, (length + step - 1) / step * step);
    }

    /// <summary>What the blurred layer that begins at <paramref name="begin"/> paints of a surface, all that it paints with
    /// its <paramref name="spread"/>, and where it ends.</summary>
    private Bounds PaintedBy(int begin, int width, int height, out Bounds spread, out int end)
    {
        ref readonly var command = ref _commands[begin];
        var held = ReachOfContent(begin, out end);
        var seen = new Bounds(0, 0, width, height);
        if (command.Clip is { } clip) seen = seen.Cut(Bounds.Around(clip.Rect));
        var (spreadX, spreadY) = SpreadOf(in command);
        spread = held.Grown(spreadX, spreadY);
        var painted = spread.Cut(seen);
        // A clip that is not a number cuts nothing here, as it leaves a command its whole surface.
        return painted.IsNumber ? painted : new Bounds(0, 0, width, height);
    }

    internal static (float X, float Y) SpreadOf(in DrawCommand layer)
    {
        var (x, y) = layer.DeviceBlur;
        return (MathF.Ceiling(x * SpreadInDeviations), MathF.Ceiling(y * SpreadInDeviations));
    }

    /// <summary>What the layer that begins at <paramref name="begin"/> can paint: what it holds, spread by its blur and cut
    /// by its clip, or cut by its mask.</summary>
    private Bounds ReachOfLayer(int begin, out int end)
    {
        ref readonly var command = ref _commands[begin];
        var reach = ReachOfContent(begin, out end);
        if (command.OpacityMask is not null) return reach.Cut(Reach(in command));
        if (!(command.LayerBlur > 0)) return reach;
        var (spreadX, spreadY) = SpreadOf(in command);
        reach = reach.Grown(spreadX, spreadY);
        return command.Clip is { } clip ? reach.Cut(Bounds.Around(clip.Rect)) : reach;
    }

    /// <summary>The box around everything the layer that begins at <paramref name="begin"/> holds, and the index of the
    /// command that ends it.</summary>
    private Bounds ReachOfContent(int begin, out int end)
    {
        var reach = Bounds.Nothing;
        for (var i = begin + 1; i < _commands.Length; i++)
        {
            ref readonly var command = ref _commands[i];
            switch (command.Kind)
            {
                case DrawCommandKind.EndLayer:
                    end = i;
                    return reach.IsNumber ? reach : Bounds.Everything;
                case DrawCommandKind.BeginLayer:
                    reach = reach.With(ReachOfLayer(i, out i));
                    continue;
                case DrawCommandKind.BackdropBlur:
                    continue;
                case DrawCommandKind.Clear:
                    reach = Bounds.Everything;
                    continue;
                default:
                    reach = reach.With(Reach(in command));
                    continue;
            }
        }
        // No builder makes a layer with no end, and the renderers refuse one on their own.
        end = _commands.Length;
        return Bounds.Everything;
    }

    /// <summary>The device pixels <paramref name="command"/> can paint, at most: its shape's bounds under its
    /// transform, widened by what it paints beyond the shape and by its edge's anti-aliasing, and cut by its clip.
    /// The anti-aliasing is counted twice over, as each renderer ramps an edge: the Reference over half a pixel at the
    /// transform's AVERAGE scale, which is a local half-pixel and reaches further than a device pixel along an axis
    /// stretched past the average, and the GPU over half a device pixel, which the device pixel added after the
    /// transform covers.</summary>
    private static Bounds Reach(in DrawCommand command)
    {
        var painted = command.Shape.Rect;
        var beyond = command.Kind == DrawCommandKind.StrokeRRect ? MathF.Max(0, command.StrokeWidth) / 2 : 0f;
        // An outer shadow paints its blurred shape out to three standard deviations, one and a half blurs; an inner one
        // paints inside its box alone.
        if (command.Shadow is { Inner: false } cast)
        {
            painted = cast.Shape.Rect;
            beyond = MathF.Max(0, cast.Blur) * 1.5f;
        }
        var scale = command.Transform.AverageScale();
        var ramp = scale > 0 ? 0.5f / scale : 0f;
        var device = command.Transform.TransformBounds(painted.Inflate(beyond + ramp));
        var reach = new Bounds(device.Left - 1, device.Top - 1, device.Right + 1, device.Bottom + 1);
        if (command.Clip is { } clip)
            reach = reach.Cut(Bounds.Around(clip.Rect));
        return reach;
    }

    /// <summary>
    /// The pixels of a surface <paramref name="width"/> by <paramref name="height"/> that <paramref name="command"/>
    /// can paint (#2608): <see cref="Reach"/> rounded outward to whole pixels and cut to the surface, so a GPU draw of
    /// the command shades nothing else. A command that reaches no pixel of the surface answers an empty rectangle,
    /// which no renderer draws, and one whose reach is not a number answers the whole surface, as
    /// <see cref="LayerMeetsSurface"/> reads it.
    /// </summary>
    internal static RhiScissor ScissorOf(in DrawCommand command, int width, int height) =>
        Scissor(Reach(in command), width, height);

    /// <summary>Whether anything painted inside <paramref name="device"/>, a box of device pixels cut by
    /// <paramref name="clip"/> and spread by <paramref name="spread"/> pixels of blur, lies on <paramref name="surface"/>. A
    /// box with an edge that is not a number does, as a command's reach would.</summary>
    internal static bool Meets(Rect device, RRect? clip, float spread, Rect surface)
    {
        var reach = Edges(device);
        if (clip is { } cut) reach = reach.Cut(Edges(cut.Rect));
        return !reach.Grown(spread, spread).Cut(Edges(surface)).IsEmpty;

        static Bounds Edges(Rect rect) => new(rect.Left, rect.Top, rect.Right, rect.Bottom);
    }

    /// <summary>The pixels of a surface <paramref name="width"/> by <paramref name="height"/> that a region
    /// painted through <paramref name="region"/>, a device-space rounded rectangle, can reach: its rect widened by the
    /// pixel its edge's anti-aliasing and the rounding of the rect add, as <see cref="Reach"/> widens a clip.</summary>
    internal static RhiScissor ScissorOfRegion(RRect region, int width, int height) =>
        Scissor(Bounds.Around(region.Rect), width, height);

    private static RhiScissor Scissor(Bounds reach, int width, int height)
    {
        if (float.IsNaN(reach.Left) || float.IsNaN(reach.Top) || float.IsNaN(reach.Right) || float.IsNaN(reach.Bottom))
            return RhiScissor.Surface(width, height);

        // Cut to the surface in floats first, so an infinite edge never meets the cast to an int.
        var left = (int)MathF.Floor(Math.Clamp(reach.Left, 0, width));
        var top = (int)MathF.Floor(Math.Clamp(reach.Top, 0, height));
        var right = (int)MathF.Ceiling(Math.Clamp(reach.Right, 0, width));
        var bottom = (int)MathF.Ceiling(Math.Clamp(reach.Bottom, 0, height));
        return right <= left || bottom <= top ? default : new RhiScissor(left, top, right - left, bottom - top);
    }

    /// <summary>
    /// A device-space box by its edges. Empty only when all four edges are numbers and the box has none of the area
    /// between them: a box with a NaN edge, on either axis, is never empty, so a command whose transform or clip
    /// made one reaches everything rather than nothing. A transform carries a NaN into both axes, but a clip, baked
    /// in device space, can bring one into a single axis, and the other axis then decides nothing.
    /// </summary>
    private readonly record struct Bounds(float Left, float Top, float Right, float Bottom)
    {
        public static Bounds Nothing => new(float.PositiveInfinity, float.PositiveInfinity, float.NegativeInfinity, float.NegativeInfinity);

        public static Bounds Everything => new(float.NegativeInfinity, float.NegativeInfinity, float.PositiveInfinity, float.PositiveInfinity);

        /// <summary>A device-space rect and the pixel its edge's anti-aliasing adds around it.</summary>
        public static Bounds Around(Rect rect) => new(rect.Left - 1, rect.Top - 1, rect.Right + 1, rect.Bottom + 1);

        public bool IsNumber => !(float.IsNaN(Left) || float.IsNaN(Top) || float.IsNaN(Right) || float.IsNaN(Bottom));

        public bool IsEmpty => IsNumber && (Right <= Left || Bottom <= Top);

        public Bounds Grown(float x, float y) => IsEmpty ? this : new(Left - x, Top - y, Right + x, Bottom + y);

        /// <summary>The box around both, and what is empty adds nothing to it.</summary>
        public Bounds With(Bounds other) => other.IsEmpty ? this : IsEmpty ? other : new(
            MathF.Min(Left, other.Left), MathF.Min(Top, other.Top),
            MathF.Max(Right, other.Right), MathF.Max(Bottom, other.Bottom));

        public Bounds Cut(Bounds other) => new(
            MathF.Max(Left, other.Left), MathF.Max(Top, other.Top),
            MathF.Min(Right, other.Right), MathF.Min(Bottom, other.Bottom));
    }
}

/// <summary>
/// Records draw commands with a transform stack (<see cref="PushTransform"/>/<see cref="Pop"/>);
/// the current transform is BAKED into each command. Shapes are radius-normalized on record.
/// </summary>
public sealed class DisplayListBuilder
{
    private readonly List<DrawCommand> _commands = new();
    private readonly Stack<(Matrix2D Current, Matrix2D? Placed)> _stack = new();
    private readonly Stack<RRect?> _clipStack = new();
    private Matrix2D _current = Matrix2D.Identity;

    /// <summary>Under a <see cref="PushPaintTransform"/>, the current transform without it: where a shape is placed,
    /// and so the pixels its edges land on. Null where nothing but its place moves it.</summary>
    private Matrix2D? _placed;

    /// <summary>Whether a <see cref="PushPaintTransform"/> moves what is drawn now from where it is placed.</summary>
    internal bool MovesPaint => _placed is not null;
    private RRect? _clip;

    public void Clear(Color color) =>
        _commands.Add(new DrawCommand { Kind = DrawCommandKind.Clear, Paint = Paint.Solid(color) });

    public void FillRect(Rect rect, in Paint paint) => FillRRect(new RRect(rect), paint);

    private readonly List<TextureData> _textures = new();

    /// <summary>Registers a texture for this frame's list and returns its id (identity dedupe —
    /// the text cache hands the SAME instance every frame, so each raster uploads/registers once).</summary>
    public int RegisterTexture(TextureData texture)
    {
        for (var i = 0; i < _textures.Count; i++)
            if (ReferenceEquals(_textures[i], texture)) return i;
        _textures.Add(texture);
        return _textures.Count - 1;
    }

    /// <summary>W4: draw <paramref name="texture"/> into <paramref name="rect"/> tinted by
    /// <paramref name="tint"/> (the A8 raster is pure coverage; color lives here).</summary>
    public void Texture(in Rect rect, Color tint, TextureData texture) =>
        Texture(rect, Paint.Solid(tint), texture);

    /// <summary>
    /// W4 + gradient text: the tint may be a PAINT, so glyph coverage can be filled with a
    /// gradient instead of a flat color. The gradient's axis is in LOCAL space (the same space the
    /// SDF path uses), and both rasterizers evaluate it through <see cref="Paint.ColorAt"/>.
    /// </summary>
    public void Texture(in Rect rect, in Paint tint, TextureData texture) => _commands.Add(new DrawCommand
    {
        Kind = DrawCommandKind.Texture,
        Shape = new RRect(rect, default),
        Paint = tint,
        TextureId = RegisterTexture(texture),
        Transform = _current,
        Clip = _clip,
    });

    /// <summary>
    /// Text: <paramref name="texture"/>, the A8 coverage of its glyphs, drawn into <paramref name="rect"/> with
    /// <paramref name="tint"/> as <see cref="Texture(in Rect, in Paint, TextureData)"/> draws, its edges corrected
    /// so text keeps its weight while every other paint blends as the web blends (<see cref="GlyphCoverage"/>, #1953).
    /// An Rgba8 <paramref name="texture"/> is glyphs with colours of their own, a color emoji's (#1073): they are drawn
    /// as they are, at the tint's opacity.
    /// </summary>
    public void Glyphs(in Rect rect, in Paint tint, TextureData texture) => _commands.Add(new DrawCommand
    {
        Kind = DrawCommandKind.Texture,
        Shape = new RRect(rect, default),
        Paint = tint,
        TextureId = RegisterTexture(texture),
        Transform = _current,
        Clip = _clip,
        Glyphs = true,
    });

    /// <summary>Text in a flat <paramref name="tint"/> (<see cref="Glyphs(in Rect, in Paint, TextureData)"/>).</summary>
    public void Glyphs(in Rect rect, Color tint, TextureData texture) => Glyphs(rect, Paint.Solid(tint), texture);

    /// <summary>
    /// A tile layer (#1937): <paramref name="texture"/>, an Rgba8 tile, repeated over
    /// <paramref name="area"/> as <paramref name="tiling"/> says, at <paramref name="opacity"/>, in ONE
    /// command. The area's edges land on whole device pixels as a fill's do, so the tiles end where the
    /// box's background ends; the tiling itself is never moved to a pixel (<see cref="Engine.Tiling"/>).
    /// </summary>
    public void TiledTexture(in Rect area, TextureData texture, in Tiling tiling, float opacity)
    {
        if (texture.Format != TextureFormat.Rgba8)
            throw new ArgumentException("A tile layer repeats an Rgba8 texture: the tile carries its own colour.", nameof(texture));
        _commands.Add(new DrawCommand
        {
            Kind = DrawCommandKind.TiledTexture,
            // NOT Normalized(): the radii slots carry the extent and the repeat flags (see the kind's doc).
            Shape = new RRect(OnDevicePixels(area), new CornerRadii(
                tiling.Extent.Width, tiling.Extent.Height, tiling.RepeatX ? 1 : 0, tiling.RepeatY ? 1 : 0)),
            Paint = new Paint
            {
                Kind = PaintKind.Solid,
                Color = Color.White,
                GradientStart = tiling.Origin,
                GradientEnd = new Point(tiling.Period.Width, tiling.Period.Height),
            },
            StrokeWidth = Math.Clamp(opacity, 0f, 1f),
            TextureId = RegisterTexture(texture),
            Transform = _current,
            Clip = _clip,
        });
    }

    /// <summary>
    /// A filled rounded rectangle, its EDGES on whole device pixels where the transform keeps it axis-aligned, as a
    /// browser snaps a box's background (#1344). Two fills that share an edge on a fractional pixel each covered a
    /// fraction of that pixel, so the one behind showed through the one in front as a hairline: a swipeable row's
    /// red action under its closed surface, on an Android emulator at 2.625 device pixels a dp. On whole pixels each
    /// covers the pixel or none of it. The corners keep their antialiasing, as a browser's do.
    /// </summary>
    public void FillRRect(in RRect shape, in Paint paint) => Fill(new RRect(OnDevicePixels(shape.Rect), shape.Radii), paint);

    private void Fill(in RRect shape, in Paint paint) => _commands.Add(new DrawCommand
    {
        Kind = DrawCommandKind.FillRRect,
        Shape = shape.Normalized(),
        Paint = paint,
        Transform = _current,
        Clip = _clip,
    });

    /// <summary>
    /// <paramref name="rect"/> with each edge moved to the nearest whole device pixel under the transform that places
    /// it, back in local space; unchanged where that transform turns or skews it, which no pixel grid lines up with. A
    /// fill thinner than a pixel keeps one, so a hairline never vanishes. A <see cref="PushPaintTransform"/> is no part
    /// of the place: it moves what already landed on its pixels.
    /// </summary>
    public Rect OnDevicePixels(Rect rect)
    {
        var transform = _placed ?? _current;
        if (!AxisAligned(transform)) return rect;
        var (left, right) = Snap(rect.Left * transform.M11 + transform.M31, rect.Right * transform.M11 + transform.M31);
        var (top, bottom) = Snap(rect.Top * transform.M22 + transform.M32, rect.Bottom * transform.M22 + transform.M32);
        return Rect.FromLTRB((left - transform.M31) / transform.M11, (top - transform.M32) / transform.M22,
            (right - transform.M31) / transform.M11, (bottom - transform.M32) / transform.M22);
    }

    /// <summary>
    /// <paramref name="rect"/> in DEVICE space under the current transform, its edges on whole device pixels where the
    /// transform keeps it axis-aligned: a clip's and a frosted region's, so each lands where the fill it bounds does
    /// (#1344). A clip that ended on a fractional pixel took the same fraction off every layer under it, the one in
    /// front and the one behind alike, so a swipeable row's red action still showed through its closed surface after
    /// the fills were snapped, as a browser snaps an overflow clip too.
    /// </summary>
    private Rect DeviceRect(Rect rect)
    {
        if (_placed is not null) return _current.TransformBounds(OnDevicePixels(rect));
        var device = _current.TransformBounds(rect);
        if (!AxisAligned(_current)) return device;
        var (left, right) = Snap(device.Left, device.Right);
        var (top, bottom) = Snap(device.Top, device.Bottom);
        return Rect.FromLTRB(left, top, right, bottom);
    }

    /// <summary>Whether <paramref name="transform"/> keeps a rect's edges on the device's axes: no turn, no skew,
    /// no mirror. Only then does a whole device pixel mean anything for them.</summary>
    private static bool AxisAligned(in Matrix2D transform) =>
        transform.M12 == 0 && transform.M21 == 0 && transform.M11 > 0 && transform.M22 > 0;

    /// <summary>A span's two ends on whole device pixels. Half a pixel goes up, as a browser rounds it, never to the
    /// even neighbour, and a span thinner than a pixel keeps one.</summary>
    private static (float From, float To) Snap(float from, float to)
    {
        var snappedFrom = MathF.Floor(from + 0.5f);
        var snappedTo = MathF.Floor(to + 0.5f);
        if (to > from && snappedTo <= snappedFrom) snappedTo = snappedFrom + 1;
        return (snappedFrom, snappedTo);
    }

    /// <summary>A filled circle — sugar over <see cref="FillRRect"/> at full radius, here because
    /// the F0 consumer's hub reached for an annular sector with rIn 0 and sweep 2π to draw one.</summary>
    public void FillCircle(Point center, float radius, in Paint paint)
    {
        if (radius <= 0) return;
        var rect = new Rect(center.X - radius, center.Y - radius, radius * 2, radius * 2);
        // A disc is drawn where it is: snapping its box would make it an ellipse a pixel out of round.
        Fill(new RRect(rect, new CornerRadii(radius)), paint);
    }

    /// <summary>
    /// W1: an annular sector (ring slice) around <paramref name="center"/>, from
    /// <paramref name="startAngle"/> to <paramref name="endAngle"/> (radians, 0 = +X, increasing
    /// toward +Y — clockwise on screen, y grows down). <paramref name="rounding"/> rounds all four
    /// corners. Sweep is capped at 2π; a full ring is sweep 2π with rounding 0.
    /// </summary>
    public void FillAnnularSector(Point center, float innerRadius, float outerRadius,
        float startAngle, float endAngle, in Paint paint, float rounding = 0)
    {
        // innerRadius >= outerRadius is a zero-width band: the SDF has no negative interior,
        // so AA would still ink a hairline arc — degenerate inputs must draw nothing.
        if (outerRadius <= 0 || endAngle <= startAngle || innerRadius >= outerRadius) return;
        innerRadius = Math.Clamp(innerRadius, 0, outerRadius);
        endAngle = MathF.Min(endAngle, startAngle + 2 * MathF.PI);
        // Rounding beyond half the band inverts the inset shape; clamp is the honest degenerate.
        rounding = Math.Clamp(rounding, 0, (outerRadius - innerRadius) / 2);
        var rect = new Rect(center.X - outerRadius, center.Y - outerRadius, outerRadius * 2, outerRadius * 2);
        _commands.Add(new DrawCommand
        {
            Kind = DrawCommandKind.FillAnnularSector,
            // NOT Normalized(): these slots are not corner radii (see the kind's doc), and the
            // normalizer would clamp the angles against the rect.
            Shape = new RRect(rect, new CornerRadii(innerRadius, startAngle, endAngle, rounding)),
            Paint = paint,
            Transform = _current,
            Clip = _clip,
        });
    }

    public void StrokeRRect(in RRect shape, float strokeWidth, in Paint paint)
    {
        if (strokeWidth <= 0) return;
        _commands.Add(new DrawCommand
        {
            Kind = DrawCommandKind.StrokeRRect,
            Shape = shape.Normalized(),
            Paint = paint,
            StrokeWidth = strokeWidth,
            Transform = _current,
            Clip = _clip,
        });
    }

    /// <summary>
    /// Records a border (#712) within <paramref name="outer"/>, its outer edge: one side a
    /// <see cref="BorderEdge"/>, physical, <paramref name="left"/> being the layout's start. The sides that share a colour
    /// and a line are one command, whatever their widths, painted in the order the four are given; a side of no width or of
    /// a transparent colour paints nothing and still shapes the band where its width is. A side's line runs as
    /// <see cref="Sdf.Border"/> says.
    /// </summary>
    public void Border(in RRect outer, in BorderEdge left, in BorderEdge top, in BorderEdge right, in BorderEdge bottom)
    {
        ReadOnlySpan<BorderEdge> edges = [left, top, right, bottom];
        var widths = new ResolvedInsets(MathF.Max(0, left.Width), MathF.Max(0, top.Width),
            MathF.Max(0, right.Width), MathF.Max(0, bottom.Width));
        // The command each side is painted by: the first of the sides that share its colour and line, or none.
        Span<int> command = [-1, -1, -1, -1];
        for (var side = 0; side < 4; side++)
        {
            if (!(edges[side].Width > 0) || edges[side].Color.A == 0) continue;
            command[side] = side;
            for (var earlier = 0; earlier < side; earlier++)
            {
                if (command[earlier] != earlier || edges[earlier].Color != edges[side].Color
                    || edges[earlier].Line != edges[side].Line) continue;
                command[side] = earlier;
                break;
            }
        }

        var shape = outer.Normalized();
        for (var first = 0; first < 4; first++)
        {
            if (command[first] != first) continue;
            var painted = BorderSides.None;
            Span<byte> over = [0, 0, 0, 0];
            for (var side = 0; side < 4; side++)
            {
                if (command[side] == first) painted |= SideAt(side);
                else if (command[side] > first) over[side] = edges[side].Color.A;
            }

            _commands.Add(new DrawCommand
            {
                Kind = DrawCommandKind.Border,
                Shape = shape,
                Paint = Paint.Solid(edges[first].Color) with
                {
                    EndColor = new Color(over[0], over[1], over[2], over[3]),
                    GradientStart = new Point(widths.Start, widths.Top),
                    GradientEnd = new Point(widths.End, widths.Bottom),
                },
                StrokeWidth = (int)painted | (int)edges[first].Line << 4,
                Transform = _current,
                Clip = _clip,
            });
        }

        // A switch and not a list of the four: reading a list of constants makes an object where the build is not optimized,
        // one for every border of every frame.
        static BorderSides SideAt(int side) => side switch
        {
            0 => BorderSides.Start,
            1 => BorderSides.Top,
            2 => BorderSides.End,
            _ => BorderSides.Bottom,
        };
    }

    /// <summary>
    /// Records one shadow of <paramref name="box"/> (#2482), painted by <see cref="Sdf.ShadowCoverage"/> over
    /// <see cref="Sdf.ShadowShape"/>. An outer one is painted outside <paramref name="box"/> alone, which is the box's own
    /// edge; an <paramref name="inner"/> one inside it alone, which is then the box inside its border (the padding box).
    /// The offsets are physical, <paramref name="blur"/> below zero draws as zero. Draw an outer one BEFORE the box's fill
    /// and an inner one over every layer of the fill and under the border, the first of a list last.
    /// <paramref name="covered"/> is the alpha of what the box then paints over its own edge, which an outer shadow needs
    /// to meet that edge with no seam (<see cref="Sdf.OuterCut"/>): 1 for an opaque fill or border, 0 for a box that
    /// paints nothing there, and 0 for an inner shadow, which reads none.
    /// </summary>
    public void ShadowRRect(in RRect box, float offsetX, float offsetY, float blur, float spread, Color color,
        bool inner = false, float covered = 0) =>
        _commands.Add(new DrawCommand
        {
            Kind = DrawCommandKind.ShadowRRect,
            Shape = box.Normalized(),
            // The offset and the spread ride the slots a solid paint leaves free, as a tiled texture's tiling does:
            // the box is a rounded rectangle of eight floats and the shadow's own shape is derived from it.
            Paint = Paint.Solid(color) with
            {
                GradientStart = new Point(offsetX, offsetY),
                // Above zero is an inner shadow; an outer one says there how much its box covers its edge.
                GradientEnd = new Point(spread, inner ? 1 : -Math.Clamp(covered, 0, 1)),
            },
            StrokeWidth = MathF.Max(0, blur),
            Transform = _current,
            Clip = _clip,
        });

    /// <summary>
    /// Records a frosted-glass region: everything drawn so far blurs by <paramref name="radius"/>
    /// (local px — scaled to device here) inside <paramref name="shape"/>, whose rrect is baked to
    /// device space with the same math as <see cref="PushClip"/> and intersected with the ambient
    /// clip. Record it BEFORE the glass surface's own translucent fill.
    /// </summary>
    public void BackdropBlur(in RRect shape, float radius)
    {
        var scale = _current.AverageScale();
        if (radius * scale <= 0) return;
        var normalized = shape.Normalized();
        var deviceRect = DeviceRect(normalized.Rect);
        var radii = new CornerRadii(
            normalized.Radii.TopLeft * scale, normalized.Radii.TopRight * scale,
            normalized.Radii.BottomRight * scale, normalized.Radii.BottomLeft * scale);
        var device = new RRect(deviceRect, radii).Normalized();
        var region = Within(device);
        if (region.Rect.IsEmpty) return;
        _commands.Add(new DrawCommand
        {
            Kind = DrawCommandKind.BackdropBlur,
            Shape = normalized,
            StrokeWidth = radius * scale,
            Transform = _current,
            Clip = region,
        });
    }

    /// <summary>Composes <paramref name="transform"/> ON TOP of the current one (applied first, like nesting).</summary>
    public void PushTransform(in Matrix2D transform)
    {
        _stack.Push((_current, _placed));
        // Inside a paint transform, a place is still a place: the pixels move with it, and not with the paint.
        if (_placed is { } placed) _placed = transform * placed;
        _current = transform * _current;
    }

    /// <summary>
    /// Composes <paramref name="transform"/> as <see cref="PushTransform"/> does, as a transform of the PAINT: what is
    /// drawn under it lands on the device pixels it would land on without it, and is moved from there, as a browser
    /// applies a CSS transform to a box it has already snapped. A dot that pulses (#713) then grows smoothly about one
    /// centre. Snapped again at every size, it grew in jumps of a pixel, was oval by one and left its centre by half.
    /// A transform about a point of a box takes the point from where the box lands (<see cref="OnDevicePixels"/>).
    /// </summary>
    public void PushPaintTransform(in Matrix2D transform)
    {
        _stack.Push((_current, _placed));
        _placed ??= _current;
        _current = transform * _current;
    }

    /// <summary>
    /// Goes back to <paramref name="place"/>, recorded earlier in the frame, whatever is pushed now: what a subtree
    /// kept for the end of the frame is drawn where the walk found it, on the very pixels, and not at a transform
    /// recomposed from its parts. It goes after what is recorded so far, and answers to the clip pushed now and not to
    /// the place's: <see cref="DrawAgain"/> is what goes back to both.
    /// </summary>
    public void PushPlace(in DrawingPlace place)
    {
        _stack.Push((_current, _placed));
        (_current, _placed) = (place.Transform, place.Placed);
    }

    /// <summary>Ends the last <see cref="PushTransform"/>, <see cref="PushPaintTransform"/> or <see cref="PushPlace"/>.</summary>
    public void Pop() => (_current, _placed) = _stack.Pop();

    /// <summary>What was around each open layer, and is again when the layer ends: the clip, and how far the blur of the
    /// layers around it spreads what is drawn.</summary>
    private readonly Stack<(RRect? Clip, float Spread)> _layers = new();

    /// <summary>How far, in device pixels, the blur of the open layers spreads what is drawn now.</summary>
    private float _spread;

    /// <summary>Opens <paramref name="layer"/>'s scope. What cuts a blurred layer cuts what the blur made of it, so nothing it
    /// holds takes the clip around it, and what it holds shows as far as the blur spreads it.</summary>
    private void Enter(in DrawCommand layer)
    {
        _layers.Push((_clip, _spread));
        if (!(layer.LayerBlur > 0)) return;
        var (x, y) = DisplayList.SpreadOf(in layer);
        _spread += MathF.Max(x, y);
        _clip = null;
    }

    /// <summary>
    /// Whether anything drawn inside <paramref name="box"/>, given in the current transform's space, can show on
    /// <paramref name="surface"/>, a rectangle of device pixels: under the transform, inside the clip and with the spread of
    /// every blur pushed now.
    /// </summary>
    internal bool Reaches(in Rect box, in Rect surface) =>
        DisplayList.Meets(_current.TransformBounds(box), _clip, _spread, surface);

    /// <summary>Commands recorded so far — marks a subtree's start for presence-exit snapshots.</summary>
    public int CommandCount => _commands.Count;

    /// <summary>Where the next command goes: after which commands, under which transform and inside which clip.
    /// <see cref="DrawAgain"/> comes back to it, and <see cref="PushPlace"/> to its transform alone.</summary>
    public DrawingPlace Place => new(_commands.Count, _current, _placed, _clip, _spread);

    /// <summary>
    /// Draws a part of the frame over again, in the part's own place in the paint order: the commands recorded from
    /// <paramref name="place"/> until the builder held <paramref name="end"/> of them are taken out, and what
    /// <paramref name="draw"/> records, under the transform and inside the clip that were there, stands in their stead.
    /// A flight is decided once a frame's tree is drawn, and the Hero it goes to is then drawn as the flight has it
    /// (#1561). Parts are drawn again from the last to the first, so that each is still where it was recorded.
    /// </summary>
    /// <param name="place">Where the part begins.</param>
    /// <param name="end">How many commands the builder held when the part was drawn.</param>
    /// <param name="draw">Draws the part, or null to leave nothing there.</param>
    public void DrawAgain(DrawingPlace place, int end, Action<DisplayListBuilder>? draw)
    {
        var after = _commands.GetRange(end, _commands.Count - end);
        _commands.RemoveRange(place.Index, _commands.Count - place.Index);
        if (draw is not null)
        {
            var (current, placed, clip, spread) = (_current, _placed, _clip, _spread);
            (_current, _placed, _clip, _spread) = (place.Transform, place.Placed, place.Clip, place.Spread);
            draw(this);
            (_current, _placed, _clip, _spread) = (current, placed, clip, spread);
        }
        _commands.AddRange(after);
    }

    /// <summary>
    /// The commands recorded since <paramref name="start"/>, with the textures they draw, as a
    /// <see cref="Picture"/> any later frame can draw (<see cref="DrawPicture"/>).
    /// </summary>
    /// <param name="start">How many commands the builder held before the first of the picture.</param>
    /// <param name="end">How many it held after the last, or null for every command so far.</param>
    public Picture PictureFrom(int start, int? end = null)
    {
        var commands = new DrawCommand[(end ?? _commands.Count) - start];
        _commands.CopyTo(start, commands, 0, commands.Length);
        TextureData?[]? textures = null;
        for (var i = 0; i < commands.Length; i++)
        {
            if (commands[i].Kind is DrawCommandKind.Texture or DrawCommandKind.TiledTexture
                || commands[i].OpacityMask is not null)
                (textures ??= new TextureData?[commands.Length])[i] = _textures[commands[i].TextureId];
        }
        return new Picture(commands, textures);
    }

    /// <summary>
    /// Draws <paramref name="picture"/> again in this frame, every command moved by <paramref name="offset"/>:
    /// a matrix in DEVICE space, applied after the transform each command was baked with, as
    /// <see cref="Replay"/> applies it. Each texture is registered in this frame's table, so a text recorded
    /// in another frame draws its own glyphs here. The picture is drawn inside the clip pushed around it.
    /// </summary>
    public void DrawPicture(Picture picture, in Matrix2D offset)
    {
        var commands = picture.Commands;
        var textures = picture.Textures;
        for (var i = 0; i < commands.Length; i++)
        {
            Replay(textures?[i] is { } texture
                ? commands[i] with { TextureId = RegisterTexture(texture) }
                : commands[i], offset);
        }
    }

    /// <summary>The transform commands are baked with now: every transform pushed and not popped, composed.</summary>
    public Matrix2D CurrentTransform => _current;

    /// <summary>
    /// Re-records an ALREADY-BAKED command (a presence-exit replay), moved by
    /// <paramref name="offset"/> in DEVICE space, which also moves the baked clip so clipped content
    /// travels with its own pixels: exact for a translation and a scale, and the box around the clip
    /// under a rotation, as the builder's own clip is (<see cref="PushClip"/>). A clip pushed around
    /// the replay cuts what it replays.
    /// <para>
    /// The offset is passed rather than taken from the current transform, and that distinction is
    /// the whole bug this signature exists to prevent. A baked command already carries every
    /// transform that was in effect when it was recorded — including the root scale on a retina
    /// display — so composing with the current transform applied that scale a SECOND time and threw
    /// the departing layer down and to the right for the one frame before it faded. Invisible at
    /// scale 1, which is every headless test.
    /// </para>
    /// </summary>
    public void Replay(in DrawCommand command, in Matrix2D offset)
    {
        if (command.Kind == DrawCommandKind.EndLayer)
        {
            // Checked before the count moves, so a refused replay leaves the builder as it was.
            if (_layers.Count == 0)
                throw new InvalidOperationException("Replay of an EndLayer with no layer open: the replayed commands are not a whole scope.");
            (_clip, _spread) = _layers.Pop();
        }
        var moved = offset.IsIdentity ? command : command.MovedBy(offset);
        if (_clip is not null) moved = moved with { Clip = moved.Clip is { } baked ? Within(baked) : _clip };
        _commands.Add(moved);
        // A replayed layer opens and closes as a pushed one does, so Build refuses a replay that leaves
        // one open: the renderer composites a layer from the target its whole scope drew into (#1952).
        if (moved.Kind == DrawCommandKind.BeginLayer) Enter(in moved);
    }

    /// <summary><paramref name="device"/>, a rounded rectangle in device space, inside the clip around it.</summary>
    private RRect Within(in RRect device)
    {
        if (_clip is not { } outer) return device;
        var inner = device;
        var room = outer.Rect.Intersect(inner.Rect);
        return new RRect(room, new CornerRadii(
            Rounder(static radii => radii.TopLeft, static rect => rect.Left, static rect => rect.Top),
            Rounder(static radii => radii.TopRight, static rect => rect.Right, static rect => rect.Top),
            Rounder(static radii => radii.BottomRight, static rect => rect.Right, static rect => rect.Bottom),
            Rounder(static radii => radii.BottomLeft, static rect => rect.Left, static rect => rect.Bottom))).Normalized();

        float Rounder(Func<CornerRadii, float> radius, Func<Rect, float> side, Func<Rect, float> edge) => MathF.Max(
            Cut(radius(outer.Radii), side(room) - side(outer.Rect), edge(room) - edge(outer.Rect)),
            Cut(radius(inner.Radii), side(room) - side(inner.Rect), edge(room) - edge(inner.Rect)));

        // How round a curve leaves a corner that stands so far inside its own: the radius that cuts as deep there, which
        // is its own at its own corner. A thousandth of a pixel is what the edge of a rectangle loses to its width.
        static float Cut(float radius, float across, float down)
        {
            if (MathF.Abs(across) < 0.001f && MathF.Abs(down) < 0.001f) return radius;
            var (x, y) = (radius - MathF.Abs(across), radius - MathF.Abs(down));
            if (x <= 0 || y <= 0) return 0;
            return MathF.Max(0, MathF.Sqrt(x * x + y * y) - radius) / (MathF.Sqrt(2) - 1);
        }
    }

    /// <summary>
    /// Begins a GROUP-opacity layer: everything until <see cref="PopLayer"/> composites as one
    /// surface at <paramref name="alpha"/> — overlapping children inside never double-blend
    /// (the CSS <c>opacity</c> semantics). Alpha is clamped to 0–1.
    /// <para>
    /// With <paramref name="blur"/>, the surface is blurred first (#2914): a Gaussian's standard deviation in the
    /// current local space, as CSS's <c>filter: blur()</c> states it. What cuts the layer cuts what the blur made of it,
    /// so nothing recorded inside takes the clip around the layer: the layer takes it when it is composited.
    /// </para>
    /// </summary>
    public void PushLayer(float alpha, float blur = 0)
    {
        var layer = new DrawCommand { Kind = DrawCommandKind.BeginLayer, StrokeWidth = Math.Clamp(alpha, 0f, 1f) };
        if (blur > 0)
            layer = layer with { Shape = new RRect(default, new CornerRadii(blur, blur, blur, blur)), Transform = _current, Clip = _clip };
        _commands.Add(layer);
        Enter(in layer);
    }

    /// <summary>
    /// Begins a MASKED group layer (#1938): everything until <see cref="PopLayer"/> composites as one surface, like
    /// <see cref="PushLayer"/>'s, multiplied at every device pixel by the opacity <paramref name="geometry"/>'s
    /// gradient and <paramref name="stops"/> give at that pixel's LOCAL point, and nothing outside
    /// <paramref name="local"/>. <paramref name="geometry"/> is a linear or a radial <see cref="Paint"/> whose
    /// points are the mask's axis or its centre and radii, in the current local space, exactly as
    /// <see cref="Paint.GradientStart"/> and <see cref="Paint.GradientEnd"/> carry them; its colors are never read.
    /// <paramref name="stops"/> is the <see cref="TextureFormat.R32Float"/> texture <see cref="MaskStops.Texture"/>
    /// lays out, whatever the number of stops: rows of at most <see cref="MaskStops.TextureWidth"/> offsets, then as
    /// many rows of opacities. The node's rect lands on whole device pixels where the transform keeps it
    /// axis-aligned, as a box's fills do, so the mask cuts where the box ends.
    /// </summary>
    /// <exception cref="ArgumentException">A solid geometry, or a texture <see cref="MaskStops"/> does not lay out:
    /// a caller's mistake, never a count of stops, which <see cref="MaskStops"/> resamples rather than refuses.</exception>
    public void PushOpacityMaskLayer(Rect local, in Paint geometry, TextureData stops)
    {
        if (geometry.Kind == PaintKind.Solid)
            throw new ArgumentException("A mask is a linear or a radial gradient: a solid paint has no geometry.", nameof(geometry));
        if (stops.Format != TextureFormat.R32Float || stops.Width is < 1 or > MaskStops.TextureWidth
            || stops.Height % 2 != 0 || stops.Height is < 2 or > MaskStops.TextureWidth)
            throw new ArgumentException(
                $"A mask's stops are the R32Float texture MaskStops lays out: rows of 1 to {MaskStops.TextureWidth} offsets, "
                + "then as many rows of opacities.",
                nameof(stops));
        var layer = new DrawCommand
        {
            Kind = DrawCommandKind.BeginLayer,
            Shape = new RRect(OnDevicePixels(local)),
            Paint = geometry,
            StrokeWidth = 1f,
            TextureId = RegisterTexture(stops),
            Transform = _current,
            Clip = _clip,
        };
        _commands.Add(layer);
        Enter(in layer);
    }

    /// <summary>
    /// Ends the layer <see cref="PushLayer"/> began. A pop with no layer open throws: the renderer
    /// composites each layer from a target its scope drew into, and a scope that ends before it begins
    /// has none (#1952).
    /// </summary>
    public void PopLayer()
    {
        if (_layers.Count == 0)
            throw new InvalidOperationException("PopLayer without an open PushLayer: no layer is open to end.");
        (_clip, _spread) = _layers.Pop();
        _commands.Add(new DrawCommand { Kind = DrawCommandKind.EndLayer });
    }

    /// <summary>
    /// Pushes a rounded-rect clip, given in the CURRENT transform's local space and baked to device
    /// space (v1 fence: the baked rect is the transform's AABB of the shape — exact under
    /// translation/scale, approximate under rotation). Nested clips intersect their RECTS (AABB), and
    /// each corner of what is left is as round as the rounder of the two makes it there (#3422): a picture
    /// that fills a round box keeps the box's corners, and a curve that ends before the corner leaves it
    /// square. Exact where a corner is one of theirs. Where one cuts the other's curve, a rounded
    /// rectangle holds the depth cut off the corner and not its outline.
    /// </summary>
    public void PushClip(in RRect shape)
    {
        _clipStack.Push(_clip);
        var normalized = shape.Normalized();
        var deviceRect = DeviceRect(normalized.Rect);
        var scale = _current.AverageScale();
        var radii = new CornerRadii(
            normalized.Radii.TopLeft * scale, normalized.Radii.TopRight * scale,
            normalized.Radii.BottomRight * scale, normalized.Radii.BottomLeft * scale);
        var device = new RRect(deviceRect, radii).Normalized();

        _clip = Within(device);
    }

    public void PopClip() => _clip = _clipStack.Pop();

    /// <summary>
    /// Ready for the next frame, keeping every internal buffer's CAPACITY — the render loop hands
    /// the same builder to every frame instead of growing fresh lists 120 times a second.
    /// </summary>
    public void Reset()
    {
        _commands.Clear();
        _textures.Clear();
        _stack.Clear();
        _clipStack.Clear();
        _current = Matrix2D.Identity;
        _placed = null;
        _clip = null;
        _spread = 0;
        _layers.Clear();
    }

    public DisplayList Build()
    {
        if (_stack.Count != 0)
            throw new InvalidOperationException($"Unbalanced transform stack: {_stack.Count} unpopped PushTransform call(s).");
        if (_clipStack.Count != 0)
            throw new InvalidOperationException($"Unbalanced clip stack: {_clipStack.Count} unpopped PushClip call(s).");
        if (_layers.Count != 0)
            throw new InvalidOperationException($"Unbalanced layer stack: {_layers.Count} unpopped PushLayer call(s).");
        return new DisplayList(_commands.ToArray(), _textures.Count > 0 ? _textures.ToArray() : null);
    }
}
