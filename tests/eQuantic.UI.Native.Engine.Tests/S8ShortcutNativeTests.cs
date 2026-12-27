using eQuantic.UI.Components;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Primitives;
using FluentAssertions;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// Spec S8 on Photon — the DESKTOP app has a real keyboard, so <see cref="Shortcut"/> is not a web
/// affordance: the shell feeds <see cref="PhotonHost.KeyDown"/> and the frame's bindings answer.
/// Being on screen IS the subscription (a closed dialog's Esc simply is not in the frame), and the
/// LAST binding wins a chord — the same LIFO the browser controller uses.
/// </summary>
public class S8ShortcutNativeTests
{
    private static PhotonHost Host(VisualNode root)
    {
        var host = new PhotonHost(root, PhotonTheme.Instance, TestSettings.Light, 400, 300);
        host.RenderFrame(new DisplayListBuilder());
        return host;
    }

    [Fact]
    public void KeyDown_FiresTheMatchingChord()
    {
        var opened = 0;
        var host = Host(new Shortcut(
            new Box(new BoxStyle { Width = 60, Height = 30 }),
            KeyChord.Command("k"),
            () => opened++));

        host.KeyDown("k", KeyModifiers.Command).Should().BeTrue("the chord was handled");
        opened.Should().Be(1);
    }

    [Fact]
    public void ModifiersMustMatch_AndKeysAreCaseInsensitive()
    {
        var fired = 0;
        var host = Host(new Shortcut(
            new Box(new BoxStyle { Width = 60, Height = 30 }),
            KeyChord.Command("k"),
            () => fired++));

        host.KeyDown("k").Should().BeFalse("a bare k is not the command chord");
        host.KeyDown("K", KeyModifiers.Command).Should().BeTrue("keys compare case-insensitively");
        fired.Should().Be(1);
    }

    [Theory]
    [InlineData(KeyboardConvention.Apple, "apple")]
    [InlineData(KeyboardConvention.Standard, "standard")]
    public void AChordOfOneKeyboardTradition_AnswersOnAHostOfThatTraditionAlone(KeyboardConvention convention,
        string answers)
    {
        var fired = new List<string>();
        VisualNode root = new Box(new BoxStyle { Width = 60, Height = 30 });
        root = new Shortcut(root, new KeyChord("f", KeyModifiers.Command | KeyModifiers.Alt), () => fired.Add("apple"),
            convention: KeyboardConvention.Apple);
        root = new Shortcut(root, new KeyChord("h", KeyModifiers.Command), () => fired.Add("standard"),
            convention: KeyboardConvention.Standard);
        var host = new PhotonHost(root, PhotonTheme.Instance, TestSettings.Light, 400, 300)
        {
            KeyboardConvention = convention,
        };
        host.RenderFrame(new DisplayListBuilder());

        host.KeyDown("f", KeyModifiers.Command | KeyModifiers.Alt).Should().Be(answers == "apple");
        host.KeyDown("h", KeyModifiers.Command).Should().Be(answers == "standard");
        fired.Should().Equal(answers);
    }

    /// <summary>
    /// A chord names the KEY (#2629). ⌥ makes a Mac's C type "ç", so the shell says both, and the chord of C answers; a
    /// German Mac reaches the bracket with ⌥5, so the character typed is asked first, whatever was declared last.
    /// </summary>
    [Fact]
    public void AKeyAModifierChangedTheCharacterOf_AnswersToTheCharacter_AndThenToTheKey()
    {
        const KeyModifiers chord = KeyModifiers.Alt | KeyModifiers.Command;
        var heard = new List<string>();
        Shortcut On(string key, VisualNode child) => new(child, new KeyChord(key, chord), () => heard.Add(key));
        var root = On("[", On("5", On("c", new Box(new BoxStyle { Width = 60, Height = 30 }))));
        var host = Host(root);

        host.KeyDown("ç", chord).Should().BeFalse("nothing is bound to the character alone");
        host.KeyDown("ç", chord, "c").Should().BeTrue();
        host.KeyDown("[", chord, "5").Should().BeTrue();
        host.KeyDown("]", chord, "6").Should().BeFalse("neither the character nor the key is bound");
        host.KeyDown("ç", KeyModifiers.Alt, "c").Should().BeFalse("the modifiers still have to be the chord's");

        heard.Should().Equal("c", "[");
    }

    /// <summary>A dialog whose Esc binding exists only while it is OPEN — the shape every real
    /// overlay has (state decides the subtree).</summary>
    private sealed class Dialog : StatefulComponent
    {
        private bool _open = true;

        public int Closed { get; private set; }

        public void Close() => SetState(() => _open = false);

