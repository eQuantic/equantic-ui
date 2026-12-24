using System.Diagnostics;
using System.Runtime.InteropServices;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Engine;
using eQuantic.UI.Native.Engine.Metal;
using eQuantic.UI.Native.Shell.Apple;
using eQuantic.UI.Primitives;
using static eQuantic.UI.Native.Shell.Apple.ObjC;
using static eQuantic.UI.Native.Shell.MacOS.AppKit;

namespace eQuantic.UI.Native.Shell.MacOS;

/// <summary>
/// The FIRST real Photon window (W5 milestone 1): an NSWindow whose content view hosts a
/// CAMetalLayer; every frame the PhotonHost realizes the write-once tree into a display list and
/// the Metal backend encodes it STRAIGHT into the layer's drawable (BGRA8_sRGB pipeline). OS input
/// (mouse down/up/move/drag, scroll) routes into the host's ordinary pointer pipeline — press
/// visuals, hover diffs, drag-to-dismiss and anchored menus all behave exactly like the tests.
/// Layout/input stay in dp; <see cref="PhotonHost.RenderScale"/> rasters at backingScaleFactor
/// (retina). The loop is cooperative: it blocks on the next OS event while idle and free-runs on
/// the frame clock only while motion is active.
/// v1 fences: fixed window size (PhotonHost dimensions are immutable — resize lands with the host
/// viewport work), keyboard/IME (W4/M4), per-process ObjC lifetimes (the documented spike leak),
/// arm64-only msgSend bindings.
/// </summary>
public sealed partial class PhotonWindow : MacPointerHold.ISystem
{
    private const ulong StyleTitled = 1;
    private const ulong StyleClosable = 2;
    private const ulong StyleMiniaturizable = 4;
    private const ulong StyleResizable = 8;
    /// <summary>The content view extends UNDER the title bar — the whole window is the app's.</summary>
    private const ulong StyleFullSizeContentView = 1UL << 15;
    private const ulong BackingBuffered = 2;

    /// <summary>How tall the strip the window controls sit in is. Reported as a top safe-area inset
    /// under <see cref="WindowChrome.Unified"/>, so an app insets its own toolbar the same way it
    /// insets under a phone's notch.</summary>
    private const float TitleBarHeight = 28;

    /// <summary>How far the traffic lights reach into the strip from the start: three 12pt buttons,
    /// two 8pt gaps, the 12pt margin before and a matching one after — the corner a title-bar
    /// toolbar keeps clear of, reported through <see cref="PhotonHost.WindowControlsInsets"/>.</summary>
    private const float TrafficLightsWidth = 74;

    /// <summary>A Control-click asked for a menu and was answered: its release is the menu's, and presses nothing.</summary>
    private bool _contextClickHeld;
    private const ulong EventTypeLeftMouseDown = 1;
    private const ulong EventTypeLeftMouseUp = 2;
    private const ulong EventTypeRightMouseDown = 3;
    private const ulong EventTypeMouseMoved = 5;
    private const ulong EventTypeLeftMouseDragged = 6;
    private const ulong EventTypeMouseExited = 9;
    private const ulong EventTypeFlagsChanged = 12;
    private const ulong EventTypeScrollWheel = 22;

    // NSTrackingArea options — the crossing events, live while the window is key, with AppKit
    // keeping the rect glued to the view's visible rect so resizes need no re-install.
    private const ulong TrackingMouseEnteredAndExited = 0x01;
    private const ulong TrackingActiveInKeyWindow = 0x20;
    private const ulong TrackingInVisibleRect = 0x200;

    private readonly string _title;
    private readonly float _width;
    private readonly float _height;
    private float _currentWidth;
    private float _currentHeight;

    // Where the pointer last moved inside the content view, and the cursor shown there: a frame that changes
    // what is under a resting pointer (a link ⌘ shows over a name, #1084) shows its cursor without a move.
    private (float X, float Y)? _pointerAt;
    private CursorShape _cursorShown;

    /// <summary>The pointer a drag holds while the host says so (#1664), the window being its system.</summary>
    private readonly MacPointerHold _hold;

