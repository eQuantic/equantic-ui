using CoreAnimation;
using CoreGraphics;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Engine;
using eQuantic.UI.Native.Engine.Metal;
using eQuantic.UI.Native.Shell.Apple;
using eQuantic.UI.Primitives;
using Foundation;
using Metal;
using ObjCRuntime;
using UIKit;
using static eQuantic.UI.Native.Shell.Apple.ObjC;
// Both the shared shell and UIKit define the Core Graphics value types. On iOS the platform's own
// win: they are what every UIKit call hands back.
using CGPoint = CoreGraphics.CGPoint;
using CGSize = CoreGraphics.CGSize;

namespace eQuantic.UI.Native.Shell.iOS;

/// <summary>
/// The Photon surface as an iOS screen. UIKit owns three things and no more — the view, the touches
/// and the clock — while the drawable is driven by the SAME messages the macOS window sends, so the
/// pixels come off one engine on both platforms rather than two that agree by inspection.
/// <para>
/// The clock is a <see cref="CADisplayLink"/> synchronised to the panel, but a frame is only
/// PRESENTED when the host says something changed. A still screen costs a callback that returns
/// immediately, which is what keeps a phone's battery out of this.
/// </para>
/// <para>
/// The system's own margins — the notch, the home indicator, a call banner — arrive as
/// <see cref="PhotonHost.SafeAreaInsets"/>, so a <c>SafeArea</c> node lays out against what the
/// device actually reserves instead of numbers guessed at build time.
/// </para>
/// <para>
/// The KEYBOARD follows the host's edit (<see cref="PhotonKeyboard"/>): it opens when a field, a code
/// surface or a sheet takes the caret and closes when it lets go, and the tree lays out above it.
/// </para>
/// </summary>
[Register("PhotonViewController")]
public sealed class PhotonViewController : UIViewController
{
    private readonly VisualNode _root;
    private readonly IAppTheme _theme;
    private readonly ThemeMode? _forcedMode;

    private MetalBackend? _backend;
    private PhotonHost? _host;
    private SystemSettingsFollower? _follower;
    private NSObject? _reduceMotionObserver;
    private CADisplayLink? _clock;
    private CoreTextService? _text;
    private PhotonKeyboard? _keyboard;
    private PhotonTextMenu? _textMenu;
    private double _startedAt;
    private nfloat _lastWidth;
    private nfloat _lastHeight;

    /// <param name="root">The tree this controller presents.</param>
    /// <param name="theme">The app's theme, which every measurement and every paint reads.</param>
    /// <param name="forcedMode">
    /// Null follows the system's light/dark setting, which is what an app should do; a value pins
    /// the mode, which is what a screenshot test wants.
    /// </param>
    public PhotonViewController(VisualNode root, IAppTheme theme, ThemeMode? forcedMode = null)
    {
        _root = root;
        _theme = theme;
        _forcedMode = forcedMode;
    }

    /// <summary>The screen's error boundary (#1452): every component of its tree builds through it, and
    /// what it contains is named on the self-test's summary line.</summary>
    public ComponentBoundary Boundary { get; init; } = new();

    /// <summary>The app's hand on the light and dark switch, attached once the host exists; null for a screen no app
    /// switches (#2614).</summary>
    public eQuantic.UI.Native.Hosting.PhotonThemeController? ThemeController { get; init; }

    public PhotonViewController(NativeHandle handle) : base(handle) =>
        throw new NotSupportedException("PhotonViewController is built in code, not from a storyboard.");

    /// <summary>
    /// Whether a scroll GLIDES to where it was sent instead of jumping. On by default on every
    /// surface — a phone rolls too, and a jump reads as a redraw there just as it does on a
    /// desktop. Reduce Motion turns it off whatever this says.
    /// </summary>
    public bool SmoothScroll { get; set; } = true;

    /// <summary>Frames actually presented — the self-test's exit evidence, as on macOS.</summary>
    public int FramesPresented { get; private set; }

    /// <summary>Stops after this many presents, when positive. Zero runs until the app closes.</summary>
    public int MaxFrames { get; init; }

    // UIKit hands a view one finger unless it asks for them all (#3223).
    public override void LoadView() => View = new PhotonView { MultipleTouchEnabled = true };

