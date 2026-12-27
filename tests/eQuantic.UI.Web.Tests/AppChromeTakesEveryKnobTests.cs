using eQuantic.UI.Components;
using eQuantic.UI.Primitives;
using eQuantic.UI.Sheet;
using eQuantic.UI.Spreadsheets;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// Every knob of a navigation rail, a language switch, a sheet's status bar and a web frame is a constructor parameter
/// the factory mirrors (#2148), the frame's four factory tails included (#2349). The factory hands them on by position,
/// so a frame's two sizes are each given alone and both read back, and what each type starts from when none is given is
/// what an initializer used to start from.
/// </summary>
public class AppChromeTakesEveryKnobTests
{
    private static readonly WebContent Page = WebContent.Url("https://example.com/embed");

    [Fact]
    public void ANavigationRail_TakesWhereItsDestinationsSit()
    {
        Components.UI.NavigationRail(Destinations(), 0, alignment: MainAlign.Center).Alignment.Should().Be(MainAlign.Center);
        Components.UI.NavigationRail(Destinations(), 0).Alignment.Should().Be(MainAlign.Start, "a rail starts at the top");
    }

    [Fact]
    public void ALanguageSwitch_TakesItsSizeItsShapeAndWhoItTells()
    {
        var told = new List<string>();

        var chosen = Components.UI.CultureSwitcher(Languages, size: SizeVariant.Large, shape: CultureSwitcherShape.Menu,
            onChanged: told.Add);

        (chosen.Size, chosen.Shape).Should().Be((SizeVariant.Large, CultureSwitcherShape.Menu));
        chosen.OnChanged!("pt-BR");
        told.Should().Equal("pt-BR");

        var plain = Components.UI.CultureSwitcher(Languages);
        (plain.Size, plain.Shape).Should().Be((SizeVariant.Small, CultureSwitcherShape.Auto));
        plain.OnChanged.Should().BeNull();
    }

    [Fact]
    public void AStatusBar_TakesItsWidth()
    {
        var sheet = new SheetController(rows: 4, cols: 4);

        SpreadsheetsUI.StatusBar(sheet, width: 320).Width.Should().Be(SizeValue.Fixed(320));
        SpreadsheetsUI.StatusBar(sheet, width: SizeValue.Hug).Width.Should().Be(SizeValue.Hug);
        SpreadsheetsUI.StatusBar(sheet).Width.Should().Be(SizeValue.Fill, "it takes the room it is given unless told");
    }

    [Fact]
    public void AWebFrame_TakesItsSixKnobs_EachFromItsOwnArgument()
    {
        var heard = new List<FrameMessage>();
        var post = new FramePost(1, "refresh", "");

        var frame = Components.UI.WebFrame(Page, "Embed", sandbox: WebSandbox.None,
            cornerRadius: new CornerRadii(Radius.Md), onMessage: heard.Add, post: post);

        frame.Sandbox.Should().Be(WebSandbox.None);
        frame.CornerRadius.Should().Be(new CornerRadii(Radius.Md));
        frame.OnMessage.Should().Be((Action<FrameMessage>)heard.Add);
        frame.Post.Should().BeSameAs(post);

        Sizes(Components.UI.WebFrame(Page, "Embed", width: 390)).Should().Be((SizeValue.Fixed(390), SizeValue.Fill));
        Sizes(Components.UI.WebFrame(Page, "Embed", height: SizeValue.WindowMinus(120)))
            .Should().Be((SizeValue.Fill, SizeValue.WindowMinus(120)));

        var plain = Components.UI.WebFrame(Page, "Embed");
        plain.Sandbox.Should().Be(WebSandbox.Scripts, "every capability past scripts is granted by name");
        plain.CornerRadius.Should().Be(default(CornerRadii));
        plain.OnMessage.Should().BeNull();
        plain.Post.Should().BeNull();
        Sizes(plain).Should().Be((SizeValue.Fill, SizeValue.Fill), "a document has no extent of its own to be asked for");
    }

    private static readonly CultureOption[] Languages = [new("en", "English"), new("pt-BR", "Português")];

    private static NavItem[] Destinations() =>
        [new(new Icon(Icons.Person), "A"), new(new Icon(Icons.Mail), "B"), new(new Icon(Icons.Search), "C")];

    private static (SizeValue Width, SizeValue Height) Sizes(WebFrame frame) => (frame.Width, frame.Height);
}
