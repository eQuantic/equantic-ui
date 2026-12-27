using System.Collections.Concurrent;
using System.Collections.Frozen;
using System.Collections.Immutable;
using System.Collections.ObjectModel;
using System.Globalization;
using eQuantic.UI.Components;
using eQuantic.UI.Primitives;
using FluentAssertions;
using HydrationSite.Sections;
using Xunit;
using static eQuantic.UI.Components.UI;

// What the SDK's generator writes in an app for the three rows below, whose bases are of another project.
[assembly: HydratedMember("eQuantic.UI.Testing.Tests.LoadedDataTests+Listing", "eQuantic.UI.Testing.Tests.LoadedDataTests+Listing", "_price", HydratedMemberKind.Field)]
[assembly: HydratedMember("eQuantic.UI.Testing.Tests.LoadedDataTests+Shelf", "eQuantic.UI.Testing.Tests.LoadedDataTests+Shelf", "_shelf", HydratedMemberKind.Field)]
[assembly: HydratedMember("eQuantic.UI.Testing.Tests.LoadedDataTests+Tagged", "HydrationSite.Sections.Listed", "Symbol", HydratedMemberKind.Property)]

namespace eQuantic.UI.Testing.Tests;

/// <summary>
/// Whose the data a page loaded is once a tap changes the page (#2726): the rule the browser follows
/// (<c>hydration-contract</c>, "What the server loaded stays with its component"), scenario by scenario, so what a
/// test of an app draws is what its browser draws.
/// </summary>
public class LoadedDataTests
{
    /// <summary>A page that builds <paramref name="body"/> anew on every build, for the number of taps so far.</summary>
    private sealed class Board(Func<int, IEnumerable<VisualNode>> body) : StatefulComponent
    {
        private int _taps;

        public override VisualNode Build(ComponentContext context) =>
            Column(children: [Button("Next", onPressed: () => SetState(() => _taps++)), .. body(_taps)]);
    }

    /// <summary>What a board shows when it loads, and after each of <paramref name="taps"/>.</summary>
    private static async Task<List<string>> Shown(int taps, Func<int, IEnumerable<VisualNode>> body)
    {
        using var tester = new ComponentTester();
        await tester.PumpPageAsync(new Board(body));
        var shown = new List<string> { Texts() };
        for (var tap = 0; tap < taps; tap++)
        {
            tester.Tap("Next");
            tester.Pump();
            shown.Add(Texts());
        }

        return shown;

        string Texts() => string.Join(" ", tester.Semantics.Select(stop => stop.Name).Where(name => name != "Next"));
    }

    private static int PriceOf(string symbol) => symbol switch { "acme" => 10, "beta" => 20, _ => throw new ArgumentException(symbol) };

    /// <summary>A row whose price the server loads. What a parent makes anew on each build, a handler, and what the
    /// row makes for itself, a focus node, say nothing of whose the row is.</summary>
    private sealed class Quote(string symbol, bool chosen = false, Action? onOpen = null) : StatelessComponent, IServerPrefetch
    {
        private readonly FocusNode _focus = new();
        private int _price;

        [ServerOnly]
        public Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken)
        {
            _price = PriceOf(symbol);
            return Task.CompletedTask;
        }

