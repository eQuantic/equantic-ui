using System.Globalization;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Engine;
using eQuantic.UI.Native.Engine.Reference;
using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Testing;

/// <summary>
/// Lays a component out the way Photon's shells do, with no window and no GPU, so an app's tests can
/// read where each node lands and how its text breaks: Flutter's <c>WidgetTester.getRect</c>, for any
/// .NET test framework.
/// <code>
/// using var tester = new PhotonTester(width: 360, height: 640);   // a phone's width
/// tester.Pump(new ProfileCard("Ana Lima", "Principal Engineer, Platform Reliability and Developer Experience"));
/// var role = tester.Find("Principal Engineer, Platform Reliability and Developer Experience");
/// Assert.Equal(2, role.Text!.Lines.Count);                      // one line at 1280 dp
/// Assert.True(role.Bounds.Right &lt;= tester.Root.Bounds.Right);
/// </code>
/// <para>
/// A FRAME is drawn by <see cref="PhotonHost"/>, the frame driver every native shell wraps: a stateful
/// instance is kept by its position from one frame to the next, a frame builds only what a
/// <c>SetState</c> marked, and the overlay layers lay out in their own pass. What a test measures is
/// what a shell lays out.
/// </para>
/// <para>
/// THE SAME ANSWER ON EVERY OS. Text is measured by the engine's deterministic measurer and drawn as
/// the native goldens draw it, a bar per line, the way Flutter's tests render every glyph in a test font
/// of boxes: a sentence wraps at the same word on a Mac and on the Linux machine CI runs.
/// </para>
/// <para>
/// ONE UI THREAD A PROCESS, as an app has. The engine's dispatcher and frame ticker belong to the
/// process, so testers whose trees are mounted at the same time must draw from one thread: a
/// <c>SetState</c> made off that thread is posted to whichever frame drains next, which on another
/// thread is another test's. A pump from a second thread while another tester is mounted fails,
/// naming the rule; run the tests that measure on Photon one at a time (xUnit's
/// <c>DisableTestParallelization</c>), as Flutter's tests share one binding.
/// </para>
/// <para>
/// A node is found by the NAME a screen reader announces, as <c>ComponentTester</c> finds a control on
/// the web: the same name finds it on both targets.
/// </para>
/// </summary>
public sealed class PhotonTester : IDisposable
{
    private PhotonHost? _host;
    private RealizeResult? _frame;
    private DisplayList? _paint;
    private MeasuredNode? _root;
    private IReadOnlyList<MeasuredNode> _layers = [];
    private Dictionary<int, MeasuredNode> _byPosition = [];
    private bool _disposed;

    /// <summary>The thread every mounted tester draws from, and how many are mounted.</summary>
    private static readonly object Mounts = new();
    private static int _uiThread;
    private static int _mounted;

    /// <summary>A tester for one component and the frames it draws.</summary>
    /// <param name="theme">The theme every component builds and paints with; the SDK's when null.</param>
    /// <param name="culture">The culture a component formats with and reads its own labels in; the
    /// invariant one when null, so a test reads the same on every machine.</param>
    /// <param name="width">The viewport's width in dp, which decides the size class and which arm of
    /// an adaptive node shows; a desktop window's by default.</param>
    /// <param name="height">The viewport's height in dp.</param>
    /// <param name="density">The density the shell asks for: Compact for a window driven by a mouse,
    /// Comfortable for a touch screen.</param>
    /// <param name="mode">The theme's mode the frame paints in.</param>
    /// <param name="typeScale">The system's text size, as a multiple of the theme's.</param>
    /// <param name="platformTypeSize">The size the platform itself sets a text of a given size at that text size,
    /// when it has a function of its own (Android's converter at a font scale of 1.3 answers 18.8 for 14 and 45 for 45).
    /// A test states it here on any machine; none says the platform answers the size times <paramref name="typeScale"/>.</param>
    /// <param name="contrast">The contrast level the person asked their system for, which the frame paints at: Standard,
    /// Medium (Android's middle setting) or More.</param>
    /// <param name="reducedMotion">Whether the person asked their system for less motion, which a component reads
    /// from its context (<see cref="ComponentContext.ReducedMotion"/>) and the frame runs its motion at.</param>
    public PhotonTester(IAppTheme? theme = null, CultureInfo? culture = null, float width = 1280f,
        float height = 800f, Density density = Density.Comfortable, ThemeMode mode = ThemeMode.Light,
        float typeScale = 1f, ContrastLevel contrast = ContrastLevel.Standard, bool reducedMotion = false,
        Func<float, float>? platformTypeSize = null)
    {
        if (!(width >= 1)) throw new ArgumentOutOfRangeException(nameof(width), width, "A viewport is at least one dp wide.");
        if (!(height >= 1)) throw new ArgumentOutOfRangeException(nameof(height), height, "A viewport is at least one dp tall.");
        if (!(typeScale > 0)) throw new ArgumentOutOfRangeException(nameof(typeScale), typeScale, "Text is drawn at some size.");

        Theme = theme ?? PhotonTheme.Instance;
        Culture = culture ?? CultureInfo.InvariantCulture;
        Width = width;
        Height = height;
        Density = density;
        Mode = mode;
        TypeScale = platformTypeSize is null ? TypeScale.Proportional(typeScale) : TypeScale.OfPlatform(typeScale, platformTypeSize);
        Contrast = contrast;
        ReducedMotion = reducedMotion;
    }

