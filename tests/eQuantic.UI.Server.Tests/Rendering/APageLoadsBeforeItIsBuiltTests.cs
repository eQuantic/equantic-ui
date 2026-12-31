using System.Text.Json;
using eQuantic.UI.Primitives;
using eQuantic.UI.Server.Metadata;
using eQuantic.UI.Server.Rendering;
using FluentAssertions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace eQuantic.UI.Server.Tests.Rendering;

/// <summary>
/// What loads data is asked once a frame reached it, and built once it has loaded (#3117), on a request and for a navigation
/// alike: what it keeps of its first build is made from its data, and one the tree leaves out is neither asked nor built. The
/// server built each first, to find out who loads, and built it again with the same instance: an editor a page kept in a field
/// was the one opened over an empty text.
/// </summary>
public class APageLoadsBeforeItIsBuiltTests
{
    /// <summary>What ran, in order, for the last request. The tests of one class run one after the other.</summary>
    private static readonly List<string> Ran = [];

    /// <summary>A page that keeps the node it built from its data, as an app keeps its editor to reach the controller.</summary>
    [Page("/loads-first/kept")]
    private sealed class KeptPage : StatefulComponent, IServerPrefetch
    {
        private string _file = "(empty)";
        private Text? _kept;

        [ServerOnly]
        public Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken)
        {
            Ran.Add("page loads");
            _file = "the file";
            return Task.CompletedTask;
        }

