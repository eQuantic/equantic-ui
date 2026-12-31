using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using eQuantic.UI.Native.Shell.Windows;
using eQuantic.UI.Primitives;
using FluentAssertions;
using static eQuantic.UI.Native.Shell.Windows.Win32;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// A real Windows window a test drives with the system's own input: opened on a thread of its own, put over every other
/// window so the input lands on it, and closed at the end with the person's cursor back where it was.
/// </summary>
[SupportedOSPlatform("windows")]
internal sealed unsafe class DrivenWindow
{
    private readonly IntPtr _hwnd;

    private DrivenWindow(IntPtr hwnd)
    {
        _hwnd = hwnd;
        Scale = GetDpiForWindow(hwnd) / 96f;
    }

    /// <summary>The window's physical pixels to a dp.</summary>
    public float Scale { get; }

    /// <summary>The point of the screen, in physical pixels, at (<paramref name="x"/>, <paramref name="y"/>) dp of the
    /// window's content.</summary>
    public POINT OnScreen(float x, float y)
    {
        var point = new POINT { X = (int)MathF.Round(x * Scale), Y = (int)MathF.Round(y * Scale) };
        ClientToScreen(_hwnd, &point);
        return point;
    }

    /// <summary>The colour the screen shows at (<paramref name="x"/>, <paramref name="y"/>) dp of the window's
    /// content.</summary>
    public Color Shown(float x, float y)
    {
        var at = OnScreen(x, y);
        var screen = GetDC(IntPtr.Zero);
        var pixel = GetPixel(screen, at.X, at.Y);
        ReleaseDC(IntPtr.Zero, screen);
        return Color.FromRgb((byte)pixel, (byte)(pixel >> 8), (byte)(pixel >> 16));
    }

    [DllImport("user32.dll")]
    private static extern IntPtr GetDC(IntPtr hwnd);

    [DllImport("user32.dll")]
    private static extern int ReleaseDC(IntPtr hwnd, IntPtr context);

    [DllImport("gdi32.dll")]
    private static extern uint GetPixel(IntPtr context, int x, int y);

    /// <summary>Whether the window is the one the keyboard goes to.</summary>
    public bool InFront => GetForegroundWindow() == _hwnd;

    /// <summary>Leaves the window over the others and gives the keyboard to the desktop, as it is when the person was
    /// working elsewhere.</summary>
    public void SendTheKeyboardAway() => SetForegroundWindow(GetShellWindow());

    [DllImport("user32.dll")]
    private static extern bool SetForegroundWindow(IntPtr hwnd);

    /// <summary>Sends the window a message of the system's, through its queue.</summary>
    public void Post(uint message) => PostMessageW(_hwnd, message, 0, 0);

    /// <summary>The content's size in dp.</summary>
    public Size Content
    {
        get
        {
            RECT client;
            GetClientRect(_hwnd, &client);
            return new Size(client.Right / Scale, client.Bottom / Scale);
        }
    }

    public static POINT Cursor
    {
        get
        {
            POINT at;
            GetCursorPos(&at);
            return at;
        }
    }

    /// <summary>Opens <paramref name="root"/> in a window of <paramref name="width"/> by <paramref name="height"/> dp,
    /// runs <paramref name="drive"/> over it, and closes it.</summary>
    public static void Run(VisualNode root, float width, float height, Action<DrivenWindow> drive,
        WindowChrome chrome = WindowChrome.Standard)
    {
        var className = "EQPhoton.Driven." + Guid.NewGuid().ToString("N");
        Exception? failure = null;
        var window = new Thread(() =>
        {
            try
            {
                new PhotonWindow(className, "Driven", width, height, chrome).Run(root, PhotonTheme.Instance, ThemeMode.Light);
            }
            catch (Exception error)
            {
                failure = error;
            }
        });
        window.SetApartmentState(ApartmentState.STA);
        window.Start();

        var original = Cursor;
        var hwnd = IntPtr.Zero;
        bool closed;
        try
        {
            // The shell shows its window once it can draw, which a cold start takes seconds to reach: input sent before
            // it lands on a window with nothing in it, and is heard by nobody.
            var shown = false;
            for (var wait = 0; wait < 600 && !shown; wait++)
            {
                Thread.Sleep(50);
                hwnd = FindWindowW(className, null);
                shown = hwnd != IntPtr.Zero && IsWindowVisible(hwnd);
            }
            shown.Should().BeTrue("the window opens and shows what it draws");
            Thread.Sleep(400);
            ScreenPoint.PutOnTop(hwnd);
            drive(new DrivenWindow(hwnd));
        }
        finally
        {
            if (hwnd != IntPtr.Zero) PostMessageW(hwnd, WM_CLOSE, 0, 0);
            closed = window.Join(TimeSpan.FromSeconds(30));
            SetCursorPos(original.X, original.Y);
        }

        // Asked after the cleanup, of a drive that finished, so a failure of the drive is the one reported.
        closed.Should().BeTrue("the window closes");
        failure.Should().BeNull();
    }
}
