using System.Globalization;
using eQuantic.UI.Material;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using static eQuantic.UI.Components.UI;

namespace eQuantic.UI.Testing.Tests;

/// <summary>
/// The scenarios of the <c>component-testing</c> spec beyond the three documented shapes, each through
/// the public surface an app's tests reach.
/// </summary>
public class ComponentTesterTests
{
    // ---- a theme and a culture ------------------------------------------------------------------

    private sealed class Total : StatelessComponent
    {
        public override VisualNode Build(ComponentContext context) => Text(1234.5.ToString("N1"));
    }

    [Fact]
    public void AComponentThatReadsTheTheme_DrawsWithNoneRegistered()
    {
        // The roadmap's case: a Select read a theme nobody had registered, and threw.
        using var tester = new ComponentTester();

        tester.Pump(Select(["One", "Two"], selectedIndex: 0));

        tester.Semantics.Should().ContainSingle(stop => stop.Role == SemanticRole.ComboBox)
            .Which.Value.Should().Be("One");
    }

    [Fact]
    public void TheCultureATestNames_IsTheOneAComponentFormatsWith_AndItIsGivenBack()
    {
        var before = CultureInfo.CurrentCulture;
        using var tester = new ComponentTester(culture: new CultureInfo("pt-BR"));

        tester.Pump(new Total());

        tester.Find("1.234,5").Role.Should().Be(SemanticRole.StaticText);
        CultureInfo.CurrentCulture.Should().BeSameAs(before);
    }

    /// <summary>Writes what its context answers for less motion (#499).</summary>
    private sealed class Motion : StatelessComponent
    {
        public override VisualNode Build(ComponentContext context) => Text($"reduced motion: {context.ReducedMotion}");
    }

    [Fact]
    public void TheMotionSettingATestNames_IsTheOneAComponentReads()
    {
        using (var still = new ComponentTester(reducedMotion: true))
        {
            still.Pump(new Motion());
            still.ReducedMotion.Should().BeTrue();
            still.Html.Should().Contain("reduced motion: True");
        }

        using var moving = new ComponentTester();
        moving.Pump(new Motion());
        moving.ReducedMotion.Should().BeFalse();
        moving.Html.Should().Contain("reduced motion: False");
    }

    /// <summary>Writes the mode its context answers for the app (#2613).</summary>
    private sealed class Mode : StatelessComponent
    {
        public override VisualNode Build(ComponentContext context) => Text($"mode: {context.AppMode}");
    }

    [Fact]
    public void TheModeATestNames_IsTheOneAComponentReads()
    {
        using (var dark = new ComponentTester(mode: ThemeMode.Dark))
        {
            dark.Pump(new Mode());
            dark.Mode.Should().Be(ThemeMode.Dark);
            dark.Html.Should().Contain("mode: Dark");
        }

        using var light = new ComponentTester();
        light.Pump(new Mode());
        light.Html.Should().Contain("mode: Light");
    }

    /// <summary>Says which theme it was built with, so the test can see the one it named reached the
    /// build rather than the default.</summary>
    private sealed class ThemeName : StatelessComponent
    {
        public override VisualNode Build(ComponentContext context) => Text(context.Theme.GetType().Name);
    }

    [Fact]
    public void TheThemeATestNames_IsTheOneEveryComponentBuildsWith()
    {
        // The wiki's example, which a build compiles here and nowhere else.
        using var tester = new ComponentTester(theme: MaterialTheme.FromSeed(Color.FromRgb(0x67, 0x50, 0xA4)));

        tester.Pump(new ThemeName());

        tester.Find(nameof(MaterialTheme)).Role.Should().Be(SemanticRole.StaticText);
    }

    /// <summary>What a component LOOKS like is in the stylesheet beside the markup: every atomic class the
    /// markup names has its rule there.</summary>
    [Fact]
    public void TheStylesheet_HoldsTheRuleOfEveryClassTheMarkupNames()
    {
        using var tester = new ComponentTester();
        tester.Pump(Button("Pay"));

        // The atomic classes: every class the markup names that the theme's own stylesheet does not define
        // (eq-type-label, eq-pressable), which the server writes apart from the atomic one.
        var themeSheet = eQuantic.UI.Web.ThemeStylesheet.Generate(PhotonTheme.Instance);
        var classes = System.Text.RegularExpressions.Regex.Matches(tester.Html, "class=\"([^\"]*)\"")
            .SelectMany(match => match.Groups[1].Value.Split(' '))
            .Where(name => name.Length > 0 && !themeSheet.Contains("." + name, StringComparison.Ordinal))
            .Distinct().ToList();
        classes.Should().NotBeEmpty();
        classes.Should().OnlyContain(name => tester.Css.Contains("." + name, StringComparison.Ordinal),
            "a class the markup names without its rule is a look a test cannot read");
        tester.Css.Should().Contain("min-width:64px", "the button's floor is written as a rule");
    }

