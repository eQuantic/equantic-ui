using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;
using eQuantic.UI.Conformance.Tests.Hydration;
using eQuantic.UI.Conformance.Tests.Infrastructure;
using eQuantic.UI.Server;
using FluentAssertions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace eQuantic.UI.Conformance.Tests;

/// <summary>
/// The hydration crossing with both halves executed: the server renders a page and writes its payload,
/// and the page's twin, transpiled from the same source, builds in the embedded Bun on that payload. The
/// browser's first build has to draw what the server drew.
/// <para>
/// Each half had tests of its own, and each agreed with itself. The server named an auto-property after
/// the field the C# compiler synthesized and a captured parameter after its storage, the twin declared
/// both under eqc's names, and the values drew on the server and vanished on hydration (#509). A service
/// the container handed a page crossed whole, and the browser, which builds the page without it, drew
/// the other branch wherever the payload did not carry it (#510). Only running one half on the other's
/// output shows either.
/// </para>
/// <para>
/// The twin renders without a DOM: adopting the payload, building and lowering are the steps that
/// decide what the first build draws, and none of them touches the document.
/// </para>
/// </summary>
public class HydrationCrossingTests(CrossingTwins twins) : IClassFixture<CrossingTwins>
{
    private const string Authority = "https://login.example.test/crossing-tenant";
    private const string ApiKey = "sk-crossing-0123456789";
    // A value only the leak could write, as the key is: every page carries the theme's stylesheet,
    // whose own CSS says "hidden".
    private const string HiddenTitle = "crossing-hidden-title";

    [Fact]
    public async Task APrefetchedPropertyAndACapturedParameter_DrawWhatTheServerDrew()
    {
        var (html, drawn) = await CrossAsync("/crossing", nameof(CrossingPage));

        html.Should().Contain("downloads 42").And.Contain("quote ACME",
            "the server draws what the prefetches loaded, which is what the twin has to match");
        drawn[0].Should().Be("downloads 42 | quote ACME",
            "the first build after hydration draws the values the server wrote into the document");
        drawn[1].Should().Be(drawn[0], "a client navigation hands the router the same values, under the same names");
    }

    [Fact]
    public async Task AServerValueReadForWhetherItIsThere_DrawsTheServersBranch_WithNothingOfIt()
    {
        var (html, drawn) = await CrossAsync("/crossing-identity", nameof(CrossingIdentityPage));

        html.Should().Contain("href=\"/account\"").And.Contain("account").And.NotContain("crossing-tenant");
        drawn[0].Should().Be("href /account | account", "the browser builds the page without the identity");
        drawn[1].Should().Be(drawn[0]);
    }

    [Fact]
    public async Task AServerValueReadThroughAField_DrawsTheMemberTheServerDrew_AndNoOther()
    {
        var (html, drawn) = await CrossAsync("/crossing-options", nameof(CrossingOptionsPage));

        html.Should().Contain("title The Docs").And.NotContain(ApiKey);
        drawn[0].Should().Be("title The Docs");
        drawn[1].Should().Be(drawn[0]);
    }

    [Fact]
    public async Task AServerValueAChildReads_DrawsWhatTheChildDrewOnTheServer()
    {
        var (html, drawn) = await CrossAsync("/crossing-account", nameof(CrossingAccountPage));

        html.Should().Contain("badge Ada").And.NotContain("crossing-tenant");
        drawn[0].Should().Be("badge Ada");
        drawn[1].Should().Be(drawn[0]);
    }

    [Fact]
    public async Task APropertyThatKeepsItsStoreThroughField_DrawsWhatTheServerDrew()
    {
        // Through its setter, the store would be halved a second time in the browser.
        var (html, drawn) = await CrossAsync("/crossing-halves", nameof(CrossingHalvesPage));

        html.Should().Contain("half 42");
        drawn[0].Should().Be("half 42");
        drawn[1].Should().Be(drawn[0]);
    }

    [Fact]
    public async Task AValueOfABasesName_CrossesBesideTheBases()
    {
        // A parameter over the base's property and over its private method, and an override's store over the base's.
        var (html, drawn) = await CrossAsync("/crossing-title", nameof(CrossingTitlePage));

        html.Should().Contain("#LOADED ada? x! 5 3");
        drawn[0].Should().Be("#LOADED ada? x! 5 3");
        drawn[1].Should().Be(drawn[0]);
    }

