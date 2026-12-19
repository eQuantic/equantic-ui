using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Shell.Windows;
using eQuantic.UI.Primitives;
using FluentAssertions;
using static eQuantic.UI.Native.Shell.Windows.Win32;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// A drag held on a real Windows window (#1664): the system's own mouse, driven through <c>SendInput</c>, presses on a
/// listener that holds the pointer and travels left far past the screen's edge. The listener hears the whole travel,
/// the cursor is hidden while it is held, and it shows again where the hold began. It moves the machine's cursor, so it
/// runs only where the host allows it (<see cref="PointerDrivenWindowsFactAttribute"/>).
/// </summary>
[SupportedOSPlatform("windows")]
public unsafe class HeldPointerWindowTests
{
    /// <summary>A page that is one holding listener over the whole window, recording what it hears.</summary>
    private sealed class Orbit : StatefulComponent
    {
        private readonly object _gate = new();
        private readonly List<PointerEvent> _heard = [];

        public PointerEvent[] Heard
        {
            get
            {
                lock (_gate) return [.. _heard];
            }
        }

        private void Hear(PointerEvent e)
        {
            lock (_gate) _heard.Add(e);
        }

        public override VisualNode Build(ComponentContext context) =>
            new Listener(new Box(new BoxStyle
            {
                Width = 480,
                Height = 360,
                Background = new ColorToken(Color.FromRgb(0x20, 0x30, 0x40)),
            }))
            {
                HoldsPointer = true,
                Behavior = HitTestBehavior.Opaque,
                OnPointerDown = Hear,
                OnPointerMove = Hear,
                OnPointerUp = Hear,
                OnPointerCancel = Hear,
            };
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MouseInput
    {
        public int Dx;
        public int Dy;
        public uint MouseData;
        public uint Flags;
        public uint Time;
        public IntPtr ExtraInfo;
    }

    /// <summary>An <c>INPUT</c> of the mouse's kind, at the union's place on a 64-bit process.</summary>
    [StructLayout(LayoutKind.Explicit)]
    private struct Input
    {
        [FieldOffset(0)] public uint Type;
        [FieldOffset(8)] public MouseInput Mouse;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct CursorInfo
    {
        public uint Size;
        public uint Flags;
        public IntPtr Cursor;
        public POINT At;
    }

    private const uint InputMouse = 0;
    private const uint MouseMove = 0x0001;
    private const uint MouseLeftDown = 0x0002;
    private const uint MouseLeftUp = 0x0004;
    private const uint InputKeyboard = 1;
    private const int VirtualScreenLeft = 76;

    [DllImport("user32.dll", SetLastError = true)]
    private static extern uint SendInput(uint count, Input* inputs, int size);

    [DllImport("user32.dll")]
    private static extern int GetSystemMetrics(int index);

    [DllImport("user32.dll")]
    private static extern bool GetCursorInfo(CursorInfo* info);

    [DllImport("user32.dll")]
    private static extern void keybd_event(byte key, byte scan, uint flags, nuint extra);

    private static void Mouse(uint flags, int dx = 0, int dy = 0)
    {
        var input = new Input { Type = InputMouse, Mouse = new MouseInput { Dx = dx, Dy = dy, Flags = flags } };
        SendInput(1, &input, Marshal.SizeOf<Input>()).Should().Be(1u, "the system takes the mouse's input");
    }

    private static POINT Cursor()
    {
        POINT at;
        GetCursorPos(&at);
        return at;
    }

    /// <summary>What a drive saw: the listener's events, where it pressed on the screen, the window's scale, whether
    /// the cursor was hidden in the middle of the hold, and where the cursor was once it ended.</summary>
    private sealed record Drive(PointerEvent[] Heard, POINT Start, float Scale, bool HiddenWhileHeld, POINT After);

