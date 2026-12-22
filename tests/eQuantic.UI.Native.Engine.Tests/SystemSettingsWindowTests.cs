using System.Diagnostics;
using System.Runtime.Versioning;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Shell.Windows;
using eQuantic.UI.Primitives;
using FluentAssertions;
using static eQuantic.UI.Native.Shell.Windows.Win32;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// A real Windows window follows what the person changes in the session's settings while it is open (#499): the
/// test changes them as Settings does, through <c>SystemParametersInfoW</c> with <c>SPIF_UPDATEINIFILE | SPIF_SENDCHANGE</c>, as Settings writes them, which
/// broadcasts <c>WM_SETTINGCHANGE</c> to every top-level window, and puts each back as it found it. What it asserts
/// is that the change asked for what it needs: the component that reads <c>context.ReducedMotion</c> BUILT again
/// with the new answer, since Photon draws every frame and a frame's pixels would come whether or not it followed;
/// and the contrast, which no build reads, as the settings the window's frames draw at. It changes the session for
/// everyone at the machine, so it runs only where the host allows it (<see cref="SettingsDrivenWindowsFactAttribute"/>).
/// </summary>
[SupportedOSPlatform("windows")]
public unsafe class SystemSettingsWindowTests
{
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(15);

    /// <summary>A screen that reads the person's request for less motion, and records each build's answer.</summary>
    private sealed class MotionReader : StatelessComponent
    {
        private readonly object _gate = new();
        private readonly List<bool> _builds = [];

        public bool[] Builds
        {
            get
            {
                lock (_gate) return [.. _builds];
            }
        }

        public override VisualNode Build(ComponentContext context)
        {
            lock (_gate) _builds.Add(context.ReducedMotion);
            return new Box(new BoxStyle { Width = 320, Height = 240 });
        }
    }

