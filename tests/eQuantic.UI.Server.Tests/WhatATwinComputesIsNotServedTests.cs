using System.Net.Http.Json;
using System.Reflection;
using System.Text.Json;
using eQuantic.UI.Primitives;
using eQuantic.UI.Server.Tests.ServerEvents;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace eQuantic.UI.Server.Tests;

/// <summary>
/// The three ways a value reaches the browser, over HTTP from an app whose web root holds the list eqc writes: a page's
/// state, in the document and on a client navigation, a Server Action's result and a topic's payload (#2357). Each
/// carries the rows without the total their twin computes, the row held as an object among them, whose type stands beside it (#3165).
/// </summary>
public class WhatATwinComputesIsNotServedTests
{
    public sealed record StockRow(int Qty, int Price)
    {
        public int Total => Qty * Price;
    }

    [Page("/stock-rows")]
    public sealed class StockPage : StatefulComponent, IServerPrefetch
    {
        private IReadOnlyList<StockRow> _rows = [];
        private object? _any;

        [ServerOnly]
        public Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken)
        {
            _rows = new List<StockRow> { new(2, 3) };
            _any = new StockRow(2, 3);
            return Task.CompletedTask;
        }

        public override VisualNode Build(ComponentContext context) => new Text($"{_rows.Count} {_any}", TypeRole.BodyM);

        [ServerAction, AllowAnonymous]
        public Task<List<StockRow>> LoadRows() => Task.FromResult(new List<StockRow> { new(2, 3) });

