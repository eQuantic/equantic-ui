using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Engine;
using eQuantic.UI.Native.Engine.Vulkan;
using eQuantic.UI.Native.Hosting;
using eQuantic.UI.Native.Shell.Windows.Accessibility;
using eQuantic.UI.Native.Shell.Windows.Graphics;
using eQuantic.UI.Primitives;
using static eQuantic.UI.Native.Shell.Windows.Win32;

namespace eQuantic.UI.Native.Shell.Windows;

/// <summary>
/// The Photon window on Windows: one HWND whose client area the engine presents into — through
/// Vulkan where a driver exposes a surface, through the Reference backend and GDI where none does —
/// with OS input routed into the host's ordinary pointer, keyboard and text pipelines. Layout and
/// input stay in dp; <see cref="PhotonHost.RenderScale"/> rasters at the window's DPI, re-read on
/// every <c>WM_DPICHANGED</c> (per-monitor V2). The loop is cooperative: it blocks on the next
/// message while idle and free-runs only while motion is active or a frame is due.
/// <para>
/// A live resize or a caption drag never returns to that loop — Windows runs its own inside
/// <c>DefWindowProc</c> until the button comes up — so the frame is drawn from the messages that
/// arrive inside it: <c>WM_SIZE</c> on every step, and a timer for motion that continues meanwhile.
/// </para>
/// <para>
/// One window per process on this head, held in statics like the Mac's content view: the window
/// procedure is a plain function pointer, and there is exactly one instance for it to find.
/// </para>
/// </summary>
public sealed unsafe class PhotonWindow : PointerHold.ISystem
{
    private const nuint LiveResizeTimer = 1;

    /// <summary>Ends a touchpad's gesture that only a wheel tells (<see cref="Touchpad.Quiet"/>).</summary>
    private const nuint TouchpadTimer = 2;

    /// <summary>The person changed their text size: <see cref="WindowsSettings"/> hears it on a thread of the system's
    /// and posts this to the window's own, where the settings are read again (#499).</summary>
    private const uint TextScaleChanged = WM_APP;

    private static PhotonWindow? _current;

    /// <summary>The app's window, which a dialog of the app's is owned by (<see cref="WindowsFileDialogs"/>); zero when
    /// none is open.</summary>
    internal static IntPtr AppWindow => _current?._hwnd ?? IntPtr.Zero;

    private readonly string _className;
    private readonly string _title;
    private readonly float _width;
    private readonly float _height;
    private readonly WindowChrome _chrome;
    private readonly bool _resizable;
    private readonly float _minWidth;
    private readonly float _minHeight;
    private readonly bool _smoothScroll;

    private IntPtr _hwnd;

    // The cursor last shown over the client area, which a frame shows again only when it changed (#1084).
    private CursorShape _cursorShown;
    private IntPtr _hinstance;
    private uint _dpi = 96;
    private float _scale = 1f;
    private int _clientWidth;
    private int _clientHeight;
    private uint _style;

    private PhotonHost? _host;
    private IAppTheme? _theme;

    /// <summary>The window's semantics tree to UI Automation (#310), made with the host: what Narrator reads.</summary>
    private UiaBridge? _accessibility;

    /// <summary>The window's OLE drop target, which hands files dropped from the file manager to the host (#1216).</summary>
    private WindowsFileDrop? _fileDrop;

    /// <summary>The window's error boundary (#1452), handed to its host when the window is created.</summary>
    private eQuantic.UI.Primitives.ComponentBoundary? _boundary;
    private IPresenter? _presenter;
    private string? _presenterName;
    private double _presentTotalMs;
    private readonly DisplayListBuilder _builder = new();
    private readonly Stopwatch _clock = new();

    /// <summary>What the person told Windows, read when the window opens and again whenever Windows says a setting
    /// changed, and what lays each change over the host's settings (#499).</summary>
    private WindowsSettings? _settings;
    private SystemSettingsFollower? _follower;
    private bool _closed;
    private bool _presenting;
    private bool _paintRequested;
    private Exception? _fault;
    private long _lastPresentMs;

    private bool _trackingLeave;

    /// <summary>Whether the left button's press holds the capture <c>WM_LBUTTONDOWN</c> took for it (#2428): the
    /// press a lost capture cancels, a held drag's included, and the one a release ends before the window gives the
    /// capture up itself.</summary>
    private bool _pressHeld;

    /// <summary>The pointer a drag holds while the host says so (#1664), the window being its system.</summary>
    private readonly PointerHold _hold;

    /// <summary>The fingers and the pen on the window (#3261).</summary>
    private readonly FingerAndPen _touch = new();

    /// <summary>The machine's touchpad (#1662), once the window asked Windows for its fingers.</summary>
    private Touchpad _touchpad = new(tellsFingers: false);
    private bool _swallowChar;
    private char _highSurrogate;
    private int _clickCount;
    private uint _lastClickTime;
    private int _lastClickX;
    private int _lastClickY;
    private uint _wheelLines = 3;
    private bool _imeAssociated = true;
    private nint _hoveredCaption;
    private nint _pressedCaption;
    private WindowLifecycle? _lifecycle;

    public PhotonWindow(string className, string title, float width = 800, float height = 600,
        WindowChrome chrome = WindowChrome.Standard, bool resizable = true,
        float minWidth = 0, float minHeight = 0, bool smoothScroll = true)
    {
        _hold = new PointerHold(this);
        _className = className;
        _title = title;
        _width = width;
        _height = height;
        _chrome = chrome;
        _resizable = resizable;
        _minWidth = minWidth > 0 ? minWidth : 320;
        _minHeight = minHeight > 0 ? minHeight : 240;
        _smoothScroll = smoothScroll;
    }

    /// <summary>Frames actually presented — the self-test's exit evidence.</summary>
    public int FramesPresented { get; private set; }

    /// <summary>Which path drew them, printed beside the count so a screenshot is never mistaken
    /// for the other one.</summary>
    public string PresenterName => _presenterName ?? "nothing yet";

    /// <summary>The mean wall time of a presented frame — realize, rasterize and blit — the number
    /// that says whether the software path is bearable on this machine.</summary>
    public double AveragePresentMs => FramesPresented == 0 ? 0 : _presentTotalMs / FramesPresented;

    /// <summary>The URL a second instance was launched with, which that process handed this window through
    /// <c>WM_COPYDATA</c> so the running app opens it. A <c>WM_COPYDATA</c> that is not the shell's own hand-over is
    /// refused and never reaches this.</summary>
    public Action<string>? OnCopyData { get; set; }

    /// <summary>Where the window reports the app's lifecycle: shown, minimized, activated and destroyed, as
    /// <see cref="WindowLifecycle"/> reads them (#1566). Null reports nothing.</summary>
    public AppLifecycleRelay? Lifecycle { get; set; }

