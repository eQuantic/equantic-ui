using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;
using static eQuantic.UI.Components.UI;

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

    [Fact]
    public async Task ARowTheServerNeverLoaded_HasItsDefaults()
    {
        var shown = await Shown(1, tap => tap == 0
            ? [Row("acme", keyed: true), Row("beta", keyed: true)]
            : [Row("new", keyed: true), Row("acme", keyed: true), Row("beta", keyed: true)]);

        shown[1].Should().Be("new=0 acme=10 beta=20");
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

    /// <summary>A row that says when it was loaded, over fields that start from the time of the build.</summary>
    private sealed class Stamp : StatelessComponent, IServerPrefetch
    {
        private readonly string _symbol;
        private readonly Guid _made = Guid.NewGuid();
        private DateTime _opened = DateTime.UtcNow;

        public Stamp(string symbol) => _symbol = symbol;

        public DateTimeOffset LoadedAt { get; set; } = DateTimeOffset.UtcNow;

        [ServerOnly]
        public Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken)
        {
            _opened = new DateTime(2026, 12, PriceOf(_symbol));
            LoadedAt = new DateTimeOffset(2027, 1, PriceOf(_symbol), 0, 0, 0, TimeSpan.Zero);
            return Task.CompletedTask;
        }

        public override VisualNode Build(ComponentContext context) => Text(FormattableString.Invariant(
            $"{_symbol}:{_opened:MMdd}:{LoadedAt:MMdd}:{_made != Guid.Empty}"));
    }

    [Fact]
    public async Task AMemberThatStartsFromTheTimeOfTheBuild_IsTheServers()
    {
        var shown = await Shown(1, tap => tap == 0
            ? [new Stamp("acme"), new Stamp("beta")]
            : [new Stamp("beta"), new Stamp("acme")]);

        shown.Should().Equal("acme:1210:0110:True beta:1220:0120:True", "beta:1220:0120:True acme:1210:0110:True");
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