        [ServerAction, AllowAnonymous]
        public Task<object> LoadAny() => Task.FromResult<object>(new StockRow(2, 3));
    }

    /// <summary>A component of any row. Its browser class is one for every closing, so its map says of a <c>T</c> that the value
    /// says what it is (#3165).</summary>
    public sealed class StockFeed<T>(T first) : StatefulComponent, IServerPrefetch
    {
        private T? _best;
        private List<T> _rows = [];
        private StockRow? _own;

        [ServerOnly]
        public Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken)
        {
            _best = first;
            _rows = [first];
            _own = new StockRow(2, 3);
            return Task.CompletedTask;
        }

        public override VisualNode Build(ComponentContext context) => new Text($"{_best} {_rows.Count} {_own}", TypeRole.BodyM);
    }

    public abstract class RowsOf<T> : StatefulComponent
    {
        protected List<T> _held = [];
    }

    /// <summary>A page that says what its base's <c>T</c> is, which its own map then says too.</summary>
    [Page("/stock-feed")]
    public sealed class FeedPage : RowsOf<StockRow>, IServerPrefetch
    {
        [ServerOnly]
        public Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken)
        {
            _held = [new StockRow(2, 3)];
            return Task.CompletedTask;
        }

        public override VisualNode Build(ComponentContext context) => new StockFeed<StockRow>(_held[0]);
    }

    private static readonly ServerTopic<StockRow> Stock = new("stock-rows");
    private static readonly ServerTopic<object> Any = new("stock-any");

    /// <summary>The row where its type stands beside it, which the browser rebuilds it by.</summary>
    private static readonly string Named = $$$"""{"$held":"{{{JsonEncodedText.Encode(typeof(StockRow).ToString())}}}","value":{"qty":2,"price":3}}""";

    [Fact]
    public async Task APagesState_InTheDocumentAndOnANavigation()
    {
        await using var app = await App.Start();

        var html = await app.Client.GetStringAsync("/stock-rows");
        var document = System.Net.WebUtility.HtmlDecode(html);
        document.Should().Contain("""_rows":[{"qty":2,"price":3}]""").And.Contain($"_any\":{Named}");

        using var request = new HttpRequestMessage(HttpMethod.Get, "/stock-rows");
        request.Headers.Add("X-EQ-Navigate", "1");
        using var response = await app.Client.SendAsync(request);
        using var payload = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var state = payload.RootElement.GetProperty("state").GetProperty(Web.ComponentIdentity.Key(typeof(StockPage), 0));
        state.GetProperty("_rows").GetRawText().Should().Be("""[{"qty":2,"price":3}]""");
        state.GetProperty("_any").GetRawText().Should().Be(Named);
    }

    [Fact]
    public async Task WhatAGenericComponentHoldsOfItsParameter_SaysWhatItIs()
    {
        await using var app = await App.Start();

        using var request = new HttpRequestMessage(HttpMethod.Get, "/stock-feed");
        request.Headers.Add("X-EQ-Navigate", "1");
        using var response = await app.Client.SendAsync(request);
        using var payload = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var state = payload.RootElement.GetProperty("state");

        var feed = PayloadKeys.Get(state, typeof(StockFeed<StockRow>));
        feed.GetProperty("_best").GetRawText().Should().Be(Named);
        feed.GetProperty("_rows").GetRawText().Should().Be($"[{Named}]");
        feed.GetProperty("_own").GetRawText().Should().Be("""{"qty":2,"price":3}""", "its definition says what this one is");
        state.GetProperty(Web.ComponentIdentity.Key(typeof(FeedPage), 0)).GetProperty("_held").GetRawText().Should().Be("""[{"qty":2,"price":3}]""",
            "the page says what its base holds");
    }

    [Fact]
    public async Task AnActionsResult()
    {
        await using var app = await App.Start();

        (await app.Invoke(nameof(StockPage.LoadRows))).Should().Be("""{"success":true,"result":[{"qty":2,"price":3}]}""");
        (await app.Invoke(nameof(StockPage.LoadAny))).Should().Be($$"""{"success":true,"result":{{Named}}}""");
    }

    [Fact]
    public async Task ATopicsPayload()
    {
        await using var app = await App.Start();
        await using var stream = await ServerEventStream.OpenAsync(app.Client);
        await app.Subscribe(stream.ConnectionId, Stock.Name);
        await app.Subscribe(stream.ConnectionId, Any.Name);

        await app.Publisher.PublishAsync(Stock, new StockRow(2, 3));
        (await stream.NextEventAsync()).Data.Should().Contain("""{"qty":2,"price":3}""").And.NotContain("total");
        await app.Publisher.PublishAsync(Any, new DateOnly(2026, 12, 31));
        (await stream.NextEventAsync()).Data.Should().Contain("""{"$held":"System.DateOnly","value":"2026-12-31"}""");
        // Any page may listen to a topic, so none says which of the app's types it builds of an object.
        await ((Func<Task>)(async () => await app.Publisher.PublishAsync(Any, new StockRow(2, 3)))).Should().ThrowAsync<InvalidOperationException>()
            .WithMessage($"*{nameof(StockRow)} is held as an object*Declare it by its own type*");
    }

    private sealed class App : IAsyncDisposable
    {
        private readonly WebApplication _app;
        private readonly string _webRoot;

        private App(WebApplication app, string webRoot)
        {
            _app = app;
            _webRoot = webRoot;
            Client = app.GetTestClient();
        }

        public HttpClient Client { get; }

        public IServerEventPublisher Publisher => _app.Services.GetRequiredService<IServerEventPublisher>();

        public static async Task<App> Start()
        {
            var webRoot = Directory.CreateTempSubdirectory("eq-twin-computes-").FullName;
            DerivedMembersFile.Write(webRoot, new Dictionary<Type, string[]> { [typeof(StockRow)] = ["Total"] });
            HeldTypesFile.Write(webRoot, new Dictionary<Type, Type[]>
            {
                [typeof(StockPage)] = [typeof(StockRow)], [typeof(StockFeed<StockRow>)] = [typeof(StockRow)],
            });
            var builder = WebApplication.CreateBuilder(new WebApplicationOptions { WebRootPath = webRoot });
            builder.WebHost.UseTestServer();
            builder.Services.AddUI(options => options.ScanAssembly(Assembly.GetExecutingAssembly())
                .UseServerEvents(events => events
                    .Topic(Stock.Name, rule => rule.AllowAnonymous()).Topic(Any.Name, rule => rule.AllowAnonymous())));
            var app = builder.Build();
            app.MapUI();
            await app.StartAsync();
            return new App(app, webRoot);
        }

        public async Task<string> Invoke(string action)
        {
            using var response = await Client.PostAsJsonAsync("/api/_equantic/actions",
                new { actionId = $"{typeof(StockPage).FullName}/{action}", arguments = Array.Empty<object>() });
            return await response.Content.ReadAsStringAsync();
        }

        public async Task Subscribe(string connection, string topic)
        {
            using var response = await Client.PostAsJsonAsync($"/_equantic/events/{connection}/subscribe", new { topic });
            response.EnsureSuccessStatusCode();
        }

        public async ValueTask DisposeAsync()
        {
            await _app.StopAsync();
            await _app.DisposeAsync();
            Directory.Delete(_webRoot, recursive: true);
        }
    }
}
