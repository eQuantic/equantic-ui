using System.Net;
using System.Net.Http.Json;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using eQuantic.UI.Code;
using eQuantic.UI.Server.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using Xunit;

namespace eQuantic.UI.Server.Tests.CodeServer;

/// <summary>Who may ask the code server, and what an editor may cost it (#2937).</summary>
public class CodeServerTests
{
    private static readonly Guid Editor = new("01234567-89ab-cdef-0123-456789abcdef");

    private static CodeQuestion Hovering(string text, Guid? editor = null, string name = "pad") => new(name, "", editor ?? Editor, CodeAsk.Hover)
    {
        Text = new CodeTextAsked(1, 0, CodeLinesChange.Between(CodeDocument.Empty, CodeDocument.FromText(text)),
            CodeDocument.FromText(text).LineCount, CodeDocument.FromText(text).Length),
    };

    private static async Task<(HttpStatusCode Status, CodeReply? Reply)> AskAsync(CodeServerApp app, CodeQuestion question, string? user = null,
        string? origin = null)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, CodeServerEndpoint.Path) { Content = JsonContent.Create(question, null, EqJson.Options) };
        if (user is not null) request.Headers.Add("X-User", user);
        if (origin is not null) request.Headers.Add("Origin", origin);
        using var response = await app.Client.SendAsync(request);
        return (response.StatusCode, response.StatusCode == HttpStatusCode.OK
            ? await response.Content.ReadFromJsonAsync<CodeReply>(EqJson.Options) : null);
    }

    [Fact]
    public async Task AnAppThatServesNone_HasNoEndpoint()
    {
        await using var without = await CodeServerApp.StartAsync(null);
        await using var with = await CodeServerApp.ServingAsync(_ => new HoveringProvider());

        without.Routes.Should().NotContain(CodeServerEndpoint.Path);
        with.Routes.Should().ContainSingle(route => route == CodeServerEndpoint.Path);
        var (status, _) = await AskAsync(without, Hovering("a"));
        CodeReply.OfStatus((int)status)!.Kind.Should().Be(CodeReplyKind.Refused, "a page is told once, and asks no more");
    }

    [Fact]
    public async Task ARule_SaysWho_OrTheAppDoesNotStart()
    {
        await FluentActions.Awaiting(() => CodeServerApp.StartAsync(code => code.Serve("pad", _ => new HoveringProvider(), _ => { })))
            .Should().ThrowAsync<ArgumentException>().WithMessage("*'pad'*no one may ask*");
        await FluentActions.Awaiting(() => CodeServerApp.StartAsync(code =>
                code.Serve("pad", _ => new HoveringProvider(), rule => rule.AllowAnonymous().RequireAuthorization())))
            .Should().ThrowAsync<ArgumentException>().WithMessage("*'pad'*choose one*");
        await FluentActions.Awaiting(() => CodeServerApp.StartAsync(code => code
                .Serve("pad", _ => new HoveringProvider(), rule => rule.AllowAnonymous())
                .Serve("pad", _ => new HoveringProvider(), rule => rule.RequireAuthorization())))
            .Should().ThrowAsync<ArgumentException>().WithMessage("*'pad' already*");
    }

    [Fact]
    public async Task TheRule_IsDecidedAtEachQuestion()
    {
        await using var app = await CodeServerApp.StartAsync(code => code
            .Serve("mine", _ => new HoveringProvider(), rule => rule.RequireAuthorization())
            .Serve("shapes", _ => new HoveringProvider(), rule => rule.Authorize(editor => editor.Path == "Shapes.cs")));

        (await AskAsync(app, Hovering("a", name: "mine"), user: "ana")).Status.Should().Be(HttpStatusCode.OK);
        (await AskAsync(app, Hovering("a", name: "mine"))).Status.Should().Be(HttpStatusCode.Forbidden, "she signed out");
        (await AskAsync(app, Hovering("a", name: "shapes"))).Status.Should().Be(HttpStatusCode.Forbidden);
        (await AskAsync(app, Hovering("a", name: "shapes") with { Path = "Shapes.cs" })).Status.Should().Be(HttpStatusCode.OK);
        app.Editors.Count.Should().Be(2, "nothing is kept for a question that was refused");
    }

    [Fact]
    public async Task AnEditor_IsWhoseOpenedIt()
    {
        await using var app = await CodeServerApp.StartAsync(code => code.Serve("pad", _ => new HoveringProvider(), rule => rule.RequireAuthorization()));
        await AskAsync(app, Hovering("the text of ana"), user: "ana");
        // What a page says of a text the server has: its number, and nothing else.
        var known = Hovering("") with { Text = new CodeTextAsked(1, 1, null, 1, 15) };

        var (_, hers) = await AskAsync(app, known, user: "ana");
        var (_, theirs) = await AskAsync(app, known, user: "rui");

        hers!.Hover!.Text.Should().Be("the text of ana");
        theirs.Should().BeEquivalentTo(new CodeReply(CodeReplyKind.Lost), "it is an editor of theirs, with no text in it");
    }

    [Fact]
    public async Task AnotherSitesRequest_IsRefused()
    {
        await using var app = await CodeServerApp.ServingAsync(_ => new HoveringProvider());

        (await AskAsync(app, Hovering("a"), origin: "https://elsewhere.example")).Status.Should().Be(HttpStatusCode.Forbidden);
        (await AskAsync(app, Hovering("a"), origin: app.Client.BaseAddress!.GetLeftPart(UriPartial.Authority))).Status.Should().Be(HttpStatusCode.OK);
    }

    [Theory]
    [InlineData("""{"served":"pad"}""", "text/plain", HttpStatusCode.UnsupportedMediaType)]
    [InlineData("""{"served":""", "application/json", HttpStatusCode.BadRequest)]
    [InlineData("null", "application/json", HttpStatusCode.BadRequest)]
    [InlineData("""{"served":"pad","path":"","editor":"short","ask":"hover"}""", "application/json", HttpStatusCode.BadRequest)]
    [InlineData("""{"served":"pad","path":"","ask":"hover"}""", "application/json", HttpStatusCode.BadRequest)]
    [InlineData("""{"served":"pad","editor":"01234567-89ab-cdef-0123-456789abcdef","ask":"hover"}""", "application/json", HttpStatusCode.BadRequest)]
    public async Task WhatIsNoQuestion_IsRefused(string body, string type, HttpStatusCode expected)
    {
        await using var app = await CodeServerApp.ServingAsync(_ => new HoveringProvider());

        using var response = await app.Client.PostAsync(CodeServerEndpoint.Path, new StringContent(body, Encoding.UTF8, type));

        response.StatusCode.Should().Be(expected);
        app.Editors.Count.Should().Be(0);
    }

    [Fact]
    public async Task ABodyPastWhatItsTextMayTake_IsNotRead()
    {
        await using var app = await CodeServerApp.ServingAsync(_ => new HoveringProvider(), null, ("MaxDocumentLength", "1000"));

        using var stated = await app.Client.PostAsync(CodeServerEndpoint.Path, new StringContent(new string(' ', 20_000), Encoding.UTF8, "application/json"));
        using var chunked = new HttpRequestMessage(HttpMethod.Post, CodeServerEndpoint.Path)
        {
            Content = new StringContent(new string(' ', 20_000), Encoding.UTF8, "application/json"),
            Headers = { TransferEncodingChunked = true },
        };
        using var unstated = await app.Client.SendAsync(chunked);

        stated.StatusCode.Should().Be(HttpStatusCode.RequestEntityTooLarge);
        unstated.StatusCode.Should().Be(HttpStatusCode.RequestEntityTooLarge);
        // The longest text there may be, in the characters that take the most.
        (await AskAsync(app, Hovering(new string('漢', 1000)))).Status.Should().Be(HttpStatusCode.OK);
        (await AskAsync(app, Hovering(new string('a', 1001)))).Status.Should().Be(HttpStatusCode.RequestEntityTooLarge);
    }

    [Fact]
    public async Task ALongText_IsReadWhereTheAppsOwnBodiesAreShort()
    {
        await using var app = await CodeServerApp.StartAsync(code => code
            .Serve("pad", _ => new HoveringProvider(), rule => rule.AllowAnonymous())
            .ConfigureEndpoints(endpoint => endpoint.WithMetadata(new RequestSizeLimitAttribute(1000))));

        (await AskAsync(app, Hovering(new string('a', 100_000)))).Status.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public void ATextTheQuestionsAreToldFrom_IsKept_HoweverManyCameAfter()
    {
        var kept = new KeptCodeEditor(new CodeEditorKey(null, "pad", "", Editor));
        kept.TextOf(new CodeTextAsked(1, 0, new CodeLinesChange(0, 1, ["a"]), 1, 1), out _);

        for (var revision = 2; revision < 4 * ServedCode.Kept; revision++)
            kept.TextOf(new CodeTextAsked(revision, 1, new CodeLinesChange(0, 1, ["ab"]), 1, 2), out _)!.Text.Should()
                .Be("ab", "a page whose keys leave their questions goes on telling from the one that was answered");
    }

    [Fact]
    public async Task APlaceOutsideTheText_IsThePlaceNearestIt()
    {
        await using var app = await CodeServerApp.ServingAsync(_ => new HoveringProvider());

        var (_, reply) = await AskAsync(app, Hovering("one\ntwo") with { Position = new CodePosition(int.MaxValue, -4) });

        reply!.Hover!.Text.Should().Be("two");
    }

    [Theory]
    [InlineData(0, 2, 3, 3)]
    [InlineData(-1, 1, 3, 3)]
    [InlineData(5, 1, 3, 3)]
    [InlineData(0, int.MaxValue, 3, 3)]
    [InlineData(0, 1, 7, 3)]
    [InlineData(0, 1, 1, 9)]
    public async Task AChangeThatIsNoneOfTheText_IsATextLost(int from, int removed, int lines, int length)
    {
        await using var app = await CodeServerApp.ServingAsync(_ => new HoveringProvider());
        var question = Hovering("") with { Text = new CodeTextAsked(1, 0, new CodeLinesChange(from, removed, ["abc"]), lines, length) };

        (await AskAsync(app, question)).Reply.Should().BeEquivalentTo(new CodeReply(CodeReplyKind.Lost));
    }

    [Fact]
    public async Task OneEditorMore_LetsGoOfTheOneThatRestedLongest()
    {
        var time = new FakeTimeProvider();
        var made = new List<NamesProvider>();
        await using var app = await CodeServerApp.ServingAsync(_ =>
        {
            var provider = new NamesProvider("Save");
            made.Add(provider);
            return provider;
        }, time, ("MaxEditors", "2"));
        CodeQuestion Of(int editor) => new("pad", "", new Guid(editor, 0, 1, new byte[8]), CodeAsk.Opening);

        await AskAsync(app, Of(1));
        time.Advance(TimeSpan.FromSeconds(1));
        await AskAsync(app, Of(2));
        time.Advance(TimeSpan.FromSeconds(1));
        await AskAsync(app, Of(1));
        time.Advance(TimeSpan.FromSeconds(1));
        await AskAsync(app, Of(3));

        app.Editors.Count.Should().Be(2);
        SpinWait.SpinUntil(() => made[1].IsDisposed, TimeSpan.FromMinutes(1)).Should().BeTrue("the second rested longest");
        made[0].IsDisposed.Should().BeFalse();
        await AskAsync(app, Of(1));
        made.Should().HaveCount(3, "the first is the one it was");
    }

    [Fact]
    public async Task AnEditorAtRest_IsLetGoOf_AndOneAnsweringIsNot()
    {
        var time = new FakeTimeProvider();
        var answer = new TaskCompletionSource();
        var asked = new TaskCompletionSource();
        var made = new List<NamesProvider>();
        await using var app = await CodeServerApp.ServingAsync(_ =>
        {
            var provider = new NamesProvider("Save")
            {
                Waits = _ =>
                {
                    asked.TrySetResult();
                    return answer.Task;
                },
            };
            made.Add(provider);
            return provider;
        }, time, ("IdleTimeout", "00:05:00"), ("QuestionTimeout", "01:00:00"));
        await AskAsync(app, new CodeQuestion("pad", "", new Guid("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"), CodeAsk.Opening));
        var working = AskAsync(app, new CodeQuestion("pad", "", new Guid("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb"), CodeAsk.Completion));
        await asked.Task.WaitAsync(TimeSpan.FromMinutes(1));

        time.Advance(TimeSpan.FromMinutes(4));
        app.Editors.Count.Should().Be(2);
        time.Advance(TimeSpan.FromMinutes(2));
        SpinWait.SpinUntil(() => made[0].IsDisposed, TimeSpan.FromMinutes(1)).Should().BeTrue();
        app.Editors.Count.Should().Be(1, "the other is answering a question");
        made[1].IsDisposed.Should().BeFalse();

        answer.SetResult();
        (await working).Status.Should().Be(HttpStatusCode.OK);
        time.Advance(TimeSpan.FromMinutes(5));
        SpinWait.SpinUntil(() => made[1].IsDisposed, TimeSpan.FromMinutes(1)).Should().BeTrue("it rested from its answer on");
        app.Editors.Count.Should().Be(0);
    }

    [Fact]
    public async Task AnAppThatStops_DisposesWhatItServed()
    {
        var provider = new NamesProvider("Save");
        await using (var app = await CodeServerApp.ServingAsync(_ => provider))
            await AskAsync(app, new CodeQuestion("pad", "", Editor, CodeAsk.Opening));

        provider.IsDisposed.Should().BeTrue();
    }

    [Fact]
    public async Task AProviderThatTakesTooLong_IsToldToStop()
    {
        var time = new FakeTimeProvider();
        var asked = new TaskCompletionSource();
        await using var app = await CodeServerApp.ServingAsync(_ => new NamesProvider("Save")
        {
            Waits = async cancellation =>
            {
                asked.SetResult();
                await Task.Delay(Timeout.InfiniteTimeSpan, cancellation);
            },
        }, time, ("QuestionTimeout", "00:00:10"));

        var answer = AskAsync(app, new CodeQuestion("pad", "", Editor, CodeAsk.Completion));
        await asked.Task.WaitAsync(TimeSpan.FromMinutes(1));
        time.Advance(TimeSpan.FromSeconds(10));

        (await answer.WaitAsync(TimeSpan.FromMinutes(1))).Status.Should().Be(HttpStatusCode.GatewayTimeout);
    }

    [Fact]
    public async Task PastTheQuestionsAnsweredAtOnce_TheNewestIsAnsweredFirst()
    {
        var gates = Enumerable.Range(0, 4).Select(_ => new TaskCompletionSource()).ToArray();
        var order = new List<string>();
        var asked = new SemaphoreSlim(0);
        await using var app = await CodeServerApp.ServingAsync(editor => new NamesProvider("Save")
        {
            Waits = _ =>
            {
                lock (order) order.Add(editor.Path);
                asked.Release();
                return gates[int.Parse(editor.Path)].Task;
            },
        }, null, ("MaxConcurrentQuestions", "1"), ("MaxEditors", "2"));
        Task<(HttpStatusCode Status, CodeReply? Reply)> Ask(int n) =>
            AskAsync(app, new CodeQuestion("pad", $"{n}", new Guid(n, 0, 1, new byte[8]), CodeAsk.Completion));

        var first = Ask(0);
        (await asked.WaitAsync(TimeSpan.FromMinutes(1))).Should().BeTrue();
        // Two wait, as many as there are editors, and one more sends the oldest of them back.
        var second = Ask(1);
        await WaitingAsync(app, 1);
        var third = Ask(2);
        await WaitingAsync(app, 2);
        var fourth = Ask(3);
        (await second.WaitAsync(TimeSpan.FromMinutes(1))).Status.Should().Be(HttpStatusCode.ServiceUnavailable);
        foreach (var gate in gates) gate.SetResult();

        await Task.WhenAll(first, third, fourth).WaitAsync(TimeSpan.FromMinutes(1));
        lock (order) order.Should().Equal("0", "3", "2");
    }

    [Fact]
    public async Task AnAnswerABrowserReadsSlowly_KeepsNobodyWaiting()
    {
        // Longer than what the server and the connection hold of an answer that is not read.
        var says = new string('a', 32 * 1024 * 1024);
        await using var app = await CodeServerApp.ServingAsync(editor => new HoveringProvider { Says = editor.Path == "slow" ? says : null }, null,
            ("MaxConcurrentQuestions", "1"));
        using var slow = new TcpClient { ReceiveBufferSize = 4096 };
        await slow.ConnectAsync(IPAddress.Loopback, app.Client.BaseAddress!.Port);
        var body = JsonSerializer.SerializeToUtf8Bytes(Hovering("a") with { Path = "slow" }, EqJson.Options);
        await slow.GetStream().WriteAsync(Encoding.ASCII.GetBytes(
            $"POST {CodeServerEndpoint.Path} HTTP/1.1\r\nHost: localhost\r\nContent-Type: application/json\r\nContent-Length: {body.Length}\r\n\r\n"));
        await slow.GetStream().WriteAsync(body);
        // Answered, and not refused, whose few bytes nobody has to read: the rest of the answer stays where it is.
        var starts = new byte["HTTP/1.1 200".Length];
        await slow.GetStream().ReadExactlyAsync(starts).AsTask().WaitAsync(TimeSpan.FromMinutes(1));
        Encoding.ASCII.GetString(starts).Should().Be("HTTP/1.1 200");

        var (status, _) = await AskAsync(app, Hovering("b", Guid.NewGuid())).WaitAsync(TimeSpan.FromMinutes(1));

        status.Should().Be(HttpStatusCode.OK, "the only turn there is ended with the answer, and not with its reading");
    }

    private static async Task WaitingAsync(CodeServerApp app, int count)
    {
        var deadline = DateTime.UtcNow.AddMinutes(1);
        while (app.Endpoint.Waiting != count)
        {
            DateTime.UtcNow.Should().BeBefore(deadline, "a question waits for its turn");
            await Task.Delay(5);
        }
    }

    [Fact]
    public async Task WhileTheServerDrawsAPage_ItsEditorIsAnsweredNothing_AndAsksNothing()
    {
        var opened = 0;
        await using var app = await CodeServerApp.ServingAsync(_ =>
        {
            opened++;
            return new HoveringProvider();
        });
        var code = app.Absent.Open("pad");
        var document = CodeDocument.FromText("Count");

        (await code.CompleteAsync(document, default, new CodeCompletionContext(CodeCompletionTrigger.Invoked, CodeLanguages.CSharp), default))
            .Items.Should().BeEmpty();
        (await code.HoverAsync(document, default, default)).Should().BeNull();
        (await code.SignatureHelpAsync(document, default, new CodeSignatureContext(CodeSignatureTrigger.Invoked), default)).Should().BeNull();
        (await code.DefinitionsAsync(document, default, CodeDefinitionKind.Definition, default)).Should().BeEmpty();
        (await code.ReferencesAsync(document, default, default)).Should().BeEmpty();
        (await code.SymbolsAsync(document, default)).Should().BeEmpty();
        (await code.FoldsAsync(document, default)).Should().BeEmpty();

        opened.Should().Be(0);
        app.Editors.Count.Should().Be(0);
    }

    [Fact]
    public async Task WhatAnswersNothing_IsTheAppsMistake()
    {
        await using var app = await CodeServerApp.ServingAsync(_ => new object());

        (await AskAsync(app, new CodeQuestion("pad", "", Editor, CodeAsk.Opening))).Status.Should().Be(HttpStatusCode.InternalServerError);
    }

    [Theory]
    [InlineData("MaxEditors", "0")]
    [InlineData("IdleTimeout", "00:00:00")]
    [InlineData("MaxDocumentLength", "0")]
    [InlineData("MaxDocumentLength", "2000000000")]
    [InlineData("MaxItems", "0")]
    [InlineData("QuestionTimeout", "-00:00:01")]
    [InlineData("MaxConcurrentQuestions", "0")]
    public async Task ALimitItCannotRunWith_StopsTheApp(string setting, string value) =>
        (await FluentActions.Awaiting(() => CodeServerApp.ServingAsync(_ => new HoveringProvider(), null, (setting, value)))
            .Should().ThrowAsync<OptionsValidationException>()).Which.Message.Should().Contain($"Eq:CodeServer:{setting} is");

    [Fact]
    public async Task WhatTheAppConfigures_IsTheLimit()
    {
        await using var app = await CodeServerApp.StartAsync(code => code
            .Serve("pad", _ => new HoveringProvider(), rule => rule.AllowAnonymous())
            .Configure(limits => limits.MaxDocumentLength = 3), null, ("MaxDocumentLength", "100"));

        (await AskAsync(app, Hovering("abcd"))).Status.Should().Be(HttpStatusCode.RequestEntityTooLarge);
    }
}