        public override VisualNode Build(ComponentContext context) => Pressable(
            Text($"{symbol}={_price}{(chosen ? "!" : "")}"), onPressed: onOpen, canRequestFocus: _focus is not null);
    }

    private static Quote Row(string symbol, bool keyed, bool chosen = false) =>
        new(symbol, chosen, () => _ = symbol.Length) { Key = keyed ? symbol : null };

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ARow_KeepsThePriceLoadedForItsSymbol_WhereverItMoves(bool keyed)
    {
        var shown = await Shown(4, tap => tap switch
        {
            0 => [Row("acme", keyed), Row("beta", keyed)],
            1 => [Row("beta", keyed), Row("acme", keyed)],
            2 => [Row("beta", keyed)],
            3 => [Row("beta", keyed), Row("acme", keyed)],
            _ => [Row("acme", keyed), Row("beta", keyed)],
        });

        shown.Should().Equal("acme=10 beta=20", "beta=20 acme=10", "beta=20", "beta=20 acme=10", "acme=10 beta=20");
    }

    /// <summary>A page is asked before it is built (#3117), and what it was handed is noted before that: one handed the same is
    /// drawn with what the first loaded, and what its load wrote is never taken for something it was handed.</summary>
    [Fact]
    public async Task APageHandedAgain_KeepsWhatItLoaded()
    {
        using var tester = new ComponentTester();
        await tester.PumpPageAsync(Row("acme", keyed: false));

        tester.Pump(Row("acme", keyed: false, chosen: true));

        tester.Semantics.Select(stop => stop.Name).Should().Equal("acme=10!");
    }

    [Fact]
    public async Task ARowTheServerNeverLoaded_HasItsDefaults()
    {
        var shown = await Shown(1, tap => tap == 0
            ? [Row("acme", keyed: true), Row("beta", keyed: true)]
            : [Row("new", keyed: true), Row("acme", keyed: true), Row("beta", keyed: true)]);

        shown[1].Should().Be("new=0 acme=10 beta=20");
    }

    /// <summary>A test may ask what a page looks like when a service fails: the load throws to it, and the next frame draws
    /// each row, the one that loaded before the failure with its data and the others with their defaults.</summary>
    [Fact]
    public async Task ALoadThatThrows_LeavesThePageToTheNextFrame()
    {
        using var tester = new ComponentTester();
        var page = new Board(_ => [new Quote("acme"), new Quote("sold nowhere"), new Quote("beta")]);

        await FluentActions.Awaiting(() => tester.PumpPageAsync(page)).Should().ThrowAsync<ArgumentException>();
        tester.Pump();

        tester.Semantics.Select(stop => stop.Name).Should().Equal("Next", "acme=10", "sold nowhere=0", "beta=0");
    }

    [Fact]
    public async Task ARowUnderAnotherKey_HasItsDefaults_ThoughItIsHandedTheSame()
    {
        var shown = await Shown(1, tap => tap == 0
            ? [new Quote("acme") { Key = "first" }]
            : [new Quote("acme") { Key = "second" }, new Quote("acme") { Key = "first" }]);

        shown[1].Should().Be("acme=0 acme=10");
    }

    /// <summary>One of two components that are handed nothing: only the type tells them apart.</summary>
    private sealed class Alone : StatelessComponent, IServerPrefetch
    {
        private string _said = "alone";

        [ServerOnly]
        public Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken)
        {
            _said = "alone, loaded";
            return Task.CompletedTask;
        }

        public override VisualNode Build(ComponentContext context) => Text(_said);
    }

    private sealed class Beside : StatelessComponent, IServerPrefetch
    {
        private string _said = "beside";

        [ServerOnly]
        public Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken)
        {
            _said = "beside, loaded";
            return Task.CompletedTask;
        }

        public override VisualNode Build(ComponentContext context) => Text(_said);
    }

    [Fact]
    public async Task AComponentOfAnotherType_HasItsDefaults()
    {
        var shown = await Shown(1, tap => tap == 0 ? [new Alone()] : [new Beside(), new Alone()]);

        shown[1].Should().Be("beside alone, loaded");
    }

    /// <summary>A page that draws a row until its own data is there, and again once the reader asks for it.</summary>
    private sealed class Placeholder : StatefulComponent, IServerPrefetch
    {
        private bool _loaded;
        private bool _asked;

        [ServerOnly]
        public Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken)
        {
            _loaded = true;
            return Task.CompletedTask;
        }

        public override VisualNode Build(ComponentContext context) => Column(children:
        [
            Button("Next", onPressed: () => SetState(() => _asked = true)),
            _loaded && !_asked ? Text("ready") : new Held("acme"),
        ]);
    }

    [Fact]
    public async Task ARowThatLeftBeforeThePageSettled_LeavesNothing()
    {
        using var tester = new ComponentTester();
        await tester.PumpPageAsync(new Placeholder());
        tester.Find("ready");

        tester.Tap("Next");
        tester.Pump();

        tester.Semantics.Select(stop => stop.Name).Should().Equal("Next", "acme=0");
    }

    [Fact]
    public async Task ARowTheServerNeverLoaded_AndNoKey_WhereAPlaceHoldsData_ShowsThatData()
    {
        // The browser's known limit: nothing tells it from a row whose argument changed, and the wiki says to give it a Key.
        var shown = await Shown(1, tap => tap == 0
            ? [Row("acme", keyed: false), Row("beta", keyed: false)]
            : [Row("new", keyed: false), Row("acme", keyed: false), Row("beta", keyed: false)]);

        shown[1].Should().Be("new=10 acme=10 beta=20");
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task AnArgumentThatChanges_IsTheParents_AndThePriceStays(bool keyed)
    {
        var shown = await Shown(2, tap => [Row("acme", keyed, chosen: tap == 0), Row("beta", keyed, chosen: tap == 1)]);

        shown.Should().Equal("acme=10! beta=20", "acme=10 beta=20!", "acme=10 beta=20");
    }

    [Fact]
    public async Task ASectionThatClosesAndOpensAgain_ShowsWhatWasLoadedForIt()
    {
        var shown = await Shown(2, tap => tap == 1 ? [] : [Row("acme", keyed: false)]);

        shown.Should().Equal("acme=10", "", "acme=10");
    }

    // These are the app's own, built by the SDK, so the hydration manifest says what their page hands them. A
    // component declared in this project has no manifest, as one declared in an app's test project has none.

    [Fact]
    public async Task AMemberThatStartsFromTheTimeOfTheBuild_IsTheServers()
    {
        var shown = await Shown(1, tap => tap == 0
            ? [new Stamp("a"), new Stamp("be")]
            : [new Stamp("be"), new Stamp("a")]);

        shown.Should().Equal("a:12/1:2027:32 be:12/2:2027:32", "be:12/2:2027:32 a:12/1:2027:32");
    }

    [Fact]
    public async Task ATitleThatItsPropertyKeepsInAField_IsTheParents_ThoughNoConstructorTakesOne()
    {
        var shown = await Shown(2, tap => tap switch
        {
            0 => [new Headline { Title = "One" }, new Headline { Title = "Three" }],
            1 => [new Headline { Title = "Three" }, new Headline { Title = "One" }],
            _ => [new Headline { Title = "Changed" }, new Headline { Title = "One" }],
        });

        shown.Should().Equal("One=30 Three=50", "Three=50 One=30", "Changed=50 One=30");
    }

    [Fact]
    public async Task ATimeMadeFromAnArgumentOfAnotherType_IsTheParents()
    {
        var shown = await Shown(2, tap => tap switch
        {
            0 => [new Week(0), new Week(1)],
            1 => [new Week(1), new Week(0)],
            _ => [new Week(2), new Week(0)],
        });

        shown.Should().Equal("1=101 8=108", "8=108 1=101", "15=108 1=101");
    }

    [Fact]
    public async Task ATimeThatIsHandedAndLoaded_IsTheServers_UntilTheParentHandsAnother()
    {
        static Agenda Of(int day) => new() { Day = new DateTime(2026, 12, day, 15, 0, 0) };

        var shown = await Shown(2, tap => tap switch
        {
            0 => [Of(1), Of(2)],
            1 => [Of(2), Of(1)],
            _ => [Of(3), Of(1)],
        });

        shown.Should().Equal("1@0=101 2@0=102", "2@0=102 1@0=101", "3@15=102 1@0=101");
    }

    [Fact]
    public async Task ACapturedArgumentOfAGenericComponent_IsTheParents_AndANumberDrawnAnewSaysNothing()
    {
        var shown = await Shown(1, tap => tap == 0
            ? [new Tagged<string>("a"), new Tagged<int>(7), new Tagged<string>("b")]
            : [new Tagged<string>("b"), new Tagged<int>(7), new Tagged<string>("a")]);

        shown.Should().Equal("a=a!:32 7=7!:32 b=b!:32", "b=b!:32 7=7!:32 a=a!:32");
    }

    [Fact]
    public async Task TwoComponentsHandedNothing_AreToldApartByTheirType()
    {
        var shown = await Shown(1, tap => tap == 0 ? [new Motto(), new Counted()] : [new Counted(), new Motto()]);

        shown.Should().Equal("onward Count 10", "Count 10 onward");
    }

    [Fact]
    public async Task AComponentWithState_TakesWhatWasLoadedOnce_AndGoesOnFromIt()
    {
        using var tester = new ComponentTester();
        await tester.PumpPageAsync(new Board(tap => tap % 2 == 1 ? [] : [new Counted()]));

        // The instance that loaded, and then a new one, which took what was loaded.
        for (var time = 0; time < 2; time++)
        {
            tester.Tap("Count 10");
            tester.Pump();
            tester.Tap("Count 11");
            tester.Pump();
            tester.Find("Count 12");
            tester.Tap("Next");
            tester.Pump();
            tester.Tap("Next");
            tester.Pump();
        }
    }

    /// <summary>A stand-in with the three shapes above, and nothing to say which members a page hands it.</summary>
    private sealed class StandIn : StatelessComponent, IServerPrefetch
    {
        private readonly DateOnly _start;
        private string _title = "";
        private int _loaded;

        public StandIn(int offset) => _start = new DateOnly(2026, 12, 1).AddDays(7 * offset);

        public string Title { get => _title; set => _title = value; }

        public DateTime Day { get; set; }

        [ServerOnly]
        public Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken)
        {
            Day = Day.Date;
            _loaded = 100 + _start.Day;
            return Task.CompletedTask;
        }

        public override VisualNode Build(ComponentContext context) => Text($"{_start.Day}{_title}{Day.Day}@{Day.Hour}={_loaded}");
    }

    [Fact]
    public async Task WithNoManifest_WhatAParentHandsIsStillTheParents()
    {
        static StandIn Of(int offset, string title, int day) => new(offset) { Title = title, Day = new DateTime(2026, 12, day, 15, 0, 0) };

        var shown = await Shown(4, tap => tap switch
        {
            0 => [Of(0, "a", 1)],
            1 => [Of(1, "a", 1)],
            2 => [Of(0, "b", 1)],
            3 => [Of(0, "a", 2)],
            _ => [Of(0, "a", 1)],
        });

        shown.Should().Equal("1a1@0=101", "8a1@0=101", "1b1@0=101", "1a2@15=101", "1a1@0=101");
    }

    /// <summary>A row handed a day, as a private field and as a property, and one that fills its lists in place.</summary>
    private sealed class Day : StatelessComponent, IServerPrefetch
    {
        private readonly DateTime _day;
        private readonly List<string> _tags = [];
        private readonly List<int> _prices = [];

        public Day(DateTime day, IEnumerable<string> tags)
        {
            _day = day;
            _tags.AddRange(tags);
        }

        public DateOnly? Until { get; init; }

        [ServerOnly]
        public Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken)
        {
            _prices.AddRange([_day.Day, _day.Day + 1]);
            return Task.CompletedTask;
        }

        public override VisualNode Build(ComponentContext context) => Text(FormattableString.Invariant(
            $"{_day.Day}-{Until?.Day}[{string.Join("+", _tags)}]={string.Join("+", _prices)}"));
    }

    [Fact]
    public async Task AListFilledInPlace_IsLoaded_AndATimeAParentHands_IsTheParents()
    {
        static Day Of(int day, int until, params string[] tags) =>
            new(new DateTime(2026, 12, day), tags) { Until = new DateOnly(2026, 12, until) };

        var shown = await Shown(3, tap => tap switch
        {
            0 => [Of(1, 5, "a"), Of(2, 6, "b")],
            1 => [Of(2, 6, "b"), Of(1, 5, "a")],
            2 => [Of(2, 6, "c"), Of(1, 7, "a")],
            _ => [Of(3, 6, "b"), Of(1, 5, "a")],
        });

        shown.Should().Equal(
            "1-5[a]=1+2 2-6[b]=2+3",
            "2-6[b]=2+3 1-5[a]=1+2",
            "2-6[c]=2+3 1-7[a]=1+2",
            "3-6[b]=2+3 1-5[a]=1+2");
    }

    private sealed record Choice(string Symbol, Action OnPick);

    /// <summary>A row handed a list of what the reader may choose, each with a handler its page makes on every build.</summary>
    private sealed class Choices(IReadOnlyList<Choice> choices) : StatelessComponent, IServerPrefetch
    {
        private int _total;

        [ServerOnly]
        public Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken)
        {
            _total = choices.Sum(choice => PriceOf(choice.Symbol));
            return Task.CompletedTask;
        }

        public override VisualNode Build(ComponentContext context) =>
            Text($"{string.Join("+", choices.Select(choice => choice.Symbol))}={_total}");
    }

    [Fact]
    public async Task AListOfTheSameItems_IsTheSameArgument_WhateverHandlersTheyCarry()
    {
        static Choices Of(params string[] symbols) => new([.. symbols.Select(symbol => new Choice(symbol, () => _ = symbol.Length))]);

        var shown = await Shown(1, tap => tap == 0
            ? [Of("acme"), Of("acme", "beta")]
            : [Of("acme", "beta"), Of("acme")]);

        shown.Should().Equal("acme=10 acme+beta=30", "acme+beta=30 acme=10");
    }

    /// <summary>A total the server loads for the symbols its page hands it, in whatever holds them.</summary>
    private sealed class Totals(IEnumerable<string> symbols) : StatelessComponent, IServerPrefetch
    {
        private int _total;

        [ServerOnly]
        public Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken)
        {
            _total = symbols.Sum(PriceOf);
            return Task.CompletedTask;
        }

        public override VisualNode Build(ComponentContext context) => Text($"{string.Join("+", symbols)}={_total}");
    }

    /// <summary>Two items, the same whatever number the method is asked with.</summary>
    private static IEnumerable<string> Written(string first, string second, int asked)
    {
        if (asked >= 0) yield return first;
        yield return second;
    }

    [Theory]
    [InlineData("a filter")]
    [InlineData("an order")]
    [InlineData("a projection")]
    [InlineData("a method that yields")]
    public async Task AQueryMadeAnew_IsTheSameArgument_WhereItAnswersTheSame(string query)
    {
        var asked = 0;
        var shown = await Shown(3, tap => tap switch
        {
            0 => [Of("acme", "acme"), Of("beta", "acme")],
            1 => [Of("beta", "acme"), Of("acme", "acme")],
            2 => [],
            _ => [Of("beta", "acme")],
        });

        var (acme, both) = ("acme+acme=20", query == "an order" ? "acme+beta=30" : "beta+acme=30");
        shown.Should().Equal($"{acme} {both}", $"{both} {acme}", "", both);

        Totals Of(string first, string second) => new(query switch
        {
            "a filter" => new[] { first, "", second }.Where(symbol => symbol.Length > 0),
            "an order" => new[] { first, second }.OrderBy(symbol => symbol),
            "a projection" => new[] { first, second }.Where(symbol => symbol.Length > 0).Select(symbol => symbol.ToLowerInvariant()),
            _ => Written(first, second, asked++),
        });
    }

    /// <summary>A row the page tells by an object that crosses nowhere: which node it holds.</summary>
    private sealed class Marked(FocusNode mark) : StatelessComponent, IServerPrefetch
    {
        private readonly FocusNode _mark = mark;
        private int _loaded;

        public static readonly Dictionary<FocusNode, int> Prices = new(ReferenceEqualityComparer.Instance);

        [ServerOnly]
        public Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken)
        {
            _loaded = Prices[_mark];
            return Task.CompletedTask;
        }

        public override VisualNode Build(ComponentContext context) => Text($"{Prices[_mark]}:{_loaded}");
    }

    [Fact]
    public async Task AnArgumentWithNoText_IsToldByItsInstance()
    {
        var (first, second) = (new FocusNode(), new FocusNode());
        Marked.Prices[first] = 1;
        Marked.Prices[second] = 2;

        var shown = await Shown(1, tap => tap == 0
            ? [new Marked(first), new Marked(second)]
            : [new Marked(second), new Marked(first)]);

        shown.Should().Equal("1:1 2:2", "2:2 1:1");
    }

    /// <summary>A component of the app's own, which another one is handed to draw.</summary>
    private sealed class Plate(string name) : StatelessComponent
    {
        public string Name => name;

        public override VisualNode Build(ComponentContext context) => Text(name);
    }

    /// <summary>A row its page hands objects with no text, through properties, and with no constructor that takes them.</summary>
    private sealed class Framed : StatelessComponent, IServerPrefetch
    {
        private int _loaded;

        public FocusNode? Mark { get; set; }

        public Plate? Child { get; set; }

        [ServerOnly]
        public Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken)
        {
            _loaded = Child!.Name.Length;
            return Task.CompletedTask;
        }

        public override VisualNode Build(ComponentContext context) => Column(children: [Child!, Text($"={_loaded}")]);
    }

    [Fact]
    public async Task AnObjectWithNoTextThatAPageSets_IsAnArgument()
    {
        var (first, second) = (new FocusNode(), new FocusNode());
        var (a, bb) = (new Plate("a"), new Plate("bb"));

        var marked = await Shown(1, tap => tap == 0
            ? [new Framed { Mark = first, Child = a }, new Framed { Mark = second, Child = bb }]
            : [new Framed { Mark = second, Child = bb }, new Framed { Mark = first, Child = a }]);

        marked.Should().Equal("a =1 bb =2", "bb =2 a =1");
    }

    /// <summary>Content around what the server loads for it. What it loads arrives by a handler, which says nothing of whose
    /// the row is.</summary>
    private sealed class Section(VisualNode content, Func<int> load) : StatelessComponent, IServerPrefetch
    {
        private int _loaded;

        [ServerOnly]
        public Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken)
        {
            _loaded = load();
            return Task.CompletedTask;
        }

        public override VisualNode Build(ComponentContext context) => Column(children: [content, Text($"={_loaded}")]);
    }

    /// <summary>A component that keeps what it makes of its argument, and makes a focus node of its own.</summary>
    private sealed class Titled(int price) : StatelessComponent
    {
        private readonly FocusNode _own = new();
        private readonly string _title = price == 10 ? "acme" : "beta";

        public override VisualNode Build(ComponentContext context) => Text(_own.HasFocus ? "" : _title);
    }

    /// <summary>A component told by the focus node its page keeps for it.</summary>
    private sealed class Pointed(FocusNode node, Func<string> name) : StatelessComponent
    {
        public override VisualNode Build(ComponentContext context) => Text(node.HasFocus ? "" : name());
    }

    [Theory]
    [InlineData("a text")]
    [InlineData("a component of the library")]
    [InlineData("a component of the app")]
    [InlineData("what a component makes of its argument")]
    [InlineData("content inside content, and a handler")]
    [InlineData("a key the page keeps")]
    [InlineData("a focus node the page keeps")]
    public async Task ContentMadeAnew_IsTheSameArgument_AndSaysWhoseTheDataIs(string content)
    {
        var (keys, nodes) = (new[] { new GlobalKey(), new GlobalKey() }, new[] { new FocusNode(), new FocusNode() });

        var shown = await Shown(3, tap => tap switch
        {
            0 => [Of("acme"), Of("beta")],
            1 => [Of("beta"), Of("acme")],
            2 => [],
            _ => [Of("acme")],
        });

        shown.Should().Equal("acme =10 beta =20", "beta =20 acme =10", "", "acme =10");

        Section Of(string name) => new(Made(name), () => PriceOf(name));

        VisualNode Made(string name) => content switch
        {
            "a text" => Text(name),
            "a component of the library" => Button(name, onPressed: () => { }),
            "a component of the app" => new Plate(name),
            "what a component makes of its argument" => new Titled(PriceOf(name)),
            "content inside content, and a handler" => Column(children: [Pressable(Text(name), onPressed: () => { })]),
            "a key the page keeps" => new Pointed(nodes[0], () => name) { GlobalKey = keys[name == "acme" ? 0 : 1] },
            _ => new Pointed(nodes[name == "acme" ? 0 : 1], () => name),
        };
    }

    /// <summary>Content the page hands, and what the server loads for it, which alone is drawn.</summary>
    private sealed class Unseen(VisualNode content, Func<int> load) : StatelessComponent, IServerPrefetch
    {
        private int _loaded;

        [ServerOnly]
        public Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken)
        {
            _loaded = load();
            return Task.CompletedTask;
        }

        public override VisualNode Build(ComponentContext context) => Text(content is null ? "" : $"={_loaded}");
    }

    [Theory]
    [InlineData("a block of code")]
    [InlineData("a header that scrolls")]
    [InlineData("a grid that scrolls")]
    [InlineData("a group that scrolls")]
    [InlineData("an app bar that scrolls")]
    public async Task ContentOfTheLibraryThatIsMoreThanNodes_IsToldByWhatItHolds(string content)
    {
        var shown = await Shown(3, tap => tap switch
        {
            0 => [Of("acme"), Of("beta")],
            1 => [Of("beta"), Of("acme")],
            2 => [],
            _ => [Of("beta")],
        });

        shown.Should().Equal("=10 =20", "=20 =10", "", "=20");

        Unseen Of(string name) => new(content switch
        {
            "a block of code" => new CodeBlock(name, "csharp"),
            "a header that scrolls" => new CustomScrollView([new SliverPersistentHeader(Text(name), 40)]),
            // A grid's items come from a handler, which says nothing of whose it is: how many there are does.
            "a grid that scrolls" => new CustomScrollView([new SliverGrid(name.Length + (name == "acme" ? 1 : 0),
                new SliverGridDelegateWithFixedCrossAxisCount(2, mainAxisSpacing: 4), _ => Text(name))]),
            "a group that scrolls" => new CustomScrollView([new SliverMainAxisGroup([new SliverPersistentHeader(Text(name), 40)])]),
            _ => new CustomScrollView([new SliverAppBar(Text("Prices"), flexibleSpace: new FlexibleSpaceBar(Text(name)), expandedHeight: 120)]),
        }, () => PriceOf(name));
    }

    [Fact]
    public async Task ASliverThePageKeeps_IsTheSameContent_OnceItHasBeenLaidOut()
    {
        var kept = new SliverList(2, _ => Text("row"), itemExtentBuilder: _ => 20);

        var shown = await Shown(2, tap => tap == 1 ? [View()] : [new Unseen(View(), () => 10)]);

        shown.Should().Equal("=10", "row row", "=10");

        VisualNode View() => new CustomScrollView([kept]);
    }

    private sealed record Tab(string Name, VisualNode Content);

    /// <summary>Content in the items of a list, as ready-made components take it.</summary>
    private sealed class Tabbed(IReadOnlyList<Tab> tabs) : StatelessComponent, IServerPrefetch
    {
        private int _loaded;

        [ServerOnly]
        public Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken)
        {
            _loaded = PriceOf(tabs[0].Name);
            return Task.CompletedTask;
        }

        public override VisualNode Build(ComponentContext context) => Column(children: [tabs[0].Content, Text($"={_loaded}")]);
    }

    [Fact]
    public async Task ContentInAListOfRecords_IsTheSameArgument()
    {
        var shown = await Shown(2, tap => tap == 1 ? [] : [new Tabbed([new Tab("acme", new Plate("one"))])]);

        shown.Should().Equal("one =10", "", "one =10");
    }

    /// <summary>A panel that stays the same one while its page hands it other titles, and counts on the server.</summary>
    private sealed class Panel(string title) : StatefulComponent, IServerPrefetch
    {
        private string _title = title;
        private int _count;

        public override void AdoptConfig(UiComponent next) => _title = ((Panel)next)._title;

        [ServerOnly]
        public Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken)
        {
            _count = 42;
            return Task.CompletedTask;
        }

        public override VisualNode Build(ComponentContext context) => Text($"{_title}: {_count}");
    }

    /// <summary>A page that loads the title it hands its panel, and opens and closes it.</summary>
    private sealed class PanelPage : StatefulComponent, IServerPrefetch
    {
        private string _title = "";
        private bool _isClosed;

        [ServerOnly]
        public Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken)
        {
            _title = "Sales";
            return Task.CompletedTask;
        }

        public override VisualNode Build(ComponentContext context) => Column(children:
        [
            Button("Next", onPressed: () => SetState(() => _isClosed = !_isClosed)),
            .. _isClosed ? new VisualNode[] { Text("closed") } : [new Panel(_title)],
        ]);
    }

    [Fact]
    public async Task AComponentWithState_IsHandedWhatItsPageHandedItLast()
    {
        // It was made for a page with no title yet, and learned the title once the page had loaded it.
        using var tester = new ComponentTester();
        await tester.PumpPageAsync(new PanelPage());

        tester.Find("Sales: 42");
        tester.Tap("Next");
        tester.Pump();
        tester.Find("closed");
        tester.Tap("Next");
        tester.Pump();

        tester.Find("Sales: 42");
    }

    /// <summary>A row over a base of another project, which the manifest of this one says nothing of.</summary>
    private sealed class Listing : Listed, IServerPrefetch
    {
        private int _price;

        [ServerOnly]
        public Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken)
        {
            _price = PriceOf(Symbol);
            return Task.CompletedTask;
        }

        public override VisualNode Build(ComponentContext context) => Text($"{Symbol}={_price}");
    }

    [Fact]
    public async Task AnArgumentABaseOfAnotherProjectDeclares_SaysWhoseTheDataIs()
    {
        var shown = await Shown(1, tap => tap == 0
            ? [new Listing { Symbol = "acme" }, new Listing { Symbol = "beta" }]
            : [new Listing { Symbol = "beta" }, new Listing { Symbol = "acme" }]);

        shown.Should().Equal("acme=10 beta=20", "beta=20 acme=10");
    }

    /// <summary>A row whose base, of another project, loads and keeps what it loaded: the build says it beside the bundle, and
    /// the manifest of this one names the row's own member alone.</summary>
    private sealed class Shelf : Weighed
    {
        private readonly int _shelf = 3;

        public override VisualNode Build(ComponentContext context) => Text($"{Symbol}={Weight}@{_shelf}");
    }

    [Fact]
    public async Task WhatABaseOfAnotherProjectLoaded_StaysWithItsRow()
    {
        var shown = await Shown(1, tap => tap == 0
            ? [new Shelf { Symbol = "a" }, new Shelf { Symbol = "bb" }]
            : [new Shelf { Symbol = "bb" }, new Shelf { Symbol = "a" }]);

        shown.Should().Equal("a=10@3 bb=20@3", "bb=20@3 a=10@3");
    }

    /// <summary>A row the manifest names a property of its base for, which the base's project declares: what a page keeps a
    /// server value in is named so, with what the page reads of it.</summary>
    private sealed class Tagged : Weighed
    {
        public override VisualNode Build(ComponentContext context) => Text($"{Symbol}={Weight}");
    }

    [Fact]
    public async Task AMemberOfAnotherProjectsBaseThatTheManifestNames_IsOneMemberOfTheRow()
    {
        var shown = await Shown(1, tap => tap == 0
            ? [new Tagged { Symbol = "a" }, new Tagged { Symbol = "bb" }]
            : [new Tagged { Symbol = "bb" }, new Tagged { Symbol = "a" }]);

        shown.Should().Equal("a=10 bb=20", "bb=20 a=10");
    }

    /// <summary>A price in a format the server chose, an object with no text.</summary>
    private sealed class Formatted : StatelessComponent, IServerPrefetch
    {
        private IFormatProvider _format = CultureInfo.InvariantCulture;

        [ServerOnly]
        public Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken)
        {
            _format = CultureInfo.GetCultureInfo("de-DE");
            return Task.CompletedTask;
        }

        public override VisualNode Build(ComponentContext context) => Text(1.5.ToString("N1", _format));
    }

    [Fact]
    public async Task AnObjectWithNoTextThatTheServerLoaded_IsLoaded()
    {
        var shown = await Shown(1, _ => [new Formatted()]);

        shown.Should().Equal("1,5", "1,5");
    }

    /// <summary>An app's own list.</summary>
    private sealed class Aisle : List<string>
    {
        public string Name { get; init; } = "none";
    }

    /// <summary>Goods the server puts in a list of the app's own class.</summary>
    private sealed class Stocked : StatelessComponent, IServerPrefetch
    {
        private Aisle _aisle = [];

        [ServerOnly]
        public Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken)
        {
            _aisle = new Aisle { Name = "teas" };
            _aisle.Add("mint");
            return Task.CompletedTask;
        }

        public override VisualNode Build(ComponentContext context) => Text($"{_aisle.Name}:{string.Join("+", _aisle)}");
    }

    [Fact]
    public async Task AListOfAClassOfTheApps_StaysOfThatClass()
    {
        var shown = await Shown(2, tap => tap == 1 ? [] : [new Stocked()]);

        shown.Should().Equal("teas:mint", "", "teas:mint");
    }

    /// <summary>Rows in an order the server gave them, which nothing but the query holds.</summary>
    private sealed class Ranked : StatelessComponent, IServerPrefetch
    {
        private IOrderedEnumerable<string> _rows = Array.Empty<string>().Order();

        [ServerOnly]
        public Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken)
        {
            _rows = new[] { "b", "a" }.Order();
            return Task.CompletedTask;
        }

        public override VisualNode Build(ComponentContext context) => Text(string.Join("<", _rows.ThenBy(row => row.Length)));
    }

    [Fact]
    public async Task AQueryThatNoListStandsInFor_IsLoadedAsItIs()
    {
        var shown = await Shown(2, tap => tap == 1 ? [] : [new Ranked()]);

        shown.Should().Equal("a<b", "", "a<b");
    }

    /// <summary>A row that adds to an object its page keeps, by hand.</summary>
    private sealed class Adder(Line line) : StatelessComponent, IServerPrefetch
    {
        private int _loaded;

        [ServerOnly]
        public Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken)
        {
            _loaded = 1;
            return Task.CompletedTask;
        }

        public override VisualNode Build(ComponentContext context) => Button($"add {_loaded}", onPressed: () => line.Text += "!");
    }

    [Fact]
    public async Task AnArgument_StaysThePagesOwnObject()
    {
        var line = new Line("tea");
        using var tester = new ComponentTester();
        await tester.PumpPageAsync(new Board(_ => [new Adder(line), Text(line.Text)]));

        // The first instance, and one that took what was loaded.
        for (var time = 0; time < 2; time++)
        {
            tester.Tap("Next");
            tester.Pump();
            tester.Tap("add 1");
        }

        line.Text.Should().Be("tea!!");
    }

    /// <summary>A row with a node of its own, which it answers by, and a price the server loads.</summary>
    private sealed class Focused(string symbol, List<FocusNode> drawn) : StatelessComponent, IServerPrefetch
    {
        private readonly FocusNode _own = new();
        private int _price;

        [ServerOnly]
        public Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken)
        {
            _price = PriceOf(symbol);
            return Task.CompletedTask;
        }

        public override VisualNode Build(ComponentContext context)
        {
            drawn.Add(_own);
            return Text($"{symbol}={_price}");
        }
    }

    [Fact]
    public async Task WhatARowMakesForItself_StaysWithTheInstanceThatMadeIt()
    {
        var drawn = new List<FocusNode>();

        var shown = await Shown(1, _ => [new Focused("acme", drawn)]);

        shown[1].Should().Be("acme=10");
        drawn[^1].Should().NotBeSameAs(drawn[0], "no controller or focus node crosses to the browser, whose row makes its own");
    }

    [Fact]
    public async Task AHandlerAComponentKeepsInWhatItMakes_RunsOnTheComponentOnThePage()
    {
        var taken = new List<int>();
        using var tester = new ComponentTester();
        await tester.PumpPageAsync(new Board(tap => [new Picks(tap + 1, taken.Add)]));

        for (var time = 0; time < 2; time++)
        {
            tester.Tap("Take");
            tester.Tap("Take two");
            tester.Tap("Next");
            tester.Pump();
        }

        tester.Find("3kg");
        taken.Should().Equal([1, 2, 2, 4], "the first instance answered for the second one's quantity");
    }

    [Fact]
    public async Task AButtonAComponentWithStateMakesOnce_RunsOnTheInstanceThatMadeIt()
    {
        using var tester = new ComponentTester();
        await tester.PumpPageAsync(new Board(tap => tap % 2 == 1 ? [] : [new Odometer()]));

        tester.Tap("Drive");
        tester.Pump();
        tester.Find("1km");
        tester.Tap("Next");
        tester.Pump();
        tester.Tap("Next");
        tester.Pump();
        tester.Find("0km");
        tester.Tap("Drive");
        tester.Pump();

        tester.Find("1km");
    }

    /// <summary>A row with state, which keeps its instance in its place.</summary>
    private sealed class Held(string symbol) : StatefulComponent, IServerPrefetch
    {
        private int _price;

        [ServerOnly]
        public Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken)
        {
            _price = PriceOf(symbol);
            return Task.CompletedTask;
        }

        public override VisualNode Build(ComponentContext context) =>
            Button($"{symbol}={_price}", onPressed: () => SetState(() => _price++));
    }

    [Fact]
    public async Task ARowWithState_KeepsItsOwn_AndANewOneTakesWhatWasLoadedForItOnce()
    {
        using var tester = new ComponentTester();
        await tester.PumpPageAsync(new Board(tap => tap == 1 ? [] : [new Held("acme") { Key = "row" }]));

        tester.Tap("acme=10");
        tester.Pump();
        tester.Find("acme=11");
        tester.Tap("Next");
        tester.Pump();
        tester.Tap("Next");
        tester.Pump();

        // The section came back as a new element, with what the server loaded, and goes on from there.
        tester.Tap("acme=10");
        tester.Pump();
        tester.Find("acme=11").Role.Should().Be(SemanticRole.Button);
    }

    /// <summary>A row whose build writes what it was handed, once: a label it makes on the first build, and a flag.</summary>
    private sealed class Labelled(string symbol) : StatelessComponent, IServerPrefetch
    {
        private string? _label;
        private bool _isBuilt;
        private int _price;

        [ServerOnly]
        public Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken)
        {
            _price = PriceOf(symbol);
            return Task.CompletedTask;
        }

        public override VisualNode Build(ComponentContext context)
        {
            _label ??= symbol.ToUpperInvariant();
            _isBuilt = true;
            return Text($"{_label}={_price}{(_isBuilt ? "" : "?")}");
        }
    }

    [Fact]
    public async Task WhatABuildWrites_SaysNothingOfWhatTheComponentWasHanded()
    {
        var shown = await Shown(1, tap => tap == 0
            ? [new Labelled("acme"), new Labelled("beta")]
            : [new Labelled("beta"), new Labelled("acme")]);

        shown.Should().Equal("ACME=10 BETA=20", "BETA=20 ACME=10");
    }

    private sealed record Link(int At, Link? Next);

    /// <summary>A row handed what has no text: a collection no code filled in, and a chain longer than any data is deep.</summary>
    private sealed class Awkward(string symbol, ImmutableArray<string> tags, Link chain) : StatelessComponent, IServerPrefetch
    {
        private int _price;

        [ServerOnly]
        public Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken)
        {
            _price = PriceOf(symbol);
            return Task.CompletedTask;
        }

        public override VisualNode Build(ComponentContext context) =>
            Text($"{symbol}{(tags.IsDefault ? "" : "!")}{(chain.Next is null ? "!" : "")}={_price}");
    }

    [Fact]
    public async Task AnArgumentThatCannotBeRead_IsToldByItsInstance()
    {
        var chain = new Link(0, null);
        for (var at = 1; at <= 20_000; at++) chain = new Link(at, chain);

        var shown = await Shown(1, tap => tap == 0
            ? [new Awkward("acme", default, chain), new Awkward("beta", default, chain)]
            : [new Awkward("beta", default, chain), new Awkward("acme", default, chain)]);

        shown.Should().Equal("acme=10 beta=20", "beta=20 acme=10");
    }

    private sealed class Line(string text)
    {
        public string Text { get; set; } = text;
    }

    /// <summary>A list the server loads, which the reader changes in place, with no state to keep it.</summary>
    private sealed class Basket : StatelessComponent, IServerPrefetch
    {
        private readonly List<Line> _lines = [];

        [ServerOnly]
        public Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken)
        {
            _lines.Add(new Line("tea"));
            return Task.CompletedTask;
        }

        public override VisualNode Build(ComponentContext context) => Button(string.Join("+", _lines.Select(line => line.Text)), onPressed: () =>
        {
            _lines[0].Text += "!";
            _lines.Add(new Line("milk"));
        });
    }

    [Fact]
    public async Task WhatOneInstanceWritesIntoItsList_IsNotWhatWasLoaded()
    {
        using var tester = new ComponentTester();
        await tester.PumpPageAsync(new Board(tap => tap % 2 == 1 ? [] : [new Basket()]));

        // The instance that loaded, and then one that took what was loaded.
        for (var time = 0; time < 2; time++)
        {
            tester.Tap("tea");
            tester.Tap("Next");
            tester.Pump();
            tester.Tap("Next");
            tester.Pump();
        }

        tester.Find("tea").Role.Should().Be(SemanticRole.Button);
    }

    /// <summary>Lines the server loads into pairs and into collections that never change, which hold what can.</summary>
    private sealed class Shelves : StatelessComponent, IServerPrefetch
    {
        private List<(string Day, List<Line> Lines)> _days = [];
        private KeyValuePair<string, Line> _pair;
        private IReadOnlyList<Line> _one = [];
        private IReadOnlyList<Line> _two = [];
        private ReadOnlyCollection<Line> _readOnly = new([]);
        private Collection<Line> _collection = [];
        private ReadOnlyDictionary<string, Line> _byName = new(new Dictionary<string, Line>());
        private ImmutableArray<Line> _array = [];
        private ImmutableList<Line> _list = [];
        private ImmutableDictionary<string, Line> _map = ImmutableDictionary<string, Line>.Empty;
        private ImmutableHashSet<Line> _set = [];
        private ImmutableSortedSet<Line> _sorted = [];
        private ImmutableSortedDictionary<string, Line> _byOrder = ImmutableSortedDictionary<string, Line>.Empty;
        private ImmutableQueue<Line> _queue = [];
        private ImmutableStack<Line> _stack = [];
        private FrozenSet<Line> _frozenSet = [];
        private FrozenDictionary<string, Line> _frozen = FrozenDictionary<string, Line>.Empty;
        private OrderedDictionary<string, Line> _ordered = [];
        private ConcurrentDictionary<string, Line> _shared = [];
        private IEnumerable<Line> _query = [];

        private IEnumerable<Line> Lines =>
        [
            .. _days[0].Lines, _pair.Value, .. _one, .. _two, .. _readOnly, .. _collection, _byName["NAMED"], .. _array, .. _list, _map["MAPPED"],
            .. _set, .. _sorted, _byOrder["ORDERED"], .. _queue, .. _stack, .. _frozenSet, _frozen["FROZEN"], _ordered["KEPT"], _shared["SHARED"],
            .. _query,
        ];

        [ServerOnly]
        public Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken)
        {
            _days = [("Monday", [new Line("a")])];
            _pair = new("pair", new Line("b"));
            _one = [new Line("c")];
            _two = [new Line("d"), new Line("e")];
            _readOnly = new([new Line("f")]);
            _collection = [new Line("g")];
            _byName = new(new Dictionary<string, Line>(StringComparer.OrdinalIgnoreCase) { ["named"] = new Line("h") });
            _array = [new Line("i")];
            _list = [new Line("j")];
            _map = ImmutableDictionary.Create<string, Line>(StringComparer.OrdinalIgnoreCase).Add("mapped", new Line("k"));
            _set = [new Line("l")];
            _sorted = ImmutableSortedSet.Create(Comparer<Line>.Create((one, other) => string.CompareOrdinal(one.Text, other.Text)), new Line("m"));
            _byOrder = ImmutableSortedDictionary.Create<string, Line>(StringComparer.OrdinalIgnoreCase).Add("ordered", new Line("n"));
            _queue = [new Line("o"), new Line("p")];
            _stack = ImmutableStack.Create(new Line("r"), new Line("q"));
            _frozenSet = new[] { new Line("s") }.ToFrozenSet();
            _frozen = new Dictionary<string, Line> { ["frozen"] = new Line("t") }.ToFrozenDictionary(StringComparer.OrdinalIgnoreCase);
            _ordered = new(StringComparer.OrdinalIgnoreCase) { ["kept"] = new Line("u") };
            _shared = new(StringComparer.OrdinalIgnoreCase) { ["shared"] = new Line("v") };
            var rows = new[] { new Line("w"), new Line("") };
            _query = rows.Where(row => row.Text.Length > 0);
            return Task.CompletedTask;
        }

        public override VisualNode Build(ComponentContext context) => Button(string.Concat(Lines.Select(line => line.Text)), onPressed: () =>
        {
            foreach (var line in Lines) line.Text += "!";
        });
    }

    [Fact]
    public async Task WhatAPairOrACollectionThatNeverChangesHolds_IsEachInstancesOwn()
    {
        using var tester = new ComponentTester();
        await tester.PumpPageAsync(new Board(tap => tap % 2 == 1 ? [] : [new Shelves()]));

        for (var time = 0; time < 2; time++)
        {
            tester.Tap("abcdefghijklmnopqrstuvw");
            tester.Tap("Next");
            tester.Pump();
            tester.Tap("Next");
            tester.Pump();
        }

        tester.Find("abcdefghijklmnopqrstuvw").Role.Should().Be(SemanticRole.Button);
    }

    /// <summary>What a page keeps, and its rows call on the server.</summary>
    private sealed class Market
    {
        public string Name { get; init; } = "";

        public int Calls { get; private set; }

        public int Ask()
        {
            Calls++;
            return Name.Length;
        }
    }

    /// <summary>A row that changes what it is handed, on the server: it asks an object, and fills a list.</summary>
    private sealed class Asker(Market market, List<int> answers) : StatelessComponent, IServerPrefetch
    {
        private int _answer;

        [ServerOnly]
        public Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken)
        {
            _answer = market.Ask();
            answers.Add(_answer);
            return Task.CompletedTask;
        }

        public override VisualNode Build(ComponentContext context) => Text($"{market.Name}={_answer}[{string.Join("+", answers)}]");
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task AnArgumentTheServersCodeChangesInPlace_StaysTheSameArgument_KeptOrMadeAnew(bool isKept)
    {
        var kept = isKept ? new Dictionary<string, (Market, List<int>)> { ["a"] = Made("a"), ["be"] = Made("be") } : null;

        var shown = await Shown(1, tap => tap == 0 ? [Of("a"), Of("be")] : [Of("be"), Of("a")]);

        shown.Should().Equal("a=1[1] be=2[2]", "be=2[2] a=1[1]");

        Asker Of(string name)
        {
            var (market, answers) = kept?[name] ?? Made(name);
            return new Asker(market, answers);
        }

        static (Market, List<int>) Made(string name) => (new Market { Name = name }, []);
    }

    /// <summary>A crate the page packs into, whose number the server draws, and which the server may pack into first.</summary>
    private sealed class Crate(List<string> packed, Func<int> next, bool isPackedThere = false) : StatelessComponent, IServerPrefetch
    {
        private int _number;

        [ServerOnly]
        public Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken)
        {
            _number = next();
            if (isPackedThere) packed.Add("Nuts");
            return Task.CompletedTask;
        }

        public override VisualNode Build(ComponentContext context) => Text($"#{_number}:{string.Join("+", packed)}");
    }

    /// <summary>What a board of crates shows, one for each list a tap leaves, after what the tap does to the lists.</summary>
    private static Task<List<string>> Crates(int taps, List<string>[] lists, Action<int> pack, Func<int, IEnumerable<int>> shown, bool isPackedThere = false)
    {
        var number = 0;
        var done = 0;
        return Shown(taps, tap =>
        {
            for (; done < tap; done++) pack(done + 1);
            return shown(tap).Select(at => new Crate(lists[at], () => ++number, isPackedThere));
        });
    }

    [Fact]
    public async Task AListThePageKeeps_IsTheSameArgument_WhateverIsPackedIntoIt()
    {
        List<string>[] lists = [["Bolts"], ["Bolts", "Nuts"]];

        // The first list says what the second one did, and is still the first one's.
        var shown = await Crates(1, lists, _ => lists[0].Add("Nuts"), _ => [0, 1]);

        shown.Should().Equal("#1:Bolts #2:Bolts+Nuts", "#1:Bolts+Nuts #2:Bolts+Nuts");
    }

    [Fact]
    public async Task AComponentThatLeftAndComesBack_IsToldByTheListItIsHanded()
    {
        List<string>[] lists = [["Bolts"], ["Bolts"]];

        // The last tap hands the place of the second list the first one, which says what the second did when it loaded.
        var shown = await Crates(3, lists, tap => { if (tap == 1) lists[1].Add("Nuts"); },
            tap => tap switch { 0 => [0, 1], 1 => [], 2 => [1], _ => [0] });

        shown.Should().Equal("#1:Bolts #2:Bolts", "", "#2:Bolts+Nuts", "#1:Bolts");
    }

    [Theory]
    [InlineData(false, "#2:Bolts+Nuts")]
    [InlineData(true, "#2:Bolts+Nuts #1:Bolts+Nuts")]
    public async Task AnElementHandedTheListBesideIt_TakesWhatWasLoadedForThatList(bool bothStay, string after)
    {
        List<string>[] lists = [["Bolts", "Nuts"], ["Bolts"]];

        var shown = await Crates(1, lists, _ => lists[1].Add("Nuts"), tap => tap == 0 ? [0, 1] : bothStay ? [1, 0] : [1]);

        shown.Should().Equal("#1:Bolts+Nuts #2:Bolts", after);
    }

    [Fact]
    public async Task OfTwoThatSayTheSame_TheOneWithTheVeryList_IsTheOne()
    {
        List<string>[] lists = [["Bolts"], ["Bolts"]];

        var shown = await Crates(2, lists, _ => { }, tap => tap switch { 0 => [0, 1], 1 => [], _ => [1, 0] });

        shown.Should().Equal("#1:Bolts #2:Bolts", "", "#2:Bolts #1:Bolts");
    }

    [Fact]
    public async Task OfTwoHandedListsMadeAnewThatSayTheSame_EachKeepsItsOwn()
    {
        var number = 0;

        var shown = await Shown(1, _ => [new Crate(["Bolts"], () => ++number), new Crate(["Bolts"], () => ++number)]);

        shown.Should().Equal("#1:Bolts #2:Bolts", "#1:Bolts #2:Bolts");
    }

    [Fact]
    public async Task AListTheServerPackedInto_IsThePagesOwn_OnceThePagePacksIntoItToo()
    {
        List<string>[] lists = [["Bolts"]];

        var shown = await Crates(2, lists, tap => { if (tap == 2) lists[0].Add("Glue"); }, _ => [0], isPackedThere: true);

        shown.Should().Equal("#1:Bolts+Nuts", "#1:Bolts+Nuts", "#1:Bolts+Nuts+Glue");
    }

    private interface IRates
    {
        int Of(string symbol);
    }

    private sealed class Rates(int factor) : IRates
    {
        public int Of(string symbol) => factor * PriceOf(symbol);
    }

    /// <summary>A row that takes a service, which says nothing of whose the row is.</summary>
    private sealed class Priced(string symbol, IRates rates) : StatelessComponent, IServerPrefetch
    {
        private int _price;

        [ServerOnly]
        public Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken)
        {
            _price = rates.Of(symbol);
            return Task.CompletedTask;
        }

        public override VisualNode Build(ComponentContext context) => Text($"{symbol}={_price}");
    }

    [Fact]
    public async Task AServiceAComponentTakes_IsNoArgument()
    {
        var shown = await Shown(1, tap => tap == 0
            ? [new Priced("acme", new Rates(1)), new Priced("beta", new Rates(1))]
            : [new Priced("beta", new Rates(2)), new Priced("acme", new Rates(3))]);

        shown.Should().Equal("acme=10 beta=20", "beta=20 acme=10");
    }

    /// <summary>A row its page hands the rates to, through a property, as it hands a value.</summary>
    private sealed class Rated : StatelessComponent, IServerPrefetch
    {
        private int _price;

        public IRates? Rates { get; set; }

        [ServerOnly]
        public Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken)
        {
            _price = Rates!.Of("acme");
            return Task.CompletedTask;
        }

        public override VisualNode Build(ComponentContext context) => Text($"{Rates!.Of("acme")}={_price}");
    }

    [Fact]
    public async Task AServiceAPageSets_IsAnArgument()
    {
        var (once, twice) = (new Rates(1), new Rates(2));

        var shown = await Shown(1, tap => tap == 0
            ? [new Rated { Rates = once }, new Rated { Rates = twice }]
            : [new Rated { Rates = twice }, new Rated { Rates = once }]);

        shown.Should().Equal("10=10 20=20", "20=20 10=10");
    }

    private sealed record Circle(int Size);

    private sealed record Square(int Size);

    /// <summary>A row handed a list of any shapes.</summary>
    private sealed class Drawn(IReadOnlyList<object> shapes) : StatelessComponent, IServerPrefetch
    {
        private string _loaded = "";

        private string Names => string.Join("+", shapes.Select(shape => shape.GetType().Name[..1]));

        [ServerOnly]
        public Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken)
        {
            _loaded = Names;
            return Task.CompletedTask;
        }

        public override VisualNode Build(ComponentContext context) => Text($"{Names}={_loaded}");
    }

    [Fact]
    public async Task TwoTypesThatHoldTheSame_AreTwoArguments_AndOneObjectTwiceIsData()
    {
        var circle = new Circle(1);

        var shown = await Shown(1, tap => tap == 0
            ? [new Drawn([circle, circle]), new Drawn([new Square(1), new Square(1)])]
            : [new Drawn([new Square(1), new Square(1)]), new Drawn([circle, circle])]);

        shown.Should().Equal("C+C=C+C S+S=S+S", "S+S=S+S C+C=C+C");
    }

    [Fact]
    public async Task OneInstanceInTwoPlaces_LeavesItsDataInBoth()
    {
        var row = new Quote("acme");

        var shown = await Shown(1, tap => tap == 0 ? [row, row] : [new Quote("one"), new Quote("two")]);

        shown.Should().Equal("acme=10 acme=10", "one=10 two=10");
    }

    [Fact]
    public async Task OfTwoRowsHandedTheSame_EachKeepsItsOwn_AndANewOneTakesTheFirstOnes()
    {
        var price = 10;

        var shown = await Shown(3, tap => tap == 2 ? [] : [new Asking(() => price++), new Asking(() => price++)]);

        // Each keeps its own while its place holds it, and one that comes back finds two that fit it.
        shown.Should().Equal("10 11", "10 11", "", "10 10");
    }

    /// <summary>A number the server draws from a counter, handed nothing.</summary>
    private sealed class Ticket(Func<int> next) : StatelessComponent, IServerPrefetch
    {
        private int _number;

        [ServerOnly]
        public Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken)
        {
            _number = next();
            return Task.CompletedTask;
        }

        public override VisualNode Build(ComponentContext context) => Text($"#{_number}");
    }

    /// <summary>A section that holds a ticket once its own data is there, so the ticket loads a round later.</summary>
    private sealed class Late(Func<int> next) : StatelessComponent, IServerPrefetch
    {
        private bool _isReady;

        [ServerOnly]
        public Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken)
        {
            _isReady = true;
            return Task.CompletedTask;
        }

        public override VisualNode Build(ComponentContext context) => _isReady ? new Ticket(next) : Text("wait");
    }

    [Fact]
    public async Task OfTwoHandedTheSame_ANewOneTakesTheFirstOnThePage_WhicheverLoadedFirst()
    {
        var drawn = 0;

        var shown = await Shown(2, tap => tap switch
        {
            0 => [new Late(() => ++drawn), new Ticket(() => ++drawn)],
            1 => [],
            _ => [new Ticket(() => ++drawn)],
        });

        shown.Should().Equal("#2 #1", "", "#2");
    }

    [Fact]
    public async Task ARootOfTheSameKind_KeepsWhatWasLoaded_AndAnotherKindHasItsDefaults()
    {
        using var tester = new ComponentTester();
        await tester.PumpPageAsync(Column(children: [new Quote("acme")]));

        tester.Pump(Column(children: [Text("again"), new Quote("acme")]));
        tester.Semantics.Select(stop => stop.Name).Should().Equal("again", "acme=10");

        tester.Pump(eQuantic.UI.Components.UI.Row(children: [new Quote("acme")]));
        tester.Semantics.Select(stop => stop.Name).Should().Equal("acme=0");
    }

    /// <summary>A page with state that adds what it loads to what it holds.</summary>
    private sealed class Collected(string word) : StatefulComponent, IServerPrefetch
    {
        private string _said = "";

        [ServerOnly]
        public Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken)
        {
            _said += word;
            return Task.CompletedTask;
        }

        public override VisualNode Build(ComponentContext context) => Text(_said);
    }

    [Fact]
    public async Task AnotherPageOfTheSameKind_IsAnotherTree_ThoughItHasState()
    {
        using var tester = new ComponentTester();
        await tester.PumpPageAsync(new Collected("tea"));
        await tester.PumpPageAsync(new Collected("milk"));

        tester.Semantics.Select(stop => stop.Name).Should().Equal("milk");
    }

    [Fact]
    public async Task AnotherPage_TakesNothingFromTheOneBefore()
    {
        var price = 10;
        using var tester = new ComponentTester();
        await tester.PumpPageAsync(new Board(_ => [new Asking(() => price)]));
        price = 11;

        await tester.PumpPageAsync(new Board(_ => [new Asking(() => price)]));
        tester.Tap("Next");
        tester.Pump();

        tester.Semantics.Select(stop => stop.Name).Should().Equal("Next", "11");
    }

    /// <summary>A row that adds what its page answers at the time to what it holds.</summary>
    private sealed class Asking(Func<int> price) : StatelessComponent, IServerPrefetch
    {
        private int _price;

        [ServerOnly]
        public Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken)
        {
            _price += price();
            return Task.CompletedTask;
        }

        public override VisualNode Build(ComponentContext context) => Text(_price.ToString());
    }
}
