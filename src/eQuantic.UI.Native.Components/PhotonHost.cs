using System.Diagnostics;
using System.Threading;
using eQuantic.UI.Native.Engine;
using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Components;

/// <summary>
/// The frame driver for a Photon surface: keeps the tree of its root in a <see cref="BuildOwner"/>
/// across frames, draws a frame when a <c>SetState</c>, input or the system asks for one (building,
/// then laying out and painting), and dispatches input to the realized hit regions. The platform
/// shells wrap it with vsync pacing and real input. A stateful component's state lives on the
/// instance its position retains (see <see cref="StatefulComponent"/>).
/// </summary>
public sealed partial class PhotonHost
{
    private readonly VisualNode _root;
    private readonly IAppTheme _theme;
    private readonly ITextMeasurer? _measurer;
    private RealizeResult? _lastFrame;
    private readonly LiveRegionAnnouncer _announcer = new();

    /// <param name="root">The tree the host draws.</param>
    /// <param name="theme">The theme every token resolves in.</param>
    /// <param name="settings">What the person told their system, which the first frame draws at: the
    /// shell reads it from its platform, and a tool with no person's system behind it states it.</param>
    /// <param name="width">The surface's width, in dp.</param>
    /// <param name="height">The surface's height, in dp.</param>
    /// <param name="measurer">The platform's text measurer; null lays text out with approximate metrics.</param>
    /// <param name="boundary">Where the host's tree keeps its instances; null makes its own.</param>
    public PhotonHost(VisualNode root, IAppTheme theme, SystemSettings settings, float width, float height,
        ITextMeasurer? measurer = null, ComponentBoundary? boundary = null)
    {
        ArgumentNullException.ThrowIfNull(settings);
        Boundary = boundary ?? new ComponentBoundary();
        _press = _mouse;
        _presses.Add(_mouse);
        _root = root;
        _theme = theme;
        _settings = settings;
        Width = width;
        Height = height;
        _measurer = measurer;
        _owner = Boundary.Owner();
        _heroes = new HeroClock(Boundary);

        // ONCE, for the whole tree: a SetState marks its position in the owner, and the owner asks
        // for the frame. Nothing subscribes per instance, so nothing can subscribe twice (#935: the
        // instance store reported a root it already held as entering every frame, and the host
        // added a handler each time).
        _owner.BuildRequested += RequestFrame;
        _focus.RequestAsked += AskedForFocus;
        _owner.RevealAsked += RequestFrame;
        _surfaceChanged = SurfaceChanged;

        // Hot reload reaches a running app through a static seam — every live host signs up, so an
        // applied edit wakes this one too. Weakly: a host is not kept alive by having existed.
        PhotonHotReload.Register(this);
        _hotReloadGeneration = PhotonHotReload.Generation;
    }

    /// <summary>The last hot-reload generation THIS host has adopted. Compared on the render
    /// thread, which is the only place the caches may be touched.</summary>
    private int _hotReloadGeneration;