    [Fact]
    public async Task AValueHeldInASlotOfItsOwn_IsTheParents_WhenItHandsAnother()
    {
        // What the parent hands wins over what the server sent (#2677), and only the member the build names as handed
        // is the parent's. Named as C# names them, these three were the server's for good: the page changed, and the
        // component drew "ada 1 2" still.
        var (html, served, _) = await ServedAsync("/crossing-item");

        html.Should().Contain("shelf ada 1 2 10");
        twins.DrawChanged(nameof(CrossingItemPage), "/crossing-item", served).Should().Equal("shelf ada 1 2 10", "shelf bob 3 4 10");
    }

    [Fact]
    public async Task AParameterOfTheNameOfOneTheBaseDoesNotKeep_CrossesUnderIt()
    {
        var (html, drawn) = await CrossAsync("/crossing-guest", nameof(CrossingGuestPage));

        html.Should().Contain("ada? &lt;ada!&gt;name");
        drawn[0].Should().Be("ada? <ada!>name");
        drawn[1].Should().Be(drawn[0]);
    }

    [Fact]
    public async Task AMemberTheRuntimeTypeHides_CrossesAsTheOneCSharpRead()
    {
        // The page reads CrossingBaseOptions.Title; the container hands it a CrossingBrandedOptions whose
        // own Title hides it, and which the page never reads.
        var (html, drawn) = await CrossAsync("/crossing-branded", nameof(CrossingBrandedPage));

        html.Should().Contain("brand bound").And.NotContain(HiddenTitle);
        drawn[0].Should().Be("brand bound");
        drawn[1].Should().Be(drawn[0]);
    }

    [Fact]
    public async Task AServiceIsReadDownToItsScalars_EachLandingAsTheServerReadIt()
    {
        // A struct's computed long, a struct's public field and a nullable struct with and without a
        // value, which whole crossed wrong or not at all; and a list a pattern reads beneath, a
        // dictionary and a list of longs, which cross whole and are rebuilt as the browser's own.
        var (html, drawn) = await CrossAsync("/crossing-report", nameof(CrossingReportPage));

        var expected = ("count 84 | count is 42 | x 5 | maybe 42 | never none | tag a | price 84 | scores 2 first 43"
                + " | roles admin of 2").Split(" | ");
        foreach (var line in expected) html.Should().Contain(line);
        drawn[0].Split(" | ").Should().Equal(expected);
        drawn[1].Should().Be(drawn[0]);
    }

    [Fact]
    public async Task ACollectionAPrefetchFilled_DrawsAsTheClassItsCodeReads()
    {
        // A set, a stack, a queue of longs, a linked list and a sorted set: each crossed as an array.
        var (html, drawn) = await CrossAsync("/crossing-collections", nameof(CrossingCollectionsPage));

        var expected = ("roles True 2 | top 3 | next 9007199254740994 | list 2 True | sorted 1 3 | names ,a,b,B"
            + " | prices ,1,9,10 3 | index ,a,b,B | ranks ,Zeta,Alpha,Mid | amounts True").Split(" | ");
        foreach (var line in expected) html.Should().Contain(line);
        drawn[0].Split(" | ").Should().Equal(expected);
        drawn[1].Should().Be(drawn[0]);
    }

    [Fact]
    public async Task ADictionaryKeyedByAnEnum_CrossesAsTheBrowserHoldsItsKeys()
    {
        // A member's camelCase name, and a flags enum's number: EqJson refused the first both ways
        // and wrote the second by its names (#442).
        var (html, drawn) = await CrossAsync("/crossing-enum-keys", nameof(CrossingEnumKeysPage));

        var expected = "ranks ,Mid=5,Zeta=1 | rank True 5 | access 3 True 2".Split(" | ");
        foreach (var line in expected) html.Should().Contain(line);
        drawn[0].Split(" | ").Should().Equal(expected);
        drawn[1].Should().Be(drawn[0]);
    }

    [Fact]
    public async Task A64BitFlagsEnum_CrossesAsALongDoes()
    {
        // Its values past 2^53 as a field, a dictionary's keys and a list's elements, and a 32-bit flags
        // field beside it: the first crossed as JSON numbers that lost their low digits, and a top-level
        // flags field crossed by its members' names (#551).
        var (html, drawn) = await CrossAsync("/crossing-wide-enum", nameof(CrossingWideEnumPage));

        var expected = ("reach 4611686018427387905 Near, Far | access 3 Read, Write | keys 7 True 2"
            + " | list True 4611686018427387904 2").Split(" | ");
        foreach (var line in expected) html.Should().Contain(line);
        drawn[0].Split(" | ").Should().Equal(expected);
        drawn[1].Should().Be(drawn[0]);
    }

