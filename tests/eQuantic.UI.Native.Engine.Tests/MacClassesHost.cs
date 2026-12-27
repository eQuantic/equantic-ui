using System.Runtime.Versioning;
using eQuantic.UI.Native.Shell.MacOS;
using static eQuantic.UI.Native.Shell.Apple.ObjC;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// The program <see cref="MacClassesTests"/> starts: several threads ask at one moment for the Objective-C classes the shell
/// makes, before anything has loaded AppKit, and it writes what each was handed. A process of its own because a class is made
/// once in a process and AppKit stays loaded in it, so a test host whose other tests came first proves nothing.
/// </summary>
[SupportedOSPlatform("macos")]
internal static class MacClassesHost
{
    /// <summary>The argument that makes this assembly ask for the classes.</summary>
    public const string Flag = "--mac-classes";

    /// <summary>How many threads ask.</summary>
    public const int Askers = 8;

    public static int Run()
    {
        var said = new string[Askers];
        using var together = new Barrier(Askers);
        var threads = Enumerable.Range(0, Askers).Select(asker => new Thread(() =>
        {
            together.SignalAndWait();
            var view = Seen(PhotonContentView.Register(), "EQPhotonContentView", "firstRectForCharacterRange:actualRange:", "setNeedsDisplay:");
            together.SignalAndWait();
            var element = Seen(PhotonAccessibility.ElementClass(), "EQAXElement", "accessibilityPerformDecrement", "setAccessibilityLabel:");
            said[asker] = $"view: {view}, element: {element}";
        })).ToArray();
        foreach (var thread in threads) thread.Start();
        foreach (var thread in threads) thread.Join();
        foreach (var line in said) System.Console.WriteLine(line);
        return 0;
    }

    /// <summary>What a thread sees of the class it is handed: that it is the one its name finds, which a class not registered
    /// yet is not, nor one of two that two threads made, and that it answers one of the methods the shell adds and one of the
    /// class it stands under.</summary>
    private static string Seen(IntPtr cls, string name, string added, string inherited) =>
        $"{cls == objc_getClass(name)} {Answers(cls, added)} {Answers(cls, inherited)}";

    private static bool Answers(IntPtr cls, string method) => SendBool(cls, Sel("instancesRespondToSelector:"), Sel(method));
}