    /// <summary>
    /// What every frame draws at: the mode and the contrast every token resolves with, whether the
    /// person asked for less motion, and the factor their text grows by (#499). A shell assigns the
    /// record its platform reads, through a <see cref="SystemSettingsFollower"/>, and the app's theme
    /// controller assigns it with another mode.
    /// <para>
    /// Assigning a record equal to the one the host holds asks for nothing. Assigning another asks for a
    /// frame and nothing more: the frame hands its builds the new values, and the owner builds again the
    /// components that read one that changed (less motion and the type scale). A change of the contrast builds
    /// no component, and a change of the mode only those that show it (<see cref="ComponentContext.AppMode"/>):
    /// a colour is a token, resolved when the frame paints.
    /// </para>
    /// </summary>
    public SystemSettings Settings
    {
        get => _settings;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            if (_settings == value) return;
            _settings = value;
            NeedsRender = true;
        }
    }

    private SystemSettings _settings;

    /// <summary>
    /// How tight this host wants its controls. A window driven by a MOUSE is Compact — the
    /// toolbars, sidebars and status rails of a desktop app; a touch screen stays Comfortable.
    /// The shell decides, and no page ever asks.
    /// </summary>
    public Density Density
    {
        get => _density;
        set
        {
            if (_density == value) return;
            _density = value;
            // The next frame hands every build the new density, and its owner builds again the
            // positions that read it, and only those (docs/ELEMENT-TREE-PLAN.md, 3.4).
            NeedsRender = true;
        }
    }

    private Density _density = Density.Comfortable;
    public float Width { get; private set; }
    public float Height { get; private set; }

    /// <summary>True when state changed since the last <see cref="RenderFrame"/> (starts true), or
    /// when the last frame carried running loop motion — animated frames keep the loop hot.</summary>
    /// <remarks>
    /// VOLATILE, because <see cref="Invalidate"/> is called from any thread: hot reload applies an
    /// edit on the runtime's thread and wakes every live host. A plain bool write is atomic but
    /// carries no barrier, so the render loop could keep reading a cached false and the frame the
    /// edit is waiting for would arrive whenever something else happened to need one. Work posted
    /// to the thread that draws is not this flag's: it is the process's, and the shells ask for it
    /// beside this through <see cref="WantsFrame"/> (#1239).
    /// </remarks>
    public bool NeedsRender
    {
        get => Volatile.Read(ref _needsRender);
        private set => Volatile.Write(ref _needsRender, value);
    }

    private bool _needsRender = true;

    /// <summary>Whether the next frame rebuilds every component rather than the marked ones — an
    /// int, so the frame can take it and clear it in one step while another thread sets it.</summary>
    private int _rebuildAll = 1;

    /// <summary>
    /// Asks for a frame that builds EVERY component, for what changes what every build reads: an
    /// invalidation the host is told of, a resize, a density change, a hot reload. Every other
    /// request builds what is marked, as on the web (#976): a <c>SetState</c> marks its own position
    /// (<see cref="RequestFrame"/>), a key typed into a field shows from the field's position and
    /// builds what its handler marked (#996), input the host routes into a surface is handed to the
    /// app, which says what it changed (<see cref="RebuildUnlessTold"/>), and the press, the focus,
    /// the hover, a caret and an offset are the host's own to paint, so a frame for them builds
    /// nothing.
    /// </summary>
    private void RebuildAll()
    {
        Volatile.Write(ref _rebuildAll, 1);
        NeedsRender = true;
    }

    /// <summary>
    /// After the host handed input it routed into a code surface or a spreadsheet to the app's
    /// handler, which ran while the owner's count of <c>SetState</c>s stood at
    /// <paramref name="marks"/>. The app says with <c>SetState</c> what it changed, as on the web, and
    /// the next frame builds what it marked (#976). A handler that called none leaves the host unable
    /// to see which component shows what the surface's model holds, so that frame rebuilds every
    /// component, as every frame after input did before.
    /// <para>
    /// A field no longer comes here: it keeps what was typed on its position and shows it with no
    /// build at all (#996), so a form that keeps a field's value without a <c>SetState</c> costs its
    /// keys nothing beyond the field.
    /// </para>
    /// </summary>
    private void RebuildUnlessTold(int marks)
    {
        if (_owner.Marks == marks) RebuildAll();
        NeedsRender = true;
    }

    /// <summary>The surface took input into its model, and its component hears it through
    /// <paramref name="onChanged"/>, the cue its contract gives it to <c>SetState</c>
    /// (<see cref="RebuildUnlessTold"/>).</summary>
    private void SurfaceChanged(Action? onChanged)
    {
        var marks = _owner.Marks;
        onChanged?.Invoke();
        RebuildUnlessTold(marks);
    }

    /// <summary><see cref="SurfaceChanged"/> as each frame is handed it: the focus manager calls it when the keyboard
    /// comes to a surface or leaves it (#1900).</summary>
    private readonly Action<Action?> _surfaceChanged;

    /// <summary>When the next frame is due even though nothing is dirty — the caret's next blink
    /// transition, or the end of a live region's quiet window, in the same clock <see cref="RenderFrame"/>
    /// is fed. Null = nothing scheduled.</summary>
    private double? _nextFrameDueMs;

    /// <summary>
    /// Whether a SCHEDULED frame has come due — the blink's half-period elapsed. The shells' idle
    /// ticks (the macOS 120Hz timer, the phones' vsync callbacks) ask this alongside
    /// <see cref="NeedsRender"/>: a caret still blinks, at two presents a second instead of the
    /// display's whole refresh rate.
    /// </summary>
    public bool IsFrameDue(double nowMs) => _nextFrameDueMs is { } due && nowMs >= due;

    /// <summary>
    /// Something OUTSIDE the tree changed and the next frame will differ — a font finished loading,
    /// the surface was recreated. The tree is the same; what it paints is not, and nothing inside it would
    /// know to say so. A change of the person's settings is not one: assigning <see cref="Settings"/>
    /// asks for the frame it needs.
    /// </summary>
    public void Invalidate() => RebuildAll();

    /// <summary>A position in the tree was marked by a <c>SetState</c>: the next frame builds it, and
    /// only it (the frame's owner knows which).</summary>
    private void RequestFrame() => NeedsRender = true;

    /// <summary>
    /// Whether a shell should draw a frame now: this host's tree changed (<see cref="NeedsRender"/>), a frame
    /// it scheduled came due (<see cref="IsFrameDue"/>), or work posted to the thread that draws is waiting
    /// for a frame to run at the top of (<see cref="PhotonDispatcher.HasWork"/>). The last is the process's,
    /// and changes neither of the first two (#1239): what it marks asks for its own frame.
    /// </summary>
    public bool WantsFrame(double nowMs) => NeedsRender || IsFrameDue(nowMs) || PhotonDispatcher.Shared.HasWork;

    /// <summary>
    /// W5 resize: adopts a new viewport WITHOUT recreating the host — component instances,
    /// transitions, scroll offsets and presence clocks all survive; the next frame lays out
    /// against the new size (size-class changes resolve naturally, S6).
    /// </summary>
    public void Resize(float width, float height)
    {
        if (width == Width && height == Height) return;
        Width = width;
        Height = height;
        RebuildAll();
    }

    /// <summary>W4: the platform text service (null = deterministic placeholder bars).</summary>
    public Framework.ITextRasterizer? TextRasterizer { get; set; }

    /// <summary>W4: the platform icon service (null = disc placeholders).</summary>
    public Framework.IIconRasterizer? IconRasterizer { get; set; }

    private readonly TextRasterCache _textCache = new();

    /// <summary>The platform clipboard (null = the copy keys do nothing, which is the honest
    /// answer on a host that has none).</summary>
    public ITextClipboard? Clipboard { get; set; }

    /// <summary>
    /// Which keyboard tradition this window's users live in — what ⌘← or Ctrl+← MEANS inside a code
    /// surface (<see cref="Primitives.KeyboardConvention"/>). Derived from the operating system the
    /// process runs on, because that is the one fact a host knows and a model never should; settable
    /// so a test can drive either tradition from any machine.
    /// </summary>
    public KeyboardConvention KeyboardConvention { get; init; } =
        OperatingSystem.IsMacOS() || OperatingSystem.IsIOS() || OperatingSystem.IsMacCatalyst()
            ? KeyboardConvention.Apple
            : KeyboardConvention.Standard;

    /// <summary>W4: the platform image service (null = SurfaceSubtle placeholder boxes).</summary>
    public Framework.IImageLoader? ImageLoader { get; set; }

    private readonly Dictionary<string, TextureData?> _imageCache = new();
    private readonly IconRasterCache _iconCache = new();
    private readonly PatternTileCache _patternCache = new();
    private readonly OpacityStopCache _opacityStopCache = new();

    /// <summary>Device pixels per dp (the shell's backingScaleFactor). Layout, input and hit
    /// regions stay in dp; the emitted commands are wrapped in one root scale so the GPU
    /// rasters at native resolution (retina).</summary>
    public float RenderScale { get; set; } = 1f;

    /// <summary>
    /// What a frame is cleared to before anything is drawn. Null, the default, is the theme's
    /// background, which a window shows. An app icon's small cut is drawn on
    /// <see cref="Color.Transparent"/>, since it stands on a browser's tab, which shows through it (#1240).
    /// </summary>
    public Color? Backdrop { get; init; }

    /// <summary>
    /// The margins the DISPLAY owns — notch, status bar, home indicator. A desktop window has none,
    /// so the default of zero is the correct answer there; a phone shell fills these from the
    /// platform and every <see cref="SafeArea"/> in the tree insets without the app knowing a number.
    /// </summary>
    public EdgeInsets SafeAreaInsets { get; set; }

    /// <summary>
    /// The part of the window something of the system's covers: a phone's keyboard, Flutter's
    /// <c>MediaQuery.viewInsets</c>. The tree lays out in what is left, as Flutter's
    /// <c>Scaffold</c> does by default, so a form ends above the keyboard instead of under it; the
    /// <see cref="SafeAreaInsets"/> the inset already covers count once, as Flutter's padding does
    /// under it; and when the keyboard rises, the field being edited is scrolled into what is left.
    /// Zero on a desktop, and on a phone with the keyboard down.
    /// </summary>
    public EdgeInsets ViewInsets
    {
        get => _viewInsets;
        set
        {
            if (value == _viewInsets) return;
            _viewInsets = value;
            NeedsRender = true;
        }
    }

    private EdgeInsets _viewInsets;

    /// <summary>The height the last frame laid out in. A frame that lays out in less reveals the
    /// field being edited.</summary>
    private float _laidHeight;

    /// <summary>
    /// How far the screen is drawn above where it was laid out, so that the field being edited
    /// clears the keyboard where nothing around it scrolls: a form that does not fit what the
    /// keyboard leaves, a phone turned on its side. Android's own <c>adjustPan</c>, which Android
    /// itself picks for a window with nothing to scroll; Flutter leaves the field covered there.
    /// Taken only while the edit has less room than the screen had before it, so it holds whether
    /// the keyboard arrives as an inset or as a window the system shortened for it, and a desktop
    /// window that was always too short for its form is not moved. Zero with nothing being edited,
    /// with the field in view, and for a field a scroll view holds: the scroll view brings it into
    /// view instead, and what the person scrolls away is theirs to scroll back. A pointer lands where
    /// the screen is drawn, and the caret and the semantics are reported where they are drawn.
    /// </summary>
    private float _lift;

    /// <summary>The height the screen laid out in before the edit began, or the most it has had since:
    /// a frame laid out in less while something is edited lost that room to the keyboard, as an
    /// inset or as a shorter window, or to a phone turned on its side.</summary>
    private float _roomBeforeEdit;

    /// <summary>
    /// The corner the system's WINDOW CONTROLS float in under <see cref="WindowChrome.Unified"/> —
    /// Start on a Mac, End on Windows, Top the strip's height — for the one <see cref="SafeArea"/>
    /// that asks for <see cref="SafeEdges.WindowControls"/>: the toolbar that is the title bar. Zero
    /// on a phone, under a standard title bar, and anywhere else the window has a bar of its own.
    /// </summary>
    public EdgeInsets WindowControlsInsets { get; set; }

    /// <summary>The NAVIGATION seam (write-once Link): a tap no pressable claims, landing on a link
    /// region, reports the destination here — the platform shell maps it to a page (the native router's
    /// future home). Null = links are inert (visuals only).
    /// <para>It is also where a component of this host's tree that navigates PROGRAMMATICALLY (a command
    /// palette's ↵) is sent, through <c>Navigator.Of(context)</c>: the tree's owner holds it, so each
    /// window of a process navigates its own.</para></summary>
    public Action<string>? NavigationRequested
    {
        get => _navigationRequested;
        set
        {
            _navigationRequested = value;
            _owner.NavigationRequested = value;
        }
    }

    private Action<string>? _navigationRequested;

    /// <summary>
    /// Builds one frame: clears to the theme background, then lays out and lowers the root via
    /// <see cref="PhotonRealizer"/>. <paramref name="timeMs"/> is the frame clock loop motion samples
    /// (injected by the platform shell — frames stay a pure function of it). Returns the realized
    /// frame (layout tree + hit regions).
    /// </summary>
    public RealizeResult RenderFrame(DisplayListBuilder builder, double timeMs = 0)
    {
        // FIRST, before anything is read: this thread is the one that draws, and whatever a worker
        // thread posted runs here, where mutating a component's fields races nothing. Both halves
        // belong at the top of the frame — the binding because the thread that renders is the only
        // one whose identity matters, the drain because this is the moment nothing is being built.
        PhotonDispatcher.Shared.BindToCurrentThread();
        PhotonDispatcher.Shared.Drain();

        // Then the frame clock: whoever moves every frame gets this frame's time BEFORE the tree is
        // built, so what they SetState here is what this frame draws. After the drain, so a worker's
        // posted result and the tick that reads it land in the same frame, in that order.
        PhotonFrameTicker.Shared.Fire(timeMs);

        // An edit landed since the last frame: drop the content caches BEFORE realizing, on this
        // thread, where they are owned. Most edits would miss them anyway (the keys are content),
        // but a patched rasterizer or an edited icon path re-rasters fresh — once.
        var drawsEdit = false;
        if (_hotReloadGeneration != PhotonHotReload.Generation)
        {
            _hotReloadGeneration = PhotonHotReload.Generation;
            drawsEdit = true;
            _textCache.Clear();
            _iconCache.Clear();
            _imageCache.Clear();
            _patternCache.Clear();
            // A patched Build has to run to be seen, in every component that has one.
            Volatile.Write(ref _rebuildAll, 1);
        }

        // The caret and the selection the frame draws, against the text the field holds: what was
        // typed, which its position keeps until the page builds the field again (#996).
        var caretIndex = CaretIndex;
        var selection = Selection;

        var settings = _settings;
        builder.Clear(Backdrop ?? _theme.Background.Resolve(settings.Mode, settings.Contrast));
        if (RenderScale != 1f) builder.PushTransform(Matrix2D.Scale(RenderScale, RenderScale));
        if (_lift != 0) builder.PushTransform(Matrix2D.Translation(0, -_lift));
        _lastTimeMs = timeMs;
        // A carried item's hold, lean and the scroll under it advance before the frame shows them (#1537).
        // An item carried over the zones advances the same way (#2117).
        var sortScrolled = TickSort(timeMs) | TickZone(timeMs);
        // A finger's hold over what a person may ask the menu of becomes a long press here (#1531), after the
        // sort's: a hold that lifted a sortable item is the lift's.
        TickContext(timeMs);
        // The recognizers' deadlines pass on the same clock (#1563), after the host's own holds: a hold that lifted a
        // sortable item or asked for a menu took the pointer first.
        TickGestures(timeMs);
        // The tree lays out above what the system covers, and a SafeArea at the bottom pads only
        // what the keyboard leaves of the home indicator: the keyboard is already in its way.
        var covered = _viewInsets.Resolve(_theme.Spacing).Bottom;
        var height = MathF.Max(0, Height - covered);
        var shorter = height < _laidHeight;
        _laidHeight = height;
        if (_textAt is null || height > _roomBeforeEdit) _roomBeforeEdit = height;
        var safeArea = covered > 0
            ? SafeAreaInsets with { Bottom = MathF.Max(0, SafeAreaInsets.Resolve(_theme.Spacing).Bottom - covered) }
            : SafeAreaInsets;
        // A gliding scroll advances BEFORE the frame is realized, so this frame paints where it
        // moved to; while anything is still gliding the host keeps asking for frames.
        // Resolved HERE, not when it was set: less motion can arrive from the system at any
        // point, and it always wins.
        _scrolls.Smooth = SmoothScroll && !settings.ReducedMotion;
        var gliding = _scrolls.Advance(timeMs);
        // A table's glide and fling move on the same clock: its scroll is the table's own.
        if (AdvanceTables(timeMs)) gliding = true;
        var previousFrame = _lastFrame;
        // Taken and cleared as late as possible: whatever the drain, the frame ticker or an edit
        // asked for before this point is in this frame, and anything after it is in the next.
        var rebuildAll = Interlocked.Exchange(ref _rebuildAll, 0) == 1;
        _iconCache.BeginFrame();
        _lastFrame = PhotonRealizer.Realize(_root, Width, height, _theme, settings, builder, _measurer, _focusVisible ? _focused : null, _hovered, _owner, timeMs, _transitions, _presences, _drags, TextRasterizer, _textCache, RenderScale, IconRasterizer, _iconCache, ImageLoader, _imageCache, _patternCache, _opacityStopCache, safeArea, PressedPlaces(),
            _focusVisible ? _focusedId : 0, _textAt, caretIndex, CaretVisible,
            selection.Start, selection.End, density: Density,
            markedText: _marked, composing: _composing,
            hoveredAt: _hoverAt, hoveredPart: _hoveredPart,
            nodePool: RecycleFrames ? _nodePool : null,
            windowControlsInsets: WindowControlsInsets, sizedLike: previousFrame, discarded: TakeDiscarded(),
            rebuildAll: rebuildAll, log: Log, surfaceChanged: _surfaceChanged, lift: _lift, heroes: _heroes,
            caretUpstream: _caretUpstream, caretMoved: _caretMoved);
        // Every detector this build drew keeps its recognizers, handed what the build wrote (#1563).
        KeepDetectors();
        // The carried item's copy goes over everything the frame drew, as the web's lies over the page.
        PaintSort(builder, sortScrolled);
        PaintZone(builder, sortScrolled);
        if (_lift != 0) builder.Pop();
        if (RenderScale != 1f) builder.Pop();
        // The frame shows what the app made of the keyboard's edit. A composition in a text the app
        // did not keep is over (see _composing): the keyboard is about to be told that text.
        if (_composing is { } composing && EditedValue != composing.Text) _composing = null;
        // The frame we just replaced is OURS to discard — nobody else holds production frames.
        // (Opt-in: anything that retains RealizeResults — tests, tooling — leaves this off and
        // every tree stays untouched forever.)
        if (RecycleFrames && previousFrame is not null)
        {
            _nodePool.RecycleTree(previousFrame.Root);
            foreach (var overlay in previousFrame.OverlayRoots) _nodePool.RecycleTree(overlay);
            // Its region lists too, for the frame after the next one: the frame just drawn is the one input reads
            // until then (#2008).
            _discarded = previousFrame;
        }
        // A control whose position left the tree took the focus with it, as an element removed from a
        // page does in a browser: the button that stands at its place next is not the one that was
        // focused, and a field that left is not being edited (#976).
        if (_focusedAt is { IsActive: false })
        {
            _focused = null;
            ForgetFocus();
        }
        if (_textAt is { IsActive: false })
        {
            // Another field may stand in its place, under the same node: it goes on from here (LandOn).
            _leftCaret = (_caret, _anchor);
            LeaveText();
        }
        // The frame's stops go to the focus manager, which tells the nodes whose stop left (#1897).
        AttachFocus();
        // WHAT CHANGED, once per frame. Here rather than in the semantics walk because that walk is
        // asked by a bridge whenever assistive tech is curious — never, once, or three times in a
        // frame — and an announcement posted from it would fire a number of times nobody chose.
        // Costs one length check in a frame with no live region, which is almost every frame.
        _announcer.Observe(_lastFrame, timeMs);
        var focusMoved = AdoptFocusNodes();
        // A subscribed frame ticker IS motion: frames keep flowing while anyone wants them, and the
        // loop goes idle the moment the last subscription is disposed. Motion builds nothing, as no
        // request does unless something marked a position. A position still waiting to build keeps
        // the request too: a SetState from a scroll callback, from a hook at the end of the frame or
        // from a build is waiting in the owner, and a write of `false` here would leave it there
        // until something else asked for a frame. So do settings assigned while the frame was drawn, a mode the app
        // applies in OnMount say, which this frame did not draw at (#2613), and a rebuild asked for meanwhile.
        NeedsRender = _lastFrame.HasActiveMotion || gliding || PhotonFrameTicker.Shared.HasSubscribers
            || _owner.HasDirty || SortWantsFrames(sortScrolled) || ZoneWantsFrames(sortScrolled) || focusMoved
            || _settings != settings || Volatile.Read(ref _rebuildAll) == 1;

        // A code surface whose caret was MOVED since the last frame is brought into view — by a key,
        // a command, a find stepping to a match. After the frame, because that is when the caret's
        // new place exists in window coordinates; the scroll it causes paints on the next one.
        if (RevealCodeCarets()) NeedsRender = true;
        // And so is the row of an open list the keyboard moved to (#2696).
        if (RevealPanelRows()) NeedsRender = true;
        // And the node a component asked for, which this frame drew where the ask found it (#676).
        if (BringIntoView()) NeedsRender = true;

        // The space shrank under the edit, and this frame laid out in what is left: the field being
        // edited is brought into it, or the person types into a field they cannot see. A keyboard
        // rising does that, as an inset or, where the system resizes the window for it, as a
        // shorter window; so does a phone turned on its side.
        if (shorter && RevealEditing()) NeedsRender = true;
        // And the line the caret moved to, in a field taller than what is left of the page. A field that was covered
        // shows its lines on the frame this one asks for, and the caret is looked for again there.
        if (RevealCaretLine()) NeedsRender = true;
        _caretMoved = shorter;
        // Where nothing scrolls the field into view, the screen is lifted until it shows.
        if (Lift(height)) NeedsRender = true;

        // The caret is 2Hz motion, not vsync motion. Holding NeedsRender for it pinned the whole
        // loop to the display's refresh — 120 presents a second on a ProMotion panel, measured, to
        // flip a rectangle twice a second. So an editing caret SCHEDULES instead: the next frame is
        // due at the next blink transition, and the shells' idle ticks ask IsFrameDue alongside
        // NeedsRender. While a drag draws a selection the caret does not blink at all (it is forced
        // solid), and the pointer is what drives frames — nothing to schedule.
        double? caretDue = _textAt is not null && _hasKeyboard && !NeedsRender && !Selecting
            ? _caretPhaseMs + (Math.Floor((_lastTimeMs - _caretPhaseMs) / CaretBlinkMs) + 1) * CaretBlinkMs
            : null;
        // A live region that owes its words is due when its quiet window ends (#1081): one frame then, as
        // the caret's blink is, rather than every tick of the display until it.
        var announcementDue = NeedsRender ? null : _announcer.DueAtMs;
        _nextFrameDueMs = caretDue is { } caret && announcementDue is { } owed
            ? Math.Min(caret, owed)
            : caretDue ?? announcementDue;
        // A finger holding a sortable item is due a frame when its hold is long enough (#1537).
        if (SortDueMs() is { } holdDue)
            _nextFrameDueMs = _nextFrameDueMs is { } due ? Math.Min(due, holdDue) : holdDue;
        // And one holding an item of a zone (#2117).
        if (ZoneDueMs() is { } zoneDue)
            _nextFrameDueMs = _nextFrameDueMs is { } due2 ? Math.Min(due2, zoneDue) : zoneDue;
        // A finger holding a target is due a frame when its hold is long enough (#1531).
        if (ContextDueMs() is { } contextDue)
            _nextFrameDueMs = _nextFrameDueMs is { } soonest ? Math.Min(soonest, contextDue) : contextDue;
        // A recognizer waiting for a time is due a frame when it passes (#1563), as a context hold is.
        if (GestureDueMs() is { } gestureDue)
            _nextFrameDueMs = _nextFrameDueMs is { } first ? Math.Min(first, gestureDue) : gestureDue;
        // Said once per edit, on the frame that draws it, as the web's server says each rebuild: the
        // person sees how long an edit took to reach the window, and the edit-to-view measurement
        // (#900) reads the same line. The shell presents this frame next, within a vsync.
        if (drawsEdit)
            Console.WriteLine($"[eQuantic.HotReload] drew the edit {Stopwatch.GetElapsedTime(PhotonHotReload.AppliedAt).TotalMilliseconds:F0}ms after it was applied");
        return _lastFrame;
    }

    /// <summary>The tree this host keeps across frames: every position, the instances it retains, and
    /// the order its components mount and unmount in, the root's included (see BuildOwner). Made from
    /// <see cref="Boundary"/>, so its components build through the window's boundary.</summary>
    private readonly BuildOwner _owner;

    /// <summary>
    /// The window's error boundary (#1452): every component of this host's tree builds through it, so a
    /// component that throws is reported to its <see cref="ComponentBoundary.Report"/>, described as its
    /// <see cref="ComponentBoundary.Diagnostics"/> say, and named in its
    /// <see cref="ComponentBoundary.Contained"/>, and in no other window's. A shell arms the report and
    /// reads the tally beside its frame summary.
    /// </summary>
    public ComponentBoundary Boundary { get; }


    private VisualNode? _hovered;
    /// <summary>The hover CHAIN — every region under the pointer, topmost first, tracked by position
    /// (the press's rebuild-surviving rule) with the node kept for the Hoverable callbacks. CSS
    /// :hover matches every ancestor, and the native pointer answers the same question.</summary>
    private readonly List<Element> _hoverAt = new();

    /// <summary>The input shape of a drawing under the pointer, by its id, or zero: where a press
    /// would land, which is the shape whose Hover is drawn (#674).</summary>
    private int _hoveredPart;

    /// <summary>The input shape of a drawing the pointer is over, by its id, or zero.</summary>
    public int HoveredPart => _hoveredPart;
    private readonly List<VisualNode> _hoverNodes = new();
    private readonly TransitionClock _transitions = new();
    private readonly ScrollClock _scrolls = new();

    /// <summary>
    /// Whether a wheel or drag GLIDES to where it was sent instead of jumping there. On by default
    /// — a jump reads as a redraw rather than as movement, and the eye loses its place. Reduce
    /// Motion turns it off whatever the app said: it is movement, and that setting means it.
    /// </summary>
    public bool SmoothScroll { get; set; } = true;

    /// <summary>
    /// Where this host's layout says what it decided that the app did not write: a table that fills an
    /// axis with no bound takes the visible extent of the scroller around it, and says so here. Every
    /// host starts with <see cref="DefaultLog"/>, which the application arms with its logger.
    /// </summary>
    public Action<string>? Log { get; set; } = DefaultLog;

    /// <summary>The <see cref="Log"/> a new host starts with. The application points it at its logger,
    /// so a shell that builds a host passes nothing for it.</summary>
    public static Action<string>? DefaultLog { get; set; }
    private readonly PresenceClock _presences = new();
    private readonly DragClock _drags = new();
    private readonly HeroClock _heroes;

    /// <summary>The clock of the last rendered frame — glide-backs anchor to it on release.</summary>
    private double _lastTimeMs;
    private Pressable? _focused;

    /// <summary>The id the keyboard focus is held by, zero for none: a control's position's, or a
    /// linked run's. With it, the position the focused stop sits in, which the focus-within and the
    /// reveal questions walk up from.</summary>
    private int _focusedId;
    private Element? _focusedAt;

    /// <summary>
    /// Whether the focus should be SEEN. Focus and the ring around it are not the same thing: a
    /// mouse user who clicks a button knows perfectly well what they clicked, and a ring left behind
    /// on every click reads as a rendering bug. A keyboard user has nothing else to go on. So the
    /// ring follows the keyboard, exactly as `:focus-visible` does on web — same rule, same reason.
    /// </summary>
    private bool _focusVisible;

    /// <summary>The Pressable holding keyboard focus (the §01 double ring renders while set).</summary>
    public Pressable? Focused => _focused;

    /// <summary>
    /// Moves focus to the next stop by the one traversal the vocabulary's <see cref="FocusManager"/> decides (#1897):
    /// the stops in paint order, which is child order, depth-first; the innermost <see cref="FocusScope"/> around the
    /// focus bounds the walk and its edge behaviour says what lies past the last stop, and at the outermost edge it
    /// wraps. Returns false when the frame has no stop the walk may take and no modal layer holds the keyboard. While a
    /// modal layer is shown, the walk stays inside the topmost one and wraps there (#1066): the layer is a closed-loop
    /// scope of its own.
    /// </summary>
    public bool FocusNext() => MoveFocus(1);

    /// <summary>The same walk backwards — Shift+Tab. Going back matters more than it sounds: it is
    /// how someone who overshot a field returns to it without cycling through the whole form.</summary>
    public bool FocusPrevious() => MoveFocus(-1);

    private bool MoveFocus(int step)
    {
        var stops = _lastFrame?.FocusStops;
        if (stops is null || stops.Count == 0) return false;

        // The walk is the manager's, the same one a node's NextFocus runs and the browser's Tab: its scope, its edges and
        // the modal layer that holds it (#1066) are decided there. It starts from where the focus is NOW, which a press or
        // a key since the last frame may have moved, so that is told first.
        ReportFocus();
        var move = _focus.Traverse(step > 0);
        // A Stop edge, or a closed loop of one stop, answers the place the focus already holds: nothing moves, and the field
        // that has the keyboard keeps its caret and its selection, where landing on it again would begin editing it anew.
        // The browser's driver keeps the key the same way, and moves nothing. The key is the keyboard's all the same, and
        // the ring follows the keyboard: a control the pointer focused shows it now, as landing on it showed it.
        if (move.To is FocusPlace place && place.Id == FocusedId)
        {
            if (_textAt is null && !_focusVisible)
            {
                _focusVisible = true;
                NeedsRender = true;
            }
            return true;
        }
        // No stop the walk may take, and no modal layer that holds the keyboard by holding it nowhere: the key is not this
        // frame's, as the browser's driver leaves it to the page.
        if (move.To is null && _lastFrame!.ModalLayerRoot() is null) return false;
        return LandOn(move);
    }

    /// <summary>Whether <paramref name="element"/> is <paramref name="root"/> or under it.</summary>
    private static bool Holds(Element root, Element element)
    {
        for (Element? at = element; at is not null && at.Depth >= root.Depth; at = at.Parent)
            if (ReferenceEquals(at, root)) return true;
        return false;
    }

    /// <summary>
    /// Puts the focus ON a stop, whatever kind it is. Shared by the Tab walk and by a screen
    /// reader's activate, because landing somewhere is one behaviour and not two: a field that
    /// starts editing when Tab reaches it has to start editing when TalkBack's double tap does.
    /// <para>
    /// A code surface and a sheet are arrived at, with a ring and no caret, unless <paramref name="enters"/>: an editor takes
    /// Tab, so a walk that entered it would never go on. Whatever is typed there enters it (<see cref="ReachedSurface"/>).
    /// </para>
    /// </summary>
    private bool Land(FocusStop stop, bool reveal = true, bool enters = false)
    {
        // Bring it into view BEFORE it takes focus: a caret blinking somewhere off screen is the
        // same as no caret at all. A stop that shows a caret (a field, a code surface, a sheet) does
        // so whatever brought the keyboard, as Flutter's text field shows its caret whenever it takes
        // the focus and as the browser scrolls to the element each of them takes the keyboard through;
        // any other stop only when the focus was walked to it, since a request scrolls nothing
        // (FocusMove.Reveals, #1897).
        if (reveal || stop.Entry is not null || stop.Code is not null || stop.Sheet is not null) ScrollIntoView(stop);

        if (stop.Entry is not null)
        {
            // Landing on a field starts editing it — Tab into a field and type is the whole point.
            BeginEditing(stop.Entry, stop.Element);
            return true;
        }
        if (enters && Enter(stop)) return true;

        LeaveText();
        // A slider under focus: the ring shows, Enter does nothing, and the ARROWS are the whole
        // point — dispatched from KeyDown against the current frame's stop.
        _focused = stop.Adjustable is null ? stop.Pressable : null;
        FocusOn(stop);
        _focusVisible = true;   // arrived without a pointer: this is exactly who the ring is for
        NeedsRender = true;
        ReportFocus();
        return true;
    }

    /// <summary>Puts the keyboard in the code surface or the sheet <paramref name="stop"/> stands for, as a press does.
    /// Answers false for any other stop.</summary>
    private bool Enter(FocusStop stop)
    {
        if (stop.Code is not null) BeginCodeEditing(stop.Element);
        else if (stop.Sheet is not null) BeginSheetEditing(stop.Element);
        else return false;
        return true;
    }

    /// <summary>
    /// The code surface or the sheet a walk arrived at and nothing has entered (#1900), or null. It has the focus, and its
    /// model hears it has, so a name box shows its address selected: a key its model claims and any text go to it, and
    /// enter it. Tab goes on, Escape lets the focus go, and Enter enters it and writes nothing (<see cref="Activate"/>).
    /// </summary>
    private FocusStop? ReachedSurface() =>
        _textAt is null && _focusedId != 0 && _lastFrame?.HolderOf(_focusedId) is { } stop
            && (stop.Code is not null || stop.Sheet is not null)
            ? stop
            : null;

    /// <summary>A surface Tab arrived at takes the keys its model claims, and is entered by them. Not Tab, which goes on, nor
    /// Escape and Enter, which let it go and enter it writing nothing.</summary>
    private bool ReachedTakes(string key, KeyModifiers modifiers, string? unmodified = null) =>
        key is not ("Tab" or "Escape" or "Enter") && ReachedSurface() is { } reached
            && (reached.Code?.Model.HandleKey(key, modifiers, KeyboardConvention, Clipboard, unmodified)
                ?? reached.Sheet!.Model.HandleKey(key, modifiers, KeyboardConvention, Clipboard))
            && EnterTyped(reached);

    /// <summary>The reached surface took what was typed: it is entered, and its component hears it.</summary>
    private bool EnterTyped(FocusStop surface)
    {
        Enter(surface);
        RestartBlink();
        SurfaceChanged(surface.Code is { } code ? code.OnChanged : surface.Sheet!.OnChanged);
        return true;
    }

    /// <summary>
    /// Brings a stop into view: whole, or by where it types, for a surface with a caret of its own (<see cref="InputOf"/>).
    /// <para>
    /// Brought into view NOW, not glided to: the ring has to be on screen in the frame that draws it, and
    /// the next Tab may arrive before a glide would have landed. The browser scrolls a focused element into
    /// view the same way. A wheel still glides; only focus jumps. (Found by the first gallery section tall
    /// enough to put a control below the fold: the glide's first frame had not moved, and the walk read the
    /// ring off-screen.)
    /// </para>
    /// </summary>
    private bool ScrollIntoView(FocusStop stop)
    {
        if (_lastFrame is null || stop.Bounds.Height <= 0) return false;
        if (RevealInTable(stop)) return true;

        var (laid, toScreen) = Laid(stop);
        // The browser scrolls to the textarea a surface takes the keyboard through, which stands where the surface types:
        // brought into view whole, one taller than its view showed one end while its caret stayed past the other (#2400).
        var scrolled = InputOf(stop) is { } input
            ? RevealRect(stop.Element, Within(laid, input), toScreen, room: stop.Code is { } code ? RoomAround(stop.Element, code) : default)
            : RevealRect(stop.Element, laid, toScreen, ScrollIntoViewMargin);
        NeedsRender |= scrolled;
        return scrolled;
    }

    /// <summary>
    /// Room left around a stop brought into view, about a control's worth: a field flush against the top of a viewport looks
    /// like the first one, and nothing tells that there is more above it.
    /// </summary>
    private const float ScrollIntoViewMargin = 24f;

    /// <summary>
    /// Where the stop types, in the surface's own space: a code surface's caret, and a sheet's entry caret or its active
    /// cell. Null for every other stop, which is brought into view whole.
    /// </summary>
    private static Rect? InputOf(FocusStop stop)
    {
        if (stop.Code is { } code) return code.Model.Carets is { Count: > 0 } carets ? carets[0] : null;
        return stop.Sheet?.Model.InputBounds;
    }

    /// <summary>
    /// Where a surface laid out at <paramref name="surface"/> shows <paramref name="input"/>, a box in its own space: where
    /// it stands, or at the edge it went past. A sheet that scrolls its own grid keeps the keyboard with its active cell
    /// thousands of points above what it shows, and the page around it was scrolled there, past the sheet.
    /// </summary>
    private static Rect Within(Rect surface, Rect input)
    {
        var (width, height) = (MathF.Min(input.Width, surface.Width), MathF.Min(input.Height, surface.Height));
        return new Rect(surface.X + Math.Clamp(input.X, 0, surface.Width - width),
            surface.Y + Math.Clamp(input.Y, 0, surface.Height - height), width, height);
    }

    /// <summary>The room <paramref name="surface"/> asks for around its caret, on the scale of the theme it stands in.</summary>
    private ResolvedInsets RoomAround(Element at, CodeSurface surface) =>
        surface.ScrollPadding.Resolve((at.ThemeAbove() ?? _theme).Spacing);

    /// <summary>
    /// A stop in a table viewport's cell is brought into view by the table's own scroll, which the
    /// scroll views' search never moves: its cells past the window are built, and Tab reaches them. The
    /// cell is the element right under the viewport's own, and its band says which axes it moves along,
    /// so a pinned header is never scrolled after. Answers whether the table moved.
    /// </summary>
    private bool RevealInTable(FocusStop stop)
    {
        var tables = _lastFrame!.TableRegions;
        for (var i = tables.Count - 1; i >= 0; i--)
        {
            var table = tables[i];
            if (CellAround(stop.Element, table.Element) is not { Mark: false } cell) continue;
            var viewport = table.Viewport;
            var area = new Rect(stop.Bounds.X - table.Bounds.X, stop.Bounds.Y - table.Bounds.Y,
                stop.Bounds.Width, stop.Bounds.Height);
            if (!viewport.Scroll.Reveal(area, cell.Column >= viewport.PinnedColumns, cell.Row >= viewport.PinnedRows))
                return false;
            NeedsRender = true;
            return true;
        }
        return false;
    }

    /// <summary>The cell of <paramref name="table"/> that <paramref name="at"/> stands in, itself included: the element right
    /// under the viewport's own on the way up. Null where it stands in none.</summary>
    private static TableViewCell? CellAround(Element at, Element table)
    {
        for (var parent = at.Parent; parent is not null; at = parent, parent = parent.Parent)
            if (ReferenceEquals(parent, table)) return at.Configuration as TableViewCell;
        return null;
    }

    /// <summary>
    /// Brings each code surface's primary caret into view when its model says it moved — the Photon
    /// half of what the browser does with <c>scrollIntoView</c>, and the reason arrowing past the edge
    /// of a code viewport no longer leaves you typing somewhere you cannot see. A surface seen for the
    /// first time is left where the layout put it: nothing moved it yet. Answers whether anything
    /// scrolled. The version a surface was last brought into view at is kept on its position
    /// (<see cref="CodeRevealState"/>), so a surface drawn at another's place starts unseen.
    /// </summary>
    private bool RevealCodeCarets()
    {
        if (_lastFrame is null) return false;
        var scrolled = false;
        var regions = _lastFrame.CodeRegions;
        for (var i = 0; i < regions.Count; i++)
        {
            var region = regions[i];
            var version = region.Surface.Model.RevealVersion;
            if (NodeStates.For<CodeRevealState>(region.Element) is not { } revealed) continue;
            var known = revealed.Known;
            var seen = revealed.Version;
            revealed.Known = true;
            revealed.Version = version;
            if (!known || seen == version) continue;

            var carets = region.Surface.Model.Carets;
            if (carets.Count == 0) continue;
            var (laid, toScreen) = Laid(regions, i, region.Bounds, carets[0]);
            scrolled |= RevealRect(region.Element, laid, toScreen, room: RoomAround(region.Element, region.Surface));
        }
        return scrolled;
    }

    /// <summary>
    /// Brings the row the keyboard is on into view in each open list, when it is another row than the one last shown: the
    /// Photon half of what the browser does with <c>scrollIntoView</c> for the option an active descendant names, so a list
    /// longer than its room follows the arrows, and opens on the row that is picked. Answers whether anything scrolled.
    /// </summary>
    private bool RevealPanelRows()
    {
        if (_lastFrame is null) return false;
        var scrolled = false;
        var layers = _lastFrame.PanelLayers;
        for (var i = 0; i < layers.Count; i++)
        {
            if (layers[i].Row is not { } row || NodeStates.For<PanelRowState>(row.Keeps) is not { } shown) continue;
            if (shown.Index == row.Index) continue;
            shown.Index = row.Index;
            scrolled |= RevealRect(row.Element, row.Bounds, null);
        }
        return scrolled;
    }

    /// <summary>
    /// Brings the line a caret moved to into view, in a field of several lines, by every view that scrolls around it: a
    /// field taller than what the keyboard leaves of the page is in view, and the line being typed may not be. The field
    /// itself scrolled to it as it was drawn. Answers whether anything scrolled.
    /// </summary>
    private bool RevealCaretLine() =>
        _caretMoved && _textAt is { } at && TextTarget is { } entry && FieldLines.Takes(entry)
            && CaretInFrame() is { } caret && RevealRect(at, caret, null);

    /// <summary>
    /// Brings what is being edited into view, by its focus stop, which a frame keeps where its
    /// viewport no longer reaches (a field the keyboard just covered has no region left to find it
    /// by). Answers whether anything scrolled.
    /// </summary>
    private bool RevealEditing()
    {
        if (_lastFrame is null || _textAt is not { } editing) return false;
        return _lastFrame.HolderOf(editing.Id) is { } stop && ScrollIntoView(stop);
    }

    /// <summary>
    /// Sets <see cref="_lift"/>: for a field being edited that ends below <paramref name="laidHeight"/>,
    /// where the keyboard took the room it needed and no scroll view can bring it up, the least that
    /// brings its bottom above it with a control's worth of margin, and never so much that its top
    /// leaves the screen. Read from the field's focus stop, which the frame keeps even where the
    /// field is drawn under the keyboard, and which is laid out where it was before the lift, so the
    /// lift a covered field takes holds as long as it is edited. Answers whether the lift changed.
    /// </summary>
    private bool Lift(float laidHeight)
    {
        var lift = 0f;
        var squeezed = _viewInsets.Resolve(_theme.Spacing).Bottom > 0 || laidHeight < _roomBeforeEdit;
        if (squeezed && _textAt is { } editing && _lastFrame is { } frame && !InVerticalScroll(frame, editing))
        {
            if (frame.HolderOf(editing.Id) is { } edited)
            {
                var field = edited.Bounds;
                if (field.Bottom > laidHeight)
                {
                    lift = Math.Clamp(field.Bottom + ScrollIntoViewMargin - laidHeight, 0,
                        MathF.Max(0, field.Top - ScrollIntoViewMargin));
                    // A field taller than the room shows the line being typed rather than its first.
                    if (edited.Entry is { } entry && FieldLines.Takes(entry) && CaretInFrame() is { } caret)
                        lift = MathF.Max(lift, caret.Bottom + ScrollIntoViewMargin - laidHeight);
                }
            }
        }
        if (lift == _lift) return false;
        _lift = lift;
        return true;
    }

    /// <summary>Whether a scroll view that moves up and down, with somewhere to move, holds
    /// <paramref name="at"/>: what it holds is brought into view by scrolling it.</summary>
    private static bool InVerticalScroll(RealizeResult frame, Element at)
    {
        var regions = frame.ScrollRegions;
        for (var i = 0; i < regions.Count; i++)
            if (regions[i].Axis != ScrollAxis.Horizontal && regions[i].MaxOffset > 0
                && IsUnder(at, regions[i].Element))
                return true;
        return false;
    }

    /// <summary>
    /// Scrolls every scroll region that holds <paramref name="at"/>, each on its own axis, the least that brings
    /// <paramref name="rect"/> inside it, as the browser scrolls to what takes the focus: a code viewport scrolls down AND
    /// across for one caret, and a page scrolls to the strip whose button has the keyboard. The innermost goes first, and
    /// each one around it finds the rect where the ones inside it left it. Measured where the last frame drew it, a caret
    /// three thousand down a code viewport moved the page around it three thousand too. A view scrolled since that frame, by
    /// a Tab pressed before the next one, has moved the rect with it. <paramref name="margin"/> is the
    /// room left around the rect, and by default a caret's: a small one that keeps it off the very edge, so the line after
    /// it is seen coming. The <paramref name="room"/> a surface asks for (<see cref="CodeSurface.ScrollPadding"/>) stands in
    /// for it where it is more, as far as the view has it.
    /// </summary>
    private bool RevealRect(Element at, Rect rect, Matrix2D? toScreen, float? margin = null, ResolvedInsets room = default)
    {
        var scrolled = false;
        var depth = int.MaxValue;
        while (Around(_lastFrame!, at, depth) is var (regions, i))
        {
            var region = regions[i];
            depth = region.Element.Depth;
            var (own, viewport) = InScrollSpace(regions, i, region.Bounds, rect, toScreen);
            var horizontal = region.Axis == ScrollAxis.Horizontal;
            var current = Math.Clamp(ScrollOffsetOf(region.Element), 0, region.MaxOffset);
            var since = region.Drawn - current;
            var (start, end, viewStart, viewEnd) = horizontal
                ? (own.X + since, own.X + own.Width + since, viewport.X, viewport.X + viewport.Width)
                : (own.Y + since, own.Y + own.Height + since, viewport.Y, viewport.Y + viewport.Height);

            var kept = MathF.Min(margin ?? (horizontal ? own.Height : own.Height / 2), (viewEnd - viewStart) / 4);
            var (before, after) = (kept, kept);
            var (roomBefore, roomAfter) = horizontal ? (room.Start, room.End) : (room.Top, room.Bottom);
            var free = viewEnd - viewStart - (end - start);
            // No more of the room asked for than the view has beside the rect, the start's first, or the room itself would take
            // the rect out. One larger than its view has none, and is brought to where it starts.
            if (roomBefore + roomAfter > 0 && free >= 0)
            {
                before = MathF.Min(MathF.Max(kept, roomBefore), free);
                after = MathF.Min(MathF.Max(kept, roomAfter), free - before);
            }
            var delta = 0f;
            if (start < viewStart + before) delta = start - viewStart - before;
            else if (end > viewEnd - after) delta = end - viewEnd + after;

            var offset = Math.Clamp(current + delta, 0, region.MaxOffset);
            if (offset != current)
            {
                _scrolls.ScrollTo(region.Element, offset, region.MaxOffset);
                scrolled = true;
            }
            var shift = region.Drawn - offset;
            if (shift == 0) continue;

            var moved = horizontal ? Matrix2D.Translation(shift, 0) : Matrix2D.Translation(0, shift);
            var carry = toScreen ?? Matrix2D.Identity;
            toScreen = TransformedAt(regions, i) is { } view && view.Inverse.Invert() is { } forward
                ? carry * view.Inverse * moved * forward
                : carry * moved;
        }
        return scrolled;
    }

    /// <summary>The innermost scroll region of <paramref name="frame"/> with somewhere to move that holds
    /// <paramref name="at"/> and lies above <paramref name="depth"/> in the tree, on screen or not, by the list that keeps
    /// it and its place there; null for none. The tree already says who contains whom: asking it is cheaper and truer than
    /// keeping a second map that can disagree.</summary>
    private static (IReadOnlyList<ScrollRegion> Regions, int Index)? Around(RealizeResult frame, Element at, int depth)
    {
        (IReadOnlyList<ScrollRegion> Regions, int Index)? innermost = null;
        var deepest = -1;
        foreach (var regions in (ReadOnlySpan<IReadOnlyList<ScrollRegion>>)[frame.ScrollRegions, frame.ScrollRegionsOffScreen])
            for (var i = 0; i < regions.Count; i++)
            {
                var above = regions[i].Element.Depth;
                if (regions[i].MaxOffset <= 0 || above >= depth || above <= deepest || !IsUnder(at, regions[i].Element)) continue;
                innermost = (regions, i);
                deepest = above;
            }
        return innermost;
    }

    /// <summary>
    /// <paramref name="rect"/> and the viewport of the <paramref name="index"/>th region of what scrolls, a view's or a
    /// table's, on screen at <paramref name="bounds"/>, both in the space the region was laid out in. <paramref name="toScreen"/> takes
    /// <paramref name="rect"/> to the screen when a transform drew what it measures, and null says it
    /// is on screen already. A scroll offset is a distance in the scroll view's own space: measured on
    /// screen, a scroll view drawn twice as large scrolled a focused control or a caret twice as far as
    /// it had to (#700). The rect crosses by its own corners, never as the box around them on screen:
    /// under a turn, that box taken back through the inverse grew a control at the foot of the view
    /// into one reaching above its top, and the view scrolled the wrong way.
    /// </summary>
    private (Rect Rect, Rect Viewport) InScrollSpace(object regions, int index, Rect bounds, Rect rect,
        Matrix2D? toScreen)
    {
        var view = TransformedAt(regions, index);
        if (view is null && toScreen is null) return (rect, bounds);
        var carry = toScreen ?? Matrix2D.Identity;
        if (view is { } turned) carry *= turned.Inverse;
        return (carry.TransformBounds(rect), view?.Local ?? bounds);
    }

    /// <summary>A focus stop's box as it was laid out, and what takes it to the screen when a
    /// transform drew it: the box on screen and nothing otherwise.</summary>
    private (Rect Rect, Matrix2D? ToScreen) Laid(FocusStop stop)
    {
        var stops = _lastFrame!.FocusStops;
        var apart = _lastFrame.ApartStops;
        TransformedRegion? drawn = null;
        for (var i = 0; i < stops.Count && drawn is null; i++)
            if (stops[i].Id == stop.Id) drawn = TransformedAt(stops, i);
        for (var i = 0; i < apart.Count && drawn is null; i++)
            if (apart[i].Stop.Id == stop.Id) drawn = TransformedAt(apart, i);
        return drawn is { } turned && turned.Inverse.Invert() is { } forward ? (turned.Local, forward) : (stop.Bounds, null);
    }

    /// <summary>Whether the keyboard focus (a field or code being edited, or the control wearing the
    /// ring) is inside the subtree at <paramref name="scope"/>: a focus-scoped shortcut's question.
    /// Web twin: <c>focusWithin</c> in the lowering, over the focused element.</summary>
    private bool FocusIsWithin(Element scope) =>
        (_textAt ?? _focusedAt) is { } focused && (ReferenceEquals(focused, scope) || IsUnder(focused, scope));

    /// <summary>
    /// Whether <paramref name="at"/> lies below <paramref name="above"/> in the tree, inside its box:
    /// walked up the parents, and never across a LAYER, an overlay's child or an anchored panel, which
    /// the realizer lays out on its own over the page and so inside none of the boxes above it. What a
    /// <see cref="LayoutBuilder"/> or an <see cref="AnimatedBuilder"/> answers is built as late as a layer
    /// is, and stands in its place in the page. A path's prefix answered the same question before #976, a
    /// layer's path starting a tree of its own.
    /// </summary>
    private static bool IsUnder(Element at, Element above)
    {
        var child = at;
        for (var parent = at.Parent; parent is not null; child = parent, parent = parent.Parent)
        {
            if (parent is NodeElement { Configuration: Overlay or Anchored } node && node.HoldsDeferred(child)) return false;
            if (ReferenceEquals(parent, above)) return true;
        }
        return false;
    }

    private bool IsFocused(HitRegion region) =>
        _focusedId != 0
            ? region.Id == _focusedId
            : _focused is not null && ReferenceEquals(region.Node, _focused);

    /// <summary>Puts the focus on a stop's id and its position.</summary>
    private void FocusOn(FocusStop stop)
    {
        _focusedId = stop.Id;
        _focusedAt = stop.Element;
    }

    /// <summary>Takes the focus off whatever id held it.</summary>
    private void ForgetFocus()
    {
        _focusedId = 0;
        _focusedAt = null;
    }

    /// <summary>Gives focus to a specific region — what a pointer press does, so that releasing over
    /// a control and then pressing Enter goes on working on the control the user just touched.
    /// <paramref name="at"/> is the control's position (a <see cref="HitRegion.Element"/>), which the
    /// focus follows across rebuilds; without one it holds the node, for a frame that never rebuilds.
    /// <paramref name="id"/> is the region's own (<see cref="HitRegion.Id"/>) where it is not its
    /// position's: an input shape of a drawing.</summary>
    public void Focus(Pressable node, Element? at = null, bool visible = true, int? id = null)
    {
        _focused = node;
        _focusedId = id ?? at?.Id ?? 0;
        _focusedAt = at;
        _focusVisible = visible;
        NeedsRender = true;
        ReportFocus();
    }

    /// <summary>True when the focus arrived by keyboard, and the ring is therefore drawn.</summary>
    public bool FocusVisible => _focusVisible;

    // ── Text editing ──────────────────────────────────────────────────────────────────────────
    //
    // The app owns the string: it hands the field a Value and gets an OnChanged back, exactly as on
    // web. What the field SHOWS lives on its position (FieldText): what was typed, until the page
    // builds the field again (#996). What lives HERE is the part neither has: which field is being
    // edited and where the caret sits.

    /// <summary>The position of the field, code surface or spreadsheet being edited, or null.</summary>
    private Element? _textAt;
    private int _caret;

    /// <summary>
    /// Where the caret is, as something you ASSIGN — because every assignment restarts the blink.
    /// <para>
    /// With a free-running phase, a caret that just moved is invisible for up to half a second: press
    /// ⇧→ and the one thing you are looking for — which end of the range you are holding — may not be
    /// on screen when you look. Every desktop text stack restarts the phase on activity, and this is
    /// the single place all activity passes through.
    /// </para>
    /// </summary>
    private int Caret
    {
        get => _caret;
        set
        {
            _caret = value;
            _caretUpstream = false;
            _caretMoved = true;
            _caretAcross = null;
            _caretPhaseMs = _lastTimeMs;
            // A caret the host moved (a key, a press, an edit the keyboard did not make) has left the
            // word a phone keyboard was composing; the keyboard's own edit sets it again after this.
            _composing = null;
        }
    }

    /// <summary>Whether the caret stands at the end of a wrapped line of a field of several: the start of the next is the
    /// same index, and where it stands unless End or a press past the line's end took it there.</summary>
    private bool _caretUpstream;

    /// <summary>Whether the caret, or the composition it stands after, moved since the last frame drawn, which a field of
    /// several lines scrolls to.</summary>
    private bool _caretMoved;

    /// <summary>How far across the arrows that walk a field's lines aim, kept while they walk: a short line in between does
    /// not move the column. Null once the caret moved any other way.</summary>
    private float? _caretAcross;

    /// <summary>When the current blink cycle started — the last time the caret moved.</summary>
    private double _caretPhaseMs;

    /// <summary>
    /// Where a selection STARTED, or null when there is none. The caret is the moving end, this is
    /// the fixed one — which is what makes shift-arrow extend in both directions and a drag reverse
    /// on itself without the range flipping inside out.
    /// </summary>
    private int? _anchor;

    /// <summary>The selected range, low end first. Empty when nothing is selected.</summary>
    public (int Start, int End) Selection
    {
        get
        {
            if (_anchor is not { } anchor) return (CaretIndex, CaretIndex);
            var caret = CaretIndex;
            var length = EditedValue?.Length ?? 0;
            anchor = Math.Clamp(anchor, 0, length);
            return anchor <= caret ? (anchor, caret) : (caret, anchor);
        }
    }

    public bool HasSelection => Selection.Start != Selection.End;

    /// <summary>
    /// The place in the text a press at <paramref name="at"/>, from the field's own corner, lands on: the character
    /// boundary NEAREST the point, on the line under it in a field of several, and whether it belongs to the end of that
    /// line where a wrap ends it.
    /// </summary>
    private (int Index, bool Upstream) IndexAt(TextRegion field, Point at)
    {
        var entry = field.Entry;
        var value = TextOf(field);
        if (FieldLines.Takes(entry) && FieldLines.Drawn(field.Element, value) is { } lines)
            return lines.IndexAt(lines.LineUnder(at.Y + ScrollOffsetOf(field.Element)), at.X);

        var measurer = _measurer ?? ApproximateTextMeasurer.Instance;
        // In the faces the field was measured and painted in, its nearest Theme's (#2300).
        var style = entry.Resolve(_theme, field.Element.ThemeAbove() ?? _theme, field.Around)
            .AtWindow(this.Width, _settings.TypeScale);
        return (FieldLines.Nearest(Shown(entry, value), at.X,
            text => measurer.Measure(text, style, _settings.TypeScale, float.PositiveInfinity, 1)
                .Lines is { Count: > 0 } measured ? measured[0].Width : 0), false);
    }

    /// <summary>Selects the word the caret is in — both edges found by the same rule, so a click
    /// between two words picks the one the nearest boundary belongs to.</summary>
    private void SelectWordAt(TextRegion field)
    {
        var value = TextOf(field);
        if (value.Length == 0) return;
        var at = Math.Clamp(CaretIndex, 0, value.Length);
        // On a boundary, prefer the word BEHIND the caret — the one the click was visually inside.
        if (at > 0 && (at == value.Length || !IsWord(value[at]))) at--;
        if (!IsWord(value[at])) { _anchor = at; Caret = at + 1; return; }   // a run of spaces
        var start = at;
        while (start > 0 && IsWord(value[start - 1])) start--;
        var end = at;
        while (end < value.Length && IsWord(value[end])) end++;
        _anchor = start;
        Caret = end;
    }

    private static bool IsWord(char c) => char.IsLetterOrDigit(c) || c == '_';

    /// <summary>
    /// What ⌘C puts on the clipboard. A password field copies NOTHING — the dots are what is drawn,
    /// and the secret behind them is not the field's to hand out.
    /// </summary>
    private static string Copyable(TextEntry entry, string value, int start, int end) =>
        entry.Obscure ? "" : value[start..end];

    /// <summary>What is actually DRAWN for a value — a password shows dots, and a click has to land
    /// where the dots are.</summary>
    private static string Shown(TextEntry entry, string value) =>
        entry.Obscure ? new string('•', value.Length) : value;

    /// <summary>The field being edited in the CURRENT frame, or null. Resolved by its position every
    /// time rather than remembered: the node handed out last frame is already stale.
    /// <para>
    /// A field scrolled out of view is still the one being edited. Its region is clipped away, so
    /// nobody can tap what they cannot see, but its focus stop is registered wherever it is and
    /// still names it. A phone's keyboard rising over the field is that case in every form: the
    /// frame that lays out above the keyboard clips the field before the reveal scrolls it back,
    /// and reading it as no field there would turn the keyboard into a key pad for that frame and
    /// drop what was typed into it.
    /// </para></summary>
    public TextEntry? TextTarget
    {
        get
        {
            if (_textAt is null || _lastFrame is null) return null;
            var fields = _lastFrame.TextRegions;
            for (var i = 0; i < fields.Count; i++)
                if (ReferenceEquals(fields[i].Element, _textAt)) return fields[i].Entry;
            return _lastFrame.HolderOf(_textAt.Id)?.Entry;
        }
    }

    /// <summary>
    /// The CODE surface being edited in the current frame, or null. Resolved by position every frame for
    /// the same reason the text field is: the node handed out last frame is already a corpse, but
    /// the CONTROLLER it points at is the component's own and outlives every rebuild.
    /// </summary>
    public CodeSurface? CodeTarget
    {
        get
        {
            if (_textAt is null || _lastFrame is null) return null;
            var regions = _lastFrame.CodeRegions;
            for (var i = 0; i < regions.Count; i++)
                if (ReferenceEquals(regions[i].Element, _textAt)) return regions[i].Surface;
            return null;
        }
    }

    /// <summary>The code surface the pointer is passing over with nothing pressed, which hears that it
    /// left when the pointer moves off it (<see cref="HoverCode"/>).</summary>
    private Element? _hoveredCode;

    /// <summary>The modifiers the pointer last moved with, or the shell last said changed (#1084).</summary>
    private KeyModifiers _pointerModifiers;

    /// <summary>Where a mouse pointer is now, lifted as <see cref="HoverCode"/> reads it, through drags and releases
    /// too: what a change of the modifiers hands the code under it again (#1084). Null once the pointer left.</summary>
    private Point? _pointerAt;

    /// <summary>The SPREADSHEET surface being edited, resolved by position every frame like the code
    /// surface: the node is a corpse, the MODEL outlives every rebuild.</summary>
    public SheetSurface? SheetTarget
    {
        get
        {
            if (_textAt is null || _lastFrame is null) return null;
            var regions = _lastFrame.SheetRegions;
            for (var i = 0; i < regions.Count; i++)
                if (ReferenceEquals(regions[i].Element, _textAt)) return regions[i].Surface;
            return null;
        }
    }

    /// <summary>
    /// Recycle each frame's LayoutNodes into the next (the frame's dominant allocation). OPT-IN:
    /// when on, a replaced RealizeResult's tree is rewritten by later frames — production shells
    /// turn this on because nothing retains their frames; tests and tooling that hold results
    /// across frames leave it off and every tree stays immutable.
    /// </summary>
    public bool RecycleFrames { get; init; }

    /// <summary>The frame before last, discarded: the next frame fills its region lists (#2008).</summary>
    private RealizeResult? _discarded;

    /// <summary>The discarded frame, once: the frame that takes its lists owns them until it is discarded in turn.</summary>
    private RealizeResult? TakeDiscarded()
    {
        var discarded = _discarded;
        _discarded = null;
        return discarded;
    }

    private readonly LayoutNodePool _nodePool = new();

    /// <summary>Gives a code surface the keyboard, by whatever door it came: a press, a request, an activation or what was
    /// typed as Tab reached it. Its model hears it by the node it holds (#1900), which is what lets the name box take what
    /// is typed.</summary>
    private void BeginCodeEditing(Element element)
    {
        LeaveTextFor(element);
        NeedsRender = true;
        ReportFocus();
    }

    /// <summary>Gives a sheet the keyboard, by the same doors as <see cref="BeginCodeEditing"/>, and restarts its caret's
    /// blink.</summary>
    private void BeginSheetEditing(Element element)
    {
        LeaveTextFor(element);
        RestartBlink();
        NeedsRender = true;
        ReportFocus();
    }

    /// <summary>What is edited is what <paramref name="element"/> holds now, and what was edited is not. Said to nobody: the
    /// one report that follows (<see cref="ReportFocus"/>) says where the focus went, so a <see cref="Primitives.Focus"/>
    /// around both hears nothing.</summary>
    private void LeaveTextFor(Element element)
    {
        TakeCaret();
        if (!ReferenceEquals(_textAt, element)) LeaveText();
        _textAt = element;
        _focused = null;
        ForgetFocus();
    }

    /// <summary>Restarts the blink — anything that moved the caret, including a code command.</summary>
    private void RestartBlink() => _caretPhaseMs = _lastTimeMs;

    /// <summary>Where the caret sits, clamped to the text that is actually there — the app may have
    /// replaced the value with something shorter (a formatter, a reset) between keystrokes.</summary>
    public int CaretIndex => Math.Clamp(_caret, 0, EditedValue?.Length ?? 0);

    /// <summary>
    /// The text the field being edited holds, which its position keeps (<see cref="FieldText"/>): what
    /// was typed, until the page builds the field again. Every edit starts from it. A keyboard edits
    /// twice between two frames (an autocorrection deletes the word and types its fix, a keyboard
    /// batches its edits), and the second edit has to start from what the first one made: read off the
    /// frame's node, it started from the value before both and undid the first.
    /// </summary>
    private string? EditedValue => TextTarget is { } entry ? FieldText.Of(_textAt, entry) : null;

    /// <summary>The text a field region shows: its position's.</summary>
    private static string TextOf(TextRegion field) => FieldText.Of(field.Element, field.Entry);

    /// <summary>A phone keyboard's composition, as a range of the value (see
    /// <see cref="TextEditingValue"/>), or null. Drawn underlined, like the desktop's marked text.
    /// It carries the text it marks a range OF: an app that rewrites the value (a formatter, an
    /// upper-caser) ends it, as setting a controller's text does in Flutter, because the keyboard is
    /// then told a text it never composed in.</summary>
    private (int Start, int End, string Text)? _composing;

    /// <summary>
    /// Half-second on, half-second off, off the frame clock — the rate every desktop uses. A caret
    /// that does not blink reads as a rendering artifact rather than a place to type.
    /// <para>
    /// The phase is measured from the last caret MOVE, not from the epoch, so a caret that just
    /// arrived somewhere is solid the instant it gets there. While a drag is drawing a selection it
    /// does not blink at all: the end following your pointer is the one thing you are watching.
    /// </para>
    /// <para>None is drawn while another window has the keyboard (<see cref="HasKeyboard"/>): nothing is typed here.</para>
    /// </summary>
    public bool CaretVisible => _hasKeyboard && (_textAt is null || Selecting
        || (int)((_lastTimeMs - _caretPhaseMs) / CaretBlinkMs) % 2 == 0);

    /// <summary>The normative phase — shared with the web mirror (CSS animates twice this).</summary>
    private const float CaretBlinkMs = CodeSurface.CaretBlinkMs;

    /// <summary>Gives <paramref name="field"/> the keyboard by a press at <paramref name="at"/>, from the field's own
    /// corner. The platform counts the clicks (its double-click interval is a system setting, not ours to guess): two take
    /// the word under the point, and three everything.</summary>
    private void BeginEditing(TextRegion field, Point at, int clickCount)
    {
        var (caret, upstream) = IndexAt(field, at);
        BeginEditing(field.Entry, field.Element, caret);
        if (clickCount >= 3) { _anchor = 0; Caret = TextOf(field).Length; }
        else if (clickCount == 2) SelectWordAt(field);
        else _caretUpstream = upstream;
    }

    private void BeginEditing(TextEntry entry, Element at, int? caret = null)
    {
        if (entry.Disabled) return;
        LeaveTextFor(at);
        // Where the pointer fell, or the end of the text when it arrived by Tab — all of it selected when the
        // field asks to be (TextEntry.SelectOnFocus), so what is typed first replaces it.
        Caret = caret ?? FieldText.Of(at, entry).Length;
        _anchor = caret is null ? (entry.SelectOnFocus && _caret > 0 ? 0 : null) : _caret;
        NeedsRender = true;
        ReportFocus();
    }

    /// <summary>
    /// Ends the edit: the field or surface that held the caret loses it, and with it any
    /// composition. Escape and back do this from inside; a shell does it when the platform took the
    /// keyboard away itself (an iPad's hide-keyboard key).
    /// </summary>
    public void EndEditing()
    {
        if (_textAt is null) return;
        LeaveText();
        ReportFocus();
    }

    /// <summary>Nothing is edited, and nobody is told yet: the report of where the focus went is what the nodes hear, once,
    /// so that moving between two fields under one node is no leaving.</summary>
    private void LeaveText()
    {
        if (_textAt is null) return;
        _textAt = null;
        _marked = "";
        Caret = 0;
        _anchor = null;
        NeedsRender = true;
    }

    /// <summary>
    /// Text the platform decided the user typed — one character, a pasted paragraph, or the result
    /// of a dead key or an input method. It arrives as a STRING for that reason: what a keystroke
    /// produces is the platform's business, and "á" may be one key or three.
    /// </summary>
    /// <summary>The modifiers of the last key the shell handed over, which the text it hands over next
    /// came from.</summary>
    private KeyModifiers _keyModifiers;

    /// <summary>Whether that key was a chord's, whose text is typed nowhere.</summary>
    private bool Chorded => (_keyModifiers & (KeyModifiers.Command | KeyModifiers.Control | KeyModifiers.Alt)) != 0;

    public bool TextInput(string text)
    {
        if (string.IsNullOrEmpty(text)) return false;
        // A surface Tab arrived at takes what is typed there, and is entered by it. A chord's text is none (see the
        // search below), but Option and AltGr are how a layout writes "@": Alt alone, or with the Ctrl AltGr holds.
        if (ReachedSurface() is { } reached && (!Chorded || _keyModifiers.HasFlag(KeyModifiers.Alt)))
            return (reached.Code?.Model.HandleText(text) ?? reached.Sheet!.Model.HandleText(text)) && EnterTyped(reached);
        // A focused SHEET types Excel's way: the first character REPLACES the cell (a fresh entry
        // takes it); the rest go in at the entry's caret. The document only changes on commit.
        if (SheetTarget is { } sheetTarget)
        {
            if (!sheetTarget.Model.HandleText(text)) return false;
            RestartBlink();
            SurfaceChanged(sheetTarget.OnChanged);
            return true;
        }
        // A code surface types through its model, which is where auto-closing pairs, the
        // "step over the closer" rule and undo coalescing all live.
        if (CodeTarget is { } surface)
        {
            if (!surface.Model.HandleText(text)) return false;
            RestartBlink();
            SurfaceChanged(surface.OnChanged);
            return true;
        }
        // A COMPOSITE under focus with no field being edited searches with what was typed (#1529): a
        // tree jumps to the item whose label starts with it. It arrives here and not in KeyDown
        // because the shells hand over a key's TEXT only once no key claimed it, the same point the
        // web's keydown reads a one-character key at. Space is a key of its own, and never searches.
        // A chord's text is not a search, as the web's keydown reads only a key with no modifier but Shift:
        // the shells hand over the text of a key KeyDown did not claim, ⌘D's "d" included.
        if (TextTarget is null && text != " " && _focusedId != 0 && !Chorded
            && _lastFrame?.FocusStops is { } searchStops)
        {
            for (var i = 0; i < searchStops.Count; i++)
            {
                if (searchStops[i].Id != _focusedId || searchStops[i].Grid is not { OnTextSearch: { } search }) continue;
                search(text);
                NeedsRender = true;
                return true;
            }
        }
        if (TextTarget is not { } entry || entry.Disabled) return false;
        // Typing over a selection REPLACES it — the one behaviour that makes selecting worth doing.
        var (start, end) = Selection;
        var value = FieldText.Of(_textAt, entry);
        Commit(entry, value[..start] + text + value[end..], start + text.Length, clearAnchor: true);
        return true;
    }

    // ---- IME composition ------------------------------------------------------------------------
    //
    // A dead key, an accent, a CJK candidate: the platform composes TEXT over several keystrokes,
    // and until it commits, the field shows the composition INLINE (underlined, caret at its end)
    // without the value changing. The value only ever changes through CommitText — cancelling a
    // composition leaves the field exactly as it was.

    private string _marked = "";

    /// <summary>Whether a field or code surface holds the caret — the shell's cue to hand key
    /// events to the platform's input context instead of interpreting them itself.</summary>
    public bool HasTextFocus => _textAt is not null;

    /// <summary>
    /// Whether what is typed now is text: a field or a surface holds the caret (<see cref="HasTextFocus"/>), or Tab arrived
    /// at a code surface or a sheet, which the first character enters (#1900). A desktop shell hands the platform's input
    /// method the keyboard while it is, or a dead key and a candidate typed first there would be lost.
    /// </summary>
    public bool TakesText => HasTextFocus || ReachedSurface() is not null;

    /// <summary>The last realized frame — the shells' read-only window onto regions and semantics
    /// (probes, bridges). Null before the first render.</summary>
    public RealizeResult? LastFrame => _lastFrame;

    /// <summary>The composition in flight for the focused field ("" when none).</summary>
    public string MarkedText => _textAt is null ? "" : _marked;

    public bool HasMarkedText => MarkedText.Length > 0;

    /// <summary>
    /// Replaces the composition in flight ("" cancels it). Composing over a selection replaces the
    /// selection first — the same rule typing has — and that edit is real: cancelling the
    /// composition afterwards does not resurrect what typing over it would also have destroyed.
    /// </summary>
    public bool SetMarkedText(string text)
    {
        if (_textAt is null)
        {
            // A composition that begins where Tab arrived enters the surface, as text does. One the model refuses does not.
            if (text.Length == 0 || ReachedSurface() is not { } reached
                || !(reached.Code?.Model.SetComposition(text) ?? reached.Sheet!.Model.SetComposition(text))) return false;
            _marked = text;
            return EnterTyped(reached);
        }
        // A read-only field takes no composition, as the web's readonly input opens none (#3010).
        if (TextTarget is { ReadOnly: true } && text.Length > 0) return false;
        // A code surface composes IN its document: the model shows the marked text where it will
        // land, underlined, and a cancellation takes it back out. The host still tracks it, because
        // the platform's input client asks the host whether anything is marked.
        if (CodeTarget is { } code)
        {
            // A composition the model refuses (a read-only editor) is not one the host may claim:
            // the platform asks the HOST whether anything is marked. A cancellation still clears it.
            if (!code.Model.SetComposition(text) && text.Length > 0) return false;
            SurfaceChanged(code.OnChanged);
        }
        // A sheet composes in its entry the same way, and a composition at rest begins one, as typing
        // does: the cell's editor shows the marked text where it will land.
        if (SheetTarget is { } sheet)
        {
            if (!sheet.Model.SetComposition(text) && text.Length > 0) return false;
            SurfaceChanged(sheet.OnChanged);
        }
        if (TextTarget is { } entry && !entry.Disabled)
        {
            var (start, end) = Selection;
            var value = FieldText.Of(_textAt, entry);
            if (end > start)
                Commit(entry, value[..start] + value[end..], start, clearAnchor: true);
        }
        if (_marked == text) return true;
        _marked = text;
        _caretMoved = true;
        RestartBlink();
        NeedsRender = true;
        return true;
    }

    /// <summary>The platform finished composing: the text enters the field at the caret, through
    /// the same door every keystroke uses, and the composition clears.</summary>
    public bool CommitText(string text)
    {
        if (_marked.Length > 0)
        {
            _marked = "";
            _caretMoved = true;
            NeedsRender = true;
        }
        return TextInput(text);
    }

    // ---- A phone's keyboard ---------------------------------------------------------------------
    //
    // A phone keyboard edits a DOCUMENT, not a stream of keys: it reads the text around the caret,
    // replaces a word it autocorrected, marks the word it is suggesting for, moves the selection.
    // Android's input connection and iOS's text input both work that way, so both phone shells hand
    // the host the field's whole new state, Flutter's TextInputClient.updateEditingValue, and the
    // host turns it into the one edit the app hears about. A code surface and a sheet keep their text
    // to themselves, have no editing value, and take the keyboard's keys and committed text instead.

    /// <summary>
    /// The field being edited as a keyboard sees it: its value (the last one typed until a frame
    /// draws it), the selection and the composition. Null when no field holds the caret, which
    /// includes a code surface and a sheet: they take keys, not a document.
    /// </summary>
    public TextEditingValue? EditingValue
    {
        get
        {
            if (TextTarget is not { } entry) return null;
            var text = FieldText.Of(_textAt, entry);
            var caret = CaretIndex;
            var anchor = _anchor is { } held ? Math.Clamp(held, 0, text.Length) : caret;
            return _composing is { } composing && composing.Text == text
                ? new TextEditingValue(text, anchor, caret, composing.Start, composing.End)
                : new TextEditingValue(text, anchor, caret);
        }
    }

    /// <summary>
    /// The keyboard's edit, as the field's whole new state (Flutter's
    /// <c>TextInputClient.updateEditingValue</c>). A new text reaches the app through
    /// <see cref="TextEntry.OnChanged"/>, once, as typing does; the selection and the composition are
    /// the host's to keep. A line break is written as a paste writes it: a space in a single line, a line feed in several. Answers false
    /// when no field holds the caret, or the one that does is disabled.
    /// </summary>
    public bool UpdateEditingValue(TextEditingValue value)
    {
        if (TextTarget is not { } entry || entry.Disabled) return false;
        value = value with { Text = value.Text ?? "" };
        // A phone pastes into its own text, so a break arrives here as the clipboard had it (PasteFromAsync).
        if (entry.Lines <= 1 && value.Text.AsSpan().IndexOfAny('\r', '\n') >= 0) value = WithBreaks(value, " ");
        else if (value.Text.Contains('\r')) value = WithBreaks(value, "\n");
        // A read-only field's selection moves and its text does not (#3010).
        if (entry.ReadOnly && value.Text != FieldText.Of(_textAt, entry)) return false;
        var text = value.Text;
        var extent = Math.Clamp(value.SelectionExtent, 0, text.Length);
        var anchor = Math.Clamp(value.SelectionBase, 0, text.Length);

        // A keyboard repeats the state it was told, as Gboard does to end its composition once a finger lifts. The caret
        // did not move by it, so it stays at the end of the line it was sent to, and a field scrolled away from it stays.
        var stands = text == FieldText.Of(_textAt, entry) && extent == CaretIndex && anchor == (_anchor ?? CaretIndex);
        var (upstream, moved, across) = (_caretUpstream, _caretMoved, _caretAcross);
        if (text != FieldText.Of(_textAt, entry)) Commit(entry, text, extent);
        Caret = extent;
        if (stands) (_caretUpstream, _caretMoved, _caretAcross) = (upstream, moved, across);
        _anchor = anchor == extent ? null : anchor;
        // After the caret, whose every move drops it: this is the one move that keeps it.
        _composing = value.HasComposing ? (value.ComposingStart, value.ComposingEnd, text) : null;
        _marked = "";
        NeedsRender = true;
        return true;
    }

    /// <summary>
    /// A keyboard's state with each line break written as <paramref name="written"/>, as a paste makes it: a space in a
    /// single line, and a line feed in several. A CRLF is two characters that become one, so an offset past one moves back
    /// with the text it is in.
    /// </summary>
    private static TextEditingValue WithBreaks(TextEditingValue value, string written)
    {
        var text = value.Text;
        int At(int offset)
        {
            var shift = 0;
            for (var i = text.IndexOf("\r\n", StringComparison.Ordinal);
                 i >= 0 && i + 2 <= offset;
                 i = text.IndexOf("\r\n", i + 2, StringComparison.Ordinal))
                shift++;
            return offset - shift;
        }
        return new TextEditingValue(text.ReplaceLineEndings(written), At(value.SelectionBase),
            At(value.SelectionExtent), At(value.ComposingStart), At(value.ComposingEnd));
    }

    /// <summary>The selected range of the focused field, as (start, length) — what
    /// NSTextInputClient's <c>selectedRange</c> answers.</summary>
    public (int Start, int Length) SelectionRange
    {
        get
        {
            var (start, end) = Selection;
            return (start, end - start);
        }
    }

    /// <summary>The composition's range in the field, or (-1, 0) when nothing is marked.</summary>
    public (int Start, int Length) MarkedRange =>
        HasMarkedText ? (CaretIndex, _marked.Length) : (-1, 0);

    /// <summary>
    /// Where the caret sits, in WINDOW coordinates — the anchor for the platform's candidate
    /// window (the CJK picker appears under the text being composed, not in a corner). Null when
    /// nothing is focused or the frame has not rendered.
    /// </summary>
    public Rect? CaretRect() => CaretInFrame() is { } caret ? caret with { Y = caret.Y - _lift } : null;

    /// <summary>The caret where the frame laid it, before <see cref="_lift"/>.</summary>
    private Rect? CaretInFrame()
    {
        if (_lastFrame is null || _textAt is null) return null;

        var fields = _lastFrame.TextRegions;
        for (var i = 0; i < fields.Count; i++)
        {
            if (!ReferenceEquals(fields[i].Element, _textAt)) continue;
            var bounds = fields[i].Bounds;
            var entry = fields[i].Entry;
            var style = entry.Resolve(_theme, fields[i].Element.ThemeAbove() ?? _theme, fields[i].Around)
                .AtWindow(this.Width, _settings.TypeScale);
            var text = TextOf(fields[i]);
            var caretInValue = Math.Min(CaretIndex, text.Length);
            var composed = _marked.Length > 0 ? text.Insert(caretInValue, _marked) : text;
            var upTo = Math.Min(caretInValue + _marked.Length, composed.Length);
            // The field's own box: under a transform, the one on screen is another size.
            var own = TransformedAt(fields, i)?.Local ?? bounds;
            if (FieldLines.Takes(entry) && FieldLines.Drawn(_textAt, composed) is { } lines)
            {
                var line = lines.LineAt(upTo, _caretUpstream);
                // On the edge it left by, for a caret whose line is scrolled out of the field, until a frame shows it.
                var top = Math.Clamp(line * lines.LineHeight - ScrollOffsetOf(_textAt), 0,
                    MathF.Max(0, own.Height - lines.LineHeight));
                return ToScreen(fields, i, bounds, new Rect(
                    Math.Clamp(lines.Across(line, upTo), 0, MathF.Max(0, own.Width - EntryPaint.CaretWidth)), top,
                    EntryPaint.CaretWidth, lines.LineHeight));
            }
            var advance = 0f;
            if (upTo > 0 && TextRasterizer is { } rasterizer)
            {
                var raster = (_textCache ?? TextRasterCache.Shared).Get(
                    rasterizer, composed[..upTo], style, _settings.TypeScale, float.MaxValue, 1, RenderScale,
                    TextAlignment.Start);   // a PREFIX's width: padding it would move the caret
                if (raster is not null) advance = raster.TextWidth / RenderScale;
            }
            // The same window-follows-caret clamp the realizer applies while editing.
            advance = MathF.Min(advance, own.Width - 8f);
            return ToScreen(fields, i, bounds, new Rect(MathF.Max(advance, 0), 0, 2f, style.LineHeight));
        }

        // A sheet's input stands at its entry's caret while a cell is edited and at the active cell before,
        // so the candidate window of a composition begun at rest opens at the cell it will type into.
        var sheets = _lastFrame.SheetRegions;
        for (var i = 0; i < sheets.Count; i++)
        {
            if (!ReferenceEquals(sheets[i].Element, _textAt)) continue;
            return ToScreen(sheets, i, sheets[i].Bounds, sheets[i].Surface.Model.InputBounds);
        }

        var surfaces = _lastFrame.CodeRegions;
        for (var i = 0; i < surfaces.Count; i++)
        {
            if (!ReferenceEquals(surfaces[i].Element, _textAt)) continue;
            var carets = surfaces[i].Surface.Model.Carets;
            if (carets.Count == 0) return null;
            return ToScreen(surfaces, i, surfaces[i].Bounds, carets[0]);
        }
        return null;
    }

    /// <summary>
    /// Types what <paramref name="clipboard"/> holds into the focused field once it hands it over, which Photon's
    /// shells do at once (#1028). A field of several lines keeps the breaks, each a line feed as Enter writes it and as a
    /// textarea reads one back, and a field of one shows them as spaces.
    /// </summary>
    private async Task PasteFromAsync(ITextClipboard clipboard)
    {
        if (await clipboard.ReadAsync() is not { Length: > 0 } pasted) return;
        TextInput(pasted.ReplaceLineEndings(TextTarget is { Lines: > 1 } ? "\n" : " "));
    }

    /// <summary>The editing keys — what Backspace and the arrows mean inside a field. Returns false
    /// for anything it does not claim, so Tab and Escape go on meaning what they mean everywhere.</summary>
    private bool EditKey(TextEntry entry, string key, KeyModifiers modifiers)
    {
        if (entry.Disabled) return false;
        var value = FieldText.Of(_textAt, entry);
        var caret = CaretIndex;
        var (start, end) = Selection;
        var selecting = modifiers.HasFlag(KeyModifiers.Shift);
        var command = modifiers.HasFlag(KeyModifiers.Command);

        // Select all, then the movements. A movement WITH shift extends from the anchor; without
        // it, an existing selection collapses to the edge you moved towards rather than to the
        // caret — press Right with three words selected and you land after them, not in the middle.
        if (command && key.Equals("a", StringComparison.OrdinalIgnoreCase))
        {
            _anchor = 0;
            Caret = value.Length;
            NeedsRender = true;
            return true;
        }

        // Copy, cut, paste. Claimed even with no clipboard behind them: letting ⌘V fall through
        // would type a "v" into the field, which is worse than nothing happening.
        if (command && key.Length == 1)
        {
            switch (char.ToLowerInvariant(key[0]))
            {
                case 'c':
                    if (start != end && Copyable(entry, value, start, end) is { Length: > 0 } copied)
                        Clipboard?.Write(copied);
                    return true;

                case 'x':
                    if (start == end) return true;
                    // An obscured field cuts by DELETING only: writing its dots' secret out is not
                    // its call, and writing "" would clear what the user already had there.
                    if (Copyable(entry, value, start, end) is { Length: > 0 } cut) Clipboard?.Write(cut);
                    Commit(entry, value.Remove(start, end - start), start, clearAnchor: true);
                    return true;

                case 'v':
                    if (Clipboard is { } clipboard) _ = PasteFromAsync(clipboard);
                    return true;
            }
        }

        switch (key)
        {
            case "Backspace" when start != end:
            case "Delete" when start != end:
                Commit(entry, value.Remove(start, end - start), start, clearAnchor: true);
                return true;

            case "Backspace" when caret > 0:
                Commit(entry, value.Remove(caret - 1, 1), caret - 1, clearAnchor: true);
                return true;
            case "Backspace":
                return true; // claimed at the start of the field: it must not fall through to Back

            case "Delete" when caret < value.Length:
                Commit(entry, value.Remove(caret, 1), caret, clearAnchor: true);
                return true;
            case "Delete":
                return true;

            case "ArrowLeft":
                MoveCaret(selecting ? Math.Max(0, caret - 1) : start != end ? start : Math.Max(0, caret - 1), selecting);
                return true;
            case "ArrowRight":
                MoveCaret(selecting ? Math.Min(value.Length, caret + 1) : start != end ? end : Math.Min(value.Length, caret + 1), selecting);
                return true;

            // In a field of several lines these read its lines, and past the first and the last, as in one of a
            // single line, they lead to the ends of the text.
            case "Home" or "End" or "ArrowUp" or "ArrowDown"
                when !command && FieldLines.Takes(entry) && FieldLines.Drawn(_textAt, value) is { } lines:
                MoveByLine(lines, key, selecting);
                return true;
            case "Home" or "ArrowUp":
                MoveCaret(0, selecting);
                return true;
            case "End" or "ArrowDown":
                MoveCaret(value.Length, selecting);
                return true;

            // Several lines take the Enter as a line, and the chord submits: the browser's textarea is told the same, with
            // a Mac's Control as well as its ⌘.
            case "Enter" when entry.Lines > 1 && (modifiers & (KeyModifiers.Command | KeyModifiers.Control)) == 0:
                return TextInput("\n");
            case "Enter":
                // Submit and STAY, as a browser's field does: a search field walks its results one
                // Enter at a time (the code editor's find bar is exactly that), and where the app
                // wants the keyboard somewhere else after a submit, it moves it. This left the field,
                // so the second Enter in a find bar went nowhere.
                entry.OnSubmit?.Invoke();
                return true;

            case "Escape":
                EndEditing();
                return true;

            // Tab belongs to the FORM, not the field — falling through is what moves to the next one.
            default:
                return false;
        }
    }

    /// <summary>
    /// Moves the caret over a field's lines: Home and End to the ends of the line it stands on, and an arrow to the line
    /// above or below, at the column the walk began in. Up from the first line leads to the start of the text and down from
    /// the last to its end, as Flutter's field and a Mac's do.
    /// </summary>
    private void MoveByLine(FieldLines lines, string key, bool selecting)
    {
        var line = lines.LineAt(CaretIndex, _caretUpstream);
        if (key is "Home" or "End")
        {
            MoveCaret(key == "Home" ? lines[line].Start : lines[line].End, selecting);
            _caretUpstream = key == "End" && lines.Wraps(line);
            return;
        }

        // A selection an arrow collapses is left by the end it is walked from, as it is along a line.
        var from = selecting ? CaretIndex : key == "ArrowUp" ? Selection.Start : Selection.End;
        if (from != CaretIndex) line = lines.LineAt(from, false);
        var across = _caretAcross ?? lines.Across(line, from);
        var to = key == "ArrowUp" ? line - 1 : line + 1;
        var (index, upstream) = to < 0 ? (0, false)
            : to >= lines.Count ? (lines.Text.Length, false)
            : lines.IndexAt(to, across);
        MoveCaret(index, selecting);
        _caretUpstream = upstream;
        _caretAcross = across;
    }

    /// <summary>Moves the caret, keeping the anchor when the movement is EXTENDING a selection and
    /// dropping it when it is not.</summary>
    private void MoveCaret(int to, bool selecting)
    {
        if (selecting) _anchor ??= Caret;
        else _anchor = null;
        Caret = to;
        NeedsRender = true;
    }

    private void Commit(TextEntry entry, string value, int caret, bool clearAnchor = false)
    {
        // A read-only field keeps its caret and its selection and refuses every edit (#3010).
        if (entry.ReadOnly) return;
        Caret = caret;
        if (clearAnchor) _anchor = null;
        NeedsRender = true;
        // The caret moves whether or not the app takes the change: a field with no OnChanged is a
        // read-only field, and pretending the character landed would be a lie the next frame undoes.
        if (entry.OnChanged is null) return;
        // The key shows at once, from the field's position, which keeps it until the page builds the
        // field again (#996). So the frame builds what the handler marked with SetState and nothing
        // else: a handler that kept the value without saying so has nothing left to rebuild.
        FieldText.Typed(_textAt, entry, value);
        entry.OnChanged(value);
    }

    /// <summary>Where the field being edited is, for a keyboard that has more to say to it once the caret left.</summary>
    internal Element? TextPosition => _textAt;

    /// <summary>
    /// Hands the field at <paramref name="at"/>, which the caret left, the text that was typed in it before it did: a
    /// keyboard may still hold letters when another field is pressed. The caret stays where it went. Answers false, and
    /// changes nothing, when the field is gone, takes no edit, or holds that text already.
    /// </summary>
    internal bool FinishEditing(Element at, string text)
    {
        TextEntry? entry = null;
        if (_lastFrame is { } frame)
        {
            for (var i = 0; i < frame.TextRegions.Count && entry is null; i++)
                if (ReferenceEquals(frame.TextRegions[i].Element, at)) entry = frame.TextRegions[i].Entry;
            entry ??= frame.HolderOf(at.Id)?.Entry;
        }
        if (entry is not { Disabled: false, ReadOnly: false, OnChanged: { } changed }) return false;
        text = text.ReplaceLineEndings(entry.Lines <= 1 ? " " : "\n");
        if (text == FieldText.Of(at, entry)) return false;
        FieldText.Typed(at, entry, text);
        NeedsRender = true;
        changed(text);
        return true;
    }

    /// <summary>Clears keyboard focus (pointer interaction, escape).</summary>
    public void ClearFocus()
    {
        if (_focused is null && _focusedId == 0) return;
        _focused = null;
        ForgetFocus();
        NeedsRender = true;
        ReportFocus();
    }

    /// <summary>
    /// Excel's keyboard over the focused sheet, through its model: the web surface hands keys to the
    /// same one, so the two cannot drift, and this host's clipboard goes with them so the copy keys
    /// are served through it. Answers false for keys the sheet does not claim. The keyboard stays on the
    /// sheet for an Escape it does not claim: the model released Tab, and the Tab that follows moves on
    /// from the sheet's own stop, which a dropped keyboard had forgotten (#732).
    /// </summary>
    /// <summary>
    /// A key a shell offers BEFORE the platform's text input, while what is typed is text (<see cref="TakesText"/>) and
    /// nothing is being composed (the Apple shells, #984): a spreadsheet under the selection may claim any, since its
    /// keymap reads Shift+Space and its chords at rest, and a code editor may claim one pressed with ⌥, which types a
    /// character of its own there: ⇧⌥F is "Ï", and it formats (#1122). One Tab arrived at claims the same keys, and is
    /// entered by them (#1900). An app's own chord with ⌥ is heard before the code's there, as it is in
    /// <see cref="KeyDown"/>. In a field, the app's shortcuts and the focus keys wait for the key the input context
    /// leaves, so a character typed into one is never a binding's.
    /// </summary>
    /// <param name="key">What the key types, or its name.</param>
    /// <param name="modifiers">The modifiers held.</param>
    /// <param name="unmodified">The key it stands on, where ⌥ made it type another character, as
    /// <see cref="KeyDown"/> takes it.</param>
    public bool KeyBeforeText(string key, KeyModifiers modifiers, string? unmodified = null)
    {
        _keyModifiers = modifiers;
        var reached = ReachedSurface();
        if (SheetTarget is not null || reached?.Sheet is not null)
        {
            if (SheetTarget is { } sheetSurface ? !SheetKey(sheetSurface, key, modifiers) : !ReachedTakes(key, modifiers)) return false;
            NeedsRender = true;
            return true;
        }
        if ((modifiers & KeyModifiers.Alt) == 0 || (CodeTarget is null && reached?.Code is null)) return false;
        if (BindingFor(key, modifiers, unmodified) is { } binding) return Fire(binding);
        return CodeTarget is { } surface
            ? CodeKey(surface, key, modifiers, unmodified)
            : ReachedTakes(key, modifiers, unmodified);
    }

    private bool CodeKey(CodeSurface surface, string key, KeyModifiers modifiers, string? unmodified)
    {
        if (!surface.Model.HandleKey(key, modifiers, KeyboardConvention, Clipboard, unmodified)) return false;
        RestartBlink();
        SurfaceChanged(surface.OnChanged);
        return true;
    }

    private bool SheetKey(SheetSurface surface, string key, KeyModifiers modifiers)
    {
        if (!surface.Model.HandleKey(key, modifiers, KeyboardConvention, Clipboard)) return false;
        RestartBlink();
        SurfaceChanged(surface.OnChanged);
        return true;
    }

    /// <summary>
    /// Runs <paramref name="region"/>'s press as the web's click runs it (#2494). A pressable that lent itself to the control
    /// it holds (<see cref="LentControl"/>) and that control are one control, and its click bubbles from where it lands. The
    /// keyboard and a reader ask the whole control, whose stop and node are the pressable's, and the web clicks the control
    /// inside it: every press runs, from the innermost out. A pointer asks the region it lands on: on the control it is the
    /// same, and on what the pressable shows around it, a card's padding, the control's press does not run, since a click
    /// never goes down.
    /// <para>
    /// The presses are gathered from <paramref name="regions"/>, this frame's, before the first one runs: a handler from a
    /// rebuild ago closes over dead state, and one that draws a frame of its own would change the list under the walk.
    /// </para>
    /// </summary>
    /// <param name="region">The region that was asked.</param>
    /// <param name="regions">This frame's regions.</param>
    /// <param name="held">The control to click inside it, for a key or a reader, or null for a pointer.</param>
    private static void Press(HitRegion region, IReadOnlyList<HitRegion> regions, LentPress? held)
    {
        var wrapper = WrapperOf(region, regions);
        if (held is null && wrapper is null)
        {
            region.Node.OnPressed?.Invoke();
            return;
        }

        var presses = new List<Action?>();
        for (; held is not null; held = held.Inner) presses.Insert(0, held.Control.OnPressed);
        presses.Add(region.Node.OnPressed);
        for (; wrapper is { } around; wrapper = WrapperOf(around, regions)) presses.Add(around.Node.OnPressed);
        foreach (var press in presses) press?.Invoke();
    }

    /// <summary>The region of the pressable that lent itself to the control at <paramref name="region"/>, or null.</summary>
    private static HitRegion? WrapperOf(HitRegion region, IReadOnlyList<HitRegion> regions)
    {
        for (var i = 0; i < regions.Count; i++)
            if (ReferenceEquals(regions[i].Lent?.Position, region.Element)) return regions[i];
        return null;
    }

    /// <summary>The region whose stop the control at <paramref name="region"/> takes the keyboard through: the outermost
    /// pressable that lent itself to it, or its own.</summary>
    private static HitRegion StopOf(HitRegion region, IReadOnlyList<HitRegion> regions)
    {
        while (WrapperOf(region, regions) is { } around) region = around;
        return region;
    }

    /// <summary>Whether a press that lands on <paramref name="region"/> brings the keyboard to the control it is part of.
    /// The control a pressable lent itself to answers for itself, whatever is around it. What a pressable shows around that
    /// control is asked of the pressable and of every one around it, since on the web the press bubbles through them all and
    /// any of them may keep the keyboard where it is, and it brings nothing to a control that may not take it (#2646).</summary>
    private static bool BringsTheKeyboard(HitRegion region, IReadOnlyList<HitRegion> regions)
    {
        if (KeepsTheKeyboard(StopOf(region, regions).Element, regions)) return false;
        if (region.Lent is not { } lent) return region.Node.CanRequestFocus;
        if (!lent.TakesKeyboard) return false;
        for (HitRegion? at = region; at is { } wrapper; at = WrapperOf(wrapper, regions))
            if (!wrapper.Node.CanRequestFocus) return false;
        return true;
    }

    /// <summary>Whether a pressable around <paramref name="at"/> may not take the keyboard. A press on what stands in one,
    /// beside other things, leaves the keyboard where it is (#2747): a menu's item, whose trigger keeps it. A field is typed
    /// into and takes it all the same.</summary>
    private static bool KeepsTheKeyboard(Element at, IReadOnlyList<HitRegion> regions)
    {
        for (var i = 0; i < regions.Count; i++)
            if (!regions[i].Node.CanRequestFocus && IsUnder(at, regions[i].Element)) return true;
        return false;
    }

    /// <summary>Runs the focused control, the way Enter and Space do everywhere else. Answers false
    /// when nothing holds focus, so the shell can let the key travel on.</summary>
    public bool ActivateFocused()
    {
        var regions = _lastFrame?.HitRegions;
        if (regions is null) return false;
        for (var i = 0; i < regions.Count; i++)
        {
            var region = regions[i];
            if (!IsFocused(region) || region.Node.Disabled) continue;
            // Resolved out of THIS frame's regions rather than the remembered node: same reason as
            // the press — the handler on a node from three rebuilds ago closes over dead state.
            if (region.OnlyLink is not { } link || !Follow(link)) Press(region, regions, region.Lent);
            NeedsRender = true;
            return true;
        }
        // The KEYBOARD's own door into an editing surface, and the same one a screen reader takes.
        // Tab ARRIVES at a code editor or a spreadsheet and leaves the keys with the page (it has
        // to: the editor would eat the next Tab as an indent), so Enter is how somebody with no
        // pointer says "in here". Without it the ring was as far as a keyboard could get — this
        // method's own doc says it runs the focused control "the way Enter and Space do everywhere
        // else", and for the two surfaces that own the keyboard it ran nothing.
        return _focusedId != 0 && Activate(_focusedId);
    }

    /// <summary>
    /// The frame's semantics tree, in reading order — what a platform accessibility bridge hands
    /// to VoiceOver/TalkBack. Derived from the last realized frame; empty before the first render.
    /// <para>
    /// A pure snapshot, deliberately: it answers "what is there", and it may be asked any number of
    /// times per frame. "What just CHANGED" is a different question with a different cadence, and
    /// it is answered by <see cref="TakeAnnouncements"/>.
    /// </para>
    /// </summary>
    public IReadOnlyList<SemanticNode> Semantics()
    {
        if (_lastFrame is null) return Array.Empty<SemanticNode>();
        var nodes = SemanticsTree.Collect(_lastFrame);
        var caret = EditedFieldSelection();
        if (_lift == 0 && caret is null) return nodes;
        var read = new SemanticNode[nodes.Count];
        for (var i = 0; i < nodes.Count; i++)
        {
            var node = nodes[i];
            // Read where it is drawn: a finger exploring the lifted screen finds what is under it.
            if (_lift != 0) node = node with { Bounds = node.Bounds with { Y = node.Bounds.Y - _lift } };
            // The caret of the field being edited, which only this host knows (#2180).
            if (caret is { } edited && node.Id == edited.Id) node = node with { Selection = edited.Selection };
            read[i] = node;
        }
        return read;
    }

    /// <summary>
    /// The text field being edited and where its selection stands, its caret when nothing is selected (#2180): a reader
    /// hears the line or the word the caret moved to. Null when no text field is being edited; a code surface's
    /// selection is its model's, which the semantics read without this host.
    /// </summary>
    private (int Id, TextSelection Selection)? EditedFieldSelection()
    {
        if (_textAt is null || TextTarget is null || EditingValue is not { } value) return null;
        return (_textAt.Id, new TextSelection(value.SelectionBase, value.SelectionExtent));
    }

    /// <summary>
    /// The live-region announcements produced since this was last called, and the queue is emptied.
    /// A shell drains it after each frame and posts each one the way its platform does —
    /// <c>NSAccessibilityPostNotification</c> on macOS, the announcement notification on UIKit, and on
    /// Android the region's node marked live and its content reported changed, the route Android keeps
    /// after deprecating announcement events (#1081).
    /// <para>
    /// DRAINING, not reading. An announcement is an event; a bridge that polled a list would post
    /// the same one every poll, which is the failure the whole diff exists to prevent, arriving
    /// from the other end.
    /// </para>
    /// </summary>
    public IReadOnlyList<LiveAnnouncement> TakeAnnouncements() => _announcer.Take();

    /// <summary>
    /// What the live region whose node has <paramref name="id"/> holds now, as one line, or null when no
    /// live region of the last frame has it (#1081). For a platform that reads a region's words from its
    /// node, as TalkBack does: the CURRENT words, so a region that empties reads empty, while
    /// <see cref="TakeAnnouncements"/> keeps deciding when it speaks.
    /// </summary>
    public string? LiveRegionText(int id) => _announcer.CurrentText(id);

    /// <summary>
    /// Runs the control named <paramref name="id"/> (a <see cref="SemanticNode.Id"/>), the way a
    /// screen reader's activate action does. Resolved out of THIS frame's regions — same reason as
    /// every press: the handler on a node from an old rebuild closes over dead state. Answers false
    /// when the id names nothing to do.
    /// <para>
    /// A pressable RUNS; anything else that takes focus is LANDED ON, which is what activating it
    /// means: double-tapping a field on TalkBack opens the keyboard in it, exactly as Tab does. Only
    /// the first half existed, so the Android bridge offered <c>ACTION_CLICK</c> over every text and
    /// code field — the table says those roles are activatable — and the tap did nothing at all.
    /// </para>
    /// </summary>
    public bool Activate(int id)
    {
        var regions = _lastFrame?.HitRegions;
        if (regions is null) return false;
        for (var i = 0; i < regions.Count; i++)
        {
            var region = regions[i];
            if (region.Id != id || region.Node.Disabled) continue;
            if (region.OnlyLink is not { } link || !Follow(link)) Press(region, regions, region.Lent);
            NeedsRender = true;
            return true;
        }

        // A LINK is FOLLOWED, never landed on — a reader's double tap, Enter and Space through
        // ActivateFocused, and a tap through FollowLink are three routes to one seam. Resolved by
        // its REGION rather than by its focus stop, which is where the first version put it and got
        // two things wrong at once (#255, found by the review):
        //
        //   - a composite SUPPRESSES the stops inside it (an Adjustable, a Navigable), so a linked
        //     run inside a grid was announced as a link the reader could not follow — the very
        //     defect this closed, one level in. A region is not suppressed, which is exactly why a
        //     pressable cell inside a Navigable is activatable today;
        //   - the stop matched on a NON-EMPTY destination, so `Link("")` was landed on by the
        //     keyboard while the pointer navigated with the empty string. The region carries what
        //     it carries, and both routes now say the same thing.
        var links = _lastFrame?.LinkRegions;
        if (links is not null)
        {
            for (var i = 0; i < links.Count; i++)
            {
                if (links[i].Id == id) return Follow(links[i]);
            }
        }

        var stops = _lastFrame?.FocusStops;
        if (stops is null) return false;
        for (var i = 0; i < stops.Count; i++)
        {
            // Everything else that takes focus is LANDED ON, and the condition names the two that
            // are answered ELSEWHERE rather than the kinds it happens to know: a pressable was
            // already answered above by the region carrying its handler, and an Adjustable is
            // stepped by Adjust, where activating does nothing on any platform. Listing the
            // kinds instead (an entry, a code surface) silently dropped the SheetSurface, which
            // announces as a CodeField and carries a stop of its own — the same shape of mistake as
            // the catch-all this file's NativeRole was written to end.
            if (stops[i].Id != id) continue;
            if (stops[i].Pressable is not null || stops[i].Adjustable is not null) continue;
            // ARRIVING and ENTERING are the same thing for a text field and two different things
            // for a surface that owns the keyboard, which is the one place `Land` is not the whole
            // answer. Tab ARRIVES: the ring shows and the next Tab travels on. Activating ENTERS,
            // which is what a pointer press does (BeginCodeEditing) and what a reader's double tap
            // means — CodeTarget and SheetTarget both resolve from _textAt, so entering IS
            // setting it, through the same door a press takes, so the model hears it has the keyboard:
            // set bare, the name box was entered and refused every character it was given.
            //
            // Telling them apart was not a preference. Making the Tab walk enter put the caret in a
            // code editor, and the editor then ate the next Tab through CodeKeymap — the Studio's
            // own walk caught a ring that never came back round.
            //
            // Asked POSITIVELY, by what the stop IS. The first version asked by elimination — "not
            // a text field, so a surface" — and the Navigable stop that arrived one PR later
            // carried neither, so activating a calendar put itself in the field being edited, left every
            // target null and killed the arrows the composite exists for. A stop that is none of
            // these ARRIVES and nothing more, which is the right default for whatever comes next.
            Land(stops[i], enters: true);
            return true;
        }

        // A GRID'S CELL OR A HEADER with no handler of its own, as a spreadsheet's are: the surface under
        // them takes the pointer for the whole grid, so activating one is a press and a release at its
        // centre, where the shell reads it, the tap a finger there makes (#1081). Asked by what the node
        // IS, as the stops above are: a calendar day is a grid cell too, and its pressable answered first.
        foreach (var node in Semantics())
        {
            if (node.Id != id || node.Role is not (SemanticRole.GridCell or SemanticRole.ColumnHeader
                    or SemanticRole.RowHeader)) continue;
            var x = node.Bounds.X + node.Bounds.Width / 2;
            var y = node.Bounds.Y + node.Bounds.Height / 2;
            PressDown(x, y);
            PressUp(x, y);
            return true;
        }
        return false;
    }

    /// <summary>
    /// Puts the focus on the stop named <paramref name="id"/> (a <see cref="SemanticNode.Id"/>) WITHOUT
    /// running it, the way a reader asks for focus rather than for an action: UI Automation's
    /// <c>SetFocus</c>, which Narrator calls to put the keyboard in a field it is reading (#310). Landing is
    /// what Tab does, a field starting to edit included, so a pressable is focused and not pressed, which
    /// is the one difference from <see cref="Activate"/>. A stop behind an open modal layer is refused, as
    /// Tab never reaches it. Answers false when the id names no stop the keyboard can take.
    /// </summary>
    public bool LandOn(int id)
    {
        var stops = _lastFrame?.FocusStops;
        if (stops is null) return false;
        var trap = _lastFrame!.ModalLayerRoot();
        for (var i = 0; i < stops.Count; i++)
        {
            if (stops[i].Id != id) continue;
            if (trap is not null && !Holds(trap, stops[i].Element)) return false;
            return Land(stops[i]);
        }
        return false;
    }

    /// <summary>
    /// Assistive tech adjusts a slider-role element (VoiceOver's swipe up/down): +1 increments,
    /// −1 decrements — the same OnAdjust the keyboard's arrows drive, resolved by the element's
    /// <see cref="SemanticNode.Id"/>.
    /// </summary>
    public bool Adjust(int id, int direction)
    {
        var stops = _lastFrame?.FocusStops;
        if (stops is null) return false;
        for (var i = 0; i < stops.Count; i++)
        {
            if (stops[i].Id != id || stops[i].Adjustable is not { } adjustable) continue;
            adjustable.OnAdjust(direction);
            NeedsRender = true;
            return true;
        }
        return false;
    }

    /// <summary>Spec S5: the node under the pointer — its Box applies its Hover diff on the next
    /// frame. Set by the platform shell's pointer tracking (the gesture slice owns the wiring).</summary>
    public VisualNode? Hovered => _hovered;

    /// <summary>Updates the hover target (pointer-over). Null clears it (pointer left / touch).</summary>
    public void SetHovered(VisualNode? node)
    {
        _hovered = node;
        _hoverAt.Clear(); // the test seam tracks by reference — one frame, one tree
        _hoverNodes.Clear();
    }

    /// <summary>
    /// Gestures v1 — pointer tracking: resolves the TOPMOST hover-reactive region under the pointer
    /// (paint order, last-contains wins) and re-renders when the target changes. Feed it from the
    /// platform shell's pointer-move events; it is a no-op until a frame has been rendered.
    /// A <see cref="PointerKind.Touch"/> move drives drags, pans and selections exactly the same —
    /// it only skips the hover resolution at the tail (spec S5: hover never fires on touch).
    /// <paramref name="timeMs"/> is when the shell saw the move, in milliseconds on its monotonic clock (#1563);
    /// without it, the host's own clock.
    /// <paramref name="stylus"/> is what the pen reads there (#1669), of a <see cref="PointerKind.Stylus"/> alone.
    /// </summary>
    public void PointerMove(float x, float y, PointerKind kind = PointerKind.Mouse, KeyModifiers modifiers = KeyModifiers.None,
        double? timeMs = null, StylusReading stylus = default, int pointer = TheMouse)
    {
        using var turn = Follow(pointer);
        y += _lift;
        var time = PointerTime(timeMs);
        stylus = ReadingOf(stylus, kind, touches: _press.Held);
        // How far it went is read once, for the listeners and the recognizers alike (#1664).
        var delta = Travel(new Point(x, y), kind);
        // The listeners hear it beside everything below, which they change nothing of (#1562).
        HearMove(new Point(x, y), delta, kind, modifiers, time, stylus);
        // The recognizers tracking a pressed pointer hear it before the host's own gestures (#1563): one that takes
        // the pointer here has already dropped what those armed.
        if (_press.Held) Route(PointerPhase.Move, new Point(x, y), delta, kind, PointerButtons.Primary, modifiers, time, stylus);
        MoveContext(new Point(x, y));
        // A finger that slid over a field's lines taps nothing there, whether anything scrolled under it or not.
        if (_press.Taps is { } tap && PastSlop(tap.At, new Point(x, y))) _press.Taps = null;
        // What the pointer holds is what a code surface hears with its hover (#1084): ⌘ over a name links it. Where it
        // is is kept through a drag, which hovers nothing, so a modifier changed after the release is heard there.
        _pointerModifiers = modifiers;
        if (kind == PointerKind.Mouse) _pointerAt = new Point(x, y);
        // A canvas being dragged keeps the pointer even when it leaves the box; otherwise the
        // topmost canvas under the point gets the move, and the one being left gets its leave.
        var overCanvas = _press.Canvas ?? CanvasUnder(new Point(x, y));
        if (!Equals(overCanvas, _press.OverCanvas))
        {
            // The frame is owed HERE, not only below: leaving a canvas for empty space announces
            // the leave and then falls past the `overCanvas is { }` branch, so a canvas that clears
            // a hover highlight in OnPointerLeave would have kept it on screen until something else
            // happened to need a frame. Every other pointer path here asks for one explicitly.
            if (_press.OverCanvas is not null) NeedsRender = true;
            _press.OverCanvas?.Node.OnPointerLeave?.Invoke();
            _press.OverCanvas = overCanvas;
        }
        if (overCanvas is { } active)
        {
            active.Node.OnPointerMove?.Invoke(
                Local(active, new Point(x, y), _press.Canvas is not null, KeyModifiers.None));
            NeedsRender = true;
            if (_press.Canvas is not null) return;   // a drag belongs to the canvas alone
        }

        // A press a table's scroll took, or a finger's candidate pan of a table: past the slop the table
        // takes it and the press under it is cancelled, as a scroll view's pan does.
        if (_press.Table is { } table)
        {
            if (!table.Active
                && MathF.Max(MathF.Abs(x - table.StartX), MathF.Abs(y - table.StartY)) > Touch.PressCancelSlop)
            {
                table.Active = true;
                _press.Table = table;
                // A sheet's press under the pan is told it was taken away: a finger's tap selects nothing once the
                // grid moved under it.
                TakePress(BuiltInGestureKind.TablePan, kind);
            }
            if (table.Active)
            {
                table.Viewport.Scroll.Pointer(PointerPhase.Move, Followed(table, x, y), kind, _lastTimeMs);
                PassOn(table, x, y);
                NeedsRender = true;
                return;
            }
        }

        // A press that began in a sheet: told to its model, which knows whether the press is growing
        // the selection or dragging a fill, and follows the pointer if it is.
        if (_press.InSheet && _lastFrame is not null)
        {
            var sheetRegions = _lastFrame.SheetRegions;
            for (var i = 0; i < sheetRegions.Count; i++)
            {
                if (!ReferenceEquals(sheetRegions[i].Element, _textAt)) continue;
                if (!sheetRegions[i].Surface.Model.HandlePointer(PointerPhase.Move,
                        ToLocal(sheetRegions, i, sheetRegions[i].Bounds, new Point(x, y)), KeyModifiers.None, 1, kind)) break;
                SurfaceChanged(sheetRegions[i].Surface.OnChanged);
                break;
            }
            return;
        }

        // The same, over a code surface — told to the model, which knows whether the press it saw
        // is drawing a selection and moves the focus with the pointer if it is.
        if (_press.SelectsCode && _lastFrame is not null)
        {
            var surfaces = _lastFrame.CodeRegions;
            for (var i = 0; i < surfaces.Count; i++)
            {
                if (!ReferenceEquals(surfaces[i].Element, _textAt)) continue;
                if (!surfaces[i].Surface.Model.HandlePointer(PointerPhase.Move,
                        ToLocal(surfaces, i, surfaces[i].Bounds, new Point(x, y)), modifiers, 1)) break;
                SurfaceChanged(surfaces[i].Surface.OnChanged);
                break;
            }
            return;
        }

        // A press that began in a field is DRAWING a selection: the anchor stays where the press
        // landed and the caret follows the pointer, so dragging back past the start reverses the
        // range instead of collapsing it.
        if (_press.SelectsText && TextTarget is not null && _lastFrame is not null)
        {
            var fields = _lastFrame.TextRegions;
            for (var i = 0; i < fields.Count; i++)
            {
                if (!ReferenceEquals(fields[i].Element, _textAt)) continue;
                var (index, upstream) = IndexAt(fields[i], ToLocal(fields, i, fields[i].Bounds, new Point(x, y)));
                if (index == Caret && upstream == _caretUpstream) break;
                Caret = index;
                _caretUpstream = upstream;
                NeedsRender = true;
                break;
            }
            return;
        }

        // An item a pointer carries between sortable lists, or picks up when it travels far enough (#1537).
        if (MoveSort(new Point(x, y))) return;
        // An item a pointer carries over the zones of a group (#2117).
        if (MoveZone(new Point(x, y))) return;

        // Gestures v2: a pressed pointer travelling inside a drag surface becomes a DRAG once it
        // passes the slop — the pressable press cancels (spec §08's cancel rule) and the subtree
        // follows the pointer (downward only) until release.
        if (_press.Drag is { } drag)
        {
            // The travel that COUNTS is the one along the gesture's own axis: a sideways swipe must
            // not arm on a vertical scroll, and a sheet must not arm on a sideways one.
            var horizontal = AxisOf(drag.Node) == ScrollAxis.Horizontal;
            var at = InGestureSpace(drag.Space, x, y);
            var travel = horizontal ? at.X - drag.StartX : at.Y - drag.StartY;
            var slops = (drag.Node is Draggable ? Math.Abs(travel) : travel) / SlopIn(drag.Space, horizontal);
            var armed = slops > 1 && !PansFurther(slops, x, y);

            if (!drag.Active && armed)
            {
                _press.Drag = drag with { Active = true };
                drag = _press.Drag.Value;
                TakePress(BuiltInGestureKind.Drag, kind);
            }
            if (drag.Active)
            {
                // A DragDismiss only travels one way; a Draggable clamps to the caller's limits.
                if (drag.Node is Draggable draggable)
                {
                    var reported = Math.Clamp(Report(draggable, travel, drag.Extent),
                        draggable.Min, draggable.Max);
                    // The PAINT offset is always dp; only what the caller HEARS is normalised.
                    if (draggable.Follows)
                    {
                        _drags.Drag(drag.Element, draggable.Normalized
                            ? reported * drag.Extent
                            : reported);
                    }
                    draggable.OnMoved?.Invoke(reported);
                }
                else
                {
                    _drags.Drag(drag.Element, Math.Max(0, travel));
                }
                NeedsRender = true;
                return;
            }
        }

        // A finger on a list. The content is UNDER it and follows it exactly — no smoothing, which
        // is what makes a surface feel attached to the hand rather than chased by it.
        // A pan armed under a finger's candidate pan of a table is the scroller around it, which moves only
        // by what the table passes on (PassOn).
        if (_press.Table is null && ChoosePan(x, y) is { } pan)
        {
            if (!pan.Active && SlopsAlong(pan, x, y) > 1)
            {
                _press.Pan = pan = BeginPan(pan);
                _press.PanBeside = null;
                TakePress(BuiltInGestureKind.Pan, kind);
            }

            if (pan.Active)
            {
                _press.Pan = PanBy(pan, AlongPan(pan, x, y) - pan.Start);
                return;
            }
        }

        // S5: hover belongs to pointers that can rest over things. A finger cannot — it is
        // pressing or it is gone — and a pen the shells report only while it touches cannot either,
        // so their moves end HERE instead of latching whatever box they happened to cross last.
        if (kind != PointerKind.Mouse) return;
        if (!_press.Held) HoverCode(new Point(x, y));
        HoverShape(new Point(x, y));

        // The CHAIN of regions under the pointer, topmost first — CSS :hover matches every
        // ancestor, so a button inside a hover-opened panel hovers BOTH (the web twin's answer).
        // Identity is the POSITION: instances are per-frame, and reference equality only answers
        // within the frame that made them (the press learned this first), while a box drawn at
        // another's place is not the box the pointer was over.
        var regions = _lastFrame?.HoverRegions;
        var chainAt = new List<Element>();
        var chainNodes = new List<VisualNode>();
        if (regions is not null)
        {
            for (var i = regions.Count - 1; i >= 0; i--)
            {
                if (!Covers(regions, i, regions[i].Bounds, new Point(x, y))) continue;
                chainAt.Add(regions[i].Element);
                chainNodes.Add(regions[i].Node);
            }
        }
        // Every control of several nodes around what the pointer lands on (#2602), as :hover matches each ancestor of
        // the frontmost element: over a gap between its parts, or over what is in front of it, a control is not hovered.
        for (var at = LandsOn(new Point(x, y)); at is not null; at = at.Parent)
        {
            if (at.Configuration is not Control control) continue;
            chainAt.Add(at);
            chainNodes.Add(control);
        }

        var sameChain = chainAt.Count == _hoverAt.Count;
        if (sameChain)
        {
            for (var i = 0; i < chainAt.Count; i++)
            {
                if (ReferenceEquals(chainAt[i], _hoverAt[i])) continue;
                sameChain = false;
                break;
            }
        }

        if (!sameChain)
        {
            // S5 programmable hover: Hoverable callbacks fire on MEMBERSHIP transitions — leave
            // BEFORE enter, the order every pointer model guarantees.
            for (var i = 0; i < _hoverNodes.Count; i++)
                if (_hoverNodes[i] is Hoverable left && !chainAt.Contains(_hoverAt[i]))
                    left.OnChanged(false);
            var previous = _hoverAt.ToList();
            _hoverAt.Clear(); _hoverAt.AddRange(chainAt);
            _hoverNodes.Clear(); _hoverNodes.AddRange(chainNodes);
            _hovered = chainNodes.Count > 0 ? chainNodes[0] : null;
            for (var i = 0; i < chainNodes.Count; i++)
                if (chainNodes[i] is Hoverable entered && !previous.Contains(chainAt[i]))
                    entered.OnChanged(true);
            NeedsRender = true;
        }
        else if (chainNodes.Count > 0)
        {
            // The pointer sat still through a rebuild: adopt the FRESH instances quietly, so the
            // eventual leave fires on nodes that are actually mounted — no churn, no repaint.
            _hoverNodes.Clear(); _hoverNodes.AddRange(chainNodes);
            _hovered = chainNodes[0];
        }
    }

    /// <summary>
    /// A wheel or a trackpad moved by <paramref name="across"/> and <paramref name="down"/> dp toward
    /// the content's end, over the point (<paramref name="x"/>, <paramref name="y"/>); a
    /// <paramref name="stepped"/> movement is a wheel's notch, which glides. The topmost table viewport
    /// under the point takes what its scroll can, and what it leaves goes to the scroll views around,
    /// each axis to the topmost one that moves along it. A horizontal view takes a movement that is only
    /// vertical, as a mouse with one wheel expects, where <see cref="AlsoGoesDown"/> does not answer for it.
    /// Returns true (and marks the frame dirty) when something moved or began to glide.
    /// <paramref name="timeMs"/> is when the shell saw the scroll, in milliseconds on its monotonic clock (#1563);
    /// without it, the host's own clock. <paramref name="kind"/> is a mouse for a wheel, and a trackpad for two fingers:
    /// between <see cref="PanZoomStart"/> and <see cref="PanZoomEnd"/> it is how far their gesture carried the content, and
    /// after it what a flick left (#1662).
    /// </summary>
    public bool ScrollBy(float x, float y, float across, float down, bool stepped = true,
        KeyModifiers modifiers = KeyModifiers.None, double? timeMs = null, PointerKind kind = PointerKind.Mouse)
    {
        y += _lift;
        if (_lastFrame is null) return false;
        var point = new Point(x, y);
        // The listeners under it hear the scroll, and the scroll views still take it (#1562).
        var at = PointerTime(timeMs);
        HearScroll(point, across, down, modifiers, at, kind);
        if (kind == PointerKind.Trackpad) Carry(point, across, down, modifiers, at);
        var leftAcross = across;
        var leftDown = down;
        var moved = false;

        var tables = _lastFrame.TableRegions;
        for (var i = tables.Count - 1; i >= 0; i--)
        {
            if (!Covers(tables, i, tables[i].Visible ?? tables[i].Bounds, point)) continue;
            var left = tables[i].Viewport.Scroll.Wheel(leftAcross, leftDown, stepped, modifiers);
            if (left.Across != leftAcross || left.Down != leftDown) moved = true;
            leftAcross = (float)left.Across;
            leftDown = (float)left.Down;
            break;
        }

        // Shift asks for sideways, and a table hands what it leaves of that on where it came from (Wheel).
        var turned = (modifiers & KeyModifiers.Shift) != 0;
        var regions = _lastFrame.ScrollRegions;
        for (var i = regions.Count - 1; i >= 0 && (leftAcross != 0 || leftDown != 0); i--)
        {
            var region = regions[i];
            if (!Covers(regions, i, region.Bounds, point)) continue;
            var takesAcross = region.Axis == ScrollAxis.Horizontal
                && (across != 0 || (!turned && AlsoGoesDown(region, point)));
            var delta = takesAcross ? leftAcross : leftDown;
            if (delta == 0) continue;
            // A view that cannot move passes the movement on to the one around it.
            // What comes in points follows the fingers, as a finger on the content does, and a notch glides.
            if (stepped ? !_scrolls.ScrollBy(region.Element, delta, region.MaxOffset)
                : !_scrolls.ScrollTo(region.Element, ScrollOffsetOf(region.Element) + delta, region.MaxOffset)) continue;
            moved = true;
            if (takesAcross) leftAcross = 0;
            else leftDown = 0;
        }

        if (moved) NeedsRender = true;
        return moved;
    }

    /// <summary>
    /// Whether something under <paramref name="point"/> that scrolls vertically, a view or a table, stands around
    /// <paramref name="strip"/>, a horizontal view, or inside it: a vertical wheel is that one's, at its end included,
    /// as a browser and Flutter give it. Code wider than its view scrolled sideways to its end before it moved down
    /// (#2761). One whose content fits has nowhere to go, and leaves the wheel to the strip.
    /// </summary>
    private bool AlsoGoesDown(ScrollRegion strip, Point point)
    {
        bool Beside(Element other) => IsUnder(strip.Element, other) || IsUnder(other, strip.Element);

        var views = _lastFrame!.ScrollRegions;
        for (var i = 0; i < views.Count; i++)
            if (views[i] is { Axis: not ScrollAxis.Horizontal, MaxOffset: > 0 } && Beside(views[i].Element)
                && Covers(views, i, views[i].Bounds, point))
                return true;

        var tables = _lastFrame.TableRegions;
        for (var i = 0; i < tables.Count; i++)
            if (tables[i].Viewport.Scroll.TrackOf(ScrollAxis.Vertical) is not null && Beside(tables[i].Element)
                && Covers(tables, i, tables[i].Visible ?? tables[i].Bounds, point))
                return true;
        return false;
    }

    /// <summary>The distance an arrow key scrolls a focused scroll view, a browser's line (#2433).</summary>
    private const float KeyLineStep = 40f;

    /// <summary>
    /// Scrolls a focused scroll view by a key, as a browser scrolls a focused scroller (#2433): a line with the arrows
    /// along its axis, a page with Page Up and Page Down and the space bar (Shift going back), and the ends with Home and
    /// End, which jump. A line and a page glide as a wheel's notch does. Answers whether the key was one of these and the
    /// view moved; any other key, or a held modifier but Shift on the space bar, is left to the rest of the host.
    /// </summary>
    private bool ScrollByKey(ScrollRegion region, string key, KeyModifiers modifiers)
    {
        var space = key is " " or "Space";
        if (modifiers != KeyModifiers.None && !(space && modifiers == KeyModifiers.Shift)) return false;
        var horizontal = region.Axis == ScrollAxis.Horizontal;
        if (key is "Home" or "End")
            return _scrolls.ScrollTo(region.Element, key == "End" ? region.MaxOffset : 0, region.MaxOffset);
        var page = MathF.Max(KeyLineStep, (horizontal ? region.Bounds.Width : region.Bounds.Height) * 0.875f);
        float? delta = (key, horizontal) switch
        {
            ("ArrowDown", false) or ("ArrowRight", true) => KeyLineStep,
            ("ArrowUp", false) or ("ArrowLeft", true) => -KeyLineStep,
            ("PageDown", false) => page,
            ("PageUp", false) => -page,
            (_, false) when space => modifiers == KeyModifiers.Shift ? -page : page,
            _ => null,
        };
        return delta is { } by && _scrolls.ScrollBy(region.Element, by, region.MaxOffset);
    }

    /// <summary>Moves on every table viewport's glide or fling the last frame drew. Answers whether one
    /// is still moving, which keeps the frames coming.</summary>
    private bool AdvanceTables(double timeMs)
    {
        if (_lastFrame is null) return false;
        var moving = false;
        foreach (var table in _lastFrame.TableRegions)
            if (table.Viewport.Scroll.Advance(timeMs)) moving = true;
        return moving;
    }

    /// <summary>A point on screen in the own space of the table a press began on, mapped as the frame it
    /// began in mapped it: the table moving on screen under a still finger, because the scroller around it
    /// took part of the pan, is no travel of the finger (#1007).</summary>
    private static Point Followed(
        (TableViewport Viewport, Rect Bounds, Element Element, float StartX, float StartY, Point Local,
            Point PerX, Point PerY, TableOffset From, bool Active) table, float x, float y)
    {
        var (dx, dy) = (x - table.StartX, y - table.StartY);
        return new Point(table.Local.X + dx * table.PerX.X + dy * table.PerY.X,
            table.Local.Y + dx * table.PerX.Y + dy * table.PerY.Y);
    }

    /// <summary>
    /// What a finger's pan of a table could not follow, on each axis, moves the nearest scroller around it
    /// on that axis, as a nested scroll does on iOS and Android and Flutter's two-dimensional scrollables do
    /// (#1007): the finger's travel along it, less what the grid took since the press. A table at its last
    /// row, filling the width of a page, no longer leaves the page impossible to scroll with a finger.
    /// </summary>
    private void PassOn(
        (TableViewport Viewport, Rect Bounds, Element Element, float StartX, float StartY, Point Local,
            Point PerX, Point PerY, TableOffset From, bool Active) table, float x, float y)
    {
        _press.Pan = PassAlong(_press.Pan, table, x, y);
        _press.PanBeside = PassAlong(_press.PanBeside, table, x, y);
    }

    /// <summary>Where a finger is along a pan's axis, in the space its view was laid out in.</summary>
    private static float AlongPan(ScrollPan pan, float x, float y)
    {
        var at = InGestureSpace(pan.Space, x, y);
        return pan.Axis == ScrollAxis.Horizontal ? at.X : at.Y;
    }

    /// <summary>How far a finger has travelled along a pan's axis since the press, in slops: past one, it is a pan.</summary>
    private float SlopsAlong(ScrollPan pan, float x, float y) =>
        MathF.Abs(AlongPan(pan, x, y) - pan.Start) / SlopIn(pan.Space, pan.Axis == ScrollAxis.Horizontal);

    /// <summary>The pan a finger at a point is making: of the two candidates the one it has travelled further along, the
    /// inner one where it has gone as far along both, and once one has begun, which lets the other go, that one.</summary>
    private ScrollPan? ChoosePan(float x, float y) =>
        _press.Pan is { } inner && _press.PanBeside is { } around && SlopsAlong(around, x, y) > SlopsAlong(inner, x, y)
            ? around
            : _press.Pan;

    /// <summary>Whether a finger that has gone <paramref name="slops"/> along a drag surface's axis has gone further along
    /// the other one, which a scroll view it may pan moves along.</summary>
    private bool PansFurther(float slops, float x, float y) =>
        _press.Table is null && ChoosePan(x, y) is { } pan && SlopsAlong(pan, x, y) > slops;

    /// <summary>The axis a drag surface moves along: a <see cref="DragDismiss"/> goes down.</summary>
    private static ScrollAxis AxisOf(VisualNode surface) =>
        surface is Draggable { Axis: DragAxis.Horizontal } ? ScrollAxis.Horizontal : ScrollAxis.Vertical;

    /// <summary>What the table did not follow on one scroller's axis, given to that scroller.</summary>
    private ScrollPan? PassAlong(
        ScrollPan? pan,
        (TableViewport Viewport, Rect Bounds, Element Element, float StartX, float StartY, Point Local,
            Point PerX, Point PerY, TableOffset From, bool Active) table, float x, float y)
    {
        if (pan is not { } around) return null;
        var horizontal = around.Axis == ScrollAxis.Horizontal;
        var travelled = AlongPan(around, x, y) - around.Start;
        var now = table.Viewport.Scroll.Offset;
        var took = (float)(horizontal ? table.From.Across - now.Across : table.From.Down - now.Down);
        var left = travelled - took;
        if (!around.Active)
        {
            // Under half a point is the rounding of the frame's mapping, not travel the table left.
            if (MathF.Abs(left) < 0.5f) return pan;
            around = BeginPan(around) with { LastTimeMs = _lastTimeMs };
        }
        return PanBy(around, left);
    }

    /// <summary>Whether <paramref name="element"/> is <paramref name="root"/> or is built under it.</summary>
    private static bool Encloses(Element root, Element element)
    {
        for (Element? at = element; at is not null; at = at.Parent)
            if (ReferenceEquals(at, root)) return true;
        return false;
    }

    /// <summary>Whether a point in a table viewport's own space lands on one of its scrollbars.</summary>
    private static bool OnScrollbar(ITableScrollModel scroll, Point local) =>
        scroll.TrackOf(ScrollAxis.Vertical) is { } vertical && vertical.Contains(local)
        || scroll.TrackOf(ScrollAxis.Horizontal) is { } horizontal && horizontal.Contains(local);

    /// <summary>
    /// What the pointer should LOOK like where it is. The web has had this since it had a mouse —
    /// a hand over what you can press, a beam over what you can type into — and its absence is the
    /// kind of thing nobody reports and everybody feels: you end up clicking to find out whether
    /// something is a control.
    /// <para>
    /// Derived from the regions already registered rather than declared anywhere. A Pressable IS a
    /// hand and a field IS a beam; making the developer say so as well would be one more thing to
    /// forget, and the shared web lowering already answers it the same way, from the same tree.
    /// </para>
    /// </summary>
    public CursorShape CursorAt(float x, float y)
    {
        y += _lift;
        if (_lastFrame is null) return CursorShape.Default;
        var point = new Point(x, y);

        // Topmost first, exactly as dispatch does — a button drawn over a field is a button.
        // Explicit cursors (BoxStyle.Cursor) go first of all: a fill handle painted OVER a cell
        // says crosshair even though the cell underneath would say default.
        var cursors = _lastFrame.CursorRegions;
        for (var i = cursors.Count - 1; i >= 0; i--)
        {
            // What an anchored panel stands over has none of the pointer where the panel is (#989): Covers asks.
            if (!Covers(cursors, i, cursors[i].Bounds, point)) continue;
            return ShapeOf(cursors[i].Cursor);
        }

        var fields = _lastFrame.TextRegions;
        var hits = _lastFrame.HitRegions;

        // A disabled control says so: the pointer is the only warning before the click that does
        // nothing. In a pressable or a link the click does something, theirs (Arm), and the pointer is theirs.
        var hit = HitAt(hits, point);
        // What a panel shows, an anchored node's or a surface's list and notes, is what the pointer is over where no
        // control of it is, and what is in the panel takes it: the page's regions under the panel are not asked, and its
        // own are (#989).
        var covered = CoveredByPanel(hit, point, out var above);
        // So is a field or a link drawn in front of the control, inside it or over it, and not one behind it.
        var taker = TakerOver(!covered && hit >= 0 ? hits[hit].Order : -1, point);
        if (!covered && hit >= 0 && taker is null)
            return hits[hit].Node.Disabled && !IsTakenAround(hits[hit].Element, point) ? CursorShape.NotAllowed : CursorShape.Pointer;
        // Over a sheet the sheet answers, as it answers a press there: a crosshair where a press would
        // grab the fill handle.
        var sheets = _lastFrame.SheetRegions;
        for (var i = sheets.Count - 1; i >= above.Sheets; i--)
        {
            if (IsTheTakers(sheets[i].Order, taker) && Covers(sheets, i, sheets[i].Visible ?? sheets[i].Bounds, point))
                return ShapeOf(sheets[i].Surface.Model.CursorAt(ToLocal(sheets, i, sheets[i].Bounds, point)));
        }
        for (var i = fields.Count - 1; i >= above.Texts; i--)
            if (IsTheTakers(fields[i].Order, taker) && Covers(fields, i, fields[i].Visible ?? fields[i].Bounds, point))
                return fields[i].Entry.Disabled ? CursorShape.NotAllowed : CursorShape.Text;
        // Code you place a caret in is a field too, and was the one kind this list forgot: the
        // pointer stayed an arrow over an editor, where every editor shows the beam. A read-only
        // editor still takes the caret and the selection, so it says the same.
        var code = _lastFrame.CodeRegions;
        for (var i = code.Count - 1; i >= above.Codes; i--)
        {
            // The engine answers, as a sheet's does: the beam over the code, and the hand over the word ⌘ links
            // to its definition (#1084).
            if (IsTheTakers(code[i].Order, taker) && Covers(code, i, code[i].Visible ?? code[i].Bounds, point))
                return ShapeOf(code[i].Surface.Model.CursorAt(ToLocal(code, i, code[i].Bounds, point)));
        }
        return taker is { Link: not null } ? CursorShape.Pointer : CursorShape.Default;
    }

    private static CursorShape ShapeOf(PointerCursor cursor) => cursor switch
    {
        PointerCursor.Pointer => CursorShape.Pointer,
        PointerCursor.Text => CursorShape.Text,
        PointerCursor.NotAllowed => CursorShape.NotAllowed,
        PointerCursor.Crosshair => CursorShape.Crosshair,
        PointerCursor.ColResize => CursorShape.ColResize,
        PointerCursor.RowResize => CursorShape.RowResize,
        _ => CursorShape.Default,
    };

    /// <summary>Where the scroll view at <paramref name="at"/> currently sits, read off its position
    /// (a <see cref="ScrollRegion.Element"/>) — the test seam for gesture regressions (a latched pan
    /// shows up here as an offset nobody asked for).</summary>
    public float ScrollOffsetOf(Element at) => ScrollClock.OffsetOf(at) ?? 0f;

    /// <summary>
    /// The modifiers held changed with the pointer at rest: a shell's <c>flagsChanged</c>, a modifier key pressed
    /// or released (#1084). The code surface under the pointer hears a hover again where it rests, with them,
    /// since its engine hears no modifier key released and the link ⌘ shows over a name goes with the key; the
    /// moves that follow carry them too (web twin: lowerCodeSurface's keydown and keyup).
    /// </summary>
    public void ModifiersChanged(KeyModifiers modifiers)
    {
        if (modifiers == _pointerModifiers) return;
        _pointerModifiers = modifiers;
        if (AnyHeld || _pointerAt is not { } point) return;
        HoverCode(point);
    }

    /// <summary>
    /// The pointer left the window, or is gone with its touch: the canvas it was over hears so, and hover clears. The
    /// hover is the mouse's, so another <paramref name="pointer"/> that leaves while the mouse's button is held, a pen out
    /// of the tablet's range or a finger that lifted, leaves it as it is.
    /// </summary>
    public void PointerLeave(int pointer = TheMouse)
    {
        using var turn = Follow(pointer);
        LeaveCanvas(_press);
        if (_mouse.Held && !ReferenceEquals(_press, _mouse)) return;
        _pointerAt = null;
        LeaveCode(except: null);
        if (_hoveredPart != 0)
        {
            _hoveredPart = 0;
            NeedsRender = true;
        }
        // A canvas under a finger that is still down keeps it.
        for (var i = _presses.Count - 1; i >= 0; i--)
            if (!_presses[i].Held) LeaveCanvas(_presses[i]);

        if (_hovered is null && _hoverNodes.Count == 0) return;
        foreach (var node in _hoverNodes)
            if (node is Hoverable left) left.OnChanged(false); // S5 programmable hover
        if (_hovered is Hoverable topmost && !_hoverNodes.Contains(topmost))
            topmost.OnChanged(false); // the SetHovered seam tracks by reference alone
        _hovered = null;
        _hoverAt.Clear();
        _hoverNodes.Clear();
        NeedsRender = true;
    }

    /// <summary>
    /// Follows the input shape of a drawing under the pointer: the one a press there would land on, so a
    /// shape drawn under another control, or a point inside its box and outside its path, hovers
    /// nothing. A change repaints, since the shape draws its own Hover (#674).
    /// </summary>
    private void HoverShape(Point point)
    {
        var regions = _lastFrame?.HitRegions;
        var at = regions is null ? -1 : HitAt(regions, point);
        // A shape an anchored panel stands over hovers no part of it (#2321).
        var part = at >= 0 && regions![at].Shape is not null && !CoveredByPanel(at, point, out _) ? regions[at].Id : 0;
        if (part == _hoveredPart) return;
        _hoveredPart = part;
        NeedsRender = true;
    }

    /// <summary>
    /// Begins a press: the topmost enabled hit region under the point becomes the pressed node and
    /// the next frame renders its pressed token swap. Returns whether a region captured the press.
    /// (v1 fence: drag-slop/cancel and fling join the gesture system.)
    /// <paramref name="timeMs"/> is when the shell saw the press, in milliseconds on its monotonic clock (#1563);
    /// without it, the host's own clock.
    /// <para>
    /// Whatever the press armed then enters the pointer's arena beside the recognizers of the detectors under it
    /// (#1563), whichever branch armed it: the gestures keep their arming, and the arena says who takes the pointer.
    /// </para>
    /// <paramref name="stylus"/> is what the pen reads there (#1669), of a <see cref="PointerKind.Stylus"/> alone.
    /// </summary>
    public bool PressDown(float x, float y, int clickCount = 1, KeyModifiers modifiers = KeyModifiers.None,
        PointerKind kind = PointerKind.Mouse, double? timeMs = null, StylusReading stylus = default, int pointer = TheMouse)
    {
        using var turn = Follow(pointer);
        y += _lift;
        _press.Held = true;
        _press.Kind = kind;
        if (_lastFrame is null) return false;
        var point = new Point(x, y);
        var time = PointerTime(timeMs);
        stylus = ReadingOf(stylus, kind, touches: true);
        // The listeners under the press hear it and follow it, beside the press itself (#1562).
        HearDown(point, kind, PointerButtons.Primary, modifiers, time, stylus);
        // A press puts back an item the keyboard carries, wherever it lands (#1537).
        if (_sort is { ByKeyboard: true } carried) CancelSort(carried);
        if (_zone is { ByKeyboard: true } zoned) CancelZone(zoned);
        // A press still followed ends here, its up never having arrived, as its listeners' does (#2447, #2427).
        EndArmedPress(kind);
        // A control of several nodes is pressed while the pointer is held on any part of it (#2602).
        HoldControl(ControlPressedAt(point));
        // A canvas under the press takes it alone, before any gesture of the host's is armed (Arm).
        var canvas = CanvasUnder(point) is not null;
        var armed = Arm(x, y, clickCount, modifiers, kind, out var link);
        if (link is { } begun && !_press.Swallowed) _press.Link = (begun.Element, begun.Id);
        var joined = OpenArena(point, kind, PointerButtons.Primary, modifiers, time, stylus, recognizersOnly: canvas);
        return armed || joined;
    }

    /// <summary>What a press at (<paramref name="x"/>, <paramref name="y"/>), already lifted, arms: the host's own
    /// gestures, in the fixed order they have always been armed in. Nothing of an earlier press is armed by then
    /// (<see cref="EndArmedPress"/>). Returns whether a region captured the press, and <paramref name="link"/> is the link
    /// it is on where it is a link's, which the release follows.</summary>
    private bool Arm(float x, float y, int clickCount, KeyModifiers modifiers, PointerKind kind, out LinkRegion? link)
    {
        link = null;
        if (_lastFrame is null) return false;
        var point = new Point(x, y);

        // W3: a canvas owns the pointer inside its box. It is asked FIRST because it draws its own
        // content and therefore knows its own hit-testing — the engine has no idea what is under
        // the point there, and a rectangle-shaped guess would be worse than asking.
        if (CanvasUnder(point) is { } pressed)
        {
            _press.Canvas = pressed;
            pressed.Node.OnPointerDown?.Invoke(Local(pressed, point, pressedNow: true, modifiers));
            NeedsRender = true;
            return true;
        }

        // A table viewport's scroll: a press on its scrollbar is the scroll's from the start; a finger
        // on its cells is a candidate pan, and the press goes on to the cell (see _press.Table).
        Element? anothersTable = null;
        var tables = _lastFrame.TableRegions;
        for (var i = tables.Count - 1; i >= 0; i--)
        {
            if (!Covers(tables, i, tables[i].Visible ?? tables[i].Bounds, point)) continue;
            var viewport = tables[i].Viewport;
            var local = ToLocal(tables, i, tables[i].Bounds, point);
            var onBar = OnScrollbar(viewport.Scroll, local);
            var from = viewport.Scroll.Offset;
            // A table another finger is panning, or may pan, is that finger's: this one goes on to the cell.
            if (AnotherPointer(press => ReferenceEquals(press.Table?.Element, tables[i].Element)))
            {
                anothersTable = tables[i].Element;
                break;
            }
            if (!viewport.Scroll.Pointer(PointerPhase.Down, local, kind, _lastTimeMs)) break;
            var perX = ToLocal(tables, i, tables[i].Bounds, new Point(point.X + 1, point.Y));
            var perY = ToLocal(tables, i, tables[i].Bounds, new Point(point.X, point.Y + 1));
            _press.Table = (viewport, tables[i].Bounds, tables[i].Element, x, y, local,
                new Point(perX.X - local.X, perX.Y - local.Y), new Point(perY.X - local.X, perY.Y - local.Y), from, onBar);
            if (!onBar) break;
            NeedsRender = true;
            return true;
        }

        // Gestures v2: arm the topmost drag surface under the point as a CANDIDATE — it only
        // becomes a drag once the pointer travels past the slop (taps inside keep working).
        (Element Element, VisualNode Node)? surface = null;
        var dragRegions = _lastFrame.DragRegions;
        for (var i = dragRegions.Count - 1; i >= 0; i--)
        {
            if (!Covers(dragRegions, i, dragRegions[i].Bounds, point)) continue;
            surface = (dragRegions[i].Element, dragRegions[i].Node);
            // One another pointer holds is that pointer's, and would jump between the two.
            if (AnotherPointer(press => ReferenceEquals(press.Drag?.Element, dragRegions[i].Element))) break;
            // The surface's own extent along the axis — what a NORMALIZED gesture divides by, in
            // the space it was laid out in, as everything else this gesture measures is: the box a
            // transform drew it in is another size, and turned, another axis.
            var horizontalSurface = dragRegions[i].Node is Draggable { Axis: DragAxis.Horizontal };
            var turned = TransformedAt(dragRegions, i);
            var own = turned?.Local ?? dragRegions[i].Bounds;
            var from = InGestureSpace(turned?.Inverse, x, y);
            _press.Drag = (dragRegions[i].Element, dragRegions[i].Node, from.X, from.Y,
                horizontalSurface ? own.Width : own.Height, false, turned?.Inverse);
            break;
        }

        // A drag surface inside a table's cell keeps its gesture, as one anywhere else does: the table's
        // candidate pan lets go of the press (#1007). One the table stands inside is the outer gesture,
        // and the table, the more specific one, keeps it.
        Element? letGo = null;
        if (_press.Drag is { } armed && _press.Table is { Active: false } underDrag && Encloses(underDrag.Element, armed.Element))
        {
            _press.Table = null;
            letGo = underDrag.Element;
            underDrag.Viewport.Scroll.Pointer(PointerPhase.Cancel, Point.Zero, kind, _lastTimeMs);
        }
        // A press over a sortable item is a candidate to carry it (#1537), which a drag surface under the
        // point outranks as it outranks a scroll.
        if (_press.Drag is null) PressSort(point, kind);
        // And a press over an item of a drop zone (#2117), unless a sortable's item took it.
        if (_press.Drag is null && _sort is null) PressZone(point, kind);

        // A finger pressing what a person may ask the menu of is a candidate long press (#1531).
        PressContext(point, kind);

        // …and the topmost SCROLLABLE surface, the same way. A drag surface is the more specific
        // gesture and keeps its own axis; along the other, and where there is none, a finger scrolls (#2809).
        // A mouse over one scrolls nothing: it drags a slider's thumb however crookedly it starts, and it has
        // a wheel. Nor does what is around a table that let go of the press, which stands nearer.
        // Under a finger's candidate
        // pan of a table it is the scroller AROUND the table, which takes what the table cannot follow
        // (#1007). Around either, one scroller on each axis: the nearest, and the nearest around it on the
        // other axis (#2809), which the page behind the dialog a strip is in is not. A table or a drag surface that is
        // another pointer's keeps what is around it from this one as from its own: two fingers that swipe over one table
        // would move it and its page at once (#3223).
        if (_press.Table is not { Active: true } && (surface is null || kind != PointerKind.Mouse))
        {
            var scrollRegions = _lastFrame.ScrollRegions;
            for (var i = scrollRegions.Count - 1; i >= 0; i--)
            {
                var region = scrollRegions[i];
                if (!Covers(scrollRegions, i, region.Bounds, point) || region.MaxOffset <= 0) continue;
                if (_press.Table is { } candidate && !Encloses(region.Element, candidate.Element)) continue;
                if (letGo is not null && Encloses(region.Element, letGo)) continue;
                if (anothersTable is not null && Encloses(region.Element, anothersTable)) continue;
                if (surface is { } dragged && (region.Axis == AxisOf(dragged.Node)
                    || !IsUnder(dragged.Element, region.Element) && !IsUnder(region.Element, dragged.Element))) continue;
                if (_press.Pan is { } nearest
                    && (region.Axis == nearest.Axis || !IsUnder(nearest.Element, region.Element))) continue;
                var space = TransformedAt(scrollRegions, i)?.Inverse;
                var pan = new ScrollPan(region.Element, region.Axis, region.MaxOffset, 0,
                    ScrollOffsetOf(region.Element), 0, _lastTimeMs, 0, false, space, ScrollClock.CorrectedOf(region.Element));
                pan = pan with { Start = AlongPan(pan, x, y) };
                if (_press.Pan is null)
                {
                    _press.Pan = pan;
                    continue;
                }
                _press.PanBeside = pan;
                break;
            }
        }

        var regions = _lastFrame.HitRegions;
        var target = TargetAt(point);
        _press.Swallowed = target.Swallowed;
        if (_press.Swallowed) return true;
        if (target.Pressable >= 0)
        {
            var region = regions[target.Pressable];
            // One control is one press: a second finger on it presses nothing more, as a view of iOS or Android hears it.
            var pair = HeldOn(region);
            if (AnotherPointer(press => HeldBy(press) == pair))
            {
                _press.Swallowed = true;
                return true;
            }
            _press.Control = region.Node;
            _press.ControlAt = region.Element;
            _press.ControlId = region.Id;
            // Pressing a control takes focus off whatever had it — including a field being edited,
            // whose caret must not go on blinking somewhere the user is no longer looking. Unless
            // it may not take the keyboard (Pressable.CanRequestFocus): a row of the list a code
            // editor shows at its caret is pressed while the code keeps the keyboard. The control the pointer
            // is on answers, though its press is the wrapper's: a button with no press of its own, in a
            // pressable that may not take the keyboard, still takes it, as on the web (#2646).
            var stop = StopOf(region, regions);
            var under = target.Inert is { } control && StopOf(control, regions).Id == stop.Id ? control : region;
            if (BringsTheKeyboard(under, regions))
            {
                TakeCaret();
                LeaveText();
                // Focused, but not RINGED: pressing Enter after clicking a button goes on working,
                // and the click leaves no ring behind it. On the control a pressable around it lent
                // itself to, that pressable's stop: it is the one Tab goes on from, the one a closed
                // dialog gives the keyboard back to, and the node a reader was told about (#2494).
                Focus(stop.Node, stop.Element, visible: false, id: stop.Id);
            }
            NeedsRender = true;
            return true;
        }

        var taker = target.Taker;
        // So is one link: what the second finger follows is the first one's to follow.
        if (taker?.Link is { } on && AnotherPointer(press => HeldBy(press) == (on.Element, on.Id)))
        {
            _press.Swallowed = true;
            return true;
        }
        link = taker?.Link;
        var above = target.Above;

        // No pressable claimed it: a field might. Fields register UNDER the buttons on purpose — a
        // button drawn over a search box is still a button.
        var fields = _lastFrame.TextRegions;
        for (var i = fields.Count - 1; i >= above.Texts; i--)
        {
            if (!IsTheTakers(fields[i].Order, taker)
                || !Covers(fields, i, fields[i].Visible ?? fields[i].Bounds, point)) continue;
            // A finger on several lines may be there to scroll them, or the page around them: which it was is known
            // when it lifts, and only a tap opens the keyboard.
            if (kind == PointerKind.Touch && FieldLines.Takes(fields[i].Entry))
            {
                _press.Taps = (fields[i].Element, clickCount, point);
                return true;
            }
            BeginEditing(fields[i], ToLocal(fields, i, fields[i].Bounds, point), clickCount);
            _press.SelectsText = clickCount < 2;   // a drag right after a double-click keeps the word
            NeedsRender = true;
            return true;
        }

        // …and so might a CODE surface. It registers under the fields for the same reason they
        // register under the buttons: whatever is drawn on top is what you meant to press.
        var surfaces = _lastFrame.CodeRegions;
        for (var i = surfaces.Count - 1; i >= above.Codes; i--)
        {
            if (!IsTheTakers(surfaces[i].Order, taker)
                || !Covers(surfaces, i, surfaces[i].Visible ?? surfaces[i].Bounds, point)) continue;
            BeginCodeEditing(surfaces[i].Element);
            // What the press MEANS — a caret, a word, a line, a shift-extended selection — is the
            // model's to decide. The platform counts the clicks: its double-click interval is a
            // system setting, never ours to guess.
            surfaces[i].Surface.Model.HandlePointer(PointerPhase.Down, ToLocal(surfaces, i, surfaces[i].Bounds, point),
                modifiers, clickCount);
            _press.SelectsCode = true;
            RestartBlink();
            SurfaceChanged(surfaces[i].Surface.OnChanged);
            return true;
        }

        // …and a SPREADSHEET surface, the same way: the model decides what the press means (the
        // cell, a stretch, an edit, the fill handle), and the press is the sheet's until it lifts.
        var sheetRegions = _lastFrame.SheetRegions;
        for (var i = sheetRegions.Count - 1; i >= above.Sheets; i--)
        {
            if (!IsTheTakers(sheetRegions[i].Order, taker)
                || !Covers(sheetRegions, i, sheetRegions[i].Visible ?? sheetRegions[i].Bounds, point)) continue;
            // The sheet is told before the keyboard moves to it, which blurs the field that held it (the formula bar's).
            sheetRegions[i].Surface.Model.PressBegins();
            BeginSheetEditing(sheetRegions[i].Element);
            var claimed = sheetRegions[i].Surface.Model.HandlePointer(PointerPhase.Down,
                ToLocal(sheetRegions, i, sheetRegions[i].Bounds, point), modifiers, clickCount, kind);
            // A press the sheet declines over a drag surface drawn inside it is the drag's: a header's resize
            // grip, which the sheet's engine reads as the grip's and leaves alone (#984). Its moves and its
            // release go to the grip, as on the web, where the sheet steps aside for `[data-eq-drag]`.
            // The table's candidate pan, which a finger's or a pen's press armed, lets go of it, or its pan
            // would take the drag past the slop before the grip.
            if (!claimed && _press.Drag is not null)
            {
                if (_press.Table is { Active: false } pending)
                {
                    _press.Table = null;
                    pending.Viewport.Scroll.Pointer(PointerPhase.Cancel, Point.Zero, kind, _lastTimeMs);
                }
                return true;
            }
            _press.InSheet = true;
            // A pen's press on the cells is the sheet's, as a mouse's is: its drag selects, so the
            // table's candidate pan lets go of it. A finger's stays a candidate, a tap or a pan.
            if (kind != PointerKind.Touch && _press.Table is { Active: false } candidate)
            {
                _press.Table = null;
                candidate.Viewport.Scroll.Pointer(PointerPhase.Cancel, Point.Zero, kind, _lastTimeMs);
            }
            SurfaceChanged(sheetRegions[i].Surface.OnChanged);
            return true;
        }

        // Where a panel stands over the page and none of its own took the press, the press is the panel's, which is no
        // empty space: it ends no editing, and its release follows no link of the page under it. A link of the panel's
        // own follows on the release (FollowLink), as a link of the page does.
        if (target.Covered && taker is null)
        {
            _press.Swallowed = true;
            return true;
        }
        // A link in a pressable that may not take the keyboard leaves it where it is, as what else stands there does.
        if (taker is { At: var at } && KeepsTheKeyboard(at, regions)) return true;
        // A press on empty space ends editing, which is how every form on every platform behaves —
        // and is the only way to leave a field without Tab. What another pointer was selecting there ends first, while
        // its surface can still be told.
        TakeCaret();
        EndEditing();
        ClearFocus();
        return _press.Drag is not null || _press.Pan is not null;
    }

    /// <summary>A press a sheet owned is taken away, by the system or by a table's pan, and its model is
    /// told: a fill pours nothing, a drag stops where it stood, and a finger's tap selects nothing.</summary>
    private void CancelSheetPress(PointerKind kind)
    {
        if (!_press.InSheet) return;
        _press.InSheet = false;
        var sheetRegions = _lastFrame?.SheetRegions ?? Array.Empty<SheetRegion>();
        for (var i = 0; i < sheetRegions.Count; i++)
        {
            if (!ReferenceEquals(sheetRegions[i].Element, _textAt)) continue;
            if (sheetRegions[i].Surface.Model.HandlePointer(PointerPhase.Cancel, Point.Zero, KeyModifiers.None, 1, kind))
                SurfaceChanged(sheetRegions[i].Surface.OnChanged);
            break;
        }
    }

    /// <summary>
    /// The system took the gesture away without ever lifting the finger — UIKit's
    /// <c>touchesCancelled</c>, a window losing key, a call arriving. Nothing was decided, so
    /// nothing is reported: the press drops and the surface glides back to where the caller last
    /// put it. The web controller answers <c>pointercancel</c> the same way.
    /// <paramref name="timeMs"/> is when the shell saw the cancel, in milliseconds on its monotonic clock (#1563);
    /// without it, the host's own clock.
    /// </summary>
    public void PointerCancel(PointerKind kind = PointerKind.Mouse, double? timeMs = null, int pointer = TheMouse)
    {
        using var turn = Follow(pointer);
        var time = PointerTime(timeMs);
        // A shell's cancel hands no keys: the ones the pointer last moved with.
        HearCancel(_pointerModifiers, time);
        // The recognizers tracking the pointer hear the cancel, and every member of its arena loses it (#1563).
        Route(PointerPhase.Cancel, _press.RoutedAt, Point.Zero, kind, PointerButtons.None, _pointerModifiers, time, default);
        _press.GestureTaken = false;
        // The press is over, released or not: the pointer moving next rests on the code again.
        _press.Held = false;
        // What the press armed ends first, its canvas's cancel among it (#2491), as the browser fires pointercancel before
        // the pointerleave of a pointer it cancels.
        EndArmedPress(kind);
        // The input sequence died with the finger still down — the finger is gone, so nothing
        // rests over anything; a pen too. A mouse keeps its position through a cancel, and its hover with it.
        if (kind != PointerKind.Mouse) PointerLeave(_press.Id);
        LetGoOfFinger(kind);

        NeedsRender = true;
    }

    /// <summary>A finger that lifted, or was taken away, is gone, and its shell may name the next one the same. A pen goes
    /// on over the surface.</summary>
    private void LetGoOfFinger(PointerKind kind)
    {
        if (kind == PointerKind.Touch) LetGo(_press);
    }

    /// <summary>
    /// Ends everything a press that will hear no up armed (#2447, #2504): a shell's cancel, or a press that goes down while
    /// it is still followed. It is the one place that does, so a gesture ends the same way whichever of the two took its
    /// pointer, and a gesture added to <see cref="Arm"/> ends here.
    /// <list type="bullet">
    /// <item>Its canvas is told the press was cancelled, once and in place of the up (#2491), as the web's canvas hears the
    /// browser's <c>pointercancel</c>, and hears nothing more of it, so the next press's moves and its up are not the
    /// canvas's.</item>
    /// <item>Its table's scroll is told so too, and a pan or a scrollbar's drag it began ends without a fling.</item>
    /// <item>An item it carried, a sortable list's or a drop zone's, goes back to its place with nothing dropped.</item>
    /// <item>A code surface's drag ends, and a sheet's fill pours nothing.</item>
    /// <item>A surface it dragged glides back to where its owner last put it, and its release is not reported.</item>
    /// </list>
    /// <paramref name="but"/> is the one gesture that goes on, where one of the press's own took it from the others
    /// (<see cref="TakePress"/>).
    /// </summary>
    private void EndArmedPress(PointerKind kind, BuiltInGestureKind? but = null)
    {
        if (_press.Canvas is { } canvas)
        {
            _press.Canvas = null;
            canvas.Node.OnPointerCancel?.Invoke();
            NeedsRender = true;
        }
        if (but != BuiltInGestureKind.TablePan && _press.Table is { } table)
        {
            _press.Table = null;
            table.Viewport.Scroll.Pointer(PointerPhase.Cancel, Point.Zero, kind, _lastTimeMs);
        }

        // The scrollers around a table move by what its pan passes on to them (PassOn), so they go on with it.
        if (but is not (BuiltInGestureKind.Pan or BuiltInGestureKind.TablePan))
        {
            _press.Pan = null;
            _press.PanBeside = null;
        }
        _press.ContextHold = null;
        if (but != BuiltInGestureKind.Sort)
        {
            CancelPointerSort();
            CancelPointerZone();
        }
        // A control held pressed is drawn at rest from here on, and a caret a drag held still blinks again: a frame is
        // owed for either, whatever the press that ended this one lands on.
        if (_press.Control is not null || _press.SelectsText || _press.SelectsCode) NeedsRender = true;
        _press.SelectsText = false;
        _press.Taps = null;
        CancelCodePress();
        // A menu asked for by a hold is asked of the cell under the finger, so a finger's tap on a sheet goes on to its
        // release, which selects that cell, as it does in the browser. A pen selected it as it went down, and is drawing a
        // range from there, which ends.
        if (but != BuiltInGestureKind.ContextHold || kind != PointerKind.Touch) CancelSheetPress(kind);
        if (but != BuiltInGestureKind.Drag) ReturnDrag();

        _press.Control = null;
        // The press's position goes with it, or the paint walk, which asks by position, kept the
        // control drawn pressed after the system took the finger.
        _press.ControlAt = null;
        HoldControl(null);
        _press.Link = null;
    }

    /// <summary>
    /// One of the gestures the press armed takes it from the others (#2755): each of them ends here, and
    /// <paramref name="winner"/> asks the arena for the pointer. Every gesture that arms after the press comes through here,
    /// so what a press armed goes off neither under the gesture that won nor later, under a pointer with no button down. A
    /// press on a table's scrollbar is the scroll's from the start and has nothing to end: <see cref="OpenArena"/> asks for it.
    /// </summary>
    private void TakePress(BuiltInGestureKind winner, PointerKind kind)
    {
        EndArmedPress(kind, winner);
        // Its release is the gesture's now, whatever the press landed on. A hold's asked for a menu, and lands on nothing.
        if (winner != BuiltInGestureKind.ContextHold) _press.Swallowed = false;
        AskFor(winner);
    }

    /// <summary>A press a code surface owned was taken away: the drag that was selecting ends where it is.</summary>
    private void CancelCodePress()
    {
        if (!_press.SelectsCode) return;
        _press.SelectsCode = false;
        var codeRegions = _lastFrame?.CodeRegions ?? Array.Empty<CodeRegion>();
        for (var i = 0; i < codeRegions.Count; i++)
        {
            if (!ReferenceEquals(codeRegions[i].Element, _textAt)) continue;
            if (codeRegions[i].Surface.Model.HandlePointer(PointerPhase.Cancel, Point.Zero, KeyModifiers.None, 1))
                SurfaceChanged(codeRegions[i].Surface.OnChanged);
            break;
        }
    }

    /// <summary>A drag surface whose press was taken away glides back to where its owner last put it.</summary>
    private void ReturnDrag()
    {
        if (_press.Drag is { Active: true } drag)
        {
            var rest = drag.Node switch
            {
                Draggable { Follows: false } => 0f,
                Draggable { Normalized: true } d => d.RestOffset * drag.Extent,
                Draggable d => d.RestOffset,
                _ => 0f,
            };
            _drags.Release(drag.Element, _lastTimeMs, rest);
            NeedsRender = true;
        }
        _press.Drag = null;
    }

    /// <summary>
    /// A point of a captured gesture in the space its surface was laid out in, which is the space of
    /// everything the gesture writes: a drag's offset and its normalized travel, a scroll offset and
    /// a fling's speed. Read on the screen, a 40dp drag of a surface drawn twice as large stored 40dp
    /// and so moved it 80, and a track turned a quarter heard no travel along the line it is drawn on
    /// (#734). <paramref name="space"/> is the one the press found and stays for the whole gesture: a
    /// surface that follows the finger moves that transform's result under it, and it has to measure
    /// against where it started.
    /// </summary>
    private static Point InGestureSpace(Matrix2D? space, float x, float y) =>
        space is { } toLocal ? toLocal.Transform(new Point(x, y)) : new Point(x, y);

    /// <summary>
    /// The slop along a gesture's own axis, in its own space. A slop is the finger's, so it is the same
    /// distance on the screen whatever a surface is drawn at, as the web measures it: read in the
    /// surface's space it took twice the travel to arm at 2×, and a tremor armed one drawn small.
    /// </summary>
    private static float SlopIn(Matrix2D? space, bool horizontal) => space is { } toLocal
        ? Touch.PressCancelSlop * (horizontal
            ? MathF.Sqrt(toLocal.M11 * toLocal.M11 + toLocal.M21 * toLocal.M21)
            : MathF.Sqrt(toLocal.M12 * toLocal.M12 + toLocal.M22 * toLocal.M22))
        : Touch.PressCancelSlop;

    /// <summary>
    /// Where the gesture now IS, as the caller wants to hear it: measured from the rest it started
    /// at — a row already open reports where it ends up, not how far this one drag went — in dp, or
    /// as a fraction of the surface's own extent.
    /// </summary>
    private static float Report(Draggable draggable, float travel, float extent) =>
        draggable.RestOffset + (draggable.Normalized && extent > 0 ? travel / extent : travel);

    // What a pointer lands on, as the browser finds it (#2602): the frontmost node under the point that drew or answers,
    // so a dialog, or what is stacked in front, takes the pointer from a control behind it. The frame's pointer targets
    // hold those nodes in paint order from its first control on (EmitVisitor); a frame that holds none answers null.
    private Element? LandsOn(Point point)
    {
        if (_lastFrame is not { PointerTargets: { Count: > 0 } targets }) return null;
        for (var i = targets.Count - 1; i >= 0; i--)
            if (targets[i].Solid && Covers(targets, i, targets[i].Visible, point))
                return targets[i].Element;
        return null;
    }

    // The control a press is in: the nearest one around what the press lands on, so a part that is no pressable presses
    // its own.
    private Element? ControlPressedAt(Point point)
    {
        var at = LandsOn(point);
        while (at is not null && at.Configuration is not Control) at = at.Parent;
        return at;
    }

    // Each pointer holds its own (#3223): what another one is in stays held.
    private void HoldControl(Element? at)
    {
        if (ReferenceEquals(at, _press.InControlAt)) return;
        _press.InControlAt = at;
        NeedsRender = true;
    }

    /// <summary>
    /// Ends a press: fires <c>OnPressed</c> when the release lands inside the pressed node's region
    /// (release outside cancels), clears the pressed visual either way.
    /// <paramref name="timeMs"/> is when the shell saw the release, in milliseconds on its monotonic clock (#1563);
    /// without it, the host's own clock.
    /// <paramref name="stylus"/> is what the pen reads there (#1669), of a <see cref="PointerKind.Stylus"/> alone.
    /// </summary>
    public bool PressUp(float x, float y, PointerKind kind = PointerKind.Mouse, double? timeMs = null,
        StylusReading stylus = default, int pointer = TheMouse)
    {
        using var turn = Follow(pointer);
        y += _lift;
        var time = PointerTime(timeMs);
        stylus = ReadingOf(stylus, kind, touches: false);
        HearUp(new Point(x, y), _pointerModifiers, time, stylus);
        // The recognizers tracking the pointer hear the up first, and the arena is swept (#1563): with nothing
        // decided the first member, the innermost under the press, takes the pointer, which may be a recognizer's.
        Route(PointerPhase.Up, new Point(x, y), Point.Zero, kind, PointerButtons.None, _pointerModifiers, time, stylus);
        _press.Held = false;
        // Where a drag ended is where the pointer is (#1084): ⌘ pressed next, with no move, is heard there.
        if (kind == PointerKind.Mouse) _pointerAt = new Point(x, y);
        var taken = Release(x, y, kind);
        // Whatever the release went to, nothing the press armed outlives it: a pan or a drag left armed went on under the
        // mouse that moved next, with no button down.
        EndArmedPress(kind);
        LetGoOfFinger(kind);
        return taken;
    }

    /// <summary>What the release at (<paramref name="x"/>, <paramref name="y"/>), already lifted, goes to: the gesture that
    /// has the press, or the control it is still on. Returns whether one took it.</summary>
    private bool Release(float x, float y, PointerKind kind)
    {
        // The canvas that took the press gets the release, wherever it happens — a drag that ends
        // outside the box still ends, which is what every gesture on every platform means by "up".
        if (_press.Canvas is { } canvas)
        {
            _press.Canvas = null;
            canvas.Node.OnPointerUp?.Invoke(Local(canvas, new Point(x, y), pressedNow: false, KeyModifiers.None));
            NeedsRender = true;
            return true;
        }

        // A finger that lifts is GONE — no pointer rests over anything, whatever set the hover
        // during the sequence, and a pen that lifts is the same. A mouse stays where it is, so its
        // hover survives the click (clearing it would flicker on every press).
        if (kind != PointerKind.Mouse) PointerLeave(_press.Id);

        // A carried item lands where it was offered; a candidate never picked up leaves the press to press.
        if (ReleaseSort()) return true;
        if (ReleaseZone()) return true;

        // A table's press ends: one the table took lands there (a finger still moving flings); a
        // candidate that never left the slop was a tap, which goes on to the cell it began on.
        if (_press.Table is { } table)
        {
            _press.Table = null;
            var local = Followed(table, x, y);
            if (table.Active)
            {
                table.Viewport.Scroll.Pointer(PointerPhase.Up, local, kind, _lastTimeMs);
                // What the scrollers around it took of the pan carries on, as a flick of their own does.
                if (_press.Pan is { Active: true } around) Flick(around);
                if (_press.PanBeside is { Active: true } beside) Flick(beside);
                _press.Pan = null;
                _press.PanBeside = null;
                NeedsRender = true;
                return true;
            }
            table.Viewport.Scroll.Pointer(PointerPhase.Cancel, local, kind, _lastTimeMs);
        }

        _press.SelectsText = false;
        if (_press.SelectsCode && _lastFrame is not null)
        {
            var codeRegions = _lastFrame.CodeRegions;
            for (var i = 0; i < codeRegions.Count; i++)
            {
                if (!ReferenceEquals(codeRegions[i].Element, _textAt)) continue;
                if (codeRegions[i].Surface.Model.HandlePointer(PointerPhase.Up,
                        ToLocal(codeRegions, i, codeRegions[i].Bounds, new Point(x, y)), KeyModifiers.None, 1))
                    SurfaceChanged(codeRegions[i].Surface.OnChanged);
                break;
            }
        }
        _press.SelectsCode = false;
        if (_press.InSheet)
        {
            _press.InSheet = false;
            var sheetRegions = _lastFrame?.SheetRegions ?? Array.Empty<SheetRegion>();
            for (var i = 0; i < sheetRegions.Count; i++)
            {
                if (!ReferenceEquals(sheetRegions[i].Element, _textAt)) continue;
                // A fill drag lands as the press lifts, the source continuing across the preview as ONE
                // undo step, and the release is the sheet's, with the modifiers held as it lifts: Ctrl or ⌥
                // swaps a series and a copy (#987). A selection drag simply ends, changing nothing, and the
                // release goes on like any other.
                if (!sheetRegions[i].Surface.Model.HandlePointer(PointerPhase.Up,
                        ToLocal(sheetRegions, i, sheetRegions[i].Bounds, new Point(x, y)), _pointerModifiers, 1, kind)) break;
                SurfaceChanged(sheetRegions[i].Surface.OnChanged);
                return true;
            }
        }
        // A recognizer that took the pointer took it from the press too: the release performs nothing (#1563).
        if (_press.Swallowed || _press.GestureTaken)
        {
            _press.GestureTaken = false;
            // The release still ends what the press armed (PressUp); it just performs nothing.
            _press.Swallowed = false;
            return true;
        }

        // Gestures v2: an ACTIVE drag resolves here — past the threshold it dismisses (state then
        // removes the subtree and the presence EXIT completes from the dragged position); short of
        // it, the offset glides back over Motion.Base. Either way the press was already cancelled.
        if (_press.Drag is { Active: true } drag)
        {
            _press.Drag = null;

            // A Draggable REPORTS and lets the caller decide; the glide target is whatever RestOffset
            // the next build carries, so a row that stays open and one that springs back are the same
            // code with a different answer.
            if (drag.Node is Draggable draggable)
            {
                var horizontal = draggable.Axis == DragAxis.Horizontal;
                var at = InGestureSpace(drag.Space, x, y);
                var raw = horizontal ? at.X - drag.StartX : at.Y - drag.StartY;
                var travel = Math.Clamp(Report(draggable, raw, drag.Extent),
                    draggable.Min, draggable.Max);
                _drags.Release(drag.Element, _lastTimeMs,
                    draggable.Normalized ? draggable.RestOffset * drag.Extent : draggable.RestOffset);
                draggable.OnReleased?.Invoke(travel);
                NeedsRender = true;
                return true;
            }

            var dismiss = (DragDismiss)drag.Node;
            var dy = InGestureSpace(drag.Space, x, y).Y - drag.StartY;
            if (dy >= DragDismiss.ThresholdDp)
            {
                _drags.Drop(drag.Element);
                dismiss.OnDismiss?.Invoke();
            }
            else
            {
                _drags.Release(drag.Element, _lastTimeMs);
            }
            NeedsRender = true;
            return true;
        }
        _press.Drag = null;

        // A flick carries on. The glide's own decay does the slowing, so the release only says how
        // much runway the speed bought.
        if (_press.Pan is { Active: true } flick)
        {
            _press.Pan = null;
            _press.PanBeside = null;
            Flick(flick);
            return true;
        }
        _press.Pan = null;
        _press.PanBeside = null;

        // The finger never went past the slop, nor lifts beyond it with no move told: it was a tap on the field's lines.
        if (_press.Taps is { } tapped && !PastSlop(tapped.At, new Point(x, y)) && _lastFrame?.TextRegions is { } fields)
        {
            for (var i = 0; i < fields.Count; i++)
            {
                if (!ReferenceEquals(fields[i].Element, tapped.Field)) continue;
                BeginEditing(fields[i], ToLocal(fields, i, fields[i].Bounds, new Point(x, y)), tapped.Clicks);
                return true;
            }
        }

        var pressed = _press.Control;
        var pressedAt = _press.ControlAt;
        if (pressed is null) return FollowLink(new Point(x, y));
        _press.Control = null;
        _press.ControlAt = null;
        NeedsRender = true;

        var point = new Point(x, y);
        var regions = _lastFrame?.HitRegions;
        if (regions is null) return false;
        for (var i = regions.Count - 1; i >= 0; i--)
        {
            var region = regions[i];
            // The SAME pressable, found by its position. Matching on object identity looked right
            // and failed for every press that outlived its frame — which is every real one, because
            // showing the pressed state repaints and the next Build hands back new nodes; matching
            // on its path ran whatever control had taken the place.
            if (!IsTheSamePressable(region, pressed, pressedAt, _press.ControlId)) continue;
            if (!Covers(regions, i, region.Bounds, point)) return false; // canceled by releasing outside
            Press(region, regions, held: null);
            return true;
        }
        return false;
    }

    /// <summary>Whether a region is the one the press began on: the same POSITION, which holds the
    /// control for as long as it stands there, as the paint walk decides it
    /// (<see cref="ControlStates.IsPressed"/>). The node alone answers only for a press the host tracks
    /// no position for: an app can keep one node and hand it to two pages, so a page replaced by the
    /// other shows the same node at a position nobody pressed. The id tells apart the input shapes of
    /// one drawing, which share its position (#674).</summary>
    private static bool IsTheSamePressable(HitRegion region, Pressable pressed, Element? pressedAt, int pressedId) =>
        pressedAt is not null
            ? ReferenceEquals(region.Element, pressedAt) && region.Id == pressedId
            : ReferenceEquals(region.Node, pressed);

    /// <summary>A tap that no pressable claimed: the link the press began on navigates through the host's seam, if the
    /// release is on it still (a Pressable INSIDE a link wins — checked before this).</summary>
    private bool FollowLink(Point point)
    {
        if (_press.Link is not { } pressed || _lastFrame is not { LinkRegions: var links }) return false;
        for (var i = links.Count - 1; i >= 0; i--)
            if (links[i].Id == pressed.Id && Covers(links, i, links[i].Bounds, point)) return Follow(links[i]);
        return false;
    }

    /// <summary>Follows a link, whichever route asked for it, once the press of the pressable whose content it is ran
    /// (#2747): the page the link opens may take that pressable away. Answers whether either of the two happened.</summary>
    private bool Follow(LinkRegion link)
    {
        // Every one of them, from the innermost out, gathered before the first runs, as in Press.
        var presses = new List<Action?>();
        var regions = _lastFrame!.HitRegions;
        for (var i = regions.Count - 1; i >= 0; i--)
            if (!regions[i].Node.Disabled && ReferenceEquals(regions[i].OnlyLink, link.Element)) presses.Add(regions[i].Node.OnPressed);
        foreach (var press in presses) press?.Invoke();
        var pressed = presses.Count > 0;
        if (pressed) NeedsRender = true;
        if (OpenedBeside(link)) return true;
        if (_navigationRequested is null) return pressed;
        _navigationRequested(link.Destination);
        return true;
    }

    /// <summary>Follows the link at a position, or answers false when the frame has none there.</summary>
    private bool Follow(Element at)
    {
        var links = _lastFrame!.LinkRegions;
        for (var i = 0; i < links.Count; i++)
            if (ReferenceEquals(links[i].Element, at)) return Follow(links[i]);
        return false;
    }

    /// <summary>The control a press on <paramref name="region"/> holds, by its position and its id: the link or the control
    /// that is all a pressable holds, where there is one, since the two are one control (#2747).</summary>
    private static (Element At, int Id) HeldOn(HitRegion region)
    {
        if (region.OnlyLink is { } link) return (link, link.Id);
        var held = (region.Element, region.Id);
        for (var lent = region.Lent; lent is not null; lent = lent.Inner) held = (lent.Position, lent.Position.Id);
        return held;
    }

    /// <summary>The control or the link <paramref name="press"/> holds (<see cref="HeldOn"/>), or null.</summary>
    private (Element At, int Id)? HeldBy(PointerPress press)
    {
        if (press.Link is { } link) return link;
        if (press.ControlAt is not { } at) return null;
        foreach (var region in _lastFrame!.HitRegions)
            if (ReferenceEquals(region.Element, at) && region.Id == press.ControlId) return HeldOn(region);
        return (at, press.ControlId);
    }

    /// <summary>What a press lands on (<see cref="TargetAt"/>).</summary>
    /// <param name="Pressable">The pressable that takes it, an index into the frame's hit regions, or -1.</param>
    /// <param name="Inert">The control in that pressable the pointer is on, enabled and with nothing to run of its own.</param>
    /// <param name="Taker">What takes it where no pressable does.</param>
    /// <param name="Swallowed">Whether it dies there: a control that takes no press is in front, and nothing around it takes one.</param>
    /// <param name="Covered">Whether a panel stands over the page there.</param>
    /// <param name="Above">Where the panel's own regions begin, when one does (#989).</param>
    private readonly record struct PressTarget(int Pressable, HitRegion? Inert, PressTaker? Taker, bool Swallowed, bool Covered, RegionMark Above);

    /// <summary>What takes a press and is no pressable: a field, a code or a sheet surface, or a <paramref name="Link"/>.
    /// <paramref name="Order"/> is its region's, which no other region of the frame has.</summary>
    private readonly record struct PressTaker(Element At, int Order, LinkRegion? Link = null);

    /// <summary>
    /// Whose a press at <paramref name="point"/> is (#2747): the innermost control's under it, of whatever kind, and where that
    /// one takes no press, what is around it's. What is drawn behind the control the point lands on has no part in it.
    /// </summary>
    private PressTarget TargetAt(Point point)
    {
        var regions = _lastFrame!.HitRegions;
        var landed = HitAt(regions, point);
        // A panel, an anchored node's or a surface's list and notes, stands over what the point lands on, and takes the
        // press where a control of its own does not: a pressable of it is the hit region the point lands on (it is not
        // covered, and goes on below), and a field, a code surface, a sheet or a link of it is registered after the page's
        // (#989). What lies under the panel takes no part: a press between two rows of a list, or on a card being read,
        // moves no caret, commits no cell, and leaves the keyboard where it is.
        var covered = CoveredByPanel(landed, point, out var above);
        Element? swallowedBy = null;
        HitRegion? inert = null;
        // From the region the point lands on (HitAt), down: a slop above it that lost the point to a
        // box drawn beside it takes no part, inert or not.
        for (var i = covered ? -1 : landed; i >= 0; i--)
        {
            var region = regions[i];
            if (!Covers(regions, i, region.Bounds, point)) continue;
            // A field or a link drawn in front of the control, inside it or over it, is the innermost there. Once a control
            // that takes no press is in front, only what is around that one is asked.
            if (TakerOver(region.Order, point, around: swallowedBy) is { } front) return new(-1, inert, front, false, covered, above);
            if (region.Node.Disabled || region.Node.OnPressed is null)
            {
                // INERT — disabled, or enabled with nothing to run (a Button used as a Menu's
                // trigger visual has no handler of its own). Inert swallows against what is BEHIND
                // it, but not against the pressable that WRAPS it: the Menu's own press was being
                // eaten by its topmost inert trigger. An ancestor (the inert one lies under its
                // position) is the owner of the gesture; a stranger underneath stays protected.
                swallowedBy ??= region.Element;
                if (!region.Node.Disabled) inert ??= region;
                continue;
            }
            var stranger = swallowedBy is not null && !IsUnder(swallowedBy, region.Element);
            return new(stranger ? -1 : i, inert, null, stranger, covered, above);
        }
        // No pressable takes it. An inert control in front of all the rest leaves it to the link it stands in, and to
        // nothing else: the link of a stranger underneath is not followed.
        var taker = TakerOver(-1, point, around: swallowedBy);
        return new(-1, inert, taker, Swallowed: swallowedBy is not null && taker is null, covered, above);
    }

    /// <summary>What takes a press at <paramref name="point"/>, is no pressable and is drawn in front of
    /// <paramref name="under"/> (a <see cref="HitRegion.Order"/>, or -1 for the page itself), the frontmost of them: a field, a
    /// code or a sheet surface, or a link, which a field in it is in front of. Of the ones around <paramref name="around"/>
    /// alone, where one is given.</summary>
    private PressTaker? TakerOver(int under, Point point, Element? around = null)
    {
        var frame = _lastFrame!;
        PressTaker? front = null;
        var texts = frame.TextRegions;
        for (var i = texts.Count - 1; i >= 0 && texts[i].Order > under; i--)
            if (Stands(texts, i, texts[i].Element, texts[i].Visible ?? texts[i].Bounds))
                front = new(texts[i].Element, under = texts[i].Order);
        var codes = frame.CodeRegions;
        for (var i = codes.Count - 1; i >= 0 && codes[i].Order > under; i--)
            if (Stands(codes, i, codes[i].Element, codes[i].Visible ?? codes[i].Bounds))
                front = new(codes[i].Element, under = codes[i].Order);
        var sheets = frame.SheetRegions;
        for (var i = sheets.Count - 1; i >= 0 && sheets[i].Order > under; i--)
            if (Stands(sheets, i, sheets[i].Element, sheets[i].Visible ?? sheets[i].Bounds))
                front = new(sheets[i].Element, under = sheets[i].Order);
        var links = frame.LinkRegions;
        for (var i = links.Count - 1; i >= 0 && links[i].Order > under; i--)
            if (Stands(links, i, links[i].Element, links[i].Bounds))
                front = new(links[i].Element, under = links[i].Order, links[i]);
        return front;

        bool Stands(object regions, int index, Element at, Rect bounds) =>
            Covers(regions, index, bounds, point) && (around is null || IsUnder(around, at));
    }

    /// <summary>Whether what stands around <paramref name="control"/>, which takes no press, takes the one at the point: a
    /// pressable with something to run, or a link.</summary>
    private bool IsTakenAround(Element control, Point point)
    {
        var hits = _lastFrame!.HitRegions;
        for (var i = hits.Count - 1; i >= 0; i--)
            if (hits[i].Node is { Disabled: false, OnPressed: not null } && IsUnder(control, hits[i].Element) && Covers(hits, i, hits[i].Bounds, point))
                return true;
        return TakerOver(-1, point, around: control) is not null;
    }

    /// <summary>Whether the region drawn at <paramref name="order"/> is what <paramref name="taker"/> says takes the press.</summary>
    private static bool IsTheTakers(int order, PressTaker? taker) => taker?.Order == order;

    /// <summary>
    /// A link that opens beside the page (<see cref="Link.OpensBeside"/>, #941), handed to the system
    /// when its destination is an absolute <c>http</c> or <c>https</c> address and the shell opens
    /// addresses (<see cref="IUrlLauncher"/>). False for an app's own route, which navigates in place.
    /// The press is the link's once it is handed over, whatever the system answers, as a browser's
    /// blocked tab still took the click; a launcher that fails says so through <see cref="Log"/>.
    /// </summary>
    private bool OpenedBeside(LinkRegion link)
    {
        if (!link.OpensBeside
            || !Uri.TryCreate(link.Destination, UriKind.Absolute, out var url)
            || url.Scheme is not ("http" or "https")
            || CapabilityScope.Resolve<IUrlLauncher>() is not { } launcher)
            return false;
        var log = Log;
        _ = launcher.OpenUrlAsync(url).AsTask().ContinueWith(
            opening => log?.Invoke($"[eQuantic.UI] the system could not open '{url}': {opening.Exception?.GetBaseException().Message}"),
            CancellationToken.None, TaskContinuationOptions.OnlyOnFaulted, TaskScheduler.Default);
        return true;
    }

    /// <summary>The TOPMOST canvas under a point — paint order, last registered wins, the same rule
    /// every other region resolution here uses.</summary>
    private CanvasRegion? CanvasUnder(Point point)
    {
        if (_lastFrame is null) return null;
        var regions = _lastFrame.CanvasRegions;
        for (var i = regions.Count - 1; i >= 0; i--)
            if (Covers(regions, i, regions[i].Bounds, point)) return regions[i];
        return null;
    }

    /// <summary>The point in the CANVAS's coordinates — the translation that makes the arithmetic
    /// the app's, through the transform that draws the canvas when one does (#658). Outside the box
    /// the numbers go negative or past the size, which is correct: a drag that left still has a
    /// position. The canvas is found in the current frame by its position, as a code surface is, since
    /// the region a drag began on is a frame old.</summary>
    private CanvasPointer Local(CanvasRegion region, Point point, bool pressedNow, KeyModifiers modifiers)
    {
        var local = new Point(point.X - region.Bounds.X, point.Y - region.Bounds.Y);
        var canvases = _lastFrame?.CanvasRegions ?? [];
        for (var i = 0; i < canvases.Count; i++)
        {
            if (!ReferenceEquals(canvases[i].Element, region.Element)) continue;
            local = ToLocal(canvases, i, canvases[i].Bounds, point);
            break;
        }
        return new(local.X, local.Y, pressedNow, modifiers);
    }

    public bool Tap(float x, float y)
    {
        y += _lift;
        if (_lastFrame is null) return false;

        var point = new Point(x, y);
        var regions = _lastFrame.HitRegions;
        if (HitAt(regions, point) < 0) return false;
        // Whose a press there is (TargetAt), a panel's that stands over the control among them (#2321): a link in front of
        // the control is followed, a field there leaves it alone, and a control that takes no press leaves it to what is
        // around it.
        var target = TargetAt(point);
        if (target.Taker is { Link: { } link }) Follow(link);
        else if (target.Pressable >= 0) Press(regions[target.Pressable], regions, held: null);
        return true;
    }

    /// <summary>
    /// The hit region <paramref name="point"/> lands on, as an index into <paramref name="regions"/>,
    /// or -1. The topmost region DRAWN under the point takes it, unless a region in front of that one
    /// reaches the point only with its slop (the target a control keeps beyond its box, §08) and
    /// stands inside its box: an icon button's target over the card it sits in, a dialog's button
    /// over its barrier. A slop never takes a press from a box drawn BESIDE it: in a list of rows
    /// shorter than the minimum target, each row's slop reached over its neighbours, and the row
    /// drawn after took their presses, the lower two thirds of every row under a finger (#630).
    /// </summary>
    private int HitAt(IReadOnlyList<HitRegion> regions, Point point)
    {
        var drawn = -1;
        for (var i = regions.Count - 1; i >= 0; i--)
        {
            // What an anchored panel stands over is hidden by it, and takes no part in who the point lands on: its slop
            // never beats a control of the panel's, nor does its box (#989).
            if (!Covers(regions, i, regions[i].Drawn, point, drawn: true) || CoveredByPanel(i, point, out _)) continue;
            drawn = i;
            break;
        }
        for (var i = regions.Count - 1; i > drawn; i--)
        {
            if (!Covers(regions, i, regions[i].Bounds, point) || CoveredByPanel(i, point, out _)) continue;
            if (drawn < 0 || StandsInside(regions, i, drawn)) return i;
        }
        return drawn;
    }

    /// <summary>
    /// Whether <paramref name="point"/> lands on the <paramref name="index"/>th region of
    /// <paramref name="regions"/>, whose box on screen is <paramref name="box"/>: inside the box and,
    /// for a region a transform drew, inside its own rect once the point is taken back into its
    /// space, since a tilted region's box holds corners its drawing does not (#513).
    /// <paramref name="drawn"/> asks about a hit region's drawn box rather than its target.
    /// </summary>
    private bool Covers(object regions, int index, Rect box, Point point, bool drawn = false)
    {
        if (!box.Contains(point) || UnderAPanel(regions, index, point)) return false;
        var local = point;
        if (TransformedAt(regions, index) is { } region)
        {
            local = region.Inverse.Transform(point);
            if (!(drawn ? region.LocalDrawn : region.Local).Contains(local)) return false;
        }
        // An input shape of a drawing is pressed where its path is, by its fill rule: its box holds
        // its neighbours' corners (#674). Tested in the space the drawing was laid out in.
        return regions is not IReadOnlyList<HitRegion> hits || hits[index].Shape is not { } shape
            || shape.Contains(local);
    }

    /// <summary>
    /// Whether <paramref name="point"/> lands inside a panel the frame shows, on no pressable of it, with the hit
    /// region at <paramref name="hit"/> (an index into the frame's hit regions, or -1) painted before the panel or none:
    /// the pointer and a press there are the panel's, as the web's panel element takes them, and not the hint's, the
    /// list's or the page's under it (#989). A pressable of the panel, or one a later layer shows over it, is not covered.
    /// <paramref name="above"/> is where the regions that stand over the page begin, the panel's own fields, links, code
    /// surfaces and sheets among them: only those take the press and the pointer where it is covered. A panel in a panel
    /// covers what the outer one stands over and the outer one's own.
    /// </summary>
    private bool CoveredByPanel(int hit, Point point, out RegionMark above)
    {
        above = default;
        if (_lastFrame is not { } frame) return false;
        var covered = false;
        foreach (var layer in frame.PanelLayers)
        {
            if (hit >= layer.AfterHit || !layer.Contains(point)) continue;
            if (hit >= 0 && Encloses(layer.Panel, frame.HitRegions[hit].Element)) continue;
            // The layers are in the order they were laid, and each one's regions begin where the one before ended.
            above = layer.From;
            covered = true;
        }
        return covered;
    }

    /// <summary>
    /// Whether the <paramref name="index"/>th region of <paramref name="regions"/>, one of the frame's lists, was registered
    /// before a panel whose box holds <paramref name="point"/>: the panel stands over it, so a press, a
    /// gesture, a hover or the pointer there is the panel's and not that region's (#989, #2321), as
    /// <see cref="CoveredByPanel"/> decides for a hit region. Every lookup of a region under a point asks it through
    /// <see cref="Covers"/>, which is what keeps a canvas, a scroll, a drag surface, a table, a context target, a sortable
    /// item, a drop region and a hover region of the page from arming under a panel. A list the mark does not count, the
    /// hit regions, is left to <see cref="CoveredByPanel"/>.
    /// </summary>
    private bool UnderAPanel(object regions, int index, Point point)
    {
        if (_lastFrame is not { PanelLayers.Count: > 0 } frame) return false;
        foreach (var layer in frame.PanelLayers)
            if (layer.Contains(point) && index < Before(layer.From, frame, regions)) return true;
        return false;
    }

    /// <summary>How many regions of <paramref name="regions"/>, a list of <paramref name="frame"/>, were registered before
    /// <paramref name="mark"/>: none for a list the mark does not count.</summary>
    private static int Before(RegionMark mark, RealizeResult frame, object regions)
    {
        if (ReferenceEquals(regions, frame.CursorRegions)) return mark.Cursors;
        if (ReferenceEquals(regions, frame.TextRegions)) return mark.Texts;
        if (ReferenceEquals(regions, frame.LinkRegions)) return mark.Links;
        if (ReferenceEquals(regions, frame.CodeRegions)) return mark.Codes;
        if (ReferenceEquals(regions, frame.SheetRegions)) return mark.Sheets;
        if (ReferenceEquals(regions, frame.HoverRegions)) return mark.Hovers;
        if (ReferenceEquals(regions, frame.ScrollRegions)) return mark.Scrolls;
        if (ReferenceEquals(regions, frame.DragRegions)) return mark.Drags;
        if (ReferenceEquals(regions, frame.CanvasRegions)) return mark.Canvases;
        if (ReferenceEquals(regions, frame.TableRegions)) return mark.Tables;
        if (ReferenceEquals(regions, frame.ContextRegions)) return mark.Contexts;
        if (ReferenceEquals(regions, frame.DropRegions)) return mark.Drops;
        if (ReferenceEquals(regions, frame.PointerTargets)) return mark.Pointers;
        if (ReferenceEquals(regions, frame.SortRegions)) return mark.Sorts;
        // The hit regions are the one list the mark does not count: CoveredByPanel decides for them by their index.
        if (ReferenceEquals(regions, frame.HitRegions)) return 0;
        // Any other list escapes every panel: a kind added without its count, or a copy of a frame's list. A debug
        // build says so where it happens rather than letting a press on a panel reach what it stands over.
        Debug.Fail($"Covers was handed a {regions.GetType().Name} the panel's mark does not count (#2321).");
        return 0;
    }

    /// <summary>
    /// The surface whose list or note is what <paramref name="point"/> lands on, a control inside it included, or null:
    /// the topmost panel there is asked, unless the hit region at <paramref name="hit"/> (an index into the frame's hit
    /// regions, or -1) is a control a later layer shows over it.
    /// </summary>
    private Element? SurfaceExplaining(int hit, Point point)
    {
        if (_lastFrame is not { PanelLayers.Count: > 0 } frame) return null;
        for (var i = frame.PanelLayers.Count - 1; i >= 0; i--)
        {
            var layer = frame.PanelLayers[i];
            if (!layer.Contains(point)) continue;
            return hit >= layer.AfterHit && !Encloses(layer.Panel, frame.HitRegions[hit].Element) ? null : layer.Surface;
        }
        return null;
    }

    /// <summary>
    /// The pointer passing over the code with nothing pressed (web twin: lowerCodeSurface's
    /// pointermove): the surface it is over hears where it rests, for its hover to explain what is
    /// there, and a surface it left hears that it left. What is drawn over the code takes the pointer
    /// as it takes a press: a control or a field, and a surface's own options and notes, so a card being
    /// read stays open while the pointer is on it.
    /// </summary>
    private void HoverCode(Point point)
    {
        if (_lastFrame is null) return;
        var fields = _lastFrame.TextRegions;
        var hit = HitAt(_lastFrame.HitRegions, point);
        // On what a surface offers or explains, or on a control of it: still over that surface, whose model hears nothing.
        if (SurfaceExplaining(hit, point) is { } explaining)
        {
            LeaveCode(except: explaining);
            _hoveredCode = explaining;
            return;
        }
        var over = hit >= 0;
        for (var i = fields.Count - 1; i >= 0 && !over; i--)
            over = Covers(fields, i, fields[i].Visible ?? fields[i].Bounds, point);
        var surfaces = _lastFrame.CodeRegions;
        for (var i = surfaces.Count - 1; i >= 0 && !over; i--)
        {
            if (!Covers(surfaces, i, surfaces[i].Visible ?? surfaces[i].Bounds, point)) continue;
            LeaveCode(except: surfaces[i].Element);
            _hoveredCode = surfaces[i].Element;
            if (surfaces[i].Surface.Model.HandlePointer(PointerPhase.Hover,
                    ToLocal(surfaces, i, surfaces[i].Bounds, point), _pointerModifiers, 0))
                SurfaceChanged(surfaces[i].Surface.OnChanged);
            return;
        }
        LeaveCode(except: null);
    }

    /// <summary>Tells the code surface the pointer was over, unless it is <paramref name="except"/>, that
    /// the pointer left it.</summary>
    private void LeaveCode(Element? except)
    {
        if (_hoveredCode is not { } left || ReferenceEquals(left, except)) return;
        _hoveredCode = null;
        if (_lastFrame is null) return;
        foreach (var region in _lastFrame.CodeRegions)
        {
            if (!ReferenceEquals(region.Element, left)) continue;
            if (region.Surface.Model.HandlePointer(PointerPhase.Exit, Point.Zero, KeyModifiers.None, 0))
                SurfaceChanged(region.Surface.OnChanged);
            return;
        }
    }

    /// <summary>
    /// <paramref name="point"/>, on screen, in the own space of the <paramref name="index"/>th region
    /// of <paramref name="regions"/>, whose box on screen is <paramref name="bounds"/>: its offset from
    /// the region's corner, taken back through the transform that drew the region when one did. It is
    /// the only arithmetic a host does for a press on a surface: what the point MEANS (a caret, a line
    /// and a column, a cell, a canvas's coordinates) is the surface's, and the same on every host.
    /// Subtracting the box's corner alone was exact for a translation, and a field drawn twice as
    /// large put the caret at twice the column the press was on (#658).
    /// </summary>
    private Point ToLocal(object regions, int index, Rect bounds, Point point)
    {
        if (TransformedAt(regions, index) is not { } region) return new Point(point.X - bounds.X, point.Y - bounds.Y);
        var local = region.Inverse.Transform(point);
        return new Point(local.X - region.Local.X, local.Y - region.Local.Y);
    }

    /// <summary>
    /// The box on screen that <paramref name="rect"/>, in the own space of the <paramref name="index"/>th
    /// region of <paramref name="regions"/>, is drawn in: <see cref="ToLocal"/> the other way, for
    /// what the host places by a surface's content: the platform's candidate window by its caret, and
    /// the caret a scroll view reveals. The frame keeps the inverse, which every pointer move asks
    /// for, so the rare way out inverts it back.
    /// </summary>
    private Rect ToScreen(object regions, int index, Rect bounds, Rect rect)
    {
        var (laid, toScreen) = Laid(regions, index, bounds, rect);
        return toScreen is { } matrix ? matrix.TransformBounds(laid) : laid;
    }

    /// <summary>
    /// <paramref name="rect"/>, in the own space of the <paramref name="index"/>th region of
    /// <paramref name="regions"/> and measured from its corner, as it was laid out, with what takes it
    /// to the screen when a transform drew the region: the rect on screen, at the corner of the box
    /// <paramref name="bounds"/>, and nothing otherwise. What carries it on (to the screen, to a scroll
    /// view's space) moves its four corners, so a turn never widens it twice.
    /// </summary>
    private (Rect Rect, Matrix2D? ToScreen) Laid(object regions, int index, Rect bounds, Rect rect) =>
        TransformedAt(regions, index) is { } region && region.Inverse.Invert() is { } forward
            ? (rect with { X = region.Local.X + rect.X, Y = region.Local.Y + rect.Y }, forward)
            : (rect with { X = bounds.X + rect.X, Y = bounds.Y + rect.Y }, null);

    /// <summary>
    /// What turns a point back into the space of the <paramref name="index"/>th region of
    /// <paramref name="regions"/>, if a transform drew it. Looked up through an index built once per
    /// frame, and only for a frame that transformed something: scanned, the table cost every region
    /// test a pass over it, and a page sliding in, all of whose regions are transformed, made a
    /// pointer move quadratic.
    /// </summary>
    private TransformedRegion? TransformedAt(object regions, int index)
    {
        var frame = _lastFrame;
        if (frame is null || frame.TransformedRegions.Count == 0) return null;
        if (!ReferenceEquals(_transformedFor, frame))
        {
            _transformedAt ??= new Dictionary<(object, int), TransformedRegion>();
            _transformedAt.Clear();
            foreach (var region in frame.TransformedRegions)
                _transformedAt[(region.Regions, region.Index)] = region;
            _transformedFor = frame;
        }
        return _transformedAt!.TryGetValue((regions, index), out var found) ? found : null;
    }

    // The frame the index of its transformed regions was built for, and the index.
    private RealizeResult? _transformedFor;
    private Dictionary<(object, int), TransformedRegion>? _transformedAt;

    /// <summary>
    /// Whether the box the <paramref name="inner"/>th hit region is drawn in lies wholly inside the box
    /// the <paramref name="outer"/>th is drawn in, compared as they are drawn: a region a transform drew
    /// is taken by its own four corners, carried into the other's space, since the boxes around two
    /// turned rows nest while the rows lie side by side, and the narrower row's slop took the wider
    /// one's presses. A box with no area lies nowhere: a row its scroll view clipped away keeps a sliver
    /// of slop on screen and a drawn box of zero height on the viewport's edge, which lay "inside" the
    /// last row shown, and took its presses for a row nobody could see.
    /// </summary>
    private bool StandsInside(IReadOnlyList<HitRegion> regions, int inner, int outer)
    {
        var box = regions[inner].Drawn;
        if (box.Width <= 0 || box.Height <= 0) return false;
        var innerTurned = TransformedAt(regions, inner);
        var outerTurned = TransformedAt(regions, outer);
        // The boxes on screen are exact, their clips included, unless a turn tilts one of them: a
        // translation, a scale and a quarter turn keep a box a box. Compared by their own corners, a
        // moved child that runs past its card lost the clip that kept it inside on screen.
        if (!Tilted(innerTurned) && !Tilted(outerTurned))
            return Holds(regions[outer].Drawn, box.Left, box.Top, box.Right, box.Bottom);
        var within = outerTurned?.LocalDrawn ?? regions[outer].Drawn;

        var local = innerTurned?.LocalDrawn ?? box;
        var carry = innerTurned?.Inverse.Invert() ?? Matrix2D.Identity;
        if (outerTurned is { } turned) carry *= turned.Inverse;
        var a = carry.Transform(new Point(local.Left, local.Top));
        var b = carry.Transform(new Point(local.Right, local.Top));
        var c = carry.Transform(new Point(local.Left, local.Bottom));
        var d = carry.Transform(new Point(local.Right, local.Bottom));
        return Holds(within, a.X, a.Y, a.X, a.Y) && Holds(within, b.X, b.Y, b.X, b.Y)
            && Holds(within, c.X, c.Y, c.X, c.Y) && Holds(within, d.X, d.Y, d.X, d.Y);
    }

    /// <summary>Whether a turn or a shear drew <paramref name="region"/>, tilting its box: its box on
    /// screen then holds corners it does not. A translation, a scale and a quarter turn keep a box a box,
    /// and a region nothing transformed is its box.</summary>
    private static bool Tilted(TransformedRegion? region)
    {
        if (region is not { } turned) return false;
        var m = turned.Inverse;
        const float flat = 1e-4f;
        var straight = MathF.Abs(m.M12) < flat && MathF.Abs(m.M21) < flat;
        var quarter = MathF.Abs(m.M11) < flat && MathF.Abs(m.M22) < flat;
        return !straight && !quarter;
    }

    /// <summary>Whether <paramref name="box"/> holds the rect from (<paramref name="left"/>,
    /// <paramref name="top"/>) to (<paramref name="right"/>, <paramref name="bottom"/>), edges included,
    /// within the hundredth of a point a matrix and its inverse round to.</summary>
    private static bool Holds(Rect box, float left, float top, float right, float bottom) =>
        left >= box.Left - 0.01f && top >= box.Top - 0.01f && right <= box.Right + 0.01f
        && bottom <= box.Bottom + 0.01f;

    /// <summary>
    /// WHERE the keyboard focus is, as the id the frame's <see cref="FocusStop"/>s carry, which a
    /// position keeps for as long as it lives — null when nothing holds it. Read-only and public
    /// because the host is not the only thing that needs the answer: a platform accessibility bridge
    /// has to report the focused element, and any harness driving this window has to know where Tab
    /// left off.
    /// <para>
    /// A field being EDITED holds the focus as much as a button wearing the ring does — the caret
    /// is simply that field's own indicator, which is why the ring state is tracked separately.
    /// Tab's own "where am I" already merges the two; reporting only the ring's half told the
    /// outside world that a form being typed into had focus nowhere.
    /// </para>
    /// </summary>
    public int? FocusedId => _textAt?.Id ?? (_focusedId != 0 ? _focusedId : null);

    /// <summary>
    /// Spec S8 — a key press from the shell (desktop windows have a real keyboard): fires the LAST
    /// matching <see cref="Shortcut"/> of the current frame (the dialog on top wins the chord) and
    /// returns whether it was handled, so the shell can stop propagating it. Being on screen IS the
    /// subscription — an unmounted dialog's Esc simply is not in the frame any more. Escape waits for the
    /// code or sheet surface the keyboard is in while it would claim the key (#1181).
    /// <para>
    /// <paramref name="modifiers"/> carries <see cref="KeyModifiers.Command"/> for the PLATFORM's
    /// command key (⌘ on macOS, Ctrl elsewhere) — the shell resolves that, exactly like the browser
    /// twin, so one authored chord is right everywhere.
    /// </para>
    /// <para>
    /// <paramref name="unmodified"/> is the key with no modifier held, given where one changed the character
    /// <paramref name="key"/> names, as Option does on a Mac: a chord answers to the character typed and then
    /// to the key, so ⌥⌘C is C's though it types "ç", and a German Mac's ⌥⌘5 is the bracket's it types (#2629).
    /// </para>
    /// </summary>
    public bool KeyDown(string key, KeyModifiers modifiers = KeyModifiers.None, string? unmodified = null)
    {
        _keyModifiers = modifiers;
        // Escape ends a held drag as a cancel, before anything else hears the key (#1664).
        if (EscapeHold(key)) return true;
        // A carried item's keys are the carry's alone, before an app's chord (#1537).
        if (SortKey(key) || ZoneKey(key))
        {
            NeedsRender = true;
            return true;
        }

        // An app's own chord wins: ⌘K is the app's, and a control holding focus has no claim on it. Escape
        // waits for the surface the keyboard is in, while the surface has something of its own to close.
        if (BindingFor(key, modifiers, unmodified) is { } binding && !SurfaceTakesFirst(key, modifiers)) return Fire(binding);

        // The menu key or Shift+F10 asks the target around the focus for its menu (#1531).
        if (RequestByKeyboard(key, modifiers)) return true;

        if (ReachedTakes(key, modifiers, unmodified)) return true;

        // A SPREADSHEET under the selection speaks Excel: arrows move (⌘ jumps to the data edge,
        // ⇧ extends), Tab/Enter walk, Delete clears, ⌘C/⌘V are TSV through the platform clipboard.
        if (SheetTarget is { } sheetSurface)
        {
            if (SheetKey(sheetSurface, key, modifiers))
            {
                NeedsRender = true;
                return true;
            }
        }

        // A CODE surface under the caret takes the key through the shared keymap — the same
        // function the web half calls, so the two never drift on what ⌥← or ⇧Tab mean.
        if (CodeTarget is { } surface)
        {
            if (CodeKey(surface, key, modifiers, unmodified)) return true;
            // Escape LEAVES the editor rather than being swallowed: an editor that traps Escape is
            // an editor you cannot get out of without a mouse.
            if (key == "Escape") { EndEditing(); return true; }
        }

        // Then the keys every UI owes the user, whatever the app declared. Reaching a control
        // without a mouse and running it from the keyboard is not a nicety — for some people it is
        // the only way in, and it is also how anyone fills a form quickly.
        if (TextTarget is { } editing && EditKey(editing, key, modifiers)) return true;

        // An Adjustable under focus answers the arrows — the reason it exists. Resolved out of
        // THIS frame's stops by id: the node from the frame it was focused in is long gone. The step is the
        // web's, by role (AdjustableKeys): up was +1 for every role, so a vertical radio group or tab strip
        // stepped backwards here (#1873). Left to right, whatever the culture says, for the reason the
        // Navigable keys below give: Photon does not mirror its layout for 1.0 (#1569).
        if (modifiers == KeyModifiers.None && _focusedId != 0
            && (key is "ArrowLeft" or "ArrowRight" or "ArrowUp" or "ArrowDown")
            && _lastFrame?.FocusStops is { } stops)
        {
            for (var i = 0; i < stops.Count; i++)
            {
                if (stops[i].Id != _focusedId || stops[i].Adjustable is not { } adjustable) continue;
                adjustable.OnAdjust(AdjustableKeys.Step(key, adjustable.Role, TextDirection.LeftToRight)!.Value);
                NeedsRender = true;
                return true;
            }
        }

        // A two-dimensional COMPOSITE under focus answers the moves its keyboard declares: arrows
        // walk a cell, PgUp/PgDn a page, +Shift a section, Home/End the row's bounds. Resolved out of
        // THIS frame's stops by id, like the Adjustable above, and read from NavigableKeys — the
        // very table the web realizer reads, which is why that table moved to where both can.
        //
        // Nothing dispatched here at all before the rows laid out (#248): Navigable.OnMove was wired
        // on one target, so a calendar on Photon was a grid you could not walk. A key the grid does
        // not claim answers null and travels on, so Tab and Escape still belong to the page.
        //
        // LEFT TO RIGHT, whatever the culture says: Photon lays out left to right for 1.0 (the direction
        // is read and not yet mirrored), so ArrowRight points the way the next item is drawn, which is
        // what this table answers for that direction. The day Photon mirrors, it passes its own direction
        // here and nothing else moves; until then a culture that reads right to left must not turn the
        // keys of a layout that did not turn (#1569).
        if (modifiers is KeyModifiers.None or KeyModifiers.Shift
            && _focusedId != 0
            && NavigableKeys.Move(key, modifiers.HasFlag(KeyModifiers.Shift), TextDirection.LeftToRight) is { } move
            && _lastFrame?.FocusStops is { } gridStops)
        {
            for (var i = 0; i < gridStops.Count; i++)
            {
                if (gridStops[i].Id != _focusedId || gridStops[i].Grid is not { } grid) continue;
                grid.OnMove(move);
                NeedsRender = true;
                return true;
            }
        }

        // A table viewport under focus scrolls with the keys its scroll takes: the arrows, the pages
        // and the ends. Tab is never one of them, so the focus still moves on.
        if (_focusedId != 0 && _lastFrame?.FocusStops is { } tableStops)
        {
            for (var i = 0; i < tableStops.Count; i++)
            {
                if (tableStops[i].Id != _focusedId || tableStops[i].Table is not { } table) continue;
                if (!table.Scroll.Key(key, modifiers)) break;
                NeedsRender = true;
                return true;
            }
        }

        // A scroll view under focus, one nothing inside of which takes the keyboard (#2433), scrolls with the keys a
        // focused scroller takes on the web. Tab is never one of them, so the focus still moves on.
        if (_focusedId != 0 && _lastFrame?.FocusStops is { } scrollStops)
        {
            for (var i = 0; i < scrollStops.Count; i++)
            {
                if (scrollStops[i].Id != _focusedId || scrollStops[i].Scroller is not { } scroller) continue;
                if (!ScrollByKey(scroller, key, modifiers)) break;
                NeedsRender = true;
                return true;
            }
        }

        // Space on a sortable item, or inside one, picks it up for the keyboard (#1537), rather than pressing it.
        if (key is " " or "Space" && modifiers == KeyModifiers.None && (CarryByKeyboard() || CarryZoneByKeyboard()))
        {
            NeedsRender = true;
            return true;
        }

        switch (key)
        {
            case "Tab":
                return modifiers.HasFlag(KeyModifiers.Shift) ? FocusPrevious() : FocusNext();

            // Space is text where Tab arrived at a surface, as any character is, so it is left to TextInput.
            case " " or "Space" when ReachedSurface() is not null:
                return false;

            case "Enter" or " " or "Space" when modifiers == KeyModifiers.None:
                return ActivateFocused();

            case "Escape" when modifiers == KeyModifiers.None:
                if (Focused is null && _focusedId == 0) return false;
                ClearFocus();
                return true;

            // A blinking caret is a running animation: the frame clock has to keep turning for it,
            // and only while a field is actually being edited.

        }
        return false;
    }

    /// <summary>
    /// Whether the code or sheet surface the keyboard is in takes <paramref name="key"/> before a binding of
    /// it fires (#1181; TS twin: the text door's answer to <c>TAKES_KEY_FIRST</c>, which shortcuts.ts asks the
    /// focus): Escape, while the surface would claim it, so a dialog stays open over an open completion list
    /// or a cell being edited, as Flutter dismisses a route only for an Escape nothing under the focus took.
    /// <see cref="KeyDown"/>'s sheet or code branch then takes the key.
    /// </summary>
    private bool SurfaceTakesFirst(string key, KeyModifiers modifiers)
    {
        if (key != KeyChord.Escape.Key || modifiers != KeyChord.Escape.Modifiers) return false;
        if (SheetTarget is { } sheet) return sheet.Model.ClaimsEscape(KeyboardConvention);
        return CodeTarget is { } code && code.Model.ClaimsEscape(KeyboardConvention);
    }

    /// <summary>Runs a binding's action and asks for the frame that shows it.</summary>
    private bool Fire(ShortcutBinding binding)
    {
        binding.OnPressed();
        NeedsRender = true;
        return true;
    }

    /// <summary>The binding of THIS frame that answers a press: to the character it types, and then to the key it stands
    /// on, where ⌥ made that another (#2629).</summary>
    private ShortcutBinding? BindingFor(string key, KeyModifiers modifiers, string? unmodified) =>
        BindingFor(key, modifiers) ?? (unmodified is null ? null : BindingFor(unmodified, modifiers));

    /// <summary>The binding of THIS frame that answers a chord: the last one declared (the dialog on
    /// top wins), skipping a focus-scoped one whose subtree does not hold the focus and one that belongs to the
    /// other keyboard tradition.</summary>
    private ShortcutBinding? BindingFor(string key, KeyModifiers modifiers)
    {
        var bindings = _lastFrame?.Shortcuts;
        if (bindings is null) return null;
        for (var i = bindings.Count - 1; i >= 0; i--)
        {
            var chord = bindings[i].Chord;
            if (chord.Modifiers != modifiers) continue;
            if (!string.Equals(chord.Key, key, StringComparison.OrdinalIgnoreCase)) continue;
            if (bindings[i].Convention is { } convention && convention != KeyboardConvention) continue;
            if (bindings[i].Scope is { } scope && !FocusIsWithin(scope)) continue;
            return bindings[i];
        }
        return null;
    }

    /// <summary>
    /// Whether the platform's back has anything to do on this frame: an Escape the frame binds, which
    /// is every open dialog, sheet, drawer, menu and picker, and a <c>ListDetail</c> showing its detail
    /// on a phone. An edit is not one of them (see <see cref="Back"/>).
    /// <para>
    /// A shell reads it after each frame because Android asks UP FRONT. Its predictive back plays
    /// the "leave the app" animation while the gesture is still under the finger, so an app takes
    /// back by registering for it before the gesture starts, and only while it has somewhere to go.
    /// False leaves back to the system, which leaves the app.
    /// </para>
    /// </summary>
    public bool CanGoBack => BindingFor(KeyChord.Escape.Key, KeyChord.Escape.Modifiers) is not null;

    /// <summary>
    /// The platform's back, Android's gesture and button: the layer on top (a dialog, a sheet, a
    /// drawer, a menu, a phone's detail pane) closes, through the Escape it already declares, because
    /// every layer back should close already answers to it. A field inside a dialog leaves with the
    /// dialog: back fires the binding itself, where <see cref="KeyDown"/> lets a code or sheet surface with
    /// something of its own to close take Escape first (#1181).
    /// <para>
    /// Unlike <see cref="KeyDown"/>, neither an edit nor a focus ring takes it, as a focused
    /// <c>TextField</c> never holds Flutter's back and an <c>EditText</c> never holds Android's. On a
    /// phone the soft keyboard has already spent the first back going down, keeping the caret; a
    /// second back spent on the caret, or on a ring, would be a press the person saw nothing useful
    /// come of. With nothing open, back is the system's, and it leaves the app with the field still
    /// focused. Answers whether anything took it.
    /// </para>
    /// </summary>
    public bool Back() => BindingFor(KeyChord.Escape.Key, KeyChord.Escape.Modifiers) is { } binding && Fire(binding);

    /// <summary>
    /// Takes the tree down: every component that mounted is told it left, the root among them.
    /// What a shell calls when the surface this host drew for is
    /// gone for good, so that what the tree subscribed to (a clock, the network, the links the app
    /// is opened with) stops calling into components nobody will draw again. Idempotent.
    /// <para>
    /// A phone ends an activity and keeps the process: without this the tree of every activity the
    /// process ever had stayed subscribed to the process's services, and each heard every event
    /// the live one did.
    /// </para>
    /// </summary>
    public void Unmount()
    {
        _owner.UnmountAll();
        _heroes.Clear();
    }
}