    public PhotonWindow(string title, float width = 800, float height = 600,
        WindowChrome chrome = WindowChrome.Standard, bool resizable = true,
        float minWidth = 0, float minHeight = 0, bool smoothScroll = true)
    {
        _hold = new MacPointerHold(this);
        _title = title;
        _width = width;
        _height = height;
        _currentWidth = width;
        _currentHeight = height;
        _chrome = chrome;
        _resizable = resizable;
        _minWidth = minWidth > 0 ? minWidth : 320;
        _minHeight = minHeight > 0 ? minHeight : 240;
        _smoothScroll = smoothScroll;
    }

    private readonly WindowChrome _chrome;
    private readonly bool _resizable;
    private readonly float _minWidth;
    private readonly float _minHeight;
    private readonly bool _smoothScroll;

    /// <summary>Where the window reports the app's lifecycle: the application active or not, hidden or not, the window
    /// miniaturized, occluded or closed, as <see cref="MacWindowLifecycle"/> reads them (#1566). Null reports nothing.</summary>
    public AppLifecycleRelay? Lifecycle { get; set; }

    /// <summary>Frames actually presented — the self-test's exit evidence.</summary>
    public int FramesPresented { get; private set; }

    /// <summary>
    /// How the window reads what the person told the system: when it opens, and again whenever macOS announces a change
    /// (#1382). <see cref="MacSystemSettings.Read"/>; a test replaces it, since no process can switch Increase Contrast or
    /// Reduce Motion.
    /// </summary>
    internal Func<SystemSettings> ReadSettings { get; set; } = MacSystemSettings.Read;

    /// <summary>The settings the window's frame draws at, for a test that drives the system's (#1382); null before the
    /// window opens. Read on the main thread, the window's.</summary>
    internal SystemSettings? Settings => _host?.Settings;

    private PhotonHost? _host;

