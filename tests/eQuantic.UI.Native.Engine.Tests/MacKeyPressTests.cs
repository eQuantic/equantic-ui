using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using eQuantic.UI.Components;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Shell.MacOS;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;
using static eQuantic.UI.Native.Shell.Apple.ObjC;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// A key press as AppKit reports it, delivered to the shell's own view, and the chord it answers (#2629). The first
/// test lets the MACHINE's layout type: it asks Quartz for the press of a key with its modifiers, so what the shell
/// reads is what a keyboard would have sent. A layout this machine does not have is stated, with the characters
/// UCKeyTranslate answers for it.
/// </summary>
[SupportedOSPlatform("macos")]
public partial class MacKeyPressTests
{
    private const KeyModifiers OptionCommand = KeyModifiers.Alt | KeyModifiers.Command;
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

    /// <summary>Delivers <paramref name="press"/> to the shell's view over <paramref name="host"/>, as its window does.</summary>
    private static void Deliver(PhotonHost host, IntPtr press)
    {
        var (key, focus) = (PhotonContentView.OnKey, PhotonContentView.HasTextFocus);
        PhotonContentView.OnKey = (name, modifiers, _, unmodified) => host.KeyDown(name, modifiers, unmodified);
        PhotonContentView.HasTextFocus = null;
        try
        {
            var view = Send(Send(PhotonContentView.Register(), Sel("alloc")), Sel("init"));
            SendVoid(view, Sel("keyDown:"), press);
        }
        finally
        {
            (PhotonContentView.OnKey, PhotonContentView.HasTextFocus) = (key, focus);
        }
    }

    /// <summary>A host whose frame binds each chord, and the keys of the ones that ran.</summary>
    private static (PhotonHost Host, List<string> Heard) Bound(params KeyChord[] chords)
    {
        var heard = new List<string>();
        VisualNode root = new Box(new BoxStyle { Width = 60, Height = 30 });
        foreach (var chord in chords) root = new Shortcut(root, chord, () => heard.Add(chord.Key));
        var host = new PhotonHost(root, PhotonTheme.Instance, TestSettings.Light, 400, 300);
        host.RenderFrame(new DisplayListBuilder());
        return (host, heard);
    }

    private static ulong Flags(KeyModifiers modifiers) =>
        (modifiers.HasFlag(KeyModifiers.Shift) ? 1UL << 17 : 0) | (modifiers.HasFlag(KeyModifiers.Control) ? 1UL << 18 : 0)
        | (modifiers.HasFlag(KeyModifiers.Alt) ? 1UL << 19 : 0) | (modifiers.HasFlag(KeyModifiers.Command) ? 1UL << 20 : 0);

    [MacTheory]
    [InlineData((ushort)8, "c", OptionCommand)]
    [InlineData((ushort)15, "r", OptionCommand)]
    [InlineData((ushort)3, "f", OptionCommand)]
    [InlineData((ushort)8, "c", OptionCommand | KeyModifiers.Shift)]
    [InlineData((ushort)5, "g", KeyModifiers.Control)]
    [InlineData((ushort)38, "j", KeyModifiers.Control)]
    [InlineData((ushort)40, "k", KeyModifiers.Command)]
    public void AKeyPressedOnThisMachinesLayout_AnswersItsLettersChord(ushort keyCode, string letter, KeyModifiers modifiers)
    {
        AppKit.LoadFrameworks();
        var (host, heard) = Bound(new KeyChord(letter, modifiers));
        var quartz = CGEventCreateKeyboardEvent(IntPtr.Zero, keyCode, true);
        quartz.Should().NotBe(IntPtr.Zero, "Quartz makes the press");
        try
        {
            CGEventSetFlags(quartz, Flags(modifiers));
            var press = Send(AppKit.Class("NSEvent"), Sel("eventWithCGEvent:"), quartz);
            FromNSString(Send(press, Sel("charactersByApplyingModifiers:"), IntPtr.Zero)).Should().Be(letter,
                "the letters pressed here stand on the same keys of the QWERTY and QWERTZ layouts");

            Deliver(host, press);

            heard.Should().Equal([letter], "the press types \"{0}\"", FromNSString(Send(press, Sel("characters"))));
        }
        finally
        {
            CFRelease(quartz);
        }
    }

    /// <summary>A German Mac types the brackets with ⌥ on its 5 and its 6: the character typed keeps its chord, and the
    /// key it stands on answers where nothing is bound to that character.</summary>
    [MacFact]
    public void AKeyTheLayoutTypesWithOption_KeepsItsChord()
    {
        AppKit.LoadFrameworks();
        var press = KeyEvent(AppKit.Class("NSEvent"),
            Sel("keyEventWithType:location:modifierFlags:timestamp:windowNumber:context:characters:charactersIgnoringModifiers:isARepeat:keyCode:"),
            KeyDown, 0, 0, Flags(OptionCommand), 0, 0, IntPtr.Zero, NSString("["), NSString("5"), false, 23);

        var (both, heard) = Bound(new KeyChord("[", OptionCommand), new KeyChord("5", OptionCommand));
        Deliver(both, press);
        heard.Should().Equal("[");

        var (digit, alone) = Bound(new KeyChord("5", OptionCommand));
        Deliver(digit, press);
        alone.Should().Equal("5");
    }
}
