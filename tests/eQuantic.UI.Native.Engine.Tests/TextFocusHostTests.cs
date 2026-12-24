using eQuantic.UI.Components;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Engine;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// What only Photon answers of the focus of what takes text (#1900): the window that loses the keyboard and gets it back, an
/// editor a walk arrived at and has not entered, and a field inside a composite. The browser answers the first two by itself,
/// and its half of the rest is in <c>src/eQuantic.UI.Runtime/src/dom/focus-manager.spec.ts</c>.
/// </summary>
public class TextFocusHostTests
{
    private const string Code = "abc";

    private sealed class Page : StatefulComponent
    {
        public readonly CodeEditor Editor = new(Code, "csharp") { ShowLineNumbers = false, Height = SizeValue.Fixed(80) };
        public readonly List<string> Heard = [];
        private bool _asking;
        private bool _covered;

        public void Ask() => SetState(() => _asking = true);

        public void Cover(bool covered) => SetState(() => _covered = covered);

        public override VisualNode Build(ComponentContext context)
        {
            var page = new Column(gap: 8);
            page.Add(Named("before", new Button("Before", onPressed: () => { })));
            page.Add(Named("editor", Editor));
            page.Add(Named("after", new Button("After", onPressed: () => { })));
            if (_asking) page.Add(Named("asking", new TextInput("", _ => { }, "Asking", autofocus: true)));
            if (_covered) page.Add(new Overlay(Named("layer", new Button("Close", onPressed: () => { })), label: "Cover"));
            return page;
        }

        private Focus Named(string name, VisualNode child) => new(child, onFocusChange: hasFocus =>
        {
            if (hasFocus) Heard.Add(name);
            else Heard.Remove(name);
        });
    }

    private static PhotonHost Host(VisualNode page)
    {
        var host = new PhotonHost(page, PhotonTheme.Instance, TestSettings.Light, 600, 600)
        {
            TextRasterizer = new FixedWidthRasterizer(),
            Density = Density.Compact,
            SmoothScroll = false,
        };
        Settle(host);
        return host;
    }

    private static void Settle(PhotonHost host)
    {
        for (var frame = 0; frame < 3; frame++) host.RenderFrame(new DisplayListBuilder());
    }

    private static void Press(PhotonHost host, string key, KeyModifiers modifiers = KeyModifiers.None)
    {
        host.KeyDown(key, modifiers);
        Settle(host);
    }

    private static void Type(PhotonHost host, string text)
    {
        host.TextInput(text);
        Settle(host);
    }

    /// <summary>A page whose editor Tab arrived at, and nothing entered.</summary>
    private static (PhotonHost Host, Page Page) Arrived()
    {
        var page = new Page();
        var host = Host(page);
        Press(host, "Tab");
        Press(host, "Tab");
        page.Heard.Should().Equal(["editor"], "Tab goes from the button to the editor");
        return (host, page);
    }

    /// <summary>The same page, with the editor entered by Enter, which writes nothing.</summary>
    private static (PhotonHost Host, Page Page) Entered()
    {
        var (host, page) = Arrived();
        Press(host, "Enter");
        page.Editor.Editor.Document.Text.Should().Be(Code);
        return (host, page);
    }

    [Fact]
    public void AWindowBehindAnother_HasNoFocusAndNoCaret_AndHasBothAgainWhereTheyWere()
    {
        var (host, page) = Entered();
        host.CaretVisible.Should().BeTrue();

        host.HasKeyboard = false;
        Settle(host);
        page.Heard.Should().BeEmpty("nothing typed goes to this window");
        host.CaretVisible.Should().BeFalse();

        host.HasKeyboard = true;
        Settle(host);
        page.Heard.Should().Equal("editor");
        host.CaretVisible.Should().BeTrue();
        Type(host, "x");
        page.Editor.Editor.Document.Text.Should().Be("xabc");
    }