    /// <summary>
    /// Opens the window and runs the event/render loop until the window closes (or
    /// <paramref name="maxFrames"/> presents, when positive — the self-test mode).
    /// </summary>
    /// <param name="root">The tree the window draws.</param>
    /// <param name="theme">The theme its tokens resolve with.</param>
    /// <param name="mode">The mode the app fixed, or null to follow the system's light or dark while the window is open.
    /// Increase Contrast and Reduce Motion are followed either way.</param>
    /// <param name="maxFrames">When positive, the frames presented before the window closes itself (the self-test).</param>
    /// <param name="themeController">The app's hand on the light/dark switch, if any.</param>
    /// <param name="cultureController">The app's hand on the culture, if any.</param>
    /// <param name="boundary">The window's error boundary.</param>
    public void Run(VisualNode root, IAppTheme theme, ThemeMode? mode, int maxFrames = 0,
        eQuantic.UI.Native.Hosting.PhotonThemeController? themeController = null,
        eQuantic.UI.Native.Hosting.PhotonCultureController? cultureController = null,
        ComponentBoundary? boundary = null)
    {
        LoadFrameworks();
        using var backend = new MetalBackend();

        // NSApplication — a regular, activatable app (no bundle needed for the dev shell).
        var app = Send(objc_getClass("NSApplication"), Sel("sharedApplication"));
        SendVoid(app, Sel("setActivationPolicy:"), 0ul);
        SendVoid(app, Sel("finishLaunching"));

        // NSWindow + CAMetalLayer content.
        var styleMask = StyleTitled | StyleClosable | StyleMiniaturizable
            | (_resizable ? StyleResizable : 0)
            | (_chrome == WindowChrome.Unified ? StyleFullSizeContentView : 0);

        var window = Send(Send(objc_getClass("NSWindow"), Sel("alloc")),
            Sel("initWithContentRect:styleMask:backing:defer:"),
            new CGRect(0, 0, _width, _height), styleMask, BackingBuffered, false);
        SendVoid(window, Sel("setTitle:"), NSString(_title));

        // Unified: the bar stops being drawn and stops being a strip the content sits below — what
        // stays is the three controls, floating over the app's own top edge.
        if (_chrome == WindowChrome.Unified)
        {
            SendVoid(window, Sel("setTitlebarAppearsTransparent:"), true);
            SendVoid(window, Sel("setTitleVisibility:"), 1ul); // NSWindowTitleHidden
        }
        SendVoid(window, Sel("setReleasedWhenClosed:"), false);
        SendVoid(window, Sel("setAcceptsMouseMovedEvents:"), true);
        SendVoid(window, Sel("setContentMinSize:"), new CGSize(_minWidth, _minHeight));
        SendVoid(window, Sel("center"));

        var scale = (float)SendDouble(window, Sel("backingScaleFactor"));
        if (scale <= 0) scale = 1;

        var layer = Send(objc_getClass("CAMetalLayer"), Sel("layer"));
        SendVoid(layer, Sel("setDevice:"), backend.DeviceHandle);
        SendVoid(layer, Sel("setPixelFormat:"), MetalBackend.PixelFormatBgra8Unorm);
        SendVoid(layer, Sel("setFramebufferOnly:"), true);
        // The frame and the layer's size change in ONE transaction — see MetalCommandList.Submit.
        SendVoid(layer, Sel("setPresentsWithTransaction:"), true);
        // …and until the new frame lands, the old one stays ANCHORED at the top-left instead of
        // being scaled to fill: a window growing shows background at the new edge, never a
        // stretched copy of what was there before.
        SendVoid(layer, Sel("setContentsGravity:"), NSString("topLeft"));
        SendVoid(layer, Sel("setContentsScale:"), (double)scale);
        SendVoid(layer, Sel("setDrawableSize:"), new CGSize(_width * scale, _height * scale));
        // OUR content view: the one place AppKit reports a live resize to (see PhotonContentView).
        var viewClass = PhotonContentView.Register();
        var contentView = Send(Send(viewClass, Sel("alloc")), Sel("init"));
        SendVoid(window, Sel("setContentView:"), contentView);
        SendVoid(contentView, Sel("setWantsLayer:"), true);
        SendVoid(contentView, Sel("setLayer:"), layer);

        // Crossing the window edge is the one pointer move AppKit never delivers — without a
        // tracking area there is no MouseExited event, and the last hovered box keeps its Hover
        // diff forever. InVisibleRect ignores the rect and tracks the view's own bounds; the
        // event reaches Route() through the same pump as every other pointer event.
        var trackingArea = Send(Send(objc_getClass("NSTrackingArea"), Sel("alloc")),
            Sel("initWithRect:options:owner:userInfo:"), default(CGRect),
            TrackingMouseEnteredAndExited | TrackingActiveInKeyWindow | TrackingInVisibleRect,
            contentView, IntPtr.Zero);
        SendVoid(contentView, Sel("addTrackingArea:"), trackingArea);

        SendVoid(window, Sel("makeKeyAndOrderFront:"), IntPtr.Zero);
        SendVoid(app, Sel("activateIgnoringOtherApps:"), true);
        // Saying YES to acceptsFirstResponder only makes the view ELIGIBLE; someone still has to
        // hand it the keyboard. Without this the window opens deaf.
        SendVoid(window, Sel("makeFirstResponder:"), contentView);

        // Observed from the moment the window is ordered front, and let go with the run. The app says nothing until
        // the window has appeared in view, and the window's close ends it.
        using var lifecycle = Lifecycle is { } relay ? new MacLifecycleObserver(new MacWindowLifecycle(relay), app, window) : null;

        // W4: CoreText serves BOTH measuring (layout breaks) and rasterizing (A8 coverage) —
        // real glyphs in the window, breaks identical by construction.
        var textService = new CoreTextService();
        // ONE builder for the loop's lifetime: Reset keeps every buffer's capacity, so a steady
        // 120 Hz stops growing fresh lists per frame.
        var frameBuilder = new DisplayListBuilder();
        // What the person told the system (#499), with the mode the frame draws in laid over it: the
        // system's, or the one the app fixed. Every token resolves with the contrast (#340), a transition
        // under Reduce Motion draws its target at once, and a component reads it from its context.
        var read = ReadSettings;
        var system = read();
        var settings = mode is { } fixedMode ? system with { Mode = fixedMode } : system;
        // Beside the shell's other [photon] lines: the settings the first frame draws at, which the check of
        // #499 reads from a real launch (a constant written in their place would print the same line every time).
        Console.WriteLine($"[photon] settings at start: {settings}");
        var host = _host = new PhotonHost(root, theme, settings, _width, _height, textService, boundary: boundary)
        {
            // Production owns its frames: nothing retains a RealizeResult past the next render,
            // so each replaced tree feeds the next (LayoutNodePool).
            RecycleFrames = true,
            RenderScale = scale,
            // A Mac is driven by a POINTER: the controls tighten, exactly as every native desktop
            // app's do. The same tree on a phone stays comfortable, and no page chose either.
            Density = Density.Compact,
            SmoothScroll = _smoothScroll,
            Clipboard = new MacClipboard(),
            // Whatever the system kept for itself is a safe area, exactly as a phone's notch is.
            SafeAreaInsets = _chrome == WindowChrome.Unified
                ? new EdgeInsets(0, TitleBarHeight, 0, 0)
                : default,
            // And WHERE in that strip the controls sit — the traffic lights' corner at the START,
            // as wide as the three of them and the margin the handoff leaves after them. A toolbar
            // that is the title bar asks for SafeEdges.WindowControls and keeps clear of it; on
            // Windows the same node keeps clear of the caption buttons at the END.
            WindowControlsInsets = _chrome == WindowChrome.Unified
                ? new EdgeInsets(TrafficLightsWidth, TitleBarHeight, 0, 0)
                : default,
            // W4b: the Metal textured pipeline is live — REAL glyphs on screen.
            TextRasterizer = textService,
            ImageLoader = new CoreGraphicsImageLoader(),
            IconRasterizer = new CoreGraphicsIconRasterizer(),
        };

        // Another app in front has the keyboard, and no field here answers that it has the focus until it is back (#1900).
        using var keyboard = Lifecycle is { } followed ? host.FollowKeyboard(followed) : null;

        // What lays each later read of the system over the host (#1382): the members the system changed, and the mode
        // only while the app chose none.
        var follower = new SystemSettingsFollower(host, system, chosen: mode);

        // The app's hand on the light/dark switch, attached now that the host exists: flipping
        // the mode re-realizes the SAME tree against the other palette on the next frame.
        themeController?.Attach(follower.Choose);
        // The culture hand's repaint: the statics are already the controller's job — the window
        // only lends the hand that makes a switch visible on the next frame.
        cultureController?.Attach(host.Invalidate);

        // Reads the system again when macOS announces a change, and hands the read to the follower. The line exists only
        // when a change reached the host: it is what the person's check at System Settings reads. A component that shows
        // the mode reads it from the frame. The controller is not told: what it is given is the app's choice, and the
        // system's mode handed to it would stop the window following the system (#2613).
        void FollowSystem(string announced)
        {
            var before = host.Settings;
            follower.Follow(read());
            var now = host.Settings;
            if (now == before) return;
            Console.WriteLine($"[photon] the system's settings reached the host ({announced}): {now}");
        }

        // Followed from here until the run ends: a window that is closed follows nothing.
        using var settingsObserver = new MacSettingsObserver(FollowSystem);

        var clock = Stopwatch.StartNew();

        // Draw one frame, wherever we are called from.
        void Present()
        {
            var drawable = Send(layer, Sel("nextDrawable"));
            if (drawable == IntPtr.Zero) return;
            frameBuilder.Reset();
            var builder = frameBuilder;
            host.RenderFrame(builder, (float)clock.Elapsed.TotalMilliseconds);
            if (_pointerAt is { } resting) ShowCursor(host, resting.X, resting.Y);
            // What a live region just said, if anything. DRAINED every frame rather than polled by
            // the accessibility tree: an announcement is an event, and the tree is asked at
            // VoiceOver's moments rather than the content's. The host has already decided whether
            // there is anything to say — this loop pays one empty-list check when there is not.
            PhotonAnnouncements.Post(window, host.TakeAnnouncements());
            // Where the keyboard went, if it moved: an event too, told once the frame that moved it drew.
            PhotonAccessibility.FocusMoved(contentView);
            backend.RenderToDrawable(builder.Build(), Send(drawable, Sel("texture")),
                MetalBackend.PixelFormatBgra8Unorm, drawable);
            FramesPresented++;
        }

        // Called by AppKit ON EVERY STEP of a resize drag, from inside its own loop.
        void OnLiveResize(float w, float h)
        {
            if (w <= 0 || h <= 0) return;
            _currentWidth = w;
            _currentHeight = h;
            SendVoid(layer, Sel("setDrawableSize:"), new CGSize(w * scale, h * scale));
            host.Resize(w, h);
            Present();
        }

        PhotonContentView.OnResized = OnLiveResize;
        PhotonContentView.OnKey = (key, modifiers, typed) =>
        {
            // The named key first — Tab, Enter, Backspace, a chord the app declared. Only what
            // nothing claimed becomes text, so Space runs the focused button instead of typing one
            // into whatever field was last touched.
            var handled = host.KeyDown(key, modifiers);
            // Escape ends a held drag (#1664).
            if (_hold.Holding) SyncHold(host, _hold.At.X, _hold.At.Y);
            if (!handled && typed.Length > 0) handled = host.TextInput(typed);
            // Drawn straight away rather than left to the next tick: a caret that appears a frame
            // after the click, or a character that shows up late, both read as a slow app.
            if (handled) Present();
            return handled;
        };
        // While a field holds the caret and nothing is composed, a sheet hears the key first: only its name, so
        // a key the sheet leaves goes on to the input context, which composes it (#984).
        PhotonContentView.OnKeyBeforeText = (key, modifiers) =>
        {
            var handled = host.KeyBeforeText(key, modifiers);
            if (handled) Present();
            return handled;
        };
        // The IME doors: while a field holds the caret the input context interprets keys, and
        // what it decides comes back through these — composed text, the composition in flight,
        // the ranges it asks about, and the caret rect its candidate window anchors to.
        PhotonContentView.HasTextFocus = () => host.HasTextFocus;
        PhotonContentView.OnInsertText = text => { if (host.CommitText(text)) Present(); };
        PhotonContentView.OnMarkedText = text => { if (host.SetMarkedText(text)) Present(); };
        PhotonContentView.HasMarked = () => host.HasMarkedText;
        PhotonContentView.SelectedRangeSource = () => host.SelectionRange;
        PhotonContentView.MarkedRangeSource = () => host.MarkedRange;
        PhotonContentView.CaretRectSource = () =>
            host.CaretRect() is { } rect ? (rect.X, rect.Y, rect.Width, rect.Height) : null;

        PhotonAccessibility.Source = host.Semantics;
        PhotonAccessibility.FocusedId = () => host.FocusedId;
        PhotonAccessibility.OnActivate = id =>
        {
            var handled = host.Activate(id);
            // Same rule as a key press: the pressed state paints NOW, not at the next tick.
            if (handled) Present();
            return handled;
        };
        PhotonAccessibility.OnAdjust = (id, direction) =>
        {
            var handled = host.Adjust(id, direction);
            if (handled) Present();
            return handled;
        };

        // A LIVE RESIZE never returns to the loop below: AppKit runs its own, inside sendEvent:,
        // until the button comes up. The window keeps growing and the last frame is stretched to
        // fit it — which is exactly what a resize looked like, snapping into place only on release.
        // A run-loop OBSERVER is called from inside whatever loop is running, so the frame is drawn
        // there: it re-measures against the new size and the content follows the edge.
        void FollowTheWindow()
        {
            var live = SendRect(contentView, Sel("bounds"));
            if (live.Width <= 0 || live.Height <= 0) return;
            if ((float)live.Width != _currentWidth || (float)live.Height != _currentHeight)
            {
                _currentWidth = (float)live.Width;
                _currentHeight = (float)live.Height;
                SendVoid(layer, Sel("setDrawableSize:"), new CGSize(_currentWidth * scale, _currentHeight * scale));
                host.Resize(_currentWidth, _currentHeight);
            }
            // A due frame is the caret's next blink transition — two a second, not every vsync.
            if (host.WantsFrame((float)clock.Elapsed.TotalMilliseconds)) Present();
        }

        // A TIMER in the common modes, because that is what still fires while AppKit is tracking a
        // drag. An observer only runs when the loop it is attached to reaches one of its phases,
        // and a resize never gives it one; a common-modes timer is scheduled by the loop that IS
        // running, whichever that happens to be. 120 Hz so it is never the thing you are waiting
        // for — it does nothing at all unless the window changed or a frame is due.
        AppKit.TimerCallback onTick = (_, _) => FollowTheWindow();
        var tickHandle = GCHandle.Alloc(onTick);
        var commonModes = AppKit.CFStringCreateWithCString(IntPtr.Zero, AppKit.CommonModes, 0x08000100 /* UTF8 */);
        var timer = AppKit.CFRunLoopTimerCreate(IntPtr.Zero, AppKit.CFAbsoluteTimeGetCurrent(),
            1.0 / 120.0, 0, 0, Marshal.GetFunctionPointerForDelegate(onTick), IntPtr.Zero);
        AppKit.CFRunLoopAddTimer(AppKit.CFRunLoopGetCurrent(), timer, commonModes);
        // COMMON modes, not the default one. The moment a button goes down, AppKit switches to
        // NSEventTrackingRunLoopMode and delivers the drag and the mouse-UP there. Asking only for
        // the default mode means the up never arrives: the press is begun and never completed, so
        // a control lights up and answers nothing. A synthetic click that never moves works — every
        // human click moves a pixel — which is exactly how this survived a self-test.
        // The same mode is why a live resize showed a stretched frame until the button was let go:
        // the resize's own events were invisible too, so nothing re-rendered until tracking ended.
        var runLoopMode = NSString("kCFRunLoopDefaultMode");
        var nsDate = objc_getClass("NSDate");
        var distantPast = Send(nsDate, Sel("distantPast"));

        while (true)
        {
            // Each turn of the loop in a pool of its own. AppKit's own loop drains one per event, and this
            // loop is the shell's: without one, whatever a turn autoreleased lived for as long as the
            // process did. Measured with OBJC_DEBUG_MISSING_POOLS on the desktop sample, every frame left
            // its drawable, its command buffer, its render pass descriptor and the GPU's render context
            // behind, one of each per frame, 482 of each after 480 frames, and the events read here with
            // them. With the pool none is left, and scripts/check-frame-pools.sh fails the samples job the
            // day one is again (#1506). Drained on every way out of the turn, a break included.
            using var pool = AutoreleasePool.Push();

            // Drain pending OS events; while idle (no motion, nothing dirty) block briefly on the
            // next event instead of spinning.
            // Self-test presents EVERY cycle (a static tree renders on demand only and would
            // otherwise idle forever short of maxFrames).
            var forced = maxFrames > 0;
            var idle = !host.WantsFrame((float)clock.Elapsed.TotalMilliseconds) && !forced;
            var until = idle ? Send(nsDate, Sel("dateWithTimeIntervalSinceNow:"), 0.05) : distantPast;
            while (true)
            {
                var e = Send(app, Sel("nextEventMatchingMask:untilDate:inMode:dequeue:"),
                    ulong.MaxValue, until, runLoopMode, true);
                if (e == IntPtr.Zero) break;
                Route(e, host);
                SendVoid(app, Sel("sendEvent:"), e);
                until = distantPast; // only the first wait blocks
            }

            // The window is gone: closed, and not merely out of sight. A window is not VISIBLE while its application is
            // hidden (Command-H) or while it is miniaturized to the Dock, and the loop ended there, taking the process
            // with it, until a real window was driven through each for the lifecycle (#1566).
            if (!SendBool(window, Sel("isVisible")) && !SendBool(app, Sel("isHidden"))
                && !SendBool(window, Sel("isMiniaturized"))) break;

            // W5 resize: poll the content size each cycle (no ObjC delegate class needed) — on a
            // change, resize the drawable and the HOST (state survives; layout adopts next frame).
            var content = SendRect(contentView, Sel("bounds"));
            var newW = (float)content.Width;
            var newH = (float)content.Height;
            if (newW > 0 && newH > 0 && (newW != _currentWidth || newH != _currentHeight))
            {
                _currentWidth = newW;
                _currentHeight = newH;
                SendVoid(layer, Sel("setDrawableSize:"), new CGSize(newW * scale, newH * scale));
                host.Resize(newW, newH);
            }

            if (forced || host.WantsFrame((float)clock.Elapsed.TotalMilliseconds)) Present();

            if (maxFrames > 0 && FramesPresented >= maxFrames)
            {
                // The AX probe, through the REAL dispatch: what VoiceOver would receive if it asked
                // this window right now. Self-test evidence, printed beside FramesPresented.
                var axChildren = Send(contentView, Sel("accessibilityChildren"));
                var axCount = axChildren != IntPtr.Zero ? SendULong(axChildren, Sel("count")) : 0;
                var axFirst = axCount > 0 ? Send(axChildren, Sel("firstObject")) : IntPtr.Zero;
                var axSample = axFirst != IntPtr.Zero
                    ? $" — first: {FromNSString(Send(axFirst, Sel("accessibilityRole")))} \"{FromNSString(Send(axFirst, Sel("accessibilityLabel")))}\""
                    : "";
                Console.WriteLine($"[photon] accessibility elements: {axCount}{axSample}");
                ProbeIme(contentView, host, (float)clock.Elapsed.TotalMilliseconds);
                SendVoid(window, Sel("close"));
                break;
            }
        }
    }