    /// <summary>
    /// Opens the window and runs the message/render loop until the window closes (or
    /// <paramref name="maxFrames"/> presents, when positive — the self-test mode). Any exception a
    /// handler raised inside the window procedure ends the loop and is rethrown HERE, on the
    /// caller's stack, rather than tearing the process down inside a callback nobody can catch.
    /// <para>
    /// The frame draws at the settings the person told Windows (#499): the mode, the contrast, less motion and the
    /// text size, read when the window opens and followed while it is open. A <paramref name="mode"/> fixes the mode
    /// over the system's; null follows the system's.
    /// </para>
    /// </summary>
    public void Run(VisualNode root, IAppTheme theme, ThemeMode? mode, int maxFrames = 0,
        PhotonThemeController? themeController = null, PhotonCultureController? cultureController = null,
        eQuantic.UI.Primitives.ComponentBoundary? boundary = null)
    {
        if (_current is not null)
            throw new InvalidOperationException("One Photon window per process on this head; the other is still open.");
        _current = this;
        _theme = theme;
        _boundary = boundary;
        try
        {
            RunCore(root, theme, mode, maxFrames, themeController, cultureController);
        }
        finally
        {
            // The text size's registration is taken back on the thread that made it, whatever ended the window.
            _settings?.Dispose();
            _settings = null;
            _follower = null;
            _current = null;
        }
        if (_fault is not null) throw new InvalidOperationException("The window's handler failed.", _fault);
    }

    private void RunCore(VisualNode root, IAppTheme theme, ThemeMode? mode, int maxFrames,
        PhotonThemeController? themeController, PhotonCultureController? cultureController)
    {
        Com.EnsureInitialized();
        SetProcessDpiAwarenessContext(DpiAwarenessPerMonitorV2);
        _hinstance = GetModuleHandleW(null);
        RefreshWheelLines();

        // The class: our window procedure, the arrow as the resting cursor (WM_SETCURSOR decides
        // the rest), the app's own icon from its executable, and NO background brush — the engine
        // paints every pixel, and a brush here is a white flash at every resize.
        var icon = ProcessIcon();
        fixed (char* className = _className)
        {
            var wndClass = new WNDCLASSEXW
            {
                Size = (uint)sizeof(WNDCLASSEXW),
                Style = 0,
                WndProc = (IntPtr)(delegate* unmanaged<IntPtr, uint, nuint, nint, nint>)&WindowProcedure,
                Instance = _hinstance,
                Icon = icon,
                IconSmall = icon,
                Cursor = LoadCursorW(IntPtr.Zero, (IntPtr)IDC_ARROW),
                ClassName = (IntPtr)className,
            };
            if (RegisterClassExW(&wndClass) == 0)
                throw new InvalidOperationException($"Window class registration failed (error {Marshal.GetLastPInvokeError()}).");
        }

        _style = WS_OVERLAPPEDWINDOW;
        if (!_resizable) _style &= ~(WS_THICKFRAME | WS_MAXIMIZEBOX);

        // Created hidden at a provisional size, then measured: the DPI that matters is the one of
        // the monitor the window LANDS on, and that is only known once it exists.
        _hwnd = CreateWindowExW(WS_EX_APPWINDOW, _className, _title, _style, CW_USEDEFAULT, CW_USEDEFAULT,
            100, 100, IntPtr.Zero, IntPtr.Zero, _hinstance, IntPtr.Zero);
        if (_hwnd == IntPtr.Zero)
            throw new InvalidOperationException($"Window creation failed (error {Marshal.GetLastPInvokeError()}).");

        _touchpad = new Touchpad(AskForTouchpad(_hwnd));
        _dpi = GetDpiForWindow(_hwnd);
        if (_dpi == 0) _dpi = 96;
        _scale = _dpi / BaseDpi;

        // What the person told Windows (#499), read before the first frame, and the mode the app fixed laid over the
        // system's. The text size is announced on a thread of the system's, and posted here to be read on this one.
        var hwnd = _hwnd;
        _settings = new WindowsSettings(() => PostMessageW(hwnd, TextScaleChanged, 0, 0));
        var system = _settings.Read();
        var settings = mode is { } fixedMode ? system with { Mode = fixedMode } : system;
        WindowsTheme.ApplyToTitleBar(_hwnd, settings.Mode);
        PlaceWindow();

        // Which path draws is decided ONCE, before the host exists, and said out loud: a driver
        // without Vulkan is common on a virtual machine or over Remote Desktop, and a screenshot from
        // the software path must never be read as evidence about the GPU one.
        _presenter = CreatePresenter();
        _presenterName = _presenter.Name;
        Console.WriteLine($"[photon] presenting through {_presenter.Name}");

        // DirectWrite serves BOTH measuring (layout breaks) and rasterizing (A8 coverage) — real
        // glyphs in the window, breaks identical by construction.
        var textService = new DirectWriteTextService();
        var iconRasterizer = new Direct2DIconRasterizer();
        var imageLoader = new WicImageLoader();
        var insets = WindowInsets.Of(_chrome);
        _host = new PhotonHost(root, theme, settings, _clientWidth / _scale, _clientHeight / _scale, textService,
            boundary: _boundary)
        {
            // Production owns its frames: nothing retains a RealizeResult past the next render.
            RecycleFrames = true,
            RenderScale = _scale,
            // A desktop is driven by a POINTER: the controls tighten, exactly as every native
            // desktop app's do. The same tree on a phone stays comfortable.
            Density = Density.Compact,
            SmoothScroll = _smoothScroll,
            Clipboard = new WindowsClipboard(),
            SafeAreaInsets = insets.SafeArea,
            WindowControlsInsets = insets.Controls,
            TextRasterizer = textService,
            ImageLoader = imageLoader,
            IconRasterizer = iconRasterizer,
        };

        var follower = _follower = new SystemSettingsFollower(_host, system, chosen: mode);

        // The app's hand on the light/dark switch, attached now that the host exists: flipping the
        // mode re-realizes the SAME tree against the other palette on the next frame.
        themeController?.Attach(next =>
        {
            follower.Choose(next);
            WindowsTheme.ApplyToTitleBar(_hwnd, _host.Settings.Mode);
        });
        cultureController?.Attach(_host.Invalidate);

        // What Narrator, NVDA and Inspect read: the same semantics tree VoiceOver and TalkBack read, handed to
        // UI Automation when it asks (WM_GETOBJECT). A reader that acts on a node is answered by a frame.
        //
        // Only on a single-threaded apartment, where UI Automation calls the bridge on this thread between two
        // messages: on a multithreaded one it would call from its own threads while a frame is drawn, and the host
        // is not thread-safe. The Main the SDK writes is [STAThread], as every Windows UI thread is, so a thread
        // that is not one was made multithreaded by whoever opened the window, and it is said out loud rather
        // than raced.
        if (Com.IsSingleThreadedApartment())
        {
            _accessibility = new UiaBridge(_hwnd, _host, ScreenOfClient, () => _paintRequested = true);
            // Files dropped from the file manager, by the same rule: OLE calls the target on this thread (#1216).
            var host = _host;
            _fileDrop = new WindowsFileDrop(WindowOfScreen, host.DragFilesOver, host.DragFilesLeft, host.DropFiles,
                path => PathPickedFile.At(path, WindowsMimeTypes.Of(Path.GetExtension(path))), () => _paintRequested = true);
            if (!_fileDrop.Register(_hwnd)) _fileDrop = null;
        }
        else
            Console.WriteLine("[photon] UI Automation and file drops are off: the window's thread is not a single-threaded apartment");

        _clock.Start();
        _lifecycle = Lifecycle is { } relay ? new WindowLifecycle(relay) : null;
        // Another window has the keyboard, and no field here answers that it has the focus until it is back (#1900).
        using var keyboard = Lifecycle is { } followed ? _host.FollowKeyboard(followed) : null;
        ShowWindow(_hwnd, SW_SHOW);

        try
        {
            Loop(maxFrames);
        }
        finally
        {
            _presenter.Dispose();
            _presenter = null;
            textService.Dispose();
            iconRasterizer.Dispose();
            imageLoader.Dispose();
            if (_hwnd != IntPtr.Zero && !_closed) DestroyWindow(_hwnd);
        }
    }

