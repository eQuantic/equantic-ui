using System.Net;
using System.Text;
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
    public async Task ADistance_CrossesAsTheSpaceItIs_ALiteralAsItsBareNumber()
    {
        var (html, drawn) = await CrossAsync("/crossing-distances", nameof(CrossingDistancesPage));

        var expected = ("gap 12.5 True True | step 24 True False | none True | plain 20 10 True | stepped 24 2 True"
            + " | node True 24").Split(" | ");
        foreach (var line in expected) html.Should().Contain(line);
        html.Should().Contain("{\"start\":16,\"top\":8,\"end\":4,\"bottom\":2}", "insets of literals cross as they did when each side was a number")
            .And.Contain("{\"step\":\"s2\",\"value\":2}");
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

    /// <summary>
    /// What a page holds and works with, a form or a focus node, is the one its own constructor made in the browser. It
    /// came back as a bare object of the class with the public members the wire carries, and threw at its first use
    /// (#2922), as a class whose override reads its base's did (#2902).
    /// </summary>
    [Theory]
    [InlineData("/crossing-form", nameof(CrossingFormPage), "team core | fields 2 ada@example.com | valid True True False")]
    [InlineData("/crossing-ruled-form", nameof(CrossingRuledFormPage), "team core | fields 1  | valid False Say who you are.")]
    [InlineData("/crossing-filled-form", nameof(CrossingFilledFormPage), "email grace@example.com False")]
    [InlineData("/crossing-focus", nameof(CrossingFocusPage), "team core | query | first key | asked False False 2 True")]
    [InlineData("/crossing-editor", nameof(CrossingEditorPage), "team core | lines 2 0")]
    [InlineData("/crossing-sheet", nameof(CrossingSheetPage), "team core | sheet kept 0 1")]
    [InlineData("/crossing-basket", nameof(CrossingBasketPage), "basket 2 ada cake+tea | loaded 1 grace milk")]
    [InlineData("/crossing-kept", nameof(CrossingKeptPage),
        "order 10 20 | off 0.2 | figure disc 12 | renamed b True | draft ada True | thread 4")]
    [InlineData("/crossing-overrides", nameof(CrossingOverridesPage), "loud ADA | circle True circle")]
    [InlineData("/crossing-given", nameof(CrossingGivenPage),
        "edition a b | a tea | over shelf 0 | note - 0 6 | line 2 6 | profile ana False | made 0")]
    [InlineData("/crossing-drawing", nameof(CrossingDrawingPage), "same True | none False False 0 | inherit True False 0.2 | solid True False 1 | linear True True 1 | radial True True 1")]
    [InlineData("/crossing-tally", nameof(CrossingTallyPage), "tally 2 2")]
    [InlineData("/crossing-rule", nameof(CrossingRulePage), "rule 4 | card 4")]
    [InlineData("/crossing-board", nameof(CrossingBoardPage), "right 15 25 | serial 9007199254740994")]
    [InlineData("/crossing-indexed", nameof(CrossingIndexedPage), "index yes")]
    [InlineData("/crossing-owned", nameof(CrossingOwnedPage), "owned of ada | placed at dock")]
    [InlineData("/crossing-spoken", nameof(CrossingSpokenPage), "label cart of ada")]
    [InlineData("/crossing-totalled", nameof(CrossingTotalledPage), "sum 12 12 1")]
    [InlineData("/crossing-told", nameof(CrossingToldPage), "format cart ada | concat cart ada | built cart ada")]
    [InlineData("/crossing-weighed", nameof(CrossingWeighedPage), "same True")]
    [InlineData("/crossing-crate", nameof(CrossingCratePage), "crate ada 9007199254740994")]
    [InlineData("/crossing-names", nameof(CrossingNamesPage),
        "article 9007199254740994 tea 5.0 t-1 | bin 9007199254740994 b2 | bill 9007199254740994 7 1.1 tea paid small | open 2 2 True | bare 3   | empty 6 0 False | values 4 1 5 | nodes 8")]
    [InlineData("/crossing-node", nameof(CrossingNodePage),
        "read True 200 -100 -100 200 -101 4000000000 66.66666666666667 0.5 k tea 6 True True True True k | An element of type 'Number' cannot be converted to a 'System.Byte'. | An element of type 'Number' cannot be converted to a 'System.Int32'. | An element of type 'Number' cannot be converted to a 'System.Int32'. | An element of type 'String' cannot be converted to a 'System.Int32'. | An element of type 'Number' cannot be converted to a 'System.String'. | An element of type 'True' cannot be converted to a 'System.Double'. | An element of type 'String' cannot be converted to a 'System.Char'. | The node must be of type 'JsonValue'. | The node must be of type 'JsonValue'.")]
    [InlineData("/crossing-node-members", nameof(CrossingNodeMembersPage),
        "named True True True own 7 held 4 True True 4 | placed 1 x True True 1 4 True 0 | walked __proto__=7,constructor=held,length=3,half=0.5,__proto__constructorlengthhalf 4 __proto__,constructor,length,half 4 [__proto__, 7] 7,held,3 | texts [~  1,~  \"x\",~  null,~  {~    \"k\": true~  }~] [~  1,~  \"x\",~  null,~  {~    \"k\": true~  }~] [~  1,~  \"x\",~  null,~  {~    \"k\": true~  }~] 0.5 é<&'\"+/ {};[];; | written 5 3 {~  \"__proto__\": 5,~  \"constructor\": \"y\",~  \"kept\": 1~} True True | The node must be of type 'JsonObject'. | The node must be of type 'JsonObject'. | The node must be of type 'JsonArray, JsonObject'. | Index was out of range. Must be non-negative and less than the size of the collection. (Parameter 'index') | Index was out of range. Must be non-negative and less than the size of the collection. (Parameter 'index') | Specified argument was out of the range of valid values. (Parameter 'index') | Index was out of range. Must be non-negative and less than the size of the collection. (Parameter 'index') | The node must be of type 'JsonObject'.")]
    [InlineData("/crossing-places", nameof(CrossingPlacesPage),
        "named 9007199254740994 tea 5.0 True | nine 8 5.00 2027 | listed tea 0.2, cup 3.0 | pair a 9007199254740994 [a, 9007199254740993] | pairs 9007199254740994 9007199254740994 True | keyed far | maybe one 0.4 | placed 9007199254740994 b2 eur 5.00 | traded 2 none 1.0")]
    public async Task WhatAPageHoldsAndWorksWith_WorksInTheBrowserAsOnTheServer(string path, string page, string expected)
    {
        var (html, drawn) = await CrossAsync(path, page);

        foreach (var text in expected.Split(" | "))
            WebUtility.HtmlDecode(html).Should().Contain(text.TrimEnd(), "the server draws it");
        drawn[0].Should().Be(expected, "the first build after hydration draws what the server drew");
        drawn[1].Should().Be(expected, "and so does a client navigation");
    }

    /// <summary>One that holds a collection of the app's own crosses too, but for the collection, which the wire carries as a
    /// list with none of its class's code (#2922).</summary>
    [Fact]
    public async Task AnObjectThatHoldsACollectionOfTheAppsOwn_CrossesButForIt()
    {
        var (html, drawn) = await CrossAsync("/crossing-tagged", nameof(CrossingTaggedPage));

        var served = Regex.Match(WebUtility.HtmlDecode(html), "tagged [0-9a-f-]{36} none");
        served.Success.Should().BeTrue("the server draws the key its own object has");
        drawn[0].Should().Be($"team core | {served.Value}");
        drawn[1].Should().MatchRegex("^team core \\| tagged [0-9a-f-]{36} none$", "a navigation is a page the server built anew");
    }

    /// <summary>An object the prefetch leaves alone crosses with what it shows, so the key its constructor drew on the server
    /// is the one the browser draws, and no other (#2922).</summary>
    [Fact]
    public async Task AKeyAConstructorDraws_IsTheServersInTheBrowser()
    {
        var (html, drawn) = await CrossAsync("/crossing-ticket", nameof(CrossingTicketPage));

        var served = Regex.Match(WebUtility.HtmlDecode(html), "ticket [0-9a-f-]{36} 0");
        served.Success.Should().BeTrue("the server draws the key its own ticket has");
        drawn[0].Should().Be($"team core | {served.Value}");
        drawn[1].Should().MatchRegex("^team core \\| ticket [0-9a-f-]{36} 0$", "a navigation is a page the server built anew");
    }

    /// <summary>A drawing a Server Action answers is the one the prefetch loads: each shape of its own class, equal to the
    /// browser's own, on the answer the endpoint wrote (#2891).</summary>
    [Fact]
    public async Task ADrawingAServerActionAnswers_ComesBackWithEveryShapeWhole()
    {
        var answer = await AnsweredAsync(typeof(CrossingDrawingPage), nameof(CrossingDrawingPage.Redrawn));

        twins.DrawAfter(nameof(CrossingDrawingPage), "redraw", answer).Should().Be(
            "same True | none False False 0 | inherit True False 0.2 | solid True False 1 | linear True True 1 | radial True True 1");
    }

    [Fact]
    public async Task AValueOfASheet_IsInTheBrowserTheOneTheServerHad()
    {
        // A text arrived with its kind and without its characters, in a field, in a list, inside a step and from an
        // action: the twin kept them where the wire's name does not reach (#3001).
        var (html, drawn) = await CrossAsync("/crossing-sheet-values", nameof(CrossingSheetValuesPage));
        var answer = await AnsweredAsync(typeof(CrossingSheetValuesPage), nameof(CrossingSheetValuesPage.AskAsync));

        const string ofEachKind = "[/True][/True][/True][kept/True][/True][/True][/True][/True]";
        string[] expected = ["field kept/True", "unset /True True", "step kept/True", $"loaded {ofEachKind}", "answered ."];
        foreach (var line in expected) html.Should().Contain(line);
        drawn[0].Split(" | ").Should().Equal(expected);
        drawn[1].Should().Be(drawn[0]);
        twins.DrawAfter(nameof(CrossingSheetValuesPage), "loadAsync", answer).Should().EndWith($"answered {ofEachKind}.");
    }

    /// <summary>What a Server Action answers has each member under the name the browser reads it by, whatever the member is
    /// called and whatever <c>[JsonPropertyName]</c> says of the app's own JSON (#2988).</summary>
    [Fact]
    public async Task WhatAServerActionAnswers_HasEachMemberUnderItsTwinsName()
    {
        var answer = await AnsweredAsync(typeof(CrossingNamesPage), nameof(CrossingNamesPage.Billed));

        twins.DrawAfter(nameof(CrossingNamesPage), "bill", answer).Should().Contain("bill 9007199254740996 8 1.2 tea due small");
    }

    /// <summary>A tuple and a pair reach an action as the array of their items the browser writes, and come back as one, each
    /// item of its own type (#3110).</summary>
    [Fact]
    public async Task ATupleAndAPair_ReachAnActionAndComeBack()
    {
        const string sent = """[["tea","9007199254740993"],[["a","1.5"],["b","2.50"]]]""";

        var answer = await AnsweredAsync(typeof(CrossingPlacesPage), nameof(CrossingPlacesPage.Traded), sent);
        var (arguments, drawn) = twins.Asked(nameof(CrossingPlacesPage), "trade", answer);

        arguments.Should().Be(sent, "it is what the page's own call writes");
        answer.Should().Be("""{"success":true,"result":["9007199254740996",["b","2.50"]]}""");
        drawn.Should().EndWith("traded 9007199254740997 b 5.00");
    }

    /// <summary>What a page of <see cref="CrossingTakenPage"/> sends: one value of each type.</summary>
    private const string Everything = """["2026-12-31","09:30:00",["2026-12-25"],[1,2,3],["9007199254740993","1"],["b","a"],[["a","0.1"],["b","2.50"]],["2027-02-28"],[[3,"c"],[1,"a"]],{"lengths":[2,3],"items":[1,2,3,4,5,6]},[4,2],["9007199254740993"],[["a","00:00:00"],["b","01:30:00"]]]""";

    /// <summary>A date, a time and each collection the browser holds as a class of its own reach an action, and come back as
    /// what C# declares: a page's call of one was refused for its type (#3166).</summary>
    [Fact]
    public async Task ADateATimeAndEachCollection_ReachAnActionAndComeBack()
    {
        var answer = await AnsweredAsync(typeof(CrossingTakenPage), nameof(CrossingTakenPage.Taken), Everything);
        var (arguments, drawn) = twins.Asked(nameof(CrossingTakenPage), "take", answer);

        arguments.Should().Be(Everything, "it is what the page's own call writes");
        drawn.Should().Be("day 2027 10 | off True ranks 1,2,3 | waiting 9007199254740994 2 walk b | prices a 0.2,b 5.00 | days 3 names 3c,1a | grid 6 of 2"
            + " | seats True some 9007199254740994 | places a 0,b 1.5 | home https://app.test/a%20b running 10.0.9");
    }

    /// <summary>A stack a record of the app's holds reaches an action with its top on top, and comes back so: the action popped
    /// the first step the page had pushed (#3183).</summary>
    [Fact]
    public async Task AStackInsideARecord_ReachesAnActionTopFirst()
    {
        const string sent = """[{"steps":["ccc","bb","a"],"taken":[[9,8,7]]}]""";

        var answer = await AnsweredAsync(typeof(CrossingUndoPage), nameof(CrossingUndoPage.Undo), sent);
        var (arguments, drawn) = twins.Asked(nameof(CrossingUndoPage), "take", answer);

        arguments.Should().Be(sent, "it is what the page's own call writes");
        answer.Should().Be("""{"success":true,"result":{"steps":["bb","a"],"taken":[[8,7],[9,3]]}}""");
        drawn.Should().Be("next bb of bb,a | taken 8,7;9,3");
    }

    /// <summary>A <c>Uri</c> and a <c>Version</c>, which a page builds none of, go back to an action as the server sent them (#3166).</summary>
    [Fact]
    public async Task AUriAndAVersionTheServerSent_AreSentBackWhole()
    {
        const string sent = """["https://app.test/a%20b","10.0.9",["https://app.test/a%20b"]]""";
        var taken = await AnsweredAsync(typeof(CrossingTakenPage), nameof(CrossingTakenPage.Taken), Everything);
        var kept = await AnsweredAsync(typeof(CrossingTakenPage), nameof(CrossingTakenPage.Kept), sent);

        var (arguments, drawn) = twins.AskedInTurn(nameof(CrossingTakenPage), ("take", taken), ("keep", kept));

        arguments[1].Should().Be(sent, "it is what the page's own call writes");
        drawn.Should().EndWith("home https://app.test/a%20b running 10.0.9 kept app.test 9 1");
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
        JsExecutor.RequireBun().Should().NotBeNullOrEmpty();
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

    /// <summary>The bytes the server answers a page's action with, called as the browser calls it.</summary>
    private static async Task<string> AnsweredAsync(Type page, string action, string arguments = "[]")
    {
        await using var app = await StartedAsync();
        using var request = new StringContent(
            $$"""{"actionId":"{{page.FullName}}/{{action}}","arguments":{{arguments}}}""",
            Encoding.UTF8, "application/json");
        var response = await app.GetTestClient().PostAsync("/api/_equantic/actions", request);
        var answer = await response.Content.ReadAsStringAsync();
        response.StatusCode.Should().Be(HttpStatusCode.OK, answer);
        return answer;
    }

    /// <summary>The app of the fixtures, started.</summary>
    private static async Task<WebApplication> StartedAsync()
    {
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
