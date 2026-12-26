using BenchBoard.Harness.Parity;

namespace BenchBoard.Harness.Tests.Parity;

/// <summary>
/// The check against pages whose server takes its time (#2732). It took 250 ms without a change for the end of a gesture,
/// and nothing changes while a call is in flight: a form answered later than that was read without its confirmation, and
/// the run failed as if the frameworks behaved differently.
/// </summary>
public sealed class AStepIsReadAfterItsAnswerTests(TestPages pages) : IClassFixture<TestPages>
{
    [Theory]
    [InlineData("late.http")]
    [InlineData("late.circuit")]
    public async Task AnAnswerHeldLongerThanTheStillness_IsWaitedFor(string late)
    {
        var result = await pages.CheckAsync(limits: null, "prompt.http", late);

        Assert.Empty(result.Failures);
        Assert.Empty(result.Differences);
        Assert.Empty(result.Refusals);
        Assert.True(result.Passed);
        var steps = result.Frameworks[late].ToDictionary(step => step.Step, step => step.Head);
        Assert.Contains("confirmation=" + HeldAnswer.Text, steps["form: submit"]);
        Assert.Equal(["confirmation=" + HeldAnswer.Text], steps["form: next page"]);
    }

    [Theory]
    [InlineData("silent.http", "POST https://silent.http.localhost:")]
    [InlineData("silent.circuit", "a call over wss://silent.circuit.localhost:")]
    public async Task ACallThatIsNeverAnswered_FailsItsStepByName_AndIsNoDifference(string silent, string call)
    {
        var result = await pages.CheckAsync(new ParityLimits { Answer = TimeSpan.FromSeconds(2) }, "prompt.http", silent, "prompt.circuit");

        var failure = Assert.Single(result.Failures);
        Assert.StartsWith($"{silent} at 'form: submit': {call}", failure);
        Assert.Matches(@" had no answer after 2\.\d seconds$", failure);
        Assert.Empty(result.Differences);
        Assert.False(result.Passed);
        Assert.Equal(["form: loaded"], result.Frameworks[silent].Select(step => step.Step));
    }

    /// <summary>The page works, and what its socket would have brought is not there to compare.</summary>
    [Fact]
    public async Task AHandshakeThatIsNeverAnswered_FailsTheFirstStepByName()
    {
        var result = await pages.CheckAsync(new ParityLimits { Answer = TimeSpan.FromSeconds(2) }, "prompt.http", "unheard.http");

        Assert.Matches(@"^unheard\.http at 'form: loaded': GET wss://unheard\.http\.localhost:\d+/socket had no answer after 2\.\d seconds$",
            Assert.Single(result.Failures));
        Assert.Empty(result.Differences);
        Assert.Empty(result.Refusals);
        Assert.False(result.Passed);
    }

    /// <summary>Time runs out on the click before any step is read, and the call is still what went wrong.</summary>
    [Fact]
    public async Task ACallThatKeepsThePageFromStarting_IsNamed()
    {
        var result = await pages.CheckAsync(new ParityLimits { FirstClick = TimeSpan.FromSeconds(5) }, "prompt.http", "unloaded.http");

        var failure = Assert.Single(result.Failures);
        Assert.StartsWith("unloaded.http at 'form: the first working click': ", failure);
        Assert.Matches(@" The page was still waiting for GET https://unloaded\.http\.localhost:\d+/silent\.js, after \d+\.\d seconds\.$", failure);
        Assert.Empty(result.Differences);
    }

    /// <summary>The check goes on to the next framework, and what the browsers said is kept: the run ends with its result.</summary>
    [Fact]
    public async Task ACircuitTheHarnessCannotRead_IsAFailure_AndTheOthersAreStillDriven()
    {
        var result = await pages.CheckAsync(limits: null, "prompt.http", "foreign.http", "prompt.circuit");

        Assert.StartsWith("foreign.http at 'form: the page's circuit': The page talks over wss://foreign.http.localhost:", Assert.Single(result.Failures));
        Assert.Empty(result.Differences);
        Assert.Equal(["prompt.http", "foreign.http", "prompt.circuit"], result.Browser.Keys);
        Assert.Equal(3, result.Frameworks["prompt.circuit"].Count);
    }