    /// <summary>
    /// Self-test evidence for the IME plumbing, through the REAL registered selectors: focus the
    /// first field (when the page has one), send <c>setMarkedText:</c> and <c>insertText:</c> to
    /// the view the way the input context would, and report what the field ended up holding. This
    /// proves the protocol methods are registered with the right encodings and route to the host —
    /// only human fingers can prove the system INVOKES them.
    /// </summary>
    private static void ProbeIme(IntPtr contentView, PhotonHost host, float timeMs)
    {
        var frame = host.LastFrame;
        if (frame is null || frame.TextRegions.Count == 0)
        {
            // No field on this page: open the ⌘K search the way the keyboard would, and let the
            // next frames realize the palette and adopt its autofocus.
            host.KeyDown("k", Primitives.KeyModifiers.Command);
            host.RenderFrame(new DisplayListBuilder(), timeMs + 16);
            host.RenderFrame(new DisplayListBuilder(), timeMs + 32);
            frame = host.LastFrame;
        }
        if (frame is null || frame.TextRegions.Count == 0)
        {
            Console.WriteLine("[photon] ime probe: no text field reachable");
            return;
        }
        if (!host.HasTextFocus)
        {
            var field = frame.TextRegions[0].Bounds;
            host.PressDown(field.Center.X, field.Center.Y);
            host.PressUp(field.Center.X, field.Center.Y);
        }

        SendVoid(contentView, Sel("setMarkedText:selectedRange:replacementRange:"),
            NSString("´"), new NSRange(0, 1), NSRange.NotFound);
        var marked = host.MarkedText;
        SendVoid(contentView, Sel("insertText:replacementRange:"), NSString("á"), NSRange.NotFound);
        var committed = host.HasMarkedText ? "still marked!" : "committed";
        Console.WriteLine($"[photon] ime probe: marked '{marked}' → {committed}");
    }