    [Fact]
    public async Task AValueWithPrivateState_CrossesAsTheValueItIs()
    {
        // The payload's keys alone built it, so it equalled nothing and its counter was NaN (#590).
        var (html, drawn) = await CrossAsync("/crossing-private-state", nameof(CrossingPrivateStatePage));

        var expected = "equal True True | state x! 1 | position 0 2 | square True square | circle True circle 3".Split(" | ");
        foreach (var line in expected) html.Should().Contain(line);
        drawn[0].Split(" | ").Should().Equal(expected);
        drawn[1].Should().Be(drawn[0]);
    }

    [Fact]
    public async Task ADictionaryKeyedByARecord_FindsItsKeysOnTheirTwins()
    {
        // A key arrived as the plain object JSON parses, so the first build missed it (#706).
        var (html, drawn) = await CrossAsync("/crossing-record-keys", nameof(CrossingRecordKeysPage));

        var expected = "keys ,1:2=5 | point 5 True False | cell far True".Split(" | ");
        foreach (var line in expected) html.Should().Contain(line);
        drawn[0].Split(" | ").Should().Equal(expected);
        drawn[1].Should().Be(drawn[0]);
    }

    [Fact]
    public async Task ARectangularArray_CrossesWithItsLengths()
    {
        // System.Text.Json refuses the type, so the document left the field out and the first build read the
        // initializer's array (#2651).
        var (html, drawn) = await CrossAsync("/crossing-grid", nameof(CrossingGridPage));

        var expected = "cells ,1,2,3,4,5,6 4 6 3 | wide 9007199254740994 3 | point True | none True".Split(" | ");
        foreach (var line in expected) html.Should().Contain(line);
        drawn[0].Split(" | ").Should().Equal(expected);
        drawn[1].Should().Be(drawn[0]);
    }

    [Fact]
    public async Task AnUnnamedValueOfAnEnum_CrossesAsTheBrowserHoldsIt()
    {
        // A value no member names, of an enum that is not a flags one, as a field, a dictionary's key and a
        // list's element, and one over a long past 2^53: each crossed as its digits in a string, where the
        // browser holds a number or a BigInt, so comparing it answered false (#1238).
        var (html, drawn) = await CrossAsync("/crossing-unnamed-enum", nameof(CrossingUnnamedEnumPage));

        var expected = ("rank True 8 True | tier True 4611686018427387905 | keys True 4 6 2"
            + " | list True 8 True").Split(" | ");
        foreach (var line in expected) html.Should().Contain(line);
        drawn[0].Split(" | ").Should().Equal(expected);
        drawn[1].Should().Be(drawn[0]);
    }

    [Fact]
    public async Task ADictionaryKeyedByIntegers_CrossesInTheOrderTheServerDrewIt()
    {
        // Integer keys out of order, a slot a removal freed taken again, and text that looks like
        // integers: a JSON object listed every such key first and ascending (#437).
        var (html, drawn) = await CrossAsync("/crossing-key-order", nameof(CrossingKeyOrderPage));

        var expected = "scores ,3=c,5=e,2=b | codes ,b=1,10=2,9=3".Split(" | ");
        foreach (var line in expected) html.Should().Contain(line);
        drawn[0].Split(" | ").Should().Equal(expected);
        drawn[1].Should().Be(drawn[0]);
    }

    [Fact]
    public async Task WhatIsNoData_StaysWithTheSideThatMadeIt()
    {
        // The navigator, an editor's controller, a form's and a node of the tree, kept in fields: each arrived as the
        // public properties the serializer writes, over the one the browser's own field had made (#2771).
        var (html, drawn) = await CrossAsync("/crossing-hands", nameof(CrossingHandsPage));

        var expected = "data loaded | editor 2 7 | form True 0 | navigator held | mark".Split(" | ");
        foreach (var line in expected) html.Should().Contain(line);
        html.Should().Contain("\"_loaded\"").And.NotContain("\"_navigator\"").And.NotContain("\"_editor\"")
            .And.NotContain("\"_form\"").And.NotContain("\"_mark\"");
        drawn[0].Split(" | ").Should().Equal(expected);
        drawn[1].Should().Be(drawn[0]);
    }

    [Fact]
    public async Task AStepOfASheet_UndoesInTheBrowserToTheSheetTheServerHad()
    {
        // What a step keeps to undo itself is all public, the sizes included: a member the wire leaves out is one the
        // browser's undo does without (#2268).
        var (html, drawn) = await CrossAsync("/crossing-sheet-step", nameof(CrossingSheetStepPage));

        var expected = "delete 10 16384 150 kept. | insert 10 16384 96 .".Split(" | ");
        foreach (var line in expected) html.Should().Contain(line);
        drawn[0].Split(" | ").Should().Equal(expected);
        drawn[1].Should().Be(drawn[0]);
    }