    private void Loop(int maxFrames)
    {
        var forced = maxFrames > 0;
        MSG message;
        while (!_closed)
        {
            // While idle (no motion, nothing dirty, nothing due) block briefly on the next message
            // instead of spinning; while animating, pace to roughly a display refresh so a fast
            // software frame does not burn a core drawing the same tween twice.
            var now = Now();
            var idle = !(_host!.WantsFrame(now) || _paintRequested || forced);
            var since = (long)now - _lastPresentMs;
            var timeout = idle ? 50u : (uint)Math.Clamp(16 - since, 0, 16);
            MsgWaitForMultipleObjectsEx(0, null, timeout, QS_ALLINPUT, MWMO_INPUTAVAILABLE);

            while (PeekMessageW(&message, IntPtr.Zero, 0, 0, PM_REMOVE))
            {
                if (message.Message == WM_QUIT) { _closed = true; break; }
                TranslateMessage(&message);
                DispatchMessageW(&message);
            }
            if (_closed || _fault is not null) break;

            now = Now();
            if (_host.WantsFrame(now) || _paintRequested || forced) Present(IntPtr.Zero);

            if (forced && FramesPresented >= maxFrames)
            {
                Console.WriteLine($"[photon] accessibility elements: {_host.Semantics().Count}");
                DestroyWindow(_hwnd);
                // Let the destroy messages drain so the process leaves nothing half-torn-down.
                while (PeekMessageW(&message, IntPtr.Zero, 0, 0, PM_REMOVE))
                {
                    TranslateMessage(&message);
                    DispatchMessageW(&message);
                }
                _closed = true;
            }
        }
    }

    private double Now() => _clock.Elapsed.TotalMilliseconds;

    /// <summary>
    /// Shows the window to the person who has just opened a link into the app: out of the taskbar if it was minimized, as
    /// large as it was, and in front of the browser the link was clicked in (#2742). Windows lets it take the front because
    /// the process that brought the link, which the click started, handed that right over. With a dialog of the app's
    /// open, the dialog is what comes to the front: the window under it takes no input until it closes.
    /// </summary>
    private void ComeForward()
    {
        if (IsIconic(_hwnd)) ShowWindow(_hwnd, SW_RESTORE);
        SetForegroundWindow(GetLastActivePopup(_hwnd));
    }

    // ---- Geometry -----------------------------------------------------------------------------

    /// <summary>
    /// Sizes the CLIENT area to the requested dp at the window's own DPI, clamped to the work area
    /// of the monitor it is on, and centres it there. Measured back after placing, because under
    /// <see cref="WindowChrome.Unified"/> the caption strip becomes client area and the frame
    /// arithmetic Windows offers does not know that; one correction closes the difference exactly.
    /// </summary>
    private void PlaceWindow()
    {
        var info = new MONITORINFO { Size = (uint)sizeof(MONITORINFO) };
        var monitor = MonitorFromWindow(_hwnd, MONITOR_DEFAULTTONEAREST);
        RECT work;
        if (monitor != IntPtr.Zero && GetMonitorInfoW(monitor, &info)) work = info.Work;
        else work = new RECT { Left = 0, Top = 0, Right = 1280, Bottom = 800 };

        var frame = new RECT { Left = 0, Top = 0, Right = (int)MathF.Round(_width * _scale), Bottom = (int)MathF.Round(_height * _scale) };
        AdjustWindowRectExForDpi(&frame, _style, false, WS_EX_APPWINDOW, _dpi);
        var outerWidth = Math.Min(frame.Width, work.Width);
        var outerHeight = Math.Min(frame.Height, work.Height);
        var x = work.Left + (work.Width - outerWidth) / 2;
        var y = work.Top + (work.Height - outerHeight) / 2;
        SetWindowPos(_hwnd, IntPtr.Zero, x, y, outerWidth, outerHeight, SWP_NOZORDER | SWP_NOACTIVATE | SWP_FRAMECHANGED);

        RECT client;
        GetClientRect(_hwnd, &client);
        var wantWidth = Math.Min((int)MathF.Round(_width * _scale), client.Width + (work.Width - outerWidth));
        var wantHeight = Math.Min((int)MathF.Round(_height * _scale), client.Height + (work.Height - outerHeight));
        if (client.Width != wantWidth || client.Height != wantHeight)
        {
            outerWidth += wantWidth - client.Width;
            outerHeight += wantHeight - client.Height;
            x = work.Left + (work.Width - outerWidth) / 2;
            y = work.Top + (work.Height - outerHeight) / 2;
            SetWindowPos(_hwnd, IntPtr.Zero, x, y, outerWidth, outerHeight, SWP_NOZORDER | SWP_NOACTIVATE);
            GetClientRect(_hwnd, &client);
        }
        _clientWidth = client.Width;
        _clientHeight = client.Height;
    }

    private IPresenter CreatePresenter()
    {
        if (VulkanBackend.IsSupported)
        {
            try
            {
                return new VulkanPresenter(_hinstance, _hwnd, _clientWidth, _clientHeight);
            }
            catch (Exception error)
            {
                // A loader that enumerates a device and then cannot present to a window is a real
                // configuration (a compute-only ICD, a driver mid-update); the software path is the
                // honest answer, and the reason is said once.
                Console.WriteLine($"[photon] Vulkan is present but cannot present to this window ({error.Message}); using the Reference backend.");
            }
        }
        return new SoftwarePresenter(_hwnd, _clientWidth, _clientHeight);
    }

    private static IntPtr ProcessIcon()
    {
        var path = Environment.ProcessPath;
        if (string.IsNullOrEmpty(path)) return IntPtr.Zero;
        IntPtr large, small;
        return ExtractIconExW(path, 0, &large, &small, 1) > 0 ? large : IntPtr.Zero;
    }

    private void RefreshWheelLines()
    {
        uint lines = 3;
        if (SystemParametersInfoW(SPI_GETWHEELSCROLLLINES, 0, &lines, 0)) _wheelLines = lines;
    }

    /// <summary>The frame band a resize grabs, in device pixels at the current DPI.</summary>
    private int FrameThickness() =>
        GetSystemMetricsForDpi(SM_CYSIZEFRAME, _dpi) + GetSystemMetricsForDpi(SM_CXPADDEDBORDER, _dpi);

    // ---- Presenting ---------------------------------------------------------------------------