    public override void ViewDidLoad()
    {
        base.ViewDidLoad();

        _backend = new MetalBackend();
        var view = (PhotonView)View!;
        var layer = view.MetalLayer;
        layer.Device = Runtime.GetINativeObject<IMTLDevice>(_backend.DeviceHandle, owns: false);
        layer.PixelFormat = (MTLPixelFormat)MetalBackend.PixelFormatBgra8Unorm;
        layer.FramebufferOnly = true;

        // Rasterise at the panel's own density: layout stays in dp, glyphs and icons land at native
        // resolution. A phone is where the difference between 2x and 3x is a whole readable step.
        var scale = (float)UIScreen.MainScreen.Scale;
        layer.ContentsScale = scale;

        // The platform's locale, copied onto .NET before the first realize (I18N-PLAN D5/W6) —
        // NSLocale carries the D13 pair natively. The statics-only write: PhotonApp.Run does not
        // carry services, so the culture's controller (repaint-on-switch) joins when it does.
        var (uiCulture, formatCulture) = AppleLocale.Resolve();
        eQuantic.UI.Native.Hosting.PhotonCultureController.ApplyToProcess(uiCulture, formatCulture);

        _text = new CoreTextService();
        // What the person told the system (#499), with the mode the app fixed laid over it, if it fixed one.
        var system = ReadSettings();
        _host = new PhotonHost(_root, _theme, system with { Mode = _forcedMode ?? system.Mode },
            (float)view.Bounds.Width, (float)view.Bounds.Height, _text, boundary: Boundary)
        {
            RecycleFrames = true,   // production owns its frames (LayoutNodePool)
            RenderScale = scale,
            TextRasterizer = _text,
            ImageLoader = new CoreGraphicsImageLoader(),
            IconRasterizer = new CoreGraphicsIconRasterizer(),
            SmoothScroll = SmoothScroll,
            // What ⌘C, X and V on a keyboard attached to the device copy, cut and paste through.
            Clipboard = new IosClipboard(),
            ClipboardHoldsText = () => IosClipboard.HoldsText,
        };

        // The semantics bridge: VoiceOver reads the SAME target-neutral tree the macOS bridge
        // does, and its gestures reach the same handlers a touch does — by the node's id, like
        // everything else that has to survive the next frame.
        view.Semantics = new PhotonAccessibility(view,
            () => _host?.Semantics() ?? [],
            id => _host?.Activate(id) ?? false,
            (id, direction) => _host?.Adjust(id, direction) ?? false);

        _keyboard = new PhotonKeyboard(view, _host);
        _textMenu = new PhotonTextMenu(view, _host) { Touched = () => _touches.Count > 0, Edited = _keyboard.Refresh };
        view.TextMenu = _textMenu;
        _keyboard.Menu = _textMenu;

        // Each fresh read of the system goes through the follower, which keeps what the app chose: a mode it
        // fixed or switched to is never replaced by the system's.
        _follower = new SystemSettingsFollower(_host, system, chosen: _forcedMode);
        // Before the first frame, so one the app applied while it started is what that frame draws in.
        ThemeController?.Attach(_follower.Choose);
        // The settings the first frame draws at, read from the unified log by the simulator's check (#499).
        PhotonLog.Write($"[photon] settings at start: {_host.Settings}");

        // The light or dark mode, the contrast and the text size, followed while the screen lives. iOS 17
        // asks for the traits by name; 15 and 16 have only the callback it deprecated, which answers every
        // trait. The handler is static and reaches the screen through the environment UIKit hands it: the
        // controller keeps the registration, so a handler holding the controller would keep it alive.
        if (OperatingSystem.IsIOSVersionAtLeast(17))
            RegisterForTraitChanges<UITraitUserInterfaceStyle, UITraitAccessibilityContrast, UITraitPreferredContentSizeCategory>(
                static (environment, _) => (environment as PhotonViewController)?.FollowSystem("traits"));

        // Reduce Motion is no trait: UIKit announces it on the default centre. The centre keeps the handler
        // until the observer is removed (Dispose), so the handler holds the screen weakly and does not keep it
        // alive; the main queue is the thread that draws.
        var screen = new WeakReference<PhotonViewController>(this);
        _reduceMotionObserver = NSNotificationCenter.DefaultCenter.AddObserver(
            UIView.ReduceMotionStatusDidChangeNotification.ToString(), null, NSOperationQueue.MainQueue,
            _ =>
            {
                if (screen.TryGetTarget(out var controller)) controller.FollowSystem("reduce motion");
            });

        _clock = CADisplayLink.Create(OnFrame);
        _clock.AddToRunLoop(NSRunLoop.Main, NSRunLoopMode.Common);
    }

