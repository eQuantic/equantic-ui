using System.Globalization;
using System.Runtime.Versioning;
using eQuantic.UI.Code;
using eQuantic.UI.Components;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Shell.MacOS;
using eQuantic.UI.Primitives;
using static eQuantic.UI.Native.Shell.Apple.ObjC;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// The program <see cref="MacCodeKeyPressTests"/> starts: it delivers one key press to the shell's own view while a code
/// editor has the caret, on this process's main thread (<see cref="MacKeyPressHost"/> says why), and writes the text the
/// editor holds after it, its lines apart by a bar, and whether the code took the key before the platform's text input.
/// </summary>
[SupportedOSPlatform("macos")]
internal static class MacCodeKeyPressHost
{
    /// <summary>The argument that makes this assembly deliver a press to a code editor: the key's code and its
    /// modifiers.</summary>
    public const string Flag = "--mac-code-key-press";

    private sealed class Spaced : ICodeFormattingProvider
    {
        public Task<IReadOnlyList<CodeTextEdit>?> FormatAsync(CodeFormattingRequest request, CancellationToken cancellation) =>
            Task.FromResult<IReadOnlyList<CodeTextEdit>?>(
                [new CodeTextEdit(new CodeRange(new CodePosition(0, 5), new CodePosition(0, 6)), " = ")]);
    }

    /// <summary>Delivers the press the arguments after <see cref="Flag"/> describe.</summary>
    public static int Run(string[] press)
    {
        if (press is not [var code, var held]) return 2;

        AppKit.LoadFrameworks();
        var editor = new CodeEditor("total=1;\nnext;", "csharp") { FormattingProviders = [new Spaced()], ShowLineNumbers = false };
        var host = new PhotonHost(editor, PhotonTheme.Instance, TestSettings.Light, 400, 300)
        {
            TextRasterizer = new FixedWidthRasterizer(),
            KeyboardConvention = KeyboardConvention.Apple,
        };
        var surface = host.RenderFrame(new DisplayListBuilder()).CodeRegions.Single().Bounds;
        host.PressDown(surface.X + 1, surface.Y + 4);
        host.PressUp(surface.X + 1, surface.Y + 4);
        host.RenderFrame(new DisplayListBuilder());
        System.Console.WriteLine($"focus: {host.HasTextFocus}");

        PhotonContentView.HasTextFocus = () => host.HasTextFocus;
        // The text input answers nothing in a process with no window, so what the code said of the key is what is written.
        PhotonContentView.OnKeyBeforeText = (name, modifiers, unmodified) =>
        {
            var taken = host.KeyBeforeText(name, modifiers, unmodified);
            System.Console.WriteLine($"taken: {taken}");
            return taken;
        };
        PhotonContentView.OnKey = (_, _, _, _) => true;
        var view = Send(Send(PhotonContentView.Register(), Sel("alloc")), Sel("init"));
        SendVoid(view, Sel("keyDown:"),
            MacKeyPressHost.Typed(ushort.Parse(code, CultureInfo.InvariantCulture), Enum.Parse<KeyModifiers>(held)));
        System.Console.WriteLine($"text: {editor.Editor.Document.Text.Replace('\n', '|')}");
        return 0;
    }
}