    /// <summary>Opens a window over <paramref name="page"/>, runs <paramref name="drive"/> while it is open, and closes it.</summary>
    private static void WithWindow(VisualNode page, Action<PhotonWindow> drive)
    {
        var className = "EQPhoton.Settings." + Guid.NewGuid().ToString("N");
        var window = new PhotonWindow(className, "Settings", 320, 240);
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            try
            {
                // Null: the window's mode follows the system's, as an app's does when it fixes none.
                window.Run(page, PhotonTheme.Instance, mode: null);
            }
            catch (Exception error)
            {
                failure = error;
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();

        var hwnd = IntPtr.Zero;
        bool closed;
        try
        {
            for (var wait = 0; wait < 200 && (hwnd == IntPtr.Zero || window.FramesPresented == 0); wait++)
            {
                Thread.Sleep(50);
                hwnd = FindWindowW(className, null);
            }
            hwnd.Should().NotBe(IntPtr.Zero, "the window opens");
            drive(window);
        }
        finally
        {
            if (hwnd != IntPtr.Zero) PostMessageW(hwnd, WM_CLOSE, 0, 0);
            closed = thread.Join(TimeSpan.FromSeconds(30));
        }
        closed.Should().BeTrue("the window closes");
        failure.Should().BeNull();
    }

    private static bool Eventually(Func<bool> condition)
    {
        var until = DateTime.UtcNow + Patience;
        while (DateTime.UtcNow < until)
        {
            if (condition()) return true;
            Thread.Sleep(50);
        }
        return condition();
    }

    private static bool ClientAreaAnimation()
    {
        int on = 1;
        SystemParametersInfoW(SPI_GETCLIENTAREAANIMATION, 0, &on, 0).Should().BeTrue("the session answers its animation setting");
        return on != 0;
    }

    /// <summary>Writes client-area animations and broadcasts the change. The value travels in the pointer itself, as
    /// <c>SPI_SETCLIENTAREAANIMATION</c> takes it.</summary>
    private static void SetClientAreaAnimation(bool on) =>
        SystemParametersInfoW(SPI_SETCLIENTAREAANIMATION, 0, (void*)(on ? 1 : 0), SPIF_UPDATEINIFILE | SPIF_SENDCHANGE)
            .Should().BeTrue("the session takes the animation setting");

    [SettingsDrivenWindowsFact]
    public void AnimationEffectsTurnedOff_BuildTheReaderAgainWithLessMotion_AndTurnedOn_WithoutIt()
    {
        var original = ClientAreaAnimation();
        var page = new MotionReader();
        try
        {
            // From the state the test chose, whatever the machine had.
            SetClientAreaAnimation(true);
            WithWindow(page, window =>
            {
                Eventually(() => window.Settings is { ReducedMotion: false }).Should().BeTrue(
                    "the window opens at the session's setting, animations on");
                var before = page.Builds.Length;
                before.Should().BeGreaterThan(0);
                page.Builds[^1].Should().BeFalse();

                SetClientAreaAnimation(false);
                Eventually(() => page.Builds.Length > before && page.Builds[^1]).Should().BeTrue(
                    "animations turned off broadcast WM_SETTINGCHANGE, and the reader built again reading less motion");

                var during = page.Builds.Length;
                SetClientAreaAnimation(true);
                Eventually(() => page.Builds.Length > during && !page.Builds[^1]).Should().BeTrue(
                    "turned back on, the reader built again without it");
            });
        }
        finally
        {
            SetClientAreaAnimation(original);
        }
    }

    [SettingsDrivenWindowsFact]
    public void AContrastThemeTurnedOn_IsTheContrastTheNextFrameDrawsAt()
    {
        var original = HighContrast();
        var wasOn = (original.Flags & HCF_HIGHCONTRASTON) != 0;
        try
        {
            SetHighContrast(original, on: false);
            WithWindow(new MotionReader(), window =>
            {
                Eventually(() => window.Settings is { Contrast: ContrastLevel.Standard }).Should().BeTrue(
                    "the window opens with the contrast theme off");

                SetHighContrast(original, on: true);
                Eventually(() => window.Settings is { Contrast: ContrastLevel.More }).Should().BeTrue(
                    "a contrast theme turned on reaches the settings the window's frames draw at");

                SetHighContrast(original, on: false);
                Eventually(() => window.Settings is { Contrast: ContrastLevel.Standard }).Should().BeTrue(
                    "and turned off, it leaves them");
            });
        }
        finally
        {
            SetHighContrast(original, wasOn);
        }
    }

    private static HIGHCONTRASTW HighContrast()
    {
        var contrast = new HIGHCONTRASTW { Size = (uint)sizeof(HIGHCONTRASTW) };
        SystemParametersInfoW(SPI_GETHIGHCONTRAST, contrast.Size, &contrast, 0).Should().BeTrue(
            "the session answers its contrast setting");
        return contrast;
    }

    /// <summary>The program Windows changes the contrast theme with, named as its process is.</summary>
    private const string ContrastProgram = "sethc";

    /// <summary>
    /// Turns the high contrast feature on or off and broadcasts the change, keeping every other flag and the
    /// scheme the session had, and returns once Windows has FINISHED it (#2628). The call only starts the change: it
    /// leaves <see cref="ContrastProgram"/> running, which covers the whole screen while the theme moves and exits when
    /// it has. A test that ended there left its cover over the next test's window, and of two changes under way at
    /// once the last one asked for is not always the one that stays.
    /// </summary>
    private static void SetHighContrast(HIGHCONTRASTW original, bool on)
    {
        var contrast = original;
        contrast.Flags = on ? original.Flags | HCF_HIGHCONTRASTON : original.Flags & ~HCF_HIGHCONTRASTON;
        SystemParametersInfoW(SPI_SETHIGHCONTRAST, contrast.Size, &contrast, SPIF_UPDATEINIFILE | SPIF_SENDCHANGE)
            .Should().BeTrue("the session takes the contrast setting");
        Eventually(() => !IsRunning(ContrastProgram)).Should().BeTrue("Windows finishes changing the contrast theme");
        ((HighContrast().Flags & HCF_HIGHCONTRASTON) != 0).Should().Be(on, "the session is left at the setting asked for");
    }

    private static bool IsRunning(string program)
    {
        var processes = Process.GetProcessesByName(program);
        foreach (var process in processes) process.Dispose();
        return processes.Length > 0;
    }
}