    /// <summary>
    /// The layout pass is where the surface's real size and the system's margins are finally known —
    /// a rotation, a split view, a call banner all arrive here and nowhere else.
    /// </summary>
    public override void ViewDidLayoutSubviews()
    {
        base.ViewDidLayoutSubviews();
        if (_host is null || View is not PhotonView view) return;

        var bounds = view.Bounds;
        if (bounds.Width <= 0 || bounds.Height <= 0) return;

        var insets = view.SafeAreaInsets;
        _host.SafeAreaInsets = new EdgeInsets(
            (float)insets.Left, (float)insets.Top, (float)insets.Right, (float)insets.Bottom);

        if (bounds.Width == _lastWidth && bounds.Height == _lastHeight) return;
        _lastWidth = bounds.Width;
        _lastHeight = bounds.Height;

        var scale = view.MetalLayer.ContentsScale;
        view.MetalLayer.DrawableSize = new CGSize(bounds.Width * scale, bounds.Height * scale);
        _host.Resize((float)bounds.Width, (float)bounds.Height);
    }

    /// <summary>
    /// How iOS 15 and 16 tell a screen its traits changed. From 17 the registration in
    /// <see cref="ViewDidLoad"/> tells it instead, naming the three traits this follows, and this callback
    /// is the one 17 deprecated: it returns there before reaching its base, so the two never both answer.
    /// </summary>
    public override void TraitCollectionDidChange(UITraitCollection? previous)
    {
        if (OperatingSystem.IsIOSVersionAtLeast(17)) return;
        base.TraitCollectionDidChange(previous);
        FollowSystem("traits");
    }

    /// <summary>
    /// Following the system means drawing at what it says when it changes, not only at launch (#499): a
    /// fresh read goes to the follower, which lays over the host only what the system changed. The log line
    /// is what a check reads to know the announcement reached the follower.
    /// </summary>
    private void FollowSystem(string announced)
    {
        if (_host is null || _follower is null) return;
        _follower.Follow(ReadSettings());
        PhotonLog.Write($"[photon] {announced} reached the follower: {_host.Settings}");
    }

    /// <summary>
    /// The shell's one read of what the person told the system: the mode and Increase Contrast (#340)
    /// from the screen's traits, Reduce Motion, and the type scale.
    /// </summary>
    private SystemSettings ReadSettings()
    {
        var traits = TraitCollection;
        return new SystemSettings
        {
            Mode = traits.UserInterfaceStyle == UIUserInterfaceStyle.Dark ? ThemeMode.Dark : ThemeMode.Light,
            Contrast = traits.AccessibilityContrast == UIAccessibilityContrast.High
                ? ContrastLevel.More
                : ContrastLevel.Standard,
            ReducedMotion = UIAccessibility.IsReduceMotionEnabled,
            TypeScale = TypeScale.OfPlatform(BodyRatio(traits), PlatformTypeSize(traits)),
        };
    }

    /// <summary>
    /// The factor body text grows by at the person's text size: Body's size at the screen's traits over its
    /// size at the default text size, both asked of the platform and divided in single precision, so that
    /// <c>14f / 17</c>, written in a table of stops, is the bits this reports. iOS has no factor of its own,
    /// only a size per text style at each of its twelve content size categories, so no table of them is written here.
    /// </summary>
    private static float BodyRatio(UITraitCollection traits) =>
        (float)UIFont.GetPreferredFontForTextStyle(UIFontTextStyle.Body, traits).PointSize
        / (float)UIFont.GetPreferredFontForTextStyle(UIFontTextStyle.Body,
            UITraitCollection.Create(UIContentSizeCategory.Large)).PointSize;

    /// <summary>
    /// The function the type scale carries for a screen's traits: the size <c>UIFontMetrics.default</c> scales a
    /// value to at them. It is not Body's ratio (17 becomes 48 at the largest accessibility size, where Body is 53,
    /// measured on a simulator at each of the twelve content sizes: design.md, D4), which is why the shell hands both.
    /// Kept for the traits it was made for, so two reads at the same text size hold the same delegate and their
    /// settings are equal.
    /// </summary>
    private Func<float, float> PlatformTypeSize(UITraitCollection traits)
    {
        if (_typeSizeFunction is { } kept && _typeSizeCategory == traits.PreferredContentSizeCategory) return kept;
        _typeSizeCategory = traits.PreferredContentSizeCategory;
        return _typeSizeFunction = size => (float)UIFontMetrics.DefaultMetrics.GetScaledValue(size, traits);
    }

    private string? _typeSizeCategory;
    private Func<float, float>? _typeSizeFunction;

    // ---- Touches --------------------------------------------------------------------------------

    /// <summary>A touch the view follows: the pointer the host knows it by, what it is, read when it lands and kept for the
    /// whole gesture, and whether it asked for a menu, whose moves and release are the menu's (#1531).</summary>
    private readonly record struct Followed(int Pointer, PointerKind Kind, bool Secondary);