    [Fact]
    public void TheStylesheet_IsAsked_BeforeAnythingIsDrawn_SaysSo()
    {
        using var tester = new ComponentTester();

        var asked = () => tester.Css;

        asked.Should().Throw<InvalidOperationException>();
    }

    [Fact]
    public void WithNoCultureNamed_ATestReadsTheSameOnEveryMachine()
    {
        using var tester = new ComponentTester();

        tester.Pump(new Total());

        tester.Find("1,234.5").Role.Should().Be(SemanticRole.StaticText);
    }

    // ---- frames through a live owner ------------------------------------------------------------

    private sealed class Counter : StatefulComponent
    {
        private int _count;

        public int Mounts { get; private set; }

        public int Unmounts { get; private set; }

        protected override void OnMount() => Mounts++;

        protected override void OnUnmount() => Unmounts++;

        public override VisualNode Build(ComponentContext context) => Column(children:
        [
            Text($"Count: {_count}"),
            Button("Add", onPressed: () => SetState(() => _count++)),
        ]);
    }

    /// <summary>A page that builds its body FRESH every time, as an app writes <c>new Stats()</c> inside a
    /// <c>Build</c>: the parent hands the position a new instance on every build, which is the whole
    /// difference between keeping an instance by its position and not. Handing it one instance made
    /// once would keep it by accident, and prove nothing.</summary>
    private sealed class Page(Func<VisualNode> body) : StatelessComponent
    {
        public override VisualNode Build(ComponentContext context) => Column(children: [Text("Title"), body()]);
    }

    [Fact]
    public void AStatefulComponentAPageBuilds_KeepsItsState()
    {
        using var tester = new ComponentTester();
        tester.Pump(new Page(() => new Counter()));

        tester.Tap("Add");
        tester.HasScheduledFrame.Should().BeTrue("the press set state and asked for a frame");
        tester.Pump();

        tester.HasScheduledFrame.Should().BeFalse();
        tester.Find("Count: 1").Role.Should().Be(SemanticRole.StaticText);
    }

    [Fact]
    public void AComponentMountsOnce_AndUnmountsWhenTheTestEnds()
    {
        var counter = new Counter();
        var tester = new ComponentTester();

        tester.Pump(counter);
        tester.Pump();
        tester.Pump();
        counter.Mounts.Should().Be(1);
        counter.Unmounts.Should().Be(0);

        tester.Dispose();
        counter.Unmounts.Should().Be(1);
    }

    // ---- acting by the name a screen reader announces --------------------------------------------

    [Fact]
    public void ANameNothingAnnounces_FailsNamingWhatIs()
    {
        using var tester = new ComponentTester();
        tester.Pump(Row(children: [Button("Save", onPressed: () => { }), Button("Cancel", onPressed: () => { })]));

        var tap = () => tester.Tap("Delete");

        tap.Should().Throw<InvalidOperationException>()
            .Which.Message.Should().Contain("\"Save\"").And.Contain("\"Cancel\"");
    }

    [Fact]
    public void ADisabledControl_CannotBeTapped()
    {
        using var tester = new ComponentTester();
        tester.Pump(new Components.Button("Save", onPressed: () => { }, disabled: true));

        var tap = () => tester.Tap("Save");

        tap.Should().Throw<InvalidOperationException>().WithMessage("*disabled*cannot be tapped*");
    }

    /// <summary>A field that fails its validation is announced so (#1967), from the <c>aria-invalid</c> the realizer
    /// writes, and a failure message names the state.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void AFieldThatFailsItsValidation_IsAnnouncedInvalid(bool invalid)
    {
        using var tester = new ComponentTester();
        tester.Pump(new TextEntry("ana@", _ => { }, label: "Email", invalid: invalid));

        var field = tester.Find(SemanticRole.TextField, "Email");
        field.Invalid.Should().Be(invalid);
        field.ToString().Contains("invalid").Should().Be(invalid, "a failure message names the state");
    }