    /// <summary>Shows the cursor the host answers where the pointer rests, when it is not the one shown.</summary>
    private void ShowCursor(PhotonHost host, float x, float y)
    {
        var shape = host.CursorAt(x, y);
        if (shape == _cursorShown) return;
        _cursorShown = shape;
        Cursors.Apply(shape);
    }

    /// <summary>
    /// Holds the pointer while the host says so, and lets it go when it no longer does (#1664), with the pointer at
    /// (<paramref name="x"/>, <paramref name="y"/>): where a hold begins. When a hold ends, the cursor shows again
    /// where it began, with the shape the host answers there.
    /// </summary>
    private void SyncHold(PhotonHost host, float x, float y)
    {
        if (host.HoldsPointer && !_hold.Holding)
        {
            _hold.Begin(x, y);
        }
        else if (!host.HoldsPointer && _hold.Holding)
        {
            _hold.End();
            if (_pointerAt is { } at) Cursors.Apply(_cursorShown = host.CursorAt(at.X, at.Y));
        }
    }

    void MacPointerHold.ISystem.Detach()
    {
        CGAssociateMouseAndMouseCursorPosition(0);
        // The delta the system gathered before the detach is the last event's, already delivered: read and dropped,
        // so the first held event does not count it again.
        CGGetLastMouseDelta(out _, out _);
        SendVoid(AppKit.Class("NSCursor"), Sel("hide"));
    }