    // Every finger is a pointer of its own (#3223). UIKit keeps one UITouch for each from its down to its lift, and it is
    // what tells them apart: it is never retained, so it is known here by its handle.
    private readonly Dictionary<NativeHandle, Followed> _touches = [];

    /// <summary>The last pointer named. 1 is the host's name for a mouse.</summary>
    private int _lastPointer = 1;

    public override void TouchesBegan(NSSet touches, UIEvent? evt)
    {
        if (_host is null) return;
        foreach (var touch in Each(touches))
        {
            var kind = KindOf(touch);
            var point = touch.LocationInView(View);
            // A pointer's secondary click asks for the menu of what it lands on (#1531), and the rest of its gesture
            // is the menu's, not a press's. A finger's long press is the host's to count.
            var secondary = kind == PointerKind.Mouse && evt is not null
                && (evt.ButtonMask & UIEventButtonMask.Secondary) != 0;
            var pointer = kind == PointerKind.Mouse ? 1 : NextPointer();
            _touches[touch.Handle] = new Followed(pointer, kind, secondary);
            if (secondary) _host.ContextRequest((float)point.X, (float)point.Y, kind, pointer: pointer);
            else _host.PressDown((float)point.X, (float)point.Y, (int)touch.TapCount, kind: kind, pointer: pointer);
        }
    }

    private int NextPointer() => _lastPointer = _lastPointer == int.MaxValue ? 2 : _lastPointer + 1;

    private static IEnumerable<UITouch> Each(NSSet touches)
    {
        foreach (var each in touches)
            if (each is UITouch touch) yield return touch;
    }

    /// <summary>
    /// A finger, the Pencil, or the pointer of a trackpad or a mouse on an iPad, which arrives as a touch
    /// too. A finger pans what it lands on and never hovers (spec S5); a pointer's click is a press, as
    /// a mouse's is on the desktop.
    /// </summary>
    private static PointerKind KindOf(UITouch touch) => touch.Type switch
    {
        UITouchType.IndirectPointer => PointerKind.Mouse,
        UITouchType.Stylus => PointerKind.Stylus,
        _ => PointerKind.Touch,
    };

    public override void TouchesMoved(NSSet touches, UIEvent? evt)
    {
        if (_host is null) return;
        foreach (var touch in Each(touches))
        {
            if (!_touches.TryGetValue(touch.Handle, out var followed) || followed.Secondary) continue;
            var point = touch.LocationInView(View);
            _host.PointerMove((float)point.X, (float)point.Y, followed.Kind, pointer: followed.Pointer);
        }
    }

    public override void TouchesEnded(NSSet touches, UIEvent? evt)
    {
        if (_host is null) return;
        // What was typed before the touch is in its field before what the touch does (a button that sends it).
        _keyboard?.Finish();
        foreach (var touch in Each(touches))
        {
            if (!_touches.Remove(touch.Handle, out var followed) || followed.Secondary) continue;
            var point = touch.LocationInView(View);
            _host.PressUp((float)point.X, (float)point.Y, followed.Kind, pointer: followed.Pointer);
        }
        // The caret may be in another field now, and what is typed before the next frame is for that one.
        _keyboard?.Follow();
    }

    /// <summary>
    /// The system took the touches away — a scroll view claimed them, a call arrived, the app went to
    /// the background. Nothing was decided, so nothing is reported and every surface returns to
    /// where its caller last put it.
    /// </summary>
    public override void TouchesCancelled(NSSet touches, UIEvent? evt)
    {
        if (_host is null) return;
        foreach (var touch in Each(touches))
        {
            if (!_touches.Remove(touch.Handle, out var followed) || followed.Secondary) continue;
            _host.PointerCancel(followed.Kind, pointer: followed.Pointer);
        }
    }

    // ---- The clock ------------------------------------------------------------------------------