    /// <summary>The tester reads <c>aria-invalid</c> as ARIA does (#1967), whatever markup wrote it: "true", "grammar"
    /// and "spelling" are invalid, and an absent, empty or "false" value is not. The realizer writes only "true",
    /// and an app's <c>HtmlElement</c> can write any, so the markup is handed to the reading directly.</summary>
    [Theory]
    [InlineData("true", true)]
    [InlineData("grammar", true)]
    [InlineData("spelling", true)]
    [InlineData("false", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void TheMarkupsAriaInvalid_IsReadAsAriaReadsIt(string? value, bool invalid)
    {
        var field = new Web.HtmlNode { Tag = "input", Attributes = { ["aria-label"] = "Email" } };
        if (value is not null) field.Attributes["aria-invalid"] = value;

        var stop = AnnouncedTree.Read(new Web.HtmlNode { Tag = "div", Children = { field } }, new Web.StyleSink(), 1280f)
            .Announcements.Should().ContainSingle().Subject;
        stop.Role.Should().Be(SemanticRole.TextField);
        stop.Invalid.Should().Be(invalid);
    }

    /// <summary>ARIA gives a heading no presentational children (#1611): its text is its name, and a control inside it
    /// is still in the tree, a stop of its own after the heading, as a browser exposes it and Photon reads a heading
    /// merge. A heading of text alone stays one stop.</summary>
    [Fact]
    public void AControlInsideAHeading_IsAStopOfItsOwnAfterIt_AndAHeadingOfTextIsOneStop()
    {
        var close = new Web.HtmlNode { Tag = "button", Attributes = { ["aria-label"] = "Close" } };
        var heading = new Web.HtmlNode
        {
            Tag = "h2", Children = { Web.HtmlNode.Text("Inbox"), new Web.HtmlNode { Tag = "span", Children = { close } } },
        };
        var title = new Web.HtmlNode { Tag = "h1", Children = { Web.HtmlNode.Text("Portfolio") } };

        var stops = AnnouncedTree.Read(new Web.HtmlNode { Tag = "div", Children = { title, heading } }, new Web.StyleSink(), 1280f)
            .Announcements;

        stops.Select(stop => (stop.Role, stop.HeadingLevel)).Should().Equal(
            (SemanticRole.StaticText, 1), (SemanticRole.StaticText, 2), (SemanticRole.Button, 0));
        stops[0].Name.Should().Be("Portfolio", "a heading of text is one stop, not one for it and one for its text");
        stops[1].Name.Should().StartWith("Inbox");
        stops[2].Name.Should().Be("Close");
    }

    [Fact]
    public void ALink_IsFollowedByTheBrowser_NotByTheTester()
    {
        // As the wiki says: the tester does not navigate, so a link with no handler of its own is
        // not something a tap can run.
        using var tester = new ComponentTester();
        tester.Pump(new Link("/docs", Text("Docs")));

        tester.Find(SemanticRole.Link, "Docs").Should().NotBeNull();
        var tap = () => tester.Tap("Docs");

        tap.Should().Throw<InvalidOperationException>().WithMessage("Nothing handles a tap on Link \"Docs\"*");
    }

    [Fact]
    public void TwoStopsOfOneName_AreToldApartByTheirRole()
    {
        // A text input shows its label as text and announces its field by the same name.
        using var tester = new ComponentTester();
        tester.Pump(TextInput("ana", title: "Email"));

        var find = () => tester.Find("Email");

        find.Should().Throw<InvalidOperationException>().WithMessage("*2 of the frame's stops*name the role*");
        tester.Find(SemanticRole.TextField, "Email").Value.Should().Be("ana");
    }

    // ---- what a screen reader announces ---------------------------------------------------------

    [Fact]
    public void ACheckbox_AnnouncesItsRoleNameAndCheck()
    {
        using var tester = new ComponentTester();

        tester.Pump(Checkbox(true, null, "Accept"));

        tester.Semantics.Should().ContainSingle().Which.Should().BeEquivalentTo(new
        {
            Role = SemanticRole.Checkbox,
            Name = "Accept",
            Checked = (SemanticCheck?)SemanticCheck.On,
        });
    }

    /// <summary>A button that toggles, a filter chip, and one that toggles nothing.</summary>
    private sealed class Filters : StatefulComponent
    {
        private bool _income = true;

        public override VisualNode Build(ComponentContext context) => Row(children:
        [
            Pressable(Text("Income"), () => SetState(() => _income = !_income), selected: _income),
            Button("Apply", onPressed: () => { }),
        ]);
    }

    [Fact]
    public void AButtonThatToggles_SaysWhetherItIsSelected_AndOneThatTogglesNothingSaysNeither()
    {
        using var tester = new ComponentTester();
        tester.Pump(new Filters());

        tester.Find(SemanticRole.Button, "Income").Selected.Should().BeTrue();
        tester.Find("Income").ToString().Should().Contain("selected").And.NotContain("not selected");

        tester.Tap("Income");
        tester.Pump();

        tester.Find(SemanticRole.Button, "Income").Selected.Should().BeFalse();
        tester.Find("Income").ToString().Should().Contain("not selected");
        tester.Find("Apply").Selected.Should().BeNull("a button that toggles nothing has no state to say");
        tester.Find("Apply").ToString().Should().NotContain("selected");
    }

    [Theory]
    [InlineData(1280f, "Desk", "Phone")]
    [InlineData(400f, "Phone", "Desk")]
    public void TheArmAWidthHides_IsNotAnnounced_ThoughTheMarkupHoldsIt(float width, string shown, string hidden)
    {
        using var tester = new ComponentTester(width: width);

        tester.Pump(AdaptiveNode(Text("Phone"), expanded: Text("Desk")));

        tester.Semantics.Select(stop => stop.Name).Should().Equal(shown);
        tester.Html.Should().Contain(hidden, "the browser gets every arm, and its media rules pick one");
    }

    // ---- a page's server data -------------------------------------------------------------------

    private interface ICatalog
    {
        Task<IReadOnlyList<string>> IdsAsync();

        Task<string> TitleAsync(string id);
    }

    private sealed class Catalog : ICatalog
    {
        public Task<IReadOnlyList<string>> IdsAsync() => Task.FromResult<IReadOnlyList<string>>(["a", "b"]);

        public Task<string> TitleAsync(string id) => Task.FromResult($"Title {id}");
    }

    private static ServiceProvider Services() =>
        new ServiceCollection().AddSingleton<ICatalog, Catalog>().BuildServiceProvider();

    /// <summary>A STATELESS component that loads its own data, nested in a page: the shape a rebuild of
    /// everything after a prefetch loses, because its parent hands the position a fresh instance.</summary>
    private sealed class Stats : StatelessComponent, IServerPrefetch
    {
        private string _title = "loading";

        [ServerOnly]
        public async Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken) =>
            _title = await services.GetRequiredService<ICatalog>().TitleAsync("stats");

        public override VisualNode Build(ComponentContext context) => Text(_title);
    }

    [Fact]
    public async Task AStatelessComponentThatLoads_InsideAPage_IsDrawnWithWhatItLoaded()
    {
        using var tester = new ComponentTester(services: Services());

        await tester.PumpPageAsync(new Page(() => new Stats()));

        tester.Find("Title stats").Role.Should().Be(SemanticRole.StaticText);
    }

    private sealed class CountingPage : StatefulComponent
    {
        private int _count;

        public override VisualNode Build(ComponentContext context) =>
            Column(children: [Button($"Tapped {_count}", onPressed: () => SetState(() => _count++)), new Stats()]);
    }

    [Fact]
    public async Task AStatelessComponentThatLoads_KeepsWhatItLoaded_WhenItsPageBuildsAgain()
    {
        // The page hands the position a fresh instance after the tap, as it does in the browser, which puts back
        // what the server loaded (#2726). LoadedDataTests holds whose the data is when the page changes.
        using var tester = new ComponentTester(services: Services());
        await tester.PumpPageAsync(new CountingPage());

        tester.Tap("Tapped 0");
        tester.Pump();

        tester.Semantics.Select(stop => stop.Name).Should().Equal("Tapped 1", "Title stats");
    }

    private sealed class Item(string id) : StatelessComponent, IServerPrefetch
    {
        private string _title = "";

        [ServerOnly]
        public async Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken) =>
            _title = await services.GetRequiredService<ICatalog>().TitleAsync(id);

        public override VisualNode Build(ComponentContext context) => Text(_title);
    }