    /// <summary>Draws one frame, wherever we are called from — the loop, WM_SIZE mid-drag, WM_PAINT.</summary>
    /// <summary>
    /// The modifiers changed with the pointer at rest (#1084): the host hears them, and the cursor where the
    /// pointer rests is shown again, since a link ⌘ shows over a name is a hand that comes without a move and
    /// Windows asks <c>WM_SETCURSOR</c> only as the pointer moves.
    /// </summary>
    private void ModifiersChanged()
    {
        if (_host is null) return;
        _host.ModifiersChanged(Held());
        Present(IntPtr.Zero);
    }

    /// <summary>What a pointer message's pointer is: a finger, a pen, two fingers on the touchpad, or null for one Windows
    /// makes the mouse's messages of.</summary>
    private static PointerKind? KindOf(nuint wParam) =>
        !GetPointerType((uint)LoWord(wParam), out var type) ? null
        : type == PT_TOUCH ? PointerKind.Touch
        : type == PT_TOUCHPAD ? PointerKind.Trackpad
        : type == PT_PEN ? PointerKind.Stylus
        : null;

    /// <summary>The modifiers the person holds now, without the Control key Windows presses for a pinch.</summary>
    private KeyModifiers Held() => _touchpad.Held(WindowsKeys.Modifiers(), Environment.TickCount64);

    /// <summary>A finger on the touchpad did something, with the cursor at <paramref name="lParam"/> of the screen.</summary>
    private void OnTouchpad(uint message, uint id, nint lParam)
    {
        var (modifiers, now) = (WindowsKeys.Modifiers(), (double)Environment.TickCount64);
        if (!GetPointerInfo(id, out var finger) || message is WM_POINTERUP or WM_POINTERLEAVE)
        {
            _touchpad.Up(_host!, id, modifiers, now);
            return;
        }
        var (across, down) = (finger.AtHimetric.X, finger.AtHimetric.Y);
        if (message == WM_POINTERUPDATE)
        {
            _touchpad.Move(_host!, id, across, down, modifiers, now);
            return;
        }
        var cursor = new POINT { X = LoWord(lParam), Y = HiWord(lParam) };
        ScreenToClient(_hwnd, &cursor);
        _touchpad.Down(_host!, id, (finger.Flags & FingerAndPen.Primary) != 0, across, down, cursor.X / _scale, cursor.Y / _scale,
            modifiers, now);
    }

    /// <summary>A wheel asked the content under <paramref name="cursor"/> to go (<paramref name="across"/>,
    /// <paramref name="down"/>) dp, a mouse's or the touchpad's.</summary>
    private void OnWheel(POINT cursor, float across, float down, int notch)
    {
        if (_touchpad.Wheel(_host!, cursor.X / _scale, cursor.Y / _scale, across, down, notch, WindowsKeys.Modifiers(),
                Environment.TickCount64))
            SetTimer(_hwnd, TouchpadTimer, Touch.PanZoomQuietMs, IntPtr.Zero);
    }

    /// <summary>Which press in a row this one is, at client point (<paramref name="x"/>, <paramref name="y"/>): the next
    /// of the last one's when it lands <paramref name="within"/> dp of it, in the time the person set for a double
    /// click.</summary>
    private int CountClick(int x, int y, float within)
    {
        var time = (uint)Environment.TickCount;
        var near = Math.Abs(x - _lastClickX) <= within * _scale && Math.Abs(y - _lastClickY) <= within * _scale;
        _clickCount = near && time - _lastClickTime <= GetDoubleClickTime() ? _clickCount + 1 : 1;
        _lastClickTime = time;
        _lastClickX = x;
        _lastClickY = y;
        return _clickCount;
    }

    /// <summary>
    /// Holds the pointer while the host says so, and lets it go when it no longer does (#1664), with the pointer at
    /// client point (<paramref name="x"/>, <paramref name="y"/>): where a hold begins. When a hold ends, the cursor
    /// shows again where it began, with the shape the host answers there.
    /// </summary>
    private void SyncHold(int x, int y)
    {
        if (_host is null) return;
        if (_host.HoldsPointer && !_hold.Holding)
        {
            _hold.Begin(x, y);
        }
        else if (!_host.HoldsPointer && _hold.Holding)
        {
            _hold.End();
            var (bx, by) = _hold.Began;
            Cursors.Apply(_cursorShown = _host.CursorAt(bx / _scale, by / _scale));
        }
    }

    /// <summary>The centre of the part of the client area on the window's monitor, the farthest from every edge the
    /// cursor can reach: a window half off the screen parks on the half that is on it.</summary>
    (int X, int Y) PointerHold.ISystem.Park()
    {
        var origin = new POINT();
        ClientToScreen(_hwnd, &origin);
        var monitor = new MONITORINFO { Size = (uint)sizeof(MONITORINFO) };
        if (!GetMonitorInfoW(MonitorFromWindow(_hwnd, MONITOR_DEFAULTTONEAREST), &monitor))
            return (_clientWidth / 2, _clientHeight / 2);
        var left = Math.Max(origin.X, monitor.Monitor.Left);
        var top = Math.Max(origin.Y, monitor.Monitor.Top);
        var right = Math.Min(origin.X + _clientWidth, monitor.Monitor.Right);
        var bottom = Math.Min(origin.Y + _clientHeight, monitor.Monitor.Bottom);
        if (right <= left || bottom <= top)
        {
            (left, top, right, bottom) = (monitor.Monitor.Left, monitor.Monitor.Top, monitor.Monitor.Right,
                monitor.Monitor.Bottom);
        }
        return ((left + right) / 2 - origin.X, (top + bottom) / 2 - origin.Y);
    }

    (int X, int Y) PointerHold.ISystem.PlaceCursor(int x, int y)
    {
        var point = new POINT { X = x, Y = y };
        ClientToScreen(_hwnd, &point);
        SetCursorPos(point.X, point.Y);
        GetCursorPos(&point);
        ScreenToClient(_hwnd, &point);
        return (point.X, point.Y);
    }

    void PointerHold.ISystem.HideCursor() => SetCursor(IntPtr.Zero);

    /// <summary>
    /// Shows the cursor the host answers where the pointer rests inside the window, when it is not the one shown:
    /// a frame that changes what is under a resting pointer (a link ⌘ shows over a name, #1084) shows its cursor
    /// without a move.
    /// </summary>
    private void ShowCursorAtRest()
    {
        // A held pointer's cursor is hidden until the hold ends (#1664).
        if (_host is null || !_trackingLeave || _hold.Holding) return;
        POINT point;
        GetCursorPos(&point);
        ScreenToClient(_hwnd, &point);
        if (point.X < 0 || point.Y < 0 || point.X >= _clientWidth || point.Y >= _clientHeight) return;
        var shape = _host.CursorAt(point.X / _scale, point.Y / _scale);
        if (shape == _cursorShown) return;
        _cursorShown = shape;
        Cursors.Apply(shape);
    }