    /// <summary>The theme every component builds and paints with.</summary>
    public IAppTheme Theme { get; }

    /// <summary>The culture every build and every handler runs in.</summary>
    public CultureInfo Culture { get; }

    /// <summary>The viewport's width in dp.</summary>
    public float Width { get; }

    /// <summary>The viewport's height in dp.</summary>
    public float Height { get; }

    /// <summary>The density the controls are laid out at.</summary>
    public Density Density { get; }

    /// <summary>The theme's mode the frame paints in.</summary>
    public ThemeMode Mode { get; }

    /// <summary>The system's text size: the factor and, when the test stated one, the platform's function.</summary>
    public TypeScale TypeScale { get; }

    /// <summary>The contrast level the frame paints at.</summary>
    public ContrastLevel Contrast { get; }

    /// <summary>Whether the person asked for less motion.</summary>
    public bool ReducedMotion { get; }

    /// <summary>The page's layout in the last frame, from the root down.</summary>
    public MeasuredNode Root
    {
        get
        {
            ThrowIfDisposed();
            return _root ?? throw NothingDrawn();
        }
    }

    /// <summary>The layout of each overlay layer the last frame showed (a dialog, a menu, a sheet), in
    /// paint order, topmost last.</summary>
    public IReadOnlyList<MeasuredNode> Layers
    {
        get
        {
            ThrowIfDisposed();
            return _frame is null ? throw NothingDrawn() : _layers;
        }
    }

    /// <summary>Whether a <c>SetState</c> asked for a frame that has not been drawn yet.</summary>
    public bool HasScheduledFrame => _host?.NeedsRender ?? false;

    /// <summary>The error boundary every tree this tester draws builds through (#1452): what a component
    /// that threw was contained as is named in its <see cref="ComponentBoundary.Contained"/>, which a test
    /// reads to say a screen drew whole.</summary>
    public ComponentBoundary Boundary { get; } = new();

    /// <summary>Mounts <paramref name="root"/> and draws its first frame. A second call starts over:
    /// the tree drawn before is taken down, every <c>OnUnmount</c> in it runs, and the boundary forgets
    /// what that tree contained.</summary>
    public void Pump(VisualNode root)
    {
        ArgumentNullException.ThrowIfNull(root);
        ThrowIfDisposed();
        Unmount();
        Boundary.ClearContained();
        Mount();
        var settings = new SystemSettings
        {
            Mode = Mode, Contrast = Contrast, ReducedMotion = ReducedMotion, TypeScale = TypeScale,
        };
        _host = new PhotonHost(root, Theme, settings, Width, Height, ApproximateTextMeasurer.Instance, Boundary)
        {
            Density = Density,
            // As every production shell runs it: each frame's layout nodes are handed to the next.
            // The measurements a test holds are copies (MeasuredNode), so recycling rewrites nothing
            // a test can see.
            RecycleFrames = true,
        };
        Draw();
    }

    /// <summary>Draws the next frame: builds what a <c>SetState</c> marked since the last one.</summary>
    public void Pump()
    {
        ThrowIfDisposed();
        if (_host is null) throw new InvalidOperationException("Nothing is mounted yet: pump a component first, with Pump(root).");
        Draw();
    }

    /// <summary>What a screen reader announces in the last frame, in reading order: each stop's role, name, value and
    /// states, as the shells hand them to their platforms. <c>ComponentTester.Semantics</c> says the same of the web,
    /// in the same words.</summary>
    public IReadOnlyList<SemanticNode> Semantics
    {
        get
        {
            ThrowIfDisposed();
            if (_host is null || _frame is null) throw NothingDrawn();
            using var culture = new CultureScope(Culture);
            return _host.Semantics();
        }
    }

    /// <summary>The node a screen reader announces as <paramref name="name"/>, as the last frame laid it
    /// out: a button by its label, a text by what it says.</summary>
    /// <exception cref="InvalidOperationException">No node is announced so, or more than one is; the
    /// message lists what the frame announces.</exception>
    public MeasuredNode Find(string name) => Locate(name, null);