        public override VisualNode Build(ComponentContext context)
        {
            Ran.Add("page builds");
            return _kept ??= new Text(_file, TypeRole.BodyM);
        }
    }

    /// <summary>A layout that loads, and keeps the heading it built from its data.</summary>
    private sealed class KeptLayout(VisualNode body) : StatefulComponent, IServerPrefetch
    {
        private string _team = "(nobody)";
        private Text? _heading;

        [ServerOnly]
        public Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken)
        {
            Ran.Add("layout loads");
            _team = "the team";
            return Task.CompletedTask;
        }

        public override VisualNode Build(ComponentContext context)
        {
            Ran.Add("layout builds");
            var column = new Column();
            column.Add(_heading ??= new Text(_team, TypeRole.Heading));
            column.Add(body);
            return column;
        }
    }

    /// <summary>A layout that loads who the visitor is, and draws a form of its own for one it does not know.</summary>
    private sealed class Gate(VisualNode body) : StatelessComponent, IServerPrefetch
    {
        private bool _known;

        [ServerOnly]
        public Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken)
        {
            Ran.Add("gate loads");
            _known = services.GetRequiredService<Visitor>().Known;
            return Task.CompletedTask;
        }

        public override VisualNode Build(ComponentContext context) => _known ? body : new Text("sign in first", TypeRole.BodyM);
    }

    private sealed record Visitor(bool Known);

    /// <summary>A page that says what it is from what it loads: its title, its description and its status.</summary>
    [Page("/loads-first/order")]
    private sealed class OrderPage : StatefulComponent, IServerPrefetch, IHandleMetadata, IHandleStatus
    {
        private string? _customer;

        public int StatusCode => _customer is null ? 404 : 200;

        public void ConfigureMetadata(SeoBuilder seo) =>
            seo.Title(_customer is null ? "Order" : "Order of " + _customer).Description(_customer is null ? "An order" : "For " + _customer);

        [ServerOnly]
        public Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken)
        {
            Ran.Add("page loads");
            _customer = "Ada Lovelace";
            return Task.CompletedTask;
        }

        public override VisualNode Build(ComponentContext context)
        {
            Ran.Add("page builds");
            return new Text("order of " + (_customer ?? "nobody"), TypeRole.BodyM);
        }
    }

    /// <summary>A card that loads its title, and keeps the node it built from it.</summary>
    private sealed class Card : StatefulComponent, IServerPrefetch
    {
        private string _title = "(untitled)";
        private Text? _kept;

        [ServerOnly]
        public Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken)
        {
            Ran.Add("card loads");
            _title = "the card";
            return Task.CompletedTask;
        }

        public override VisualNode Build(ComponentContext context)
        {
            Ran.Add("card builds");
            return _kept ??= new Text(_title, TypeRole.BodyM);
        }
    }

    /// <summary>A page that loads the number of cards it composes, each of which loads too.</summary>
    [Page("/loads-first/cards")]
    private sealed class CardsPage : StatelessComponent, IServerPrefetch
    {
        private int _cards;

        [ServerOnly]
        public Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken)
        {
            Ran.Add("page loads");
            _cards = 1;
            return Task.CompletedTask;
        }

        public override VisualNode Build(ComponentContext context)
        {
            Ran.Add("page builds");
            var column = new Column();
            for (var card = 0; card < _cards; card++) column.Add(new Card());
            return column;
        }
    }

    /// <summary>A page that loads nothing, and composes a card.</summary>
    [Page("/loads-first/one-card")]
    private sealed class OneCardPage : StatelessComponent
    {
        public override VisualNode Build(ComponentContext context) => new Card();
    }

    /// <summary>A page written by hand, which composes what it is given through the bridge.</summary>
    private abstract class ByHand : Web.HtmlElement
    {
        protected ByHand(UiComponent composed) => AddChild(new Web.VisualNodeComponent(composed));

        public override Web.HtmlNode Render() => new() { Tag = "div", Children = Children.Select(child => child.Render()).ToList() };
    }

    private sealed class HandWrittenPage() : ByHand(new Card());

    /// <summary>One that loads, and once it has, composes the next inside it: thirteen, and ten rounds load nine.</summary>
    private sealed class Nested(int depth) : StatelessComponent, IServerPrefetch
    {
        private string _value = "waiting";

        [ServerOnly]
        public Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken)
        {
            _value = "loaded";
            return Task.CompletedTask;
        }

        public override VisualNode Build(ComponentContext context)
        {
            var column = new Column();
            column.Add(new Text($"level {depth} {_value};", TypeRole.BodyM));
            if (_value == "loaded" && depth < 13) column.Add(new Nested(depth + 1));
            return column;
        }
    }

    [Page("/loads-first/nested")]
    private sealed class NestedPage : StatelessComponent
    {
        public override VisualNode Build(ComponentContext context) => new Nested(1);
    }

    private sealed class HandWrittenNestedPage() : ByHand(new Nested(1));

    private static async Task<ServerRenderResult> AskAsync(Type page, bool navigation,
        Action<UIOptions>? configure = null, bool known = false)
    {
        var builder = WebApplication.CreateBuilder();
        builder.Services.AddSingleton(new Visitor(known));
        builder.Services.AddUI(options =>
        {
            options.ScanAssembly(typeof(APageLoadsBeforeItIsBuiltTests).Assembly);
            configure?.Invoke(options);
        });
        await using var app = builder.Build();
        app.MapPage<HandWrittenPage>("/loads-first/by-hand");
        app.MapPage<HandWrittenNestedPage>("/loads-first/nested-by-hand");
        Ran.Clear();
        var rendering = app.Services.GetRequiredService<IServerRenderingService>();
        var context = new DefaultHttpContext { RequestServices = app.Services };

        var result = navigation ? await rendering.PreparePageAsync(page, context) : await rendering.RenderPageAsync(page, context);

        result.Success.Should().BeTrue(result.Error);
        return result;
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task APageThatLoads_IsBuiltOnce_FromItsData(bool navigation)
    {
        var result = await AskAsync(typeof(KeptPage), navigation);

        Ran.Should().Equal("page loads", "page builds");
        using var payload = JsonDocument.Parse(result.SerializedState!);
        payload.RootElement.GetProperty(Web.ComponentIdentity.Key(typeof(KeptPage), 0)).GetProperty("_file").GetString()
            .Should().Be("the file");
        if (!navigation) result.Html.Should().Contain("the file").And.NotContain("(empty)");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ALayoutThatLoads_IsBuiltFromItsData_BeforeThePageItPlacesIsAsked(bool navigation)
    {
        var result = await AskAsync(typeof(KeptPage), navigation, options => options.UseLayout<KeptLayout>());

        Ran.Should().Equal("layout loads", "layout builds", "page loads", "page builds");
        using var payload = JsonDocument.Parse(result.SerializedState!);
        payload.RootElement.EnumerateObject().Select(entry => entry.Value.ToString())
            .Should().ContainSingle(state => state.Contains("the team")).And.ContainSingle(state => state.Contains("the file"));
        if (!navigation) result.Html.Should().Contain("the team").And.Contain("the file").And.NotContain("(nobody)").And.NotContain("(empty)");
    }

    /// <summary>A visitor the layout does not let in learns nothing the page would have loaded: not from the markup or the state,
    /// and not from the title, the description or the status, which the server reads from the page whether or not it is placed.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task APageItsLayoutLeavesOut_IsNeitherAskedNorBuilt_AndSaysNothingItWouldHaveLoaded(bool navigation)
    {
        var result = await AskAsync(typeof(OrderPage), navigation, options => options.UseLayout<Gate>());

        Ran.Should().Equal("gate loads");
        result.Metadata!.Title.Should().Be("Order");
        result.Metadata.RenderTags().Should().Contain("An order").And.NotContain("Ada");
        result.StatusCode.Should().Be(404);
        (result.SerializedState ?? "").Should().NotContain("Ada");
        if (!navigation) result.Html.Should().Contain("sign in first").And.NotContain("Ada");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task APageItsLayoutPlaces_SaysWhatItLoaded(bool navigation)
    {
        var result = await AskAsync(typeof(OrderPage), navigation, options => options.UseLayout<Gate>(), known: true);

        Ran.Should().Equal("gate loads", "page loads", "page builds");
        result.Metadata!.Title.Should().Be("Order of Ada Lovelace");
        result.StatusCode.Should().Be(200);
        result.SerializedState.Should().Contain("Ada");
        if (!navigation) result.Html.Should().Contain("order of Ada Lovelace");
    }

    /// <summary>What a page composes is known by the build that makes it, and is not built by the frame that finds it.</summary>
    [Theory]
    [InlineData(typeof(CardsPage), false, "page loads", "page builds", "card loads", "card builds")]
    [InlineData(typeof(CardsPage), true, "page loads", "page builds", "card loads", "card builds")]
    [InlineData(typeof(OneCardPage), false, "card loads", "card builds")]
    [InlineData(typeof(OneCardPage), true, "card loads", "card builds")]
    [InlineData(typeof(HandWrittenPage), false, "card loads", "card builds")]
    [InlineData(typeof(HandWrittenPage), true, "card loads", "card builds")]
    public async Task AComponentAPageComposes_IsBuiltOnce_FromItsData(Type page, bool navigation, params string[] ran)
    {
        var result = await AskAsync(page, navigation);

        Ran.Should().Equal(ran);
        result.SerializedState.Should().Contain("the card");
        if (!navigation) result.Html.Should().Contain("the card").And.NotContain("(untitled)");
    }

    /// <summary>What a page still waits for at the bound was not built, and is built with its defaults: the markup and the state
    /// name the same ten.</summary>
    [Theory]
    [InlineData(typeof(NestedPage), false)]
    [InlineData(typeof(NestedPage), true)]
    [InlineData(typeof(HandWrittenNestedPage), false)]
    [InlineData(typeof(HandWrittenNestedPage), true)]
    public async Task WhatStillWaitsAtTheBound_IsBuiltWithItsDefaults(Type page, bool navigation)
    {
        var result = await AskAsync(page, navigation);

        using var payload = JsonDocument.Parse(result.SerializedState!);
        payload.RootElement.EnumerateObject().Select(entry => entry.Value.GetProperty("_value").GetString())
            .Should().Equal([.. Enumerable.Repeat("loaded", 9), "waiting"]);
        if (!navigation) result.Html.Should().Contain("level 9 loaded;").And.Contain("level 10 waiting;").And.NotContain("level 11");
    }
}