    private void Present(IntPtr hdc)
    {
        if (_host is null || _presenter is null || _presenting || _clientWidth <= 0 || _clientHeight <= 0) return;
        _presenting = true;
        try
        {
            _paintRequested = false;
            var started = Now();
            _builder.Reset();
            _host.RenderFrame(_builder, started);
            ShowCursorAtRest();
            if (_chrome == WindowChrome.Unified) DrawCaptionButtons(_builder);
            _presenter.Present(_builder.Build(), hdc);
            // Drained every frame, whether or not a reader listens: an announcement is an event, and one kept
            // for a reader that arrives later would be said about a screen long gone.
            var announcements = _host.TakeAnnouncements();
            _accessibility?.FrameDrawn(announcements);
            FramesPresented++;
            _lastPresentMs = (long)Now();
            _presentTotalMs += _lastPresentMs - started;
            SyncIme();
        }
        finally
        {
            _presenting = false;
        }
    }

    /// <summary>Where the client area stands on the screen now, in physical pixels, and its scale: what turns
    /// a node's dp into the screen pixels UI Automation speaks. Read at each question, since the window moves.</summary>
    private UiaScreen ScreenOfClient()
    {
        POINT origin = default;
        ClientToScreen(_hwnd, &origin);
        return new UiaScreen(origin.X, origin.Y, _scale);
    }

    /// <summary>A point OLE hands a drop target, in screen pixels, as dp from the client area: where the host finds
    /// the target under dropped files. Read at each call, since the window moves.</summary>
    private Point WindowOfScreen(OleDragDrop.PointL screen)
    {
        var point = new POINT { X = screen.X, Y = screen.Y };
        ScreenToClient(_hwnd, &point);
        return new Point(point.X / _scale, point.Y / _scale);
    }

    private void Resized(int width, int height)
    {
        if (width <= 0 || height <= 0) return;
        _clientWidth = width;
        _clientHeight = height;
        _presenter?.Resize(width, height);
        _host?.Resize(width / _scale, height / _scale);
        // Drawn NOW rather than left to the loop: a live resize runs inside DefWindowProc and the
        // loop is not running, so this message is the only chance the content has to follow the edge.
        Present(IntPtr.Zero);
    }

    /// <summary>The caption buttons over a frame just drawn, in the theme's ink: the frame took its own scale off at its
    /// end, so they are drawn at the screen's (#3262).</summary>
    private void DrawCaptionButtons(DisplayListBuilder builder)
    {
        if (_host is null || _theme is null) return;
        CaptionButtons.Draw(builder, _clientWidth, _scale, _theme.TextPrimary.Resolve(_host.Settings.Mode, _host.Settings.Contrast),
            _hoveredCaption, IsZoomed(_hwnd));
    }

    /// <summary>Which caption button a client-space point (device pixels) is over, or 0.</summary>
    private nint CaptionButtonAt(int x, int y) =>
        _chrome == WindowChrome.Unified ? CaptionButtons.At(x, y, _clientWidth, _scale) : 0;

    /// <summary>Whether the app put something PRESSABLE under a point in the caption strip — a
    /// control of its own toolbar, which the click belongs to rather than to a window drag.</summary>
    private bool AppControlAt(float xDp, float yDp)
    {
        if (_host?.LastFrame is not { } frame) return false;
        var point = new Point(xDp, yDp);
        foreach (var region in frame.HitRegions) if (region.Bounds.Contains(point)) return true;
        foreach (var region in frame.TextRegions) if (region.Bounds.Contains(point)) return true;
        foreach (var region in frame.DragRegions) if (region.Bounds.Contains(point)) return true;
        foreach (var region in frame.LinkRegions) if (region.Bounds.Contains(point)) return true;
        foreach (var region in frame.ScrollRegions) if (region.Bounds.Contains(point)) return true;
        return false;
    }

    private void SetCaptionHover(nint code)
    {
        if (_hoveredCaption == code) return;
        _hoveredCaption = code;
        _host?.Invalidate();
        _paintRequested = true;
    }

    // ---- IME ----------------------------------------------------------------------------------

    /// <summary>
    /// The IME is ASSOCIATED only while what is typed is text: with a Japanese or Chinese method
    /// active, typing "k" over a button would otherwise open a composition for a chord. Re-associated
    /// with the window's default context the moment a field takes focus.
    /// </summary>
    private void SyncIme()
    {
        if (_host is null) return;
        var wanted = _host.TakesText;
        if (wanted == _imeAssociated) return;
        if (wanted) ImmAssociateContextEx(_hwnd, IntPtr.Zero, IACE_DEFAULT);
        else ImmAssociateContext(_hwnd, IntPtr.Zero);
        _imeAssociated = wanted;
    }

    /// <summary>The candidate window anchors under the caret — the CJK picker appears beneath the
    /// text being composed, not in a corner of the screen.</summary>
    private void PositionImeWindows(IntPtr context)
    {
        if (_host?.CaretRect() is not { } caret) return;
        var composition = new COMPOSITIONFORM
        {
            Style = CFS_POINT,
            CurrentPos = new POINT { X = (int)(caret.X * _scale), Y = (int)(caret.Y * _scale) },
        };
        ImmSetCompositionWindow(context, &composition);
        var candidate = new CANDIDATEFORM
        {
            Index = 0,
            Style = CFS_CANDIDATEPOS,
            CurrentPos = new POINT { X = (int)(caret.X * _scale), Y = (int)((caret.Y + caret.Height) * _scale) },
        };
        ImmSetCandidateWindow(context, &candidate);
    }

    private static string CompositionString(IntPtr context, uint kind)
    {
        var bytes = ImmGetCompositionStringW(context, kind, null, 0);
        if (bytes <= 0) return "";
        var buffer = new char[bytes / sizeof(char)];
        fixed (char* destination = buffer)
        {
            bytes = ImmGetCompositionStringW(context, kind, destination, (uint)bytes);
        }
        return bytes <= 0 ? "" : new string(buffer, 0, bytes / sizeof(char));
    }

    // ---- The window procedure -----------------------------------------------------------------

    [UnmanagedCallersOnly]
    private static nint WindowProcedure(IntPtr hwnd, uint message, nuint wParam, nint lParam)
    {
        var window = _current;
        if (window is null) return DefWindowProcW(hwnd, message, wParam, lParam);
        try
        {
            return window.Handle(hwnd, message, wParam, lParam);
        }
        catch (Exception error)
        {
            // An exception must not cross into user32: it would take the process down with no
            // managed stack anyone could read. Remembered, the loop is asked to stop, and Run rethrows.
            window._fault ??= error;
            window._closed = true;
            PostQuitMessage(1);
            return 0;
        }
    }

    /// <summary>Whether Windows still knows the finger or the pen <paramref name="id"/>.</summary>
    private static bool KnownToWindows(uint id) => GetPointerType(id, out _);

