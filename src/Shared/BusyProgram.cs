using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace eQuantic.UI;

/// <summary>
/// Starts a program that was just written, once nothing holds its file open for writing. Linux refuses to start a file any
/// process has open for writing ("Text file busy"), and a process another thread forked while the program was being
/// written holds it until it execs, a few milliseconds later. A build starts such programs, the embedded bun first among
/// them: the start was refused, and the step failed with MSB6003 (#2680) or the bundle with "bun's bundle worker stopped"
/// (#2805).
/// <para>
/// One source for the product, compiled into each assembly that starts one: the SDKs' tasks, which MSBuild loads as
/// netstandard2.0, eqc, and the package that hydrates a page in a test.
/// </para>
/// </summary>
internal static class BusyProgram
{
    /// <summary>
    /// What <paramref name="start"/> answers, asked again while Linux refuses it because the program is open for writing.
    /// Any other refusal is the caller's at once, and so is that one after ten seconds: a forked process lets go when it
    /// execs, which takes milliseconds, so by then it is a file something keeps writing, and the start says so.
    /// </summary>
    public static T StartedOnceLetGo<T>(Func<T> start) => StartedOnceLetGo(start, TimeSpan.FromSeconds(10));

    /// <summary>The same, for as long as <paramref name="deadline"/> says.</summary>
    internal static T StartedOnceLetGo<T>(Func<T> start, TimeSpan deadline)
    {
        var refused = Stopwatch.StartNew();
        while (true)
        {
            try
            {
                return start();
            }
            catch (Win32Exception busy) when (busy.NativeErrorCode == TextFileBusy
                && RuntimeInformation.IsOSPlatform(OSPlatform.Linux) && refused.Elapsed < deadline)
            {
                Thread.Sleep(10);
            }
        }
    }

    /// <summary>The <c>errno</c> Linux answers a start with while the program is open for writing somewhere.</summary>
    private const int TextFileBusy = 26;
}