    private sealed class CatalogPage : StatelessComponent, IServerPrefetch
    {
        private IReadOnlyList<string> _ids = [];

        [ServerOnly]
        public async Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken) =>
            _ids = await services.GetRequiredService<ICatalog>().IdsAsync();

        public override VisualNode Build(ComponentContext context) =>
            Column(children: [.. _ids.Select(VisualNode (id) => new Item(id))]);
    }

    [Fact]
    public async Task AComponentTheDataBrings_LoadsToo()
    {
        using var tester = new ComponentTester(services: Services());

        await tester.PumpPageAsync(new CatalogPage());

        tester.Semantics.Select(stop => stop.Name).Should().Equal("Title a", "Title b");
    }

    /// <summary>A STATEFUL section handed what its page loads, through its constructor, which loads nothing
    /// itself. It counts the instances that mounted and unmounted, so a test can see which one is drawn.</summary>
    private sealed class Greeting(string name, List<string> lifecycle) : StatefulComponent
    {
        private readonly string _name = name;

        protected override void OnMount() => lifecycle.Add("mount " + _name);

        protected override void OnUnmount() => lifecycle.Add("unmount " + _name);

        public override VisualNode Build(ComponentContext context) => Text("Hello " + _name);
    }

    private sealed class GreetingPage(List<string> lifecycle) : StatelessComponent, IServerPrefetch
    {
        private string _name = "";

        [ServerOnly]
        public async Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken) =>
            _name = await services.GetRequiredService<ICatalog>().TitleAsync("ana");

        public override VisualNode Build(ComponentContext context) =>
            Column(children: [Text("Name " + _name), new Greeting(_name, lifecycle)]);
    }

    /// <summary>A page that loads nothing and draws nothing of its own around what it composes.</summary>
    private sealed class PageAround(Func<VisualNode> body) : StatelessComponent
    {
        public override VisualNode Build(ComponentContext context) => Column(children: [body()]);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task AStatefulSectionHandedWhatWasLoaded_IsDrawnWithIt(bool composed)
    {
        // A position keeps a stateful instance, so a section made before what holds it had loaded kept the empty
        // name, and the page drew "Name Title ana" beside "Hello " (#1776): the server's markup and the state the
        // browser hydrates. What loads is built once it has loaded (#3117), and its section made once.
        var lifecycle = new List<string>();
        using var tester = new ComponentTester(services: Services());

        await tester.PumpPageAsync(composed ? new PageAround(() => new GreetingPage(lifecycle)) : new GreetingPage(lifecycle));

        tester.Semantics.Select(stop => stop.Name).Should().Equal("Name Title ana", "Hello Title ana");
        tester.Html.Should().Contain("Hello Title ana");
        lifecycle.Should().Equal(["mount Title ana"],
            "the one drawn is mounted once, and the one built with the empty name never mounted: a tree mounts "
            + "after the frame that settles it, and the position it was queued at holds the fresh one by then");
    }

    [Fact]
    public async Task AStatefulSection_KeepsItsInstanceOnceThePageHasLoaded()
    {
        // Only the rounds give a position to the fresh instance: once they settle, a stateful component
        // keeps its state through its parent's builds, as it always did.
        var lifecycle = new List<string>();
        using var tester = new ComponentTester(services: Services());
        await tester.PumpPageAsync(new GreetingPage(lifecycle));
        lifecycle.Clear();

        tester.Pump(new GreetingPage(lifecycle));

        lifecycle.Should().BeEmpty("the section drawn after the rounds is the one its position keeps");
        tester.Find("Hello Title ana").Role.Should().Be(SemanticRole.StaticText,
            "and it keeps what it was built with, though the page handed again holds an empty name");
    }

    [Fact]
    public async Task TheArmAWidthHides_LoadsItsDataAsTheServersDoes()
    {
        // On a desk the compact arm is hidden, and the server still loads it: its markup carries every
        // arm with its data, and the media rules pick one. The tester's markup is the server's.
        using var tester = new ComponentTester(width: 1280, services: Services());

        await tester.PumpPageAsync(new Page(() => AdaptiveNode(new Stats(), expanded: Text("Desk"))));

        tester.Semantics.Select(stop => stop.Name).Should().Equal("Title", "Desk");
        tester.Html.Should().Contain("Title stats").And.NotContain("loading");
    }

    /// <summary>Counts what it was asked, so a test can see a component asked twice.</summary>
    private sealed class CountingCatalog : ICatalog
    {
        public List<string> Asked { get; } = [];

        public Task<IReadOnlyList<string>> IdsAsync()
        {
            Asked.Add("ids");
            return Task.FromResult<IReadOnlyList<string>>(["a"]);
        }

        public Task<string> TitleAsync(string id)
        {
            Asked.Add(id);
            return Task.FromResult($"Title {id}");
        }
    }

    /// <summary>A component that loads AND builds a stateless component that loads too.</summary>
    private sealed class LoadingPage : StatelessComponent, IServerPrefetch
    {
        private string _heading = "";

        [ServerOnly]
        public async Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken) =>
            _heading = (await services.GetRequiredService<ICatalog>().IdsAsync())[0];

        public override VisualNode Build(ComponentContext context) => Column(children: [Text(_heading), new Stats()]);
    }

    [Fact]
    public async Task AComponentBelowAnotherThatLoads_IsAskedOnce()
    {
        // The inner one is made by the outer one's build, which runs once the outer one has loaded: it is reached
        // then, and asked then. Built before that, it would be made twice, and what the first loaded thrown away.
        var catalog = new CountingCatalog();
        using var tester = new ComponentTester(
            services: new ServiceCollection().AddSingleton<ICatalog>(catalog).BuildServiceProvider());

        await tester.PumpPageAsync(new PageAround(() => new LoadingPage()));

        tester.Semantics.Select(stop => stop.Name).Should().Equal("a", "Title stats");
        catalog.Asked.Should().Equal("ids", "stats");
    }

    /// <summary>A STATEFUL component that loads its own data, which its position keeps through its
    /// parent's builds, loaded or not.</summary>
    private sealed class StatefulStats : StatefulComponent, IServerPrefetch
    {
        private string _title = "loading";

        [ServerOnly]
        public async Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken) =>
            _title = await services.GetRequiredService<ICatalog>().TitleAsync("stats");

        public override VisualNode Build(ComponentContext context) => Text(_title);
    }

    private sealed class PageOverStatefulStats : StatelessComponent, IServerPrefetch
    {
        private string _heading = "";

        [ServerOnly]
        public async Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken) =>
            _heading = (await services.GetRequiredService<ICatalog>().IdsAsync())[0];

        public override VisualNode Build(ComponentContext context) => Column(children: [Text(_heading), new StatefulStats()]);
    }

    [Fact]
    public async Task AStatefulComponentThatLoads_KeepsWhatItLoaded_ThroughItsLoadingParentsBuild()
    {
        // The parent is built once, from its data, so the component below it is made once and asked once: a page
        // loads once what it draws once.
        var catalog = new CountingCatalog();
        using var tester = new ComponentTester(
            services: new ServiceCollection().AddSingleton<ICatalog>(catalog).BuildServiceProvider());

        await tester.PumpPageAsync(new PageAround(() => new PageOverStatefulStats()));

        tester.Semantics.Select(stop => stop.Name).Should().Equal("a", "Title stats");
        catalog.Asked.Should().Equal("ids", "stats");
    }

    /// <summary>A component that keeps the node it builds from what it loads, and counts its builds.</summary>
    private sealed class KeptPage : StatefulComponent, IServerPrefetch
    {
        private string _title = "";
        private VisualNode? _kept;

        public int Builds { get; private set; }

        [ServerOnly]
        public async Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken) =>
            _title = await services.GetRequiredService<ICatalog>().TitleAsync("kept");

        public override VisualNode Build(ComponentContext context)
        {
            Builds++;
            return _kept ??= Text("Shows " + _title);
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task WhatLoads_IsBuiltOnce_FromItsData(bool composed)
    {
        // Asked before it is built, a page or a component one composes has the data in what it keeps of its first build (#3117).
        var page = new KeptPage();
        using var tester = new ComponentTester(services: Services());

        await tester.PumpPageAsync(composed ? new PageAround(() => page) : page);

        tester.Semantics.Select(stop => stop.Name).Should().Equal("Shows Title kept");
        page.Builds.Should().Be(1);
    }

    private sealed class Chain(int depth) : StatelessComponent, IServerPrefetch
    {
        private bool _loaded;

        [ServerOnly]
        public Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken)
        {
            _loaded = true;
            return Task.CompletedTask;
        }

        public override VisualNode Build(ComponentContext context) =>
            _loaded ? Column(children: [Text($"Link {depth}"), new Chain(depth + 1)]) : Text("waiting");
    }

    [Fact]
    public async Task APageThatNeverSettles_FailsRatherThanDrawingDefaults()
    {
        using var tester = new ComponentTester();

        var pump = () => tester.PumpPageAsync(new Chain(0));

        (await pump.Should().ThrowAsync<InvalidOperationException>())
            .Which.Message.Should().Contain("still asks for data after 10 rounds").And.Contain(nameof(Chain));
    }

    // ---- what a screen reader reads, as the browser builds its tree (#339) ------------------------

    [Fact]
    public void ATableWrittenInBands_IsReadRowByRow_ThroughAriaOwns()
    {
        // The cells are added down the columns, and the web writes pinned and scrolled cells in bands of
        // their own: a reader meets the rows through aria-owns, each row's cells by column.
        var rows = new eQuantic.UI.Components.UniformTableSpans(2, 28);
        var columns = new eQuantic.UI.Components.UniformTableSpans(2, 96);
        var scroll = new eQuantic.UI.Components.TableScroll();
        scroll.Arrange(new Size(400, 300), columns.Total, rows.Total, 96, 28, reduceMotion: true);
        var viewport = new TableViewport(rows, columns, scroll) { Label = "Ledger", Role = TableRole.Table };
        foreach (var (row, column) in new[] { (0, 0), (1, 0), (0, 1), (1, 1) })
            viewport.Add(new TableViewCell(row, column, Text($"{row}:{column}")));
        using var tester = new ComponentTester();

        tester.Pump(viewport);

        tester.Semantics.Select(stop => stop.Name).Should().Equal("Ledger", "0:0", "0:1", "1:0", "1:1");
    }

    [Fact]
    public void AFieldWithNoLabel_IsNamedByItsPlaceholder()
    {
        using var tester = new ComponentTester();

        tester.Pump(TextInput("", placeholder: "Search the archive"));

        tester.Find(SemanticRole.TextField, "Search the archive").Value.Should().BeEmpty();
    }

    [Fact]
    public void ALiveRegion_IsTheVocabularysGroup_AroundWhatItSays()
    {
        using var tester = new ComponentTester();

        tester.Pump(Toast("Saved"));

        tester.Semantics.Select(stop => (stop.Role, stop.Name)).Should()
            .ContainInOrder((SemanticRole.Group, ""), (SemanticRole.StaticText, "Saved"));
    }


    // ---- a drawing's paint servers --------------------------------------------------------------

    /// <summary>
    /// A drawing filled by a gradient references a paint server the server declares once for the
    /// document, beside the page, so the frame's markup carries none of its own. The tester's markup
    /// carries them after the frame, as the document does, or a test reading it would find a fill that
    /// points at nothing (#1404).
    /// </summary>
    [Fact]
    public void AGradientADrawingIsFilledWith_IsInTheTestersMarkup()
    {
        var sky = SvgDocument.Parse("""
            <svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 10 10">
              <rect width="10" height="10" fill="url(#sky)"/>
              <defs>
                <linearGradient id="sky" x1="0" y1="0" x2="0" y2="1">
                  <stop offset="0" stop-color="#4facfe"/>
                  <stop offset="1" stop-color="#00f2fe"/>
                </linearGradient>
              </defs>
            </svg>
            """);
        using var tester = new ComponentTester();

        tester.Pump(new Drawing(sky, 10, 10));

        tester.Html.Should().Contain("<linearGradient", "the fill's paint server is declared beside the frame");
    }

    private sealed class Throws : UiComponent
    {
        public override VisualNode Build(ComponentContext context) => throw new InvalidOperationException("no data");
    }

    /// <summary>What a component contained is the tester's to read (#1452), so a test can say it drew whole.</summary>
    [Fact]
    public void WhatAComponentContained_IsNamedInTheTestersBoundary()
    {
        using var tester = new ComponentTester();
        var column = new Column(gap: 0);
        column.Add(new Throws());

        tester.Pump(column);

        tester.Boundary.Contained.Should().Equal(["Throws"]);
    }
}