        public override VisualNode Build(ComponentContext context)
        {
            var body = new Box(new BoxStyle { Width = 60, Height = 30 });
            return _open
                ? new Shortcut(body, KeyChord.Escape, () => Closed++)
                : body;
        }
    }

    [Fact]
    public void AnUnmountedBinding_StopsFiring()
    {
        var dialog = new Dialog();
        var host = Host(dialog);

        host.KeyDown("Escape").Should().BeTrue();
        dialog.Closed.Should().Be(1);

        dialog.Close();
        host.RenderFrame(new DisplayListBuilder());

        host.KeyDown("Escape").Should().BeFalse("the binding left with its subtree");
        dialog.Closed.Should().Be(1);
    }

    [Fact]
    public void TheLastBindingWinsAChord()
    {
        var log = new List<string>();
        var stack = new Column(gap: 0);
        stack.Add(new Shortcut(new Box(new BoxStyle { Width = 60, Height = 30 }), KeyChord.Escape,
            () => log.Add("page")));
        stack.Add(new Shortcut(new Box(new BoxStyle { Width = 60, Height = 30 }), KeyChord.Escape,
            () => log.Add("dialog")));

        Host(stack).KeyDown("Escape").Should().BeTrue();

        log.Should().ContainSingle("the topmost — last mounted — binding claims the chord")
            .Which.Should().Be("dialog");
    }

    /// <summary>
    /// A FOCUS-SCOPED binding is its subtree's own: of two that claim one chord, the one the keyboard
    /// is in answers, and with the keyboard in neither the key is not taken. Page-wide, the last one
    /// mounted answered wherever the keyboard was, which is how F7 typed in one code diff stepped the
    /// other.
    /// </summary>
    [Fact]
    public void AFocusScopedBinding_AnswersForTheSubtreeTheKeyboardIsIn()
    {
        var log = new List<string>();
        var page = new Column(gap: Space.S2);
        page.Add(new Shortcut(new Button("first", onPressed: () => { }), new KeyChord("F7"),
            () => log.Add("first"), focusScoped: true));
        page.Add(new Shortcut(new Button("second", onPressed: () => { }), new KeyChord("F7"),
            () => log.Add("second"), focusScoped: true));
        var host = Host(page);

        host.KeyDown("F7").Should().BeFalse("the keyboard is in neither");
        host.KeyDown("Tab").Should().BeTrue();
        host.KeyDown("F7").Should().BeTrue();
        host.KeyDown("Tab").Should().BeTrue();
        host.KeyDown("F7").Should().BeTrue();

        log.Should().Equal("first", "second");
    }

    /// <summary>
    /// Of two NESTED bindings of one chord, the inner one answers: a component's own Escape inside a
    /// dialog closes what the component opened before the dialog closes, as the Shortcuts nearest the
    /// focus answer first in Flutter. The frame lists a binding before the ones inside it, so the LIFO
    /// walk reaches the inner one first; the web declares them in the same order (#457).
    /// </summary>
    [Fact]
    public void OfTwoNestedBindings_TheInnerOneAnswers()
    {
        var log = new List<string>();
        var inner = new Shortcut(new Box(new BoxStyle { Width = 60, Height = 30 }), KeyChord.Escape,
            () => log.Add("inner"));
        var host = Host(new Shortcut(new Column(gap: 0) { inner }, KeyChord.Escape, () => log.Add("dialog")));

        host.KeyDown("Escape").Should().BeTrue();

        log.Should().Equal("inner");
    }

    /// <summary>
    /// A binding that is not ENABLED stays in the tree and takes nothing: the key goes on to the one
    /// around it, as a disabled Action lets it go in Flutter (#457).
    /// </summary>
    [Fact]
    public void ABindingThatIsNotEnabled_LeavesTheKeyToTheOneAroundIt()
    {
        var log = new List<string>();
        var inner = new Shortcut(new Box(new BoxStyle { Width = 60, Height = 30 }), KeyChord.Escape,
            () => log.Add("inner"), enabled: false);
        var host = Host(new Shortcut(inner, KeyChord.Escape, () => log.Add("dialog")));

        host.KeyDown("Escape").Should().BeTrue();
        log.Should().Equal("dialog");

        Host(new Shortcut(new Box(new BoxStyle { Width = 60, Height = 30 }), KeyChord.Escape, () => { },
            enabled: false)).KeyDown("Escape").Should().BeFalse("nothing else takes it");
    }

    [Fact]
    public void NoBinding_IsNotHandled()
    {
        Host(new Box(new BoxStyle { Width = 60, Height = 30 })).KeyDown("Escape").Should().BeFalse();
    }
}