    /// <summary>The node announced as <paramref name="name"/> in <paramref name="role"/>, for a name that
    /// two nodes of different roles share.</summary>
    /// <exception cref="InvalidOperationException">No node is announced so, or more than one is.</exception>
    public MeasuredNode Find(SemanticRole role, string name) => Locate(name, role);

    /// <summary>
    /// Paints the last frame on the CPU, through the reference backend every GPU backend is held to,
    /// and answers its pixels: sRGB, four bytes a pixel (red, green, blue, alpha), row after row, from
    /// the top-left. The viewport's size rounds up to whole pixels at one pixel a dp.
    /// </summary>
    public byte[] ReadPixelsSrgb()
    {
        ThrowIfDisposed();
        var paint = _paint ?? throw NothingDrawn();
        var width = (int)MathF.Ceiling(Width);
        var height = (int)MathF.Ceiling(Height);
        using var backend = new ReferenceBackend();
        using var surface = new ReferenceSurface(width, height);
        backend.Render(paint, surface);
        var pixels = new byte[width * height * 4];
        surface.ReadPixelsSrgb(pixels);
        return pixels;
    }

    /// <summary>Takes the tree down, so every <c>OnUnmount</c> in it runs.</summary>
    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        Unmount();
    }

    private void Draw()
    {
        ClaimTheUiThread();
        using var culture = new CultureScope(Culture);
        var builder = new DisplayListBuilder();
        var frame = _host!.RenderFrame(builder);
        _paint = builder.Build();
        _frame = frame;

        var byPosition = new Dictionary<int, MeasuredNode>();
        _root = MeasuredNode.Copy(frame.Root, byPosition);
        var layers = new MeasuredNode[frame.OverlayRoots.Count];
        for (var i = 0; i < layers.Length; i++) layers[i] = MeasuredNode.Copy(frame.OverlayRoots[i], byPosition);
        _layers = layers;
        _byPosition = byPosition;
    }

    private MeasuredNode Locate(string name, SemanticRole? role)
    {
        ArgumentNullException.ThrowIfNull(name);

        var announced = Semantics;
        var matches = announced.Where(node => node.Label == name && (role is null || node.Role == role)).ToList();
        if (matches.Count == 1) return Measured(matches[0]);

        // The failure lists what IS announced: the test's author learns the name the reader hears,
        // which is the one to write.
        var heard = announced.Count == 0
            ? " Nothing is announced."
            : " It announces:\n  " + string.Join("\n  ", announced.Select(node => $"{node.Role} \"{node.Label}\""));
        var what = role is null ? "node" : role.ToString();
        throw new InvalidOperationException((matches.Count == 0
            ? $"No {what} in the frame is announced as \"{name}\"."
            : role is null
                ? $"{matches.Count} of the frame's nodes are announced as \"{name}\"; name the role to tell them apart."
                : $"{matches.Count} of the frame's {role} nodes are announced as \"{name}\": the frame cannot tell them apart.") + heard);
    }

    /// <summary>The measured node <paramref name="announced"/> was read from: the one its position holds.</summary>
    private MeasuredNode Measured(SemanticNode announced) =>
        _byPosition.TryGetValue(announced.Id, out var measured)
            ? measured
            : throw new InvalidOperationException(
                $"{announced.Role} \"{announced.Label}\" was announced from a position the frame laid nothing out at.");

    /// <summary>Counts this tester among the mounted ones, from this thread.</summary>
    private void Mount()
    {
        lock (Mounts)
        {
            ClaimTheUiThread();
            _mounted++;
        }
    }

    /// <summary>Makes this thread the one frames are drawn from, unless another tester is mounted and
    /// draws from another: then the two would share the engine's one dispatcher across threads.</summary>
    private void ClaimTheUiThread()
    {
        lock (Mounts)
        {
            var thread = Environment.CurrentManagedThreadId;
            var others = _mounted - (_host is null ? 0 : 1);
            if (others > 0 && _uiThread != thread)
                throw new InvalidOperationException(
                    "Another PhotonTester is mounted on another thread. Photon has one UI thread a process, as an "
                    + "app does: run the tests that measure on Photon one at a time (in xUnit, "
                    + "[assembly: CollectionBehavior(DisableTestParallelization = true)]), and dispose each tester.");
            _uiThread = thread;
        }
    }

    private void Unmount()
    {
        if (_host is null) return;
        using var culture = new CultureScope(Culture);
        try
        {
            _host.Unmount();
        }
        finally
        {
            lock (Mounts) _mounted--;
        }
        _host = null;
        _frame = null;
        _paint = null;
        _root = null;
        _layers = [];
        _byPosition = [];
    }

    private static InvalidOperationException NothingDrawn() =>
        new("Nothing is drawn yet: pump a component first, with Pump(root).");

    private void ThrowIfDisposed() => ObjectDisposedException.ThrowIf(_disposed, this);
}