    private nint Handle(IntPtr hwnd, uint message, nuint wParam, nint lParam)
    {
        if (_touch.Touching && _host is not null)
        {
            // The mouse is heard beside the fingers, and says the person is back from wherever a finger's lift was lost.
            if (message is WM_MOUSEMOVE or WM_LBUTTONDOWN) _touch.LetGoOfTheGone(_host, KnownToWindows);
            // A system dialog ended the mode the window was in: every press ends, the mouse's among them, below.
            if (message == WM_CANCELMODE)
            {
                _touch.TakenAll(_host);
                _paintRequested = true;
            }
        }
        switch (message)
        {
            case WM_NCCALCSIZE when _chrome == WindowChrome.Unified && wParam != 0:
            {
                // Windows computes the frame; the TOP is put back where the window's edge is, so the
                // caption stops existing and the content owns the top edge. The side and bottom
                // borders stay — the shadow, the rounded corners and the resize grip live there.
                var parameters = (NCCALCSIZE_PARAMS*)lParam;
                var originalTop = parameters->Rect0.Top;
                var result = DefWindowProcW(hwnd, message, wParam, lParam);
                parameters->Rect0.Top = originalTop;
                // Maximised, the frame hangs off the screen by its own thickness; the content must not.
                if (IsZoomed(hwnd)) parameters->Rect0.Top += FrameThickness();
                return result;
            }

            case WM_NCHITTEST when _chrome == WindowChrome.Unified:
            {
                var fromWindows = DefWindowProcW(hwnd, message, wParam, lParam);
                if (fromWindows != HTCLIENT) return fromWindows;
                var point = new POINT { X = LoWord(lParam), Y = HiWord(lParam) };
                ScreenToClient(hwnd, &point);
                var frame = FrameThickness();
                if (_resizable && !IsZoomed(hwnd) && point.Y < frame)
                    return point.X < frame ? HTTOPLEFT : point.X >= _clientWidth - frame ? HTTOPRIGHT : HTTOP;
                if (point.Y < WindowInsets.TitleBarHeight * _scale)
                {
                    var button = CaptionButtonAt(point.X, point.Y);
                    if (button != 0) return button;
                    return AppControlAt(point.X / _scale, point.Y / _scale) ? HTCLIENT : HTCAPTION;
                }
                return HTCLIENT;
            }

            case WM_NCMOUSEMOVE when _chrome == WindowChrome.Unified:
            {
                SetCaptionHover((nint)wParam is HTMINBUTTON or HTMAXBUTTON or HTCLOSE ? (nint)wParam : 0);
                var track = new TRACKMOUSEEVENT { Size = (uint)sizeof(TRACKMOUSEEVENT), Flags = TME_LEAVE | TME_NONCLIENT, Track = hwnd };
                TrackMouseEvent(&track);
                break;
            }

            case WM_NCMOUSELEAVE:
                SetCaptionHover(0);
                break;

            case WM_NCLBUTTONDOWN when _chrome == WindowChrome.Unified
                && (nint)wParam is HTMINBUTTON or HTMAXBUTTON or HTCLOSE:
                // Ours to track: DefWindowProc would try to draw a caption button that is not there.
                _pressedCaption = (nint)wParam;
                return 0;

            case WM_NCLBUTTONUP when _chrome == WindowChrome.Unified && _pressedCaption != 0:
            {
                var released = (nint)wParam;
                if (released == _pressedCaption)
                {
                    var command = released switch
                    {
                        HTMINBUTTON => SC_MINIMIZE,
                        HTMAXBUTTON => IsZoomed(hwnd) ? SC_RESTORE : SC_MAXIMIZE,
                        _ => SC_CLOSE,
                    };
                    PostMessageW(hwnd, WM_SYSCOMMAND, command, 0);
                }
                _pressedCaption = 0;
                return 0;
            }

            case WM_SIZE:
                if (wParam != SIZE_MINIMIZED) Resized((int)(lParam & 0xFFFF), (int)((lParam >> 16) & 0xFFFF));
                // The two other kinds are said to pop-up windows about another window's maximize.
                if (wParam is SIZE_MINIMIZED or SIZE_RESTORED or SIZE_MAXIMIZED)
                    _lifecycle?.Minimized(wParam == SIZE_MINIMIZED);
                return 0;

            // The lifecycle's two other facts, noted on the way to the default procedure, which still shows the
            // window and moves the keyboard's focus as it always did.
            case WM_SHOWWINDOW:
                _lifecycle?.Shown(wParam != 0);
                break;

            case WM_ACTIVATE:
                _lifecycle?.Activated((wParam & 0xFFFF) != WA_INACTIVE);
                break;

            case WM_GETMINMAXINFO:
            {
                var info = (MINMAXINFO*)lParam;
                var frame = new RECT { Right = (int)(_minWidth * _scale), Bottom = (int)(_minHeight * _scale) };
                AdjustWindowRectExForDpi(&frame, _style, false, WS_EX_APPWINDOW, _dpi);
                info->MinTrackSize = new POINT { X = frame.Width, Y = frame.Height };
                return 0;
            }

            case WM_DPICHANGED:
            {
                // The monitor changed under the window, or its scale did: every dp is now a
                // different number of pixels. Windows suggests where the window should sit so it
                // keeps its size in inches; the host keeps its size in dp and rasters at the new scale.
                _dpi = (uint)HiWord(wParam);
                if (_dpi == 0) _dpi = 96;
                _scale = _dpi / BaseDpi;
                var suggested = (RECT*)lParam;
                SetWindowPos(hwnd, IntPtr.Zero, suggested->Left, suggested->Top, suggested->Width, suggested->Height,
                    SWP_NOZORDER | SWP_NOACTIVATE);
                if (_host is not null)
                {
                    _host.RenderScale = _scale;
                    _host.Invalidate();
                }
                return 0;
            }

            case WM_PAINT:
            {
                PAINTSTRUCT paint;
                var hdc = BeginPaint(hwnd, &paint);
                if (hdc != IntPtr.Zero && _host is not null && _presenter is not null) Present(hdc);
                EndPaint(hwnd, &paint);
                return 0;
            }

            case WM_ERASEBKGND:
                return 1;   // the frame paints every pixel; erasing first is a flash

            // A held pointer's cursor stays hidden, whatever asks for a shape (#1664).
            case WM_SETCURSOR when LoWord(lParam) == HTCLIENT && _hold.Holding:
                SetCursor(IntPtr.Zero);
                return 1;

            case WM_SETCURSOR when LoWord(lParam) == HTCLIENT && _host is not null:
            {
                POINT point;
                GetCursorPos(&point);
                ScreenToClient(hwnd, &point);
                Cursors.Apply(_cursorShown = _host.CursorAt(point.X / _scale, point.Y / _scale));
                return 1;
            }

            // A finger on the touchpad (#1662). Windows makes the wheel of these messages, so they go on to it.
            case WM_POINTERDOWN or WM_POINTERUPDATE or WM_POINTERUP or WM_POINTERLEAVE
                when _host is not null && KindOf(wParam) == PointerKind.Trackpad:
                OnTouchpad(message, (uint)LoWord(wParam), lParam);
                break;

            // A finger or a pen, as what it is (#3261). Read here, none of these becomes a mouse's message.
            case WM_POINTERDOWN or WM_POINTERUPDATE or WM_POINTERUP or WM_POINTERLEAVE
                when _host is not null && KindOf(wParam) is { } kind:
            {
                var at = new POINT { X = LoWord(lParam), Y = HiWord(lParam) };
                ScreenToClient(hwnd, &at);
                var (x, y) = (at.X, at.Y);
                var id = (uint)LoWord(wParam);
                var contact = new FingerAndPen.Contact(id, kind, (uint)(wParam >> 16) & 0xFFFF, x / _scale, y / _scale,
                    WindowsKeys.Modifiers(),
                    kind == PointerKind.Stylus && GetPointerPenInfo(id, out var pen) ? FingerAndPen.ReadingOf(pen) : default);
                if (message == WM_POINTERDOWN) _touch.LetGoOfTheGone(_host, KnownToWindows);
                switch (message)
                {
                    // A fingertip lands less exactly than a mouse: two taps are one double tap within a press's slop.
                    case WM_POINTERDOWN:
                        _touch.Down(_host, contact, () => CountClick(x, y, Touch.PressCancelSlop));
                        break;
                    case WM_POINTERUPDATE: _touch.Move(_host, contact); break;
                    case WM_POINTERUP: _touch.Up(_host, contact); break;
                    default: _touch.Leave(_host, contact); break;
                }
                // Over the caption Windows makes a mouse's messages of a pen, which light its buttons. Here it left them.
                SetCaptionHover(0);
                return 0;
            }

            // Another window took the finger or the pen. Which pointer it was is asked of the id alone: Windows may no
            // longer know what device it is.
            case WM_POINTERCAPTURECHANGED when _touch.Touching && !_touchpad.Has((uint)LoWord(wParam)) && _host is not null:
                _touch.Taken(_host, (uint)LoWord(wParam));
                _paintRequested = true;
                return 0;

            // …or the touchpad's, which is no finger of the window's from here on.
            case WM_POINTERCAPTURECHANGED when _touchpad.Has((uint)LoWord(wParam)) && _host is not null:
                _touchpad.Up(_host, (uint)LoWord(wParam), WindowsKeys.Modifiers(), Environment.TickCount64);
                break;

            case WM_MOUSEMOVE when _host is not null:
            {
                if (!_trackingLeave)
                {
                    // Crossing the window edge is the one pointer move Windows never delivers unasked
                    // — without this there is no WM_MOUSELEAVE, and the last hovered box keeps its
                    // Hover diff forever.
                    var track = new TRACKMOUSEEVENT { Size = (uint)sizeof(TRACKMOUSEEVENT), Flags = TME_LEAVE, Track = hwnd };
                    _trackingLeave = TrackMouseEvent(&track);
                }
                var (x, y) = PointOf(lParam);
                // A held pointer moves by its travel from the park, and the echo of its return there is no move (#1664).
                if (_hold.Holding)
                {
                    if (!_hold.Moved(x, y)) return 0;
                    (x, y) = _hold.At;
                }
                // What the pointer holds is what a code surface hears with its hover (#1084): Ctrl over a name
                // links it.
                _host.PointerMove(x / _scale, y / _scale, modifiers: Held());
                SyncHold(x, y);
                SetCaptionHover(0);
                return 0;
            }

            case WM_LBUTTONDOWN when _host is not null:
            {
                // Captured so a drag that leaves the window still reports its moves and its release —
                // the same guarantee AppKit's tracking mode gives the Mac for free.
                SetCapture(hwnd);
                _pressHeld = true;
                var (x, y) = PointOf(lParam);
                _host.PressDown(x / _scale, y / _scale, CountClick(x, y, within: 4), WindowsKeys.Modifiers());
                SyncHold(x, y);
                return 0;
            }

            case WM_LBUTTONUP when _host is not null:
            {
                // The press ends here, before the capture is given up: giving it up sends WM_CAPTURECHANGED too, and
                // a release is never a cancel.
                _pressHeld = false;
                ReleaseCapture();
                _pressedCaption = 0;
                var (x, y) = PointOf(lParam);
                // A held pointer lifts where it would be had the screen no edge, and its hold ends with the press.
                if (_hold.Holding) (x, y) = _hold.At;
                _host.PressUp(x / _scale, y / _scale);
                SyncHold(x, y);
                return 0;
            }

            // A secondary click asks for the menu of what it lands on (#1531), on the release, where Windows
            // opens its own context menus. Answered by nothing, it goes on to the default procedure.
            case WM_RBUTTONUP when _host is not null:
            {
                var (x, y) = PointOf(lParam);
                if (_host.ContextRequest(x / _scale, y / _scale)) return 0;
                break;
            }

            case WM_MOUSELEAVE:
                _trackingLeave = false;
                _host?.PointerLeave();
                return 0;

            case WM_MOUSEWHEEL when _host is not null:
            {
                // Wheel messages carry SCREEN coordinates, unlike every other mouse message.
                var point = new POINT { X = LoWord(lParam), Y = HiWord(lParam) };
                ScreenToClient(hwnd, &point);
                var notch = HiWord(wParam);
                var travel = WindowsKeys.WheelTravel(notch, _wheelLines);
                // Windows leaves Shift with a vertical wheel to the app, and every app it ships turns
                // it horizontal.
                var across = (LoWord(wParam) & MK_SHIFT) != 0;
                OnWheel(point, across ? travel : 0, across ? 0 : travel, notch);
                return 0;
            }

            case WM_MOUSEHWHEEL when _host is not null:
            {
                // The tilt wheel and a touchpad's sideways swipe: a positive delta moves to the right,
                // the opposite sense of the vertical wheel's.
                var point = new POINT { X = LoWord(lParam), Y = HiWord(lParam) };
                ScreenToClient(hwnd, &point);
                var notch = HiWord(wParam);
                OnWheel(point, -WindowsKeys.WheelTravel(notch, _wheelLines), 0, notch);
                return 0;
            }

            case WM_KEYDOWN or WM_SYSKEYDOWN when _host is not null:
            {
                // The named key first — Tab, Enter, Backspace, a chord the app declared. Only what
                // nothing claimed becomes text, so Space runs the focused button instead of typing
                // one into whatever field was last touched. The text arrives NEXT, as WM_CHAR, and
                // is swallowed when the key was already answered.
                var name = WindowsKeys.NameOf((uint)wParam);
                // Windows pressed it for a pinch, and no one else did.
                if (name == "Control" && (Held() & KeyModifiers.Command) == 0) break;
                // A modifier pressed with the pointer at rest: the code under it hears so (#1084).
                if (name is "Shift" or "Control" or "Alt") ModifiersChanged();
                var handled = name.Length > 0 && _host.KeyDown(name, Held());
                // Escape ends a held drag (#1664).
                if (_hold.Holding) SyncHold(_hold.At.X, _hold.At.Y);
                _swallowChar = handled;
                if (handled)
                {
                    // Drawn straight away rather than left to the next tick: a caret that appears a
                    // frame after the click reads as a slow app.
                    Present(IntPtr.Zero);
                    return 0;
                }
                break;   // Alt+F4, F10 and the system menu keep working
            }

            case WM_KEYUP or WM_SYSKEYUP when _host is not null && WindowsKeys.NameOf((uint)wParam) is "Shift" or "Control" or "Alt":
                // …and released, which the default procedure still sees (Alt's release opens the menu).
                ModifiersChanged();
                break;

            case WM_CHAR when _host is not null:
            {
                if (_swallowChar) { _swallowChar = false; return 0; }
                var character = (char)wParam;
                // A supplementary-plane character arrives as two messages; the pair is one string.
                if (char.IsHighSurrogate(character)) { _highSurrogate = character; return 0; }
                string text;
                if (char.IsLowSurrogate(character) && _highSurrogate != 0)
                {
                    text = new string([_highSurrogate, character]);
                    _highSurrogate = '\0';
                }
                else
                {
                    text = WindowsKeys.TypedText(character, Held());
                }
                if (text.Length > 0 && _host.TextInput(text)) Present(IntPtr.Zero);
                return 0;
            }

            case WM_SYSCHAR:
                // Alt+letter chords were offered to the app as WM_SYSKEYDOWN; the beep DefWindowProc
                // answers an unclaimed one with helps nobody. Alt+Space stays the system menu.
                if ((char)wParam == ' ') break;
                return 0;

            case WM_IME_STARTCOMPOSITION when _host is not null:
            {
                var context = ImmGetContext(hwnd);
                if (context != IntPtr.Zero)
                {
                    PositionImeWindows(context);
                    ImmReleaseContext(hwnd, context);
                }
                // Not passed on: the default composition window would draw the text a second time,
                // beside the marked run the field already shows.
                return 0;
            }

            case WM_IME_COMPOSITION when _host is not null:
            {
                var context = ImmGetContext(hwnd);
                if (context == IntPtr.Zero) break;
                try
                {
                    var changed = false;
                    // The platform finished composing: committed text enters the field. Handled here
                    // rather than by DefWindowProc, which would replay it as WM_CHARs — twice.
                    if (((uint)lParam & GCS_RESULTSTR) != 0)
                        changed |= _host.CommitText(CompositionString(context, GCS_RESULTSTR));
                    // The composition in flight changed ("" = cancelled).
                    if (((uint)lParam & GCS_COMPSTR) != 0)
                        changed |= _host.SetMarkedText(CompositionString(context, GCS_COMPSTR));
                    PositionImeWindows(context);
                    if (changed) Present(IntPtr.Zero);
                }
                finally
                {
                    ImmReleaseContext(hwnd, context);
                }
                return 0;
            }

            case WM_IME_ENDCOMPOSITION when _host is not null:
                if (_host.SetMarkedText("")) Present(IntPtr.Zero);
                return 0;

            // "In general, when you receive this message, you should check and reload any system parameter settings
            // that are used by your application": the four settings are read again on each, whichever section it
            // names, and a read in which nothing changed asks for nothing (#499).
            case WM_SETTINGCHANGE:
                RefreshWheelLines();
                FollowSystem();
                break;

            case WM_THEMECHANGED:
                FollowSystem();
                break;

            case TextScaleChanged:
                FollowSystem();
                return 0;

            case WM_ENTERSIZEMOVE:
                // Windows runs its own loop until the button comes up; a timer is what still fires
                // inside it, so motion keeps moving while the edge is dragged.
                SetTimer(hwnd, LiveResizeTimer, 16, IntPtr.Zero);
                break;

            case WM_EXITSIZEMOVE:
                KillTimer(hwnd, LiveResizeTimer);
                break;

            case WM_TIMER when wParam == LiveResizeTimer && _host is not null:
                if (_host.WantsFrame(Now())) Present(IntPtr.Zero);
                return 0;

            case WM_TIMER when wParam == TouchpadTimer && _host is not null:
                KillTimer(hwnd, TouchpadTimer);
                _touchpad.Quiet(_host, WindowsKeys.Modifiers());
                return 0;

            case WM_COPYDATA:
            {
                var data = (COPYDATASTRUCT*)lParam;
                // Any program may send this message. Only the shell's own hand-over is a link, and another one is refused
                // before the window comes forward or the app hears anything.
                if (data is null || data->Data != WindowsDeepLinks.LinkData) return 0;
                if (data->Bytes != IntPtr.Zero && data->Size >= sizeof(char))
                {
                    var text = new string((char*)data->Bytes, 0, (int)(data->Size / sizeof(char)));
                    // Answered before the app hears it. The process that sent it waits for this answer, for a while: an app
                    // that is slow with a link it took would be opened a second time, with the same link (#2734).
                    ReplyMessage(1);
                    ComeForward();
                    OnCopyData?.Invoke(text.TrimEnd('\0'));
                }
                return 1;
            }

            // UI Automation asks for the window's provider; any other object id (an MSAA client's) is left to the
            // default procedure, which serves it from this same provider through UI Automation's proxy.
            case WM_GETOBJECT when _accessibility is not null && UiaBridge.AsksForUia(lParam):
                return _accessibility.Answer(wParam, lParam);

            case WM_CLOSE:
                DestroyWindow(hwnd);
                return 0;

            // Something else took the mouse while the button was held (Alt+Tab, a system dialog, another window's
            // SetCapture), or the system cancelled the mode the capture was for: the release goes elsewhere, so the
            // press ends here with a cancel, as a touch the system takes away does on iOS and Android (#2428). A held
            // drag is such a press, and its hold ends with it (#1664).
            case WM_CAPTURECHANGED or WM_CANCELMODE when _pressHeld && _host is not null:
                _pressHeld = false;
                if (message == WM_CANCELMODE) ReleaseCapture();
                _host.PointerCancel();
                if (_hold.Holding) SyncHold(_hold.At.X, _hold.At.Y);
                _paintRequested = true;
                return message == WM_CANCELMODE ? DefWindowProcW(hwnd, message, wParam, lParam) : 0;

            case WM_DESTROY:
                _accessibility?.Dispose();
                _accessibility = null;
                _fileDrop?.Revoke();
                _fileDrop = null;
                _closed = true;
                _lifecycle?.Destroyed();
                PostQuitMessage(0);
                return 0;
        }
        return DefWindowProcW(hwnd, message, wParam, lParam);
    }

    /// <summary>
    /// Reads the person's settings again and hands the read to the follower, which lays over the host what the system
    /// changed and keeps what the app chose (#499). When that moved the mode, the title bar follows it; a component that
    /// shows the mode reads it from the frame. The controller is not told: what it is given is the app's choice, and
    /// the system's mode handed to it would stop the window following the system (#2613).
    /// </summary>
    private void FollowSystem()
    {
        if (_host is null || _settings is null || _follower is null) return;
        var before = _host.Settings;
        _follower.Follow(_settings.Read());
        var now = _host.Settings;
        if (now == before) return;
        // Written only when a read changed what the host draws at: the line the settings tests and a run on the
        // Windows runner read to know the broadcast reached the follower (#499).
        Console.WriteLine($"[photon] the system's settings reached the host: {now}");
        if (now.Mode != before.Mode) WindowsTheme.ApplyToTitleBar(_hwnd, now.Mode);
    }

    /// <summary>The settings the window's frame draws at, for a test that drives the system's (#499). Read across
    /// threads: the record is immutable and the reference is replaced whole.</summary>
    internal SystemSettings? Settings => _host?.Settings;
}