    [Fact]
    public async Task AValueOfASheet_IsInTheBrowserTheOneTheServerHad()
    {
        // A text arrived with its kind and without its characters, in a field, in a list, inside a step and from an
        // action: the twin kept them where the wire's name does not reach (#3001).
        var (html, served, navigated) = await ServedAsync("/crossing-sheet-values");
        var loaded = twins.Draw(nameof(CrossingSheetValuesPage), "/crossing-sheet-values", served, navigated);
        var answered = twins.DrawAnswered(nameof(CrossingSheetValuesPage), "/crossing-sheet-values", served,
            await AnsweredAsync(nameof(CrossingSheetValuesPage), nameof(CrossingSheetValuesPage.AskAsync)));

        const string ofEachKind = "[/True][/True][/True][kept/True][/True][/True][/True][/True]";
        string[] expected = ["field kept/True", "unset /True True", "step kept/True", $"loaded {ofEachKind}", "answered ."];
        foreach (var line in expected) html.Should().Contain(line);
        loaded[0].Split(" | ").Should().Equal(expected);
        loaded[1].Should().Be(loaded[0]);
        answered[0].Should().Be(loaded[0]);
        answered[1].Split(" | ").Should().Equal([.. expected[..4], $"answered {ofEachKind}."]);
    }

    /// <summary>
    /// The page served for a load, and what its twin draws on the payload of that load and on the state
    /// a navigation to it receives.
    /// </summary>
    private async Task<(string Html, string[] Drawn)> CrossAsync(string path, string page)
    {
        var (html, served, navigated) = await ServedAsync(path);
        return (html, twins.Draw(page, path, served, navigated));
    }

    /// <summary>The page the server writes, the payload it writes into the document, and the one a client navigation
    /// is answered with.</summary>
    private static async Task<(string Html, string Served, string Navigated)> ServedAsync(string path)
    {
        await using var app = await StartedAsync();
        var client = app.GetTestClient();

        var html = await client.GetStringAsync(path);
        var served = Regex.Match(html, @"window\.__INITIAL_STATE__\s*=\s*(\{.*?\});", RegexOptions.Singleline);
        served.Success.Should().BeTrue("a page whose state crosses carries it in the document");

        using var request = new HttpRequestMessage(HttpMethod.Get, path);
        request.Headers.Add("X-EQ-Navigate", "1");
        var response = await client.SendAsync(request);
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var navigation = await response.Content.ReadAsStringAsync();
        navigation.Should().NotContain(ApiKey).And.NotContain("crossing-tenant");
        using var state = JsonDocument.Parse(navigation);

        return (html, served.Groups[1].Value, state.RootElement.GetProperty("state").GetRawText());
    }

    /// <summary>The text the server answers a page's action with, called as the browser calls it.</summary>
    private static async Task<string> AnsweredAsync(string page, string action)
    {
        await using var app = await StartedAsync();
        var response = await app.GetTestClient().PostAsJsonAsync("/api/_equantic/actions",
            new { actionId = $"{typeof(CrossingPage).Namespace}.{page}/{action}", arguments = Array.Empty<object>() });
        var answer = await response.Content.ReadAsStringAsync();
        response.StatusCode.Should().Be(HttpStatusCode.OK, answer);
        return answer;
    }

    /// <summary>The app that serves the fixtures, started.</summary>
    private static async Task<WebApplication> StartedAsync()
    {
        JsExecutor.RequireBun().Should().NotBeNullOrEmpty();

        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Services.AddSingleton(new CrossingIdentity { Authority = Authority, DisplayName = "Ada" });
        builder.Services.AddSingleton(new CrossingOptions { Title = "The Docs", ApiKey = ApiKey });
        var branded = new CrossingBrandedOptions { Title = HiddenTitle };
        ((CrossingBaseOptions)branded).Title = "bound";
        builder.Services.AddSingleton<CrossingBaseOptions>(branded);
        builder.Services.AddSingleton(new CrossingReport
        {
            Totals = new CrossingTotals(7),
            Maybe = new CrossingTotals(7),
            Position = new CrossingPosition { X = 5 },
            Tags = ["a", "b"],
            Prices = new() { ["a"] = 42 },
            Scores = [42, 7],
            Roles = ["admin", "editor"],
        });
        builder.Services.AddUI(options => options.ScanAssembly(typeof(CrossingPage).Assembly));
        var app = builder.Build();
        app.MapUI();
        await app.StartAsync();
        return app;
    }
}