    /// <summary>Opens the window, presses at its centre, runs <paramref name="steps"/> with the button down, releases,
    /// and closes it, leaving the person's cursor where it was.</summary>
    private static Drive Run(Action<POINT> steps)
    {
        var className = "EQPhoton.Hold." + Guid.NewGuid().ToString("N");
        var page = new Orbit();
        Exception? failure = null;
        var window = new Thread(() =>
        {
            try
            {
                new PhotonWindow(className, "Hold", 480, 360).Run(page, PhotonTheme.Instance, ThemeMode.Light);
            }
            catch (Exception error)
            {
                failure = error;
            }
        });
        window.SetApartmentState(ApartmentState.STA);
        window.Start();

        var original = Cursor();
        var hwnd = IntPtr.Zero;
        Drive drive;
        bool closed;
        try
        {
            for (var wait = 0; wait < 200 && hwnd == IntPtr.Zero; wait++)
            {
                Thread.Sleep(50);
                hwnd = FindWindowW(className, null);
            }
            hwnd.Should().NotBe(IntPtr.Zero, "the window opens");
            Thread.Sleep(600);
            SetWindowPos(hwnd, new IntPtr(-1), 0, 0, 0, 0, 0x0001 | 0x0002 | 0x0040);
            var scale = GetDpiForWindow(hwnd) / 96f;

            RECT client;
            GetClientRect(hwnd, &client);
            var start = new POINT { X = client.Right / 2, Y = client.Bottom / 2 };
            ClientToScreen(hwnd, &start);
            SetCursorPos(start.X, start.Y);
            Thread.Sleep(150);
            Mouse(MouseLeftDown);
            Thread.Sleep(150);

            steps(start);
            CursorInfo info;
            info.Size = (uint)sizeof(CursorInfo);
            GetCursorInfo(&info);
            var hidden = info.Cursor == IntPtr.Zero;

            Mouse(MouseLeftUp);
            Thread.Sleep(400);
            drive = new Drive(page.Heard, start, scale, hidden, Cursor());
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
        return drive;
    }

    /// <summary>Where on the screen, in physical pixels, a position the listener heard is: its origin is read from the
    /// press, which went down at <see cref="Drive.Start"/>.</summary>
    private static (float X, float Y) OnScreen(Drive drive, Point position)
    {
        var down = drive.Heard.First(e => e.Phase == PointerPhase.Down).Position;
        return (drive.Start.X + (position.X - down.X) * drive.Scale, drive.Start.Y + (position.Y - down.Y) * drive.Scale);
    }

    [PointerDrivenWindowsFact]
    public void AnOrbitDraggedPastTheScreensEdge_KeepsTurning_AndTheCursorComesBackWhereTheHoldBegan()
    {
        var screenLeft = GetSystemMetrics(VirtualScreenLeft);
        var drive = Run(start =>
        {
            // Twice the way to the left edge of every screen, in moves a hand would make.
            var steps = Math.Min(600, (start.X - screenLeft) * 2 / 60 + 20);
            for (var step = 0; step < steps; step++)
            {
                Mouse(MouseMove, dx: -60);
                Thread.Sleep(12);
            }
        });

        var moves = drive.Heard.Where(e => e.Phase == PointerPhase.Move).ToArray();
        moves.Should().NotBeEmpty();
        var last = moves[^1];
        OnScreen(drive, last.Position).X.Should().BeLessThan(screenLeft,
            "a held drag goes on past the screen's left edge, where the cursor would have stopped");
        moves.Sum(e => e.Delta.X).Should().BeApproximately(last.Position.X - drive.Heard[0].Position.X, 0.5f,
            "the deltas add up to the travel");
        drive.HiddenWhileHeld.Should().BeTrue("the cursor hides while the pointer is held");
        drive.Heard[^1].Phase.Should().Be(PointerPhase.Up);

        // The hold began at the first move past the slop (Windows also reports a move that went nowhere right after
        // the press): the cursor shows again there.
        var down = drive.Heard[0].Position;
        var first = moves.First(e =>
            MathF.Sqrt(MathF.Pow(e.Position.X - down.X, 2) + MathF.Pow(e.Position.Y - down.Y, 2)) > Touch.PressCancelSlop);
        var began = OnScreen(drive, first.Position);
        drive.After.X.Should().BeCloseTo((int)MathF.Round(began.X), 2);
        drive.After.Y.Should().BeCloseTo((int)MathF.Round(began.Y), 2);
    }

    [PointerDrivenWindowsFact]
    public void Escape_EndsAHeldDrag_AsACancel_AndTheCursorShowsAgain()
    {
        var drive = Run(_ =>
        {
            for (var step = 0; step < 10; step++)
            {
                Mouse(MouseMove, dx: -40);
                Thread.Sleep(12);
            }
            keybd_event(0x1B, 0, 0, 0);
            keybd_event(0x1B, 0, 2, 0);
            Thread.Sleep(200);
            Mouse(MouseMove, dx: -40);
            Thread.Sleep(100);
        });

        drive.Heard.Select(e => e.Phase).Distinct().Should().Equal(
            PointerPhase.Down, PointerPhase.Move, PointerPhase.Cancel);
        drive.HiddenWhileHeld.Should().BeFalse("the hold ended at Escape, and the cursor shows again");
    }

    /// <summary>
    /// The system cancels the mode a held drag's capture was for, as it does when a dialog takes the screen (#2428):
    /// the press ends with a cancel, and its hold ends with it, so the cursor shows again (#1664). The window's own
    /// release of the capture that follows is no second cancel.
    /// </summary>
    [PointerDrivenWindowsFact]
    public void AHeldDragWhoseModeTheSystemCancels_EndsAsACancel_AndTheCursorShowsAgain()
    {
        var drive = Run(_ =>
        {
            for (var step = 0; step < 10; step++)
            {
                Mouse(MouseMove, dx: -40);
                Thread.Sleep(12);
            }
            // Nothing moves after it: a move syncs the hold on its own, and would show the cursor whoever ended it.
            PostMessageW(FindWindowW(null, "Hold"), WM_CANCELMODE, 0, 0);
            Thread.Sleep(300);
        });

        var phases = drive.Heard.Select(e => e.Phase).ToArray();
        phases.Distinct().Should().Equal(PointerPhase.Down, PointerPhase.Move, PointerPhase.Cancel);
        phases.Count(phase => phase == PointerPhase.Cancel).Should().Be(1, "the press ends once");
        drive.HiddenWhileHeld.Should().BeFalse("the hold ended with the press the system cancelled, and the cursor shows again");
    }
}
