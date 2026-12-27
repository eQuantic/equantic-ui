using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using FluentAssertions;
using static eQuantic.UI.Native.Shell.Windows.Win32;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// A point of the SCREEN, asked by a test of a real Windows window (#2628). What answers there is whatever is on top,
/// and a test's window need not be: on the CI's machine its console and Windows' own cover for a contrast change both
/// stood over one. So a test that asks puts its window on top first, and one whose answer is another window says whose
/// it is.
/// </summary>
[SupportedOSPlatform("windows")]
internal static unsafe class ScreenPoint
{
    private const uint NoSize = 0x0001;
    private const uint NoMove = 0x0002;
    private const uint Shown = 0x0040;
    private const uint RootAncestor = 2;
    private static readonly IntPtr Topmost = new(-1);

    [DllImport("user32.dll")]
    private static extern IntPtr WindowFromPoint(POINT point);

    [DllImport("user32.dll")]
    private static extern IntPtr GetAncestor(IntPtr hwnd, uint flags);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetClassNameW(IntPtr hwnd, char* text, int length);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetWindowTextW(IntPtr hwnd, char* text, int length);

    /// <summary>Puts <paramref name="hwnd"/> over every other window, the ones that stay on top included, where it is and
    /// at its size, and shows it: the shell creates its window hidden, and shows it once it can draw.</summary>
    public static void PutOnTop(IntPtr hwnd) =>
        SetWindowPos(hwnd, Topmost, 0, 0, 0, 0, NoSize | NoMove | Shown).Should().BeTrue("the window goes on top");

    /// <summary>The top-level window that answers at <paramref name="point"/>.</summary>
    public static IntPtr WindowAt(POINT point) => GetAncestor(WindowFromPoint(point), RootAncestor);

    /// <summary>A window in words a failure can be read by: its title, its class and its process.</summary>
    public static string Describe(IntPtr hwnd)
    {
        if (hwnd == IntPtr.Zero) return "no window";
        const int length = 256;
        var text = stackalloc char[length];
        var title = new string(text, 0, GetWindowTextW(hwnd, text, length));
        var className = new string(text, 0, GetClassNameW(hwnd, text, length));
        GetWindowThreadProcessId(hwnd, out var process);
        return $"the window \"{title}\" of class {className}, of {ProcessName((int)process)}";
    }

    /// <summary>A process by its name and id, or by its id alone once it has gone.</summary>
    public static string ProcessName(int id)
    {
        try
        {
            using var process = Process.GetProcessById(id);
            return $"{process.ProcessName} ({id})";
        }
        catch (ArgumentException)
        {
            return $"process {id}";
        }
    }
}