    [Fact]
    public void TheWindowHasTheKeyboardWhileItsAppIsResumed_AndInNoOtherState()
    {
        var host = Host(new Page());
        var lifecycle = new AppLifecycleRelay();
        using (host.FollowKeyboard(lifecycle))
        {
            host.HasKeyboard.Should().BeTrue("the app has not said where it is");
            foreach (var (state, has) in new[]
                     {
                         (AppLifecycleState.Resumed, true), (AppLifecycleState.Inactive, false), (AppLifecycleState.Resumed, true),
                         (AppLifecycleState.Hidden, false), (AppLifecycleState.Resumed, true),
                     })
            {
                lifecycle.Report(state);
                host.HasKeyboard.Should().Be(has, $"the app is {state}");
            }
        }

        lifecycle.Report(AppLifecycleState.Inactive);
        host.HasKeyboard.Should().BeTrue("nothing follows the app any more");
    }

    [Fact]
    public void AnEditorTabArrivedAt_IsEnteredByWhatIsTyped()
    {
        var (host, page) = Arrived();

        Type(host, "x");
        Type(host, "y");

        page.Editor.Editor.Document.Text.Should().Be("xyabc");
    }

    [Fact]
    public void AnEditorTabArrivedAt_IsEnteredByAKeyOfItsOwn()
    {
        var (host, page) = Arrived();

        Press(host, "ArrowRight");
        Type(host, "x");

        page.Editor.Editor.Document.Text.Should().Be("axbc", "the arrow moved the caret");
    }

    [Fact]
    public void AnEditorTabArrivedAt_TakesNoChordsText_AndLetsTabGoOn()
    {
        var (host, page) = Arrived();

        host.KeyDown("j", KeyModifiers.Command);
        Type(host, "j");
        page.Editor.Editor.Document.Text.Should().Be(Code, "the text a shell hands over with a chord is typed nowhere");

        Press(host, "Tab");
        page.Heard.Should().Equal("after");
        page.Editor.Editor.Document.Text.Should().Be(Code);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ALayerGivesAnEditorBackAsItWas_EnteredOrOnlyArrivedAt(bool entered)
    {
        var (host, page) = entered ? Entered() : Arrived();

        page.Cover(true);
        Settle(host);
        page.Heard.Should().Equal("layer");
        page.Cover(false);
        Settle(host);
        page.Heard.Should().Equal("editor");

        // Tab writes in an editor the person is in, and goes on from one it only arrived at.
        Press(host, "Tab");
        page.Heard.Should().Equal(entered ? "editor" : "after");
        (page.Editor.Editor.Document.Text != Code).Should().Be(entered);
    }

    [Theory]
    [InlineData(true, "editor")]
    [InlineData(false, "asking")]
    public void AFieldThatAppears_TakesNothingFromSomebodyInAnEditor_AndTakesItFromAButton(bool typing, string holder)
    {
        var page = new Page();
        var host = Host(page);
        Press(host, "Tab");
        if (typing)
        {
            Press(host, "Tab");
            Press(host, "Enter");
        }

        page.Ask();
        Settle(host);

        page.Heard.Should().Equal(holder);
    }

    [Fact]
    public void AFieldInsideAComposite_IsHeardWhenItIsPressed_AndIsNoStopOfTab()
    {
        var heard = new List<string>();
        Focus Named(string name, VisualNode child) => new(child, onFocusChange: hasFocus =>
        {
            if (hasFocus) heard.Add(name);
            else heard.Remove(name);
        });
        var page = new Column(gap: 8);
        page.Add(Named("before", new Button("Before", onPressed: () => { })));
        page.Add(new Navigable(_ => { }, [Named("cell", new TextInput("", _ => { }, "Cell"))], label: "Cells"));
        page.Add(Named("after", new Button("After", onPressed: () => { })));
        var host = Host(page);

        var walked = new List<string>();
        for (var press = 0; press < 6; press++)
        {
            Press(host, "Tab");
            walked.AddRange(heard);
        }
        walked.Should().Contain(["before", "after"]).And.NotContain("cell", "the composite is one stop, and its arrows move inside");

        var field = host.Semantics().Single(node => node.Role == SemanticRole.TextField).Bounds.Center;
        host.PressDown(field.X, field.Y);
        host.PressUp(field.X, field.Y);
        Settle(host);
        heard.Should().Equal("cell");
    }
}
