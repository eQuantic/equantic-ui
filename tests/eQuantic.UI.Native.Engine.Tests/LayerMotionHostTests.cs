using eQuantic.UI.Components;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Engine;
using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// The dashboard's <see cref="eQuantic.Console.LayerFocusScreen"/> on Photon (#2913), compiled in from the sample: layers
/// with a motion take the keyboard as they open and give it back as they close, by the keys the browser runs in
/// <c>tests/e2e/tests/layer-motion.spec.ts</c>.
/// </summary>
public class LayerMotionHostTests
{
    private static PhotonHost Host()
    {
        var host = new PhotonHost(new eQuantic.Console.LayerFocusScreen(), PhotonTheme.Instance, TestSettings.Light, 900, 700)
        {
            TextRasterizer = new FixedWidthRasterizer(),
            Density = Density.Compact,
            SmoothScroll = false,
        };
        Frame(host);
        Frame(host);
        return host;
    }

    private static void Frame(PhotonHost host) => host.RenderFrame(new DisplayListBuilder());

    private static void Press(PhotonHost host, string key, KeyModifiers modifiers = KeyModifiers.None)
    {
        host.KeyDown(key, modifiers);
        Frame(host);
        Frame(host);
    }

    private static void Type(PhotonHost host, string text)
    {
        host.TextInput(text);
        Frame(host);
        Frame(host);
    }

    /// <summary>The words of the control that holds the keyboard, or null when a field or nothing does.</summary>
    private static string? Held(PhotonHost host) => host.Focused is { } held ? held.Label ?? Words(held.Child) : null;

    /// <summary>The first words drawn in <paramref name="node"/>, in tree order.</summary>
    private static string? Words(VisualNode? node) => node switch
    {
        Text text => text.Content,
        SingleChildNode wrapper => Words(wrapper.Child),
        Box box => Words(box.Child),
        FlexNode flex => flex.Children.Select(Words).FirstOrDefault(words => words is not null),
        _ => null,
    };

    private static PhotonHost On(string label)
    {
        var host = Host();
        for (var press = 0; press < 10 && Held(host) != label; press++) Press(host, "Tab");
        Held(host).Should().Be(label, "Tab reaches the button");
        return host;
    }

    [Fact]
    public void AShortcutOpensTheSearch_AndWhatIsTypedAfterItGoesIntoItsField()
    {
        var host = Host();

        Press(host, "k", KeyModifiers.Command);
        Type(host, "invoices");
        Press(host, "Escape");

        Press(host, "k", KeyModifiers.Command);
        host.EditingValue?.Text.Should().Be("invoices", "the field the keys open is the one that was typed in");
        host.EditingValue.Should().NotBeNull();
    }

    [Fact]
    public void ALayerThatAsksForNothing_StartsOnItsFirstControl_AndGivesTheFocusBack_EachTimeItOpens()
    {
        var host = On("Filter");
        for (var time = 0; time < 2; time++)
        {
            Press(host, "Enter");
            Held(host).Should().Be("Apply");
            Press(host, "Tab");
            Held(host).Should().Be("Clear");
            Press(host, "Escape");
            Held(host).Should().Be("Filter");
        }
    }

    [Fact]
    public void AnAnchoredPanel_GivesItsFieldTheKeyboard_EachTimeItOpens()
    {
        var host = On("Label");

        Press(host, "Enter");
        Type(host, "one");
        host.EditingValue?.Text.Should().Be("one");
        Press(host, "Escape");
        host.EditingValue.Should().BeNull("the panel is gone, and its field with it");

        for (var press = 0; press < 10 && Held(host) != "Label"; press++) Press(host, "Tab");
        Press(host, "Enter");
        Type(host, "two");
        host.EditingValue?.Text.Should().Be("onetwo");
    }
}