    [Fact]
    public async Task WhatTheBrowserSaid_IsInTheResult_UnderTheStepItWasSaidIn()
    {
        var result = await pages.CheckAsync(limits: null, "prompt.http", "refused.http");

        Assert.StartsWith("refused.http differs from prompt.http at 'form: submit'", result.Differences[0]);
        // The form's call and the link's, each under its own step.
        Assert.Equal([("form: submit", 413, null), ("form: next page", 413, null)],
            result.Browser["refused.http"].FailedRequests.Select(call => (call.Step, call.Status, call.Error)));
        Assert.All(result.Browser["refused.http"].FailedRequests,
            call => Assert.StartsWith("POST https://refused.http.localhost:", call.Request));
        Assert.Contains(result.Browser["refused.http"].Console,
            line => line is { Step: "form: submit", Type: "error", Text: "the server refused the form" });
        Assert.Empty(result.Browser["prompt.http"].FailedRequests);
        // Both calls are one request, refused alike, so the run is told of it once.
        Assert.Matches(@"^refused\.http at 'form: submit': POST https://refused\.http\.localhost:\d+/answer was answered with 413$",
            Assert.Single(result.Refusals));
    }

    /// <summary>
    /// Every step of the two is the same, and one of them asks for what its server does not have (#2759): the benchmark's
    /// WebAssembly app did, on every page, and the run went on to measure it.
    /// </summary>
    [Theory]
    [InlineData("prompt.http", "lacking.http", @"^lacking\.http at 'form: the first working click': GET https://lacking\.http\.localhost:\d+/lacking\.css was answered with 404$")]
    [InlineData("lacking.http", "prompt.http", @"^lacking\.http at 'form: the first working click': GET https://lacking\.http\.localhost:\d+/lacking\.css was answered with 404$")]
    [InlineData("prompt.http", "dropping.http", @"^dropping\.http at 'form: [^']+': GET https://dropping\.http\.localhost:\d+/dropped\.css was refused: net::ERR_.+$")]
    [InlineData("prompt.http", "unjoined.http", @"^unjoined\.http at 'form: [^']+': GET wss://unjoined\.http\.localhost:\d+/socket was answered with 403$")]
    [InlineData("prompt.http", "unknown.http", @"^unknown\.http at 'form: [^']+': GET wss://unknown\.http\.localhost:\d+/socket was refused: .+$")]
    [InlineData("prompt.http", "unjoined-late.http", @"^unjoined-late\.http at 'form: [^']+': GET wss://unjoined-late\.http\.localhost:\d+/socket was answered with 403$")]
    public async Task ARequestThatIsRefused_FailsTheRun_ThoughTheFrameworksBehaveAlike(string first, string second, string refusal)
    {
        var result = await pages.CheckAsync(limits: null, first, second);

        Assert.Empty(result.Differences);
        Assert.Empty(result.Failures);
        Assert.Matches(refusal, Assert.Single(result.Refusals));
        Assert.False(result.Passed);
    }

    /// <summary>The step that could not be read and the refusal that kept it from being read are both told.</summary>
    [Fact]
    public async Task ARefusedScriptThatKeepsThePageFromStarting_IsNamedBesideTheStep()
    {
        var result = await pages.CheckAsync(new ParityLimits { FirstClick = TimeSpan.FromSeconds(5) }, "broken.http", "prompt.http");

        Assert.StartsWith("broken.http at 'form: the first working click': ", Assert.Single(result.Failures));
        Assert.Matches(@"^broken\.http at 'form: the first working click': GET https://broken\.http\.localhost:\d+/broken\.js was answered with 500$",
            Assert.Single(result.Refusals));
        Assert.Empty(result.Differences);
    }
}