    private void OnFrame()
    {
        if (_host is null || _backend is null || View is not PhotonView view) return;

        var forced = MaxFrames > 0;
        if (_startedAt == 0) _startedAt = _clock!.Timestamp;
        var nowMs = (_clock!.Timestamp - _startedAt) * 1000;
        // Dirty, forced, DUE (the caret's next blink transition), or posted work waiting
        // (PhotonHost.WantsFrame). The vsync tick itself keeps firing either way; what it skips is
        // the render and the present.
        if (!_host.WantsFrame(nowMs) && !forced) return;

        var drawable = Send(view.MetalLayer.Handle, Sel("nextDrawable"));
        if (drawable == IntPtr.Zero) return;         // the pool is empty this vsync; try the next

        // A finger may still be down on the field the caret went to, and the frame gives the keyboard that one.
        _keyboard?.Finish();
        var builder = new DisplayListBuilder();
        _host.RenderFrame(builder, nowMs);
        _backend.RenderToDrawable(builder.Build(), Send(drawable, Sel("texture")),
            MetalBackend.PixelFormatBgra8Unorm, drawable);
        FramesPresented++;
        // The screen just changed: if that changed what a screen reader would read, tell it.
        view.Semantics?.FrameRendered();
        // And what a live region said since the last frame, wherever the reader is (#1081).
        PhotonAnnouncements.Post(_host.TakeAnnouncements());
        // And whether the keyboard has to open, start over, close or take a new value.
        _keyboard?.Sync();
        // And what menu stands over the text a finger selected (#3432).
        _textMenu?.Sync();

        if (forced && FramesPresented >= MaxFrames)
        {
            ProbeAccessibility(view);
            // What the render CONTAINED, on the one line a self-test reads. No exit code here — a
            // UIViewController has no process status to set — but silence was the worse half: this
            // shell printed nothing at all, so a run whose whole chrome threw looked like a clean one.
            var contained = Boundary.Contained;
            var missing = eQuantic.UI.Primitives.FaceResolution.Unresolved;
            var summary = $"frames presented: {FramesPresented}";
            if (contained.Count > 0) summary += $" — CONTAINED: {string.Join(", ", contained)}";
            // CoreTextService serves this shell too, so a family it could not find is RECORDED here
            // whether or not anything says so. Recording without surfacing is the silence again.
            if (missing.Count > 0) summary += $" — FACE NOT FOUND: {string.Join(", ", missing)}";
            Console.WriteLine($"[photon] {summary}");
            Stop();
        }
    }

    /// <summary>
    /// Self-test evidence for the semantics bridge, taken through the REAL dispatch: what VoiceOver
    /// would receive if it asked this view right now, and what happens when it double-taps the
    /// first control. The selectors are answered by the Objective-C runtime, so only a message
    /// actually SENT proves they are registered — a managed call would pass whether or not UIKit
    /// can reach them.
    /// </summary>
    private static void ProbeAccessibility(PhotonView view)
    {
        var elements = Send(view.Handle, Sel("accessibilityElements"));
        var count = elements != IntPtr.Zero ? SendULong(elements, Sel("count")) : 0;
        if (count == 0)
        {
            PhotonLog.Write("[photon] accessibility elements: 0");
            return;
        }

        var first = Send(elements, Sel("firstObject"));
        var label = FromNSString(Send(first, Sel("accessibilityLabel")));
        var traits = SendULong(first, Sel("accessibilityTraits"));
        PhotonLog.Write($"[photon] accessibility elements: {count} — first: traits 0x{traits:x} \"{label}\"");

        // The whole loop, end to end: VoiceOver's double tap on the first BUTTON reaches the same
        // handler a finger does. A screen with no button reports that instead of a false pass.
        for (var index = 0UL; index < count; index++)
        {
            var element = Send(elements, Sel("objectAtIndex:"), (long)index);
            if ((SendULong(element, Sel("accessibilityTraits")) & (ulong)UIAccessibilityTrait.Button) == 0) continue;
            var ran = SendBool(element, Sel("accessibilityActivate"));
            PhotonLog.Write($"[photon] accessibility activate \"{FromNSString(Send(element, Sel("accessibilityLabel")))}\": {ran}");
            return;
        }
        PhotonLog.Write("[photon] accessibility activate: no button on this screen");
    }

    /// <summary>
    /// The scene went to the background, where the system refuses GPU work: the clock stops
    /// rather than ask for a drawable it will not get.
    /// </summary>
    internal void Pause()
    {
        if (_clock is not null) _clock.Paused = true;
    }

    /// <summary>
    /// The scene is coming back. The clock runs again and the next tick presents a frame, because
    /// what the system kept of the last one while the app was away is not something to rely on.
    /// A self-test whose clock already stopped stays stopped.
    /// </summary>
    internal void Resume()
    {
        if (_clock is null) return;
        _clock.Paused = false;
        _host?.Invalidate();
    }

    private void Stop()
    {
        _clock?.RemoveFromRunLoop(NSRunLoop.Main, NSRunLoopMode.Common);
        _clock?.Invalidate();
        _clock = null;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            if (_reduceMotionObserver is not null) NSNotificationCenter.DefaultCenter.RemoveObserver(_reduceMotionObserver);
            _reduceMotionObserver = null;
            Stop();
            _keyboard?.Dispose();
            _keyboard = null;
            _backend?.Dispose();
            _backend = null;
        }
        base.Dispose(disposing);
    }
}
