using eQuantic.Console;
using eQuantic.UI.Components;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Engine;
using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// The dashboard's <see cref="FieldFocusScreen"/> on Photon (#1900), compiled in from the sample: fields, an editor and a
/// sheet asked for by name, heard through their nodes and shown by a press. The browser drives the same screen with the same
/// keys (<c>tests/e2e/tests/field-focus.spec.ts</c>). The two differ in one thing on purpose: a browser's Tab selects what a
/// field holds, as every page's does, and Photon's leaves the caret at the end of it.
/// </summary>
public class FieldFocusHostTests
{
    private static PhotonHost Screen()
    {
        var host = new PhotonHost(new FieldFocusScreen(), PhotonTheme.Instance, TestSettings.Light, 900, 1200)
        {
            TextRasterizer = new FixedWidthRasterizer(),
            Density = Density.Compact,
            SmoothScroll = false,
        };
        Settle(host);
        return host;
    }

    /// <summary>The frame that applies what was asked, and the one that draws what the screen heard.</summary>
    private static void Settle(PhotonHost host)
    {
        host.RenderFrame(new DisplayListBuilder());
        host.RenderFrame(new DisplayListBuilder());
    }

    private static IEnumerable<LayoutNode> Walk(LayoutNode node)
    {
        yield return node;
        foreach (var child in node.Children)
            foreach (var below in Walk(child))
                yield return below;
    }

    private static IEnumerable<LayoutNode> Drawn(PhotonHost host) => Walk(host.LastFrame!.Root);

    private static string KeyboardLine(PhotonHost host) =>
        Drawn(host).Select(n => n.Source).OfType<Text>().Select(t => t.Content)
            .Single(c => c.StartsWith("The keyboard is on", StringComparison.Ordinal) || c.StartsWith("Nothing here", StringComparison.Ordinal));

    /// <summary>The field a reader hears as <paramref name="name"/>, which is its title.</summary>
    private static SemanticNode Field(PhotonHost host, string name) =>
        host.Semantics().Single(node => node.Role == SemanticRole.TextField && node.Label == name);

    /// <summary>What the field named <paramref name="name"/> holds.</summary>
    private static string Held(PhotonHost host, string name) => Field(host, name).Value ?? "";

    private static void Press(PhotonHost host, string key, KeyModifiers modifiers = KeyModifiers.None)
    {
        host.KeyDown(key, modifiers);
        Settle(host);
    }

    private static void Type(PhotonHost host, string text)
    {
        foreach (var character in text) host.TextInput(character.ToString());
        Settle(host);
    }

    private static void Click(PhotonHost host, Rect box)
    {
        var at = box.Center;
        host.PressDown(at.X, at.Y);
        host.PressUp(at.X, at.Y);
        Settle(host);
    }

    private static void ClickField(PhotonHost host, string name) => Click(host, Field(host, name).Bounds);

    /// <summary>Presses the button whose words are <paramref name="words"/>, or the box beside them.</summary>
    private static void ClickButton(PhotonHost host, string words) =>
        Click(host, Drawn(host).Last(n => n.Source is Pressable
            && Walk(n).Any(below => below.Source is Text text && text.Content == words)).Bounds);

    [Fact]
    public void TheFirstFieldOpensWithItsCaretAtTheEnd_AndEnterAsksForTheNextByName()
    {
        var host = Screen();
        KeyboardLine(host).Should().Be("The keyboard is on the first name.");
        Type(host, " L");
        Held(host, "First name").Should().Be("Ada L");

        Press(host, "Enter");
        KeyboardLine(host).Should().Be("The keyboard is on the last name.");
        Type(host, "Lovelace");
        Held(host, "Last name").Should().Be("Lovelace");
    }

    [Fact]
    public void ADisabledFieldIsNoStop_AndIsOneAsSoonAsItIsEnabledAndAskedFor()
    {
        var host = Screen();
        Press(host, "Tab");
        KeyboardLine(host).Should().Be("The keyboard is on the last name.");
        Press(host, "Tab");
        Press(host, "Tab");
        KeyboardLine(host).Should().Be("The keyboard is on the code.", "past the box, the nickname is disabled");

        ClickButton(host, "Has a nickname");
        KeyboardLine(host).Should().Be("The keyboard is on the nickname.", "enabled and asked for in one press");
        Type(host, "Countess");
        Held(host, "Nickname").Should().Be("Countess");
    }

    [Fact]
    public void AFieldShownByAPress_TakesTheKeyboardWithItsTextSelected_AndOneThatAppearsWhileTypingDoesNot()
    {
        var host = Screen();
        ClickButton(host, "Rename");
        KeyboardLine(host).Should().Be("The keyboard is on the file's name.");
        Type(host, "Main.cs");
        Press(host, "Enter");
        Drawn(host).Select(n => n.Source).OfType<Text>().Should().Contain(text => text.Content == "Main.cs");

        ClickField(host, "Code");
        Type(host, "123");
        Held(host, "Note").Should().BeEmpty();
        Type(host, "4");
        KeyboardLine(host).Should().Be("The keyboard is on the code.", "somebody is typing here");
        Held(host, "Code").Should().Be("1234");
    }

    [Fact]
    public void AnEditorAPressOpens_TakesWhatIsTyped_AndItsFindFieldGivesTheKeyboardBackToTheCode()
    {
        var host = Screen();
        ClickButton(host, "Open it");
        KeyboardLine(host).Should().Be("The keyboard is on the editor.");
        Type(host, "// x ");
        var editor = Drawn(host).Select(n => n.Source).OfType<CodeEditor>().Single();
        editor.Editor.Document.Text.Should().Be("// x var total = 1;");

        Press(host, "f", KeyModifiers.Command);
        Type(host, "two");
        (host.TextTarget?.Value).Should().Be("two", "the find field has the keyboard");
        Press(host, "Escape");
        Type(host, "y");
        editor.Editor.Document.Text.Should().Be("// x yvar total = 1;");
    }

    [Fact]
    public void ASheetAPressOpens_TakesWhatIsTypedIntoItsActiveCell()
    {
        var host = Screen();
        ClickButton(host, "Open the ledger");
        KeyboardLine(host).Should().Be("The keyboard is on the ledger.");
        Type(host, "7");
        Press(host, "Enter");
        Type(host, "8");
        Press(host, "Enter");
        Drawn(host).Select(n => n.Source).OfType<Text>().Select(text => text.Content).Should().Contain(["7", "8"]);
    }
}