    void MacPointerHold.ISystem.Attach()
    {
        CGAssociateMouseAndMouseCursorPosition(1);
        SendVoid(AppKit.Class("NSCursor"), Sel("unhide"));
    }

    /// <summary>Connects the cursor to the mouse (1) or detaches it (0) while the app is in front: detached, the
    /// cursor stands still and the mouse's events still carry their deltas.</summary>
    [LibraryImport("/System/Library/Frameworks/CoreGraphics.framework/CoreGraphics")]
    private static partial int CGAssociateMouseAndMouseCursorPosition(int connected);

    /// <summary>The mouse's travel since the last mouse event, which reading resets.</summary>
    [LibraryImport("/System/Library/Frameworks/CoreGraphics.framework/CoreGraphics")]
    private static partial void CGGetLastMouseDelta(out int deltaX, out int deltaY);

    /// <summary>OS event → the host's pointer pipeline. AppKit is bottom-left; the UI is top-left.</summary>
    private void Route(IntPtr e, PhotonHost host)
    {
        var type = SendULong(e, Sel("type"));
        switch (type)
        {
            case EventTypeLeftMouseDown:
            case EventTypeLeftMouseUp:
            case EventTypeRightMouseDown:
            case EventTypeMouseMoved:
            case EventTypeLeftMouseDragged:
            case EventTypeMouseExited:
            case EventTypeScrollWheel:
                break;
            case EventTypeFlagsChanged:
                // A modifier pressed or released with the pointer at rest: the code under it hears so (#1084).
                host.ModifiersChanged(MacKeys.ModifiersOf(SendULong(e, Sel("modifierFlags"))));
                return;
            default:
                return;
        }

        if (type == EventTypeMouseExited)
        {
            // The pointer left the content view — its location is already outside; hover clears.
            _pointerAt = null;
            host.PointerLeave();
            return;
        }

        var location = SendPoint(e, Sel("locationInWindow"));
        var x = (float)location.X;
        var y = _currentHeight - (float)location.Y;
        // When AppKit saw the event, seconds since the boot on a monotonic clock, as the milliseconds a pointer event
        // carries (#1563): a recognizer measures a velocity by the difference of two of them.
        var timeMs = SendDouble(e, Sel("timestamp")) * 1000;

        switch (type)
        {
            case EventTypeRightMouseDown:
                // A secondary click asks for the menu of what it lands on (#1531); where nothing answers, AppKit's
                // own handling of the event goes on as before.
                host.ContextRequest(x, y, timeMs: timeMs);
                break;
            case EventTypeLeftMouseDown:
                var modifiers = MacKeys.ModifiersOf(SendULong(e, Sel("modifierFlags")));
                // A Control-click is a Mac's secondary click (#1531). Answered, the release that follows it is the
                // menu's, not a press's; answered by nothing, it presses as it always did.
                if (modifiers == KeyModifiers.Control
                    && host.ContextRequest(x, y, buttons: PointerButtons.Primary, modifiers: KeyModifiers.Control, timeMs: timeMs))
                {
                    _contextClickHeld = true;
                    break;
                }
                // Shift+click extends a sheet/text selection, ⌥ and a press adds a caret, ⌘ and a press follows a
                // link: the same bits OnKeyDown reads, all four of them.
                host.PressDown(x, y, (int)SendULong(e, Sel("clickCount")), modifiers, timeMs: timeMs);
                SyncHold(host, x, y);
                break;
            case EventTypeLeftMouseUp:
                if (_contextClickHeld)
                {
                    // The release is the menu's, not a press's: the host hears the button let go, and nothing pressed.
                    _contextClickHeld = false;
                    host.PointerCancel(timeMs: timeMs);
                    break;
                }
                // A held pointer lifts where it would be had the screen no edge, and its hold ends with the press.
                if (_hold.Holding) (x, y) = _hold.At;
                host.PressUp(x, y, timeMs: timeMs);
                SyncHold(host, x, y);
                break;
            case EventTypeMouseMoved:
            case EventTypeLeftMouseDragged:
                // A move with no button down while the pointer is held: the press ended where the window did not see it
                // (the app was left and came back), so the system took it away. A cancel, and the hold ends.
                if (_hold.Holding && type == EventTypeMouseMoved)
                {
                    host.PointerCancel(timeMs: timeMs);
                    SyncHold(host, x, y);
                }
                // A held pointer moves by each event's own delta, its cursor standing still (#1664).
                if (_hold.Holding)
                {
                    _hold.Moved(SendDouble(e, Sel("deltaX")), SendDouble(e, Sel("deltaY")));
                    (x, y) = _hold.At;
                }
                host.PointerMove(x, y, modifiers: MacKeys.ModifiersOf(SendULong(e, Sel("modifierFlags"))), timeMs: timeMs);
                SyncHold(host, x, y);
                if (_hold.Holding) break;
                _pointerAt = (x, y);
                Cursors.Apply(_cursorShown = host.CursorAt(x, y));
                break;
            case EventTypeScrollWheel:
            {
                var (across, down, stepped) = MacWheel.Read(e);
                host.ScrollBy(x, y, across, down, stepped, timeMs: timeMs);
                break;
            }
        }
    }
}
