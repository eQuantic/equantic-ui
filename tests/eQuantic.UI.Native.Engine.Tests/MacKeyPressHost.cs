using System.Globalization;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using eQuantic.UI.Components;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Shell.MacOS;
using eQuantic.UI.Primitives;
using static eQuantic.UI.Native.Shell.Apple.ObjC;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// The program <see cref="MacKeyPressTests"/> starts: it delivers one key press to the shell's own view on this
/// process's MAIN thread, where AppKit delivers every one, and writes the chords that ran.
/// <para>
/// A process of its own because the view asks the event what its key types without modifiers, and AppKit answers that on
/// the main thread, waiting for it from any other. A test host's main thread takes no such work, so the question asked
/// from a test never came back, and the run stood until it was cancelled (#2629).
/// </para>
/// </summary>
[SupportedOSPlatform("macos")]
internal static partial class MacKeyPressHost
{
    /// <summary>The argument that makes this assembly deliver a press: the key's code, its modifiers, the characters the
    /// press types and the ones it types with Shift alone, both empty for what this machine's layout answers, and then
    /// the key of each chord the frame binds with those modifiers.</summary>
    public const string Flag = "--mac-key-press";

    private const ulong KeyDown = 10;

    [LibraryImport("/System/Library/Frameworks/CoreGraphics.framework/CoreGraphics")]
    private static partial IntPtr CGEventCreateKeyboardEvent(IntPtr source, ushort key, [MarshalAs(UnmanagedType.I1)] bool down);

    [LibraryImport("/System/Library/Frameworks/CoreGraphics.framework/CoreGraphics")]
    private static partial void CGEventSetFlags(IntPtr @event, ulong flags);

    [LibraryImport("/System/Library/Frameworks/CoreFoundation.framework/CoreFoundation")]
    private static partial void CFRelease(IntPtr reference);

    [LibraryImport("/usr/lib/libobjc.A.dylib", EntryPoint = "objc_msgSend")]
    private static partial IntPtr KeyEvent(IntPtr receiver, IntPtr selector, ulong type, double x, double y, ulong flags,
        double timestamp, long window, IntPtr context, IntPtr characters, IntPtr ignoringModifiers,
        [MarshalAs(UnmanagedType.I1)] bool isRepeat, ushort keyCode);

    /// <summary>Delivers the press the arguments after <see cref="Flag"/> describe.</summary>
    public static int Run(string[] press)
    {
        if (press is not [var code, var held, var typed, var ignoring, .. var chords]) return 2;
        var keyCode = ushort.Parse(code, CultureInfo.InvariantCulture);
        var modifiers = Enum.Parse<KeyModifiers>(held);

        AppKit.LoadFrameworks();
        VisualNode root = new Box(new BoxStyle { Width = 60, Height = 30 });
        foreach (var chord in chords)
            root = new Shortcut(root, new KeyChord(chord, modifiers), () => System.Console.WriteLine($"heard: {chord}"));
        var host = new PhotonHost(root, PhotonTheme.Instance, TestSettings.Light, 400, 300);
        host.RenderFrame(new DisplayListBuilder());

        var @event = typed.Length == 0 ? Typed(keyCode, modifiers) : Stated(keyCode, modifiers, typed, ignoring);
        System.Console.WriteLine($"key: {FromNSString(Send(@event, Sel("charactersByApplyingModifiers:"), IntPtr.Zero))}");
        System.Console.WriteLine($"types: {FromNSString(Send(@event, Sel("characters")))}");

        PhotonContentView.OnKey = (name, down, _, unmodified) => host.KeyDown(name, down, unmodified);
        var view = Send(Send(PhotonContentView.Register(), Sel("alloc")), Sel("init"));
        SendVoid(view, Sel("keyDown:"), @event);
        System.Console.WriteLine("delivered");
        return 0;
    }

    /// <summary>The press as Quartz makes it of a key and its modifiers: this machine's layout decides what it types.</summary>
    private static IntPtr Typed(ushort keyCode, KeyModifiers modifiers)
    {
        var quartz = CGEventCreateKeyboardEvent(IntPtr.Zero, keyCode, true);
        CGEventSetFlags(quartz, Flags(modifiers));
        var press = Send(AppKit.Class("NSEvent"), Sel("eventWithCGEvent:"), quartz);
        CFRelease(quartz);
        return press;
    }

    /// <summary>The press of a layout this machine does not have, with the characters stated.</summary>
    private static IntPtr Stated(ushort keyCode, KeyModifiers modifiers, string typed, string ignoring) =>
        KeyEvent(AppKit.Class("NSEvent"),
            Sel("keyEventWithType:location:modifierFlags:timestamp:windowNumber:context:characters:charactersIgnoringModifiers:isARepeat:keyCode:"),
            KeyDown, 0, 0, Flags(modifiers), 0, 0, IntPtr.Zero, NSString(typed), NSString(ignoring), false, keyCode);

    private static ulong Flags(KeyModifiers modifiers) =>
        (modifiers.HasFlag(KeyModifiers.Shift) ? 1UL << 17 : 0) | (modifiers.HasFlag(KeyModifiers.Control) ? 1UL << 18 : 0)
        | (modifiers.HasFlag(KeyModifiers.Alt) ? 1UL << 19 : 0) | (modifiers.HasFlag(KeyModifiers.Command) ? 1UL << 20 : 0);
}
