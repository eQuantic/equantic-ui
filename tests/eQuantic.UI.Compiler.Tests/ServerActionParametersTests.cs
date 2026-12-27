using System.Linq;
using eQuantic.UI.Compiler;
using Xunit;

namespace eQuantic.UI.Compiler.Tests;

/// <summary>
/// What an action's stub takes and what it sends. A <c>CancellationToken</c> is the request's, which the server hands
/// the action itself, so the caller's stays in the browser, where it ends the request: sent, it was refused by the
/// server, and every call of an action that took one answered 500 (#3013). A parameter with a C# default keeps it:
/// written without one, a call that left it out posted null, which the server refused or took for the caller's own.
/// </summary>
public class ServerActionParametersTests
{
    private static string Stub(string action, string mark = "[ServerAction]")
    {
        var source = $$"""
            using System;
            using System.Threading;
            using System.Threading.Tasks;
            using eQuantic.UI.Primitives;
            using static Quotas;
            using Stop = System.Threading.CancellationToken;

            public enum Order { Name, HighestPrice }

            public static class Limits { public const int Most = 50; }

            [ServerOnly]
            public static class Quotas { public const int Least = 5; public const Order First = Order.HighestPrice; }

            [Page("/search")]
            public sealed partial class Search : StatefulComponent
            {
                private const int Size = 20;

                {{mark}}
                public {{action}}

                public override VisualNode Build(ComponentContext context) => new Text("r");
            }
            """;
        var search = new ComponentCompiler().CompileSource(source, "Search.cs").Single(r => r.ComponentName == "Search");
        Assert.True(search.Success, string.Join("; ", search.Errors.Select(e => e.Message)));
        var lines = search.TypeScript!.Split('\n').Select(line => line.Trim()).ToArray();
        var at = System.Array.FindIndex(lines, line => line.StartsWith("async run("));
        var stub = $"{lines[at]} {lines[at + 1]}";
        // A default the SDK's helpers write is of no use to a module that never imports them.
        if (stub.Contains("$eq$")) Assert.Contains(lines, line => line.StartsWith("import ") && line.Contains("$eq$"));
        return stub;
    }

    [Theory]
    [InlineData("Task Run(string word, CancellationToken cancellationToken) => Task.CompletedTask;",
        "async run(word: string, cancellationToken: CancellationToken) {",
        "invoke('Search/Run', [word], { cancellationTokens: [cancellationToken] })")]
    [InlineData("Task Run(CancellationToken stop) => Task.CompletedTask;",
        "async run(stop: CancellationToken) {", "invoke('Search/Run', [], { cancellationTokens: [stop] })")]
    [InlineData("Task Run(CancellationToken stop, string word) => Task.CompletedTask;",
        "async run(stop: CancellationToken, word: string) {", "invoke('Search/Run', [word], { cancellationTokens: [stop] })")]
    [InlineData("Task Run(string word, CancellationToken? stop = null) => Task.CompletedTask;",
        "async run(word: string, stop: CancellationToken | null = null) {", "invoke('Search/Run', [word], { cancellationTokens: [stop] })")]
    [InlineData("Task Run(System.Threading.CancellationToken stop = default, CancellationToken @new = default) => Task.CompletedTask;",
        "async run(stop: CancellationToken = $eq$cancellation$none, new$: CancellationToken = $eq$cancellation$none) {",
        "invoke('Search/Run', [], { cancellationTokens: [stop, new$] })")]
    [InlineData("Task Run(string word, in CancellationToken stop) => Task.CompletedTask;",
        "async run(word: string, stop: CancellationToken) {", "invoke('Search/Run', [word], { cancellationTokens: [stop] })")]
    [InlineData("Task Run(CancellationToken stop, string word, params string[] tags) => Task.CompletedTask;",
        "async run(stop: CancellationToken, word: string, ",
        "invoke('Search/Run', [word, tags], { cancellationTokens: [stop] })")]
    [InlineData("Task Run(string word, Stop stop) => Task.CompletedTask;", "async run(word: string, stop: Stop) {",
        "invoke('Search/Run', [word], { cancellationTokens: [stop] })")]
    public void AToken_StaysInTheBrowser_AndEndsTheRequest(string action, string signature, string invoke)
    {
        var stub = Stub(action);

        Assert.Contains(signature, stub);
        Assert.Contains(invoke, stub);
    }

    [Fact]
    public void AToken_StandsBesideTheTimeoutTheActionStates()
    {
        var stub = Stub("Task Run(string word, CancellationToken stop = default) => Task.CompletedTask;", "[ServerAction(TimeoutSeconds = 120)]");

        Assert.Contains("invoke('Search/Run', [word], { timeoutMs: 120000, cancellationTokens: [stop] })", stub);
    }

    [Theory]
    [InlineData("int page = 1", "page: number = 1")]
    [InlineData("string? sort = \"name\"", "sort: string | null = 'name'")]
    [InlineData("string? sort = null", "sort: string | null = null")]
    [InlineData("Order order = Order.HighestPrice", "= 'highestPrice'")]
    [InlineData("long since = 5", "since: bigint = 5n")]
    [InlineData("decimal least = 1.50m", "= $eq$num$dec(")]
    [InlineData("int page", "async run(page: number) {")]
    [InlineData("string quote = \"it's\"", "= 'it\\'s'")]
    [InlineData("int most = Limits.Most", "most: number = 50")]
    [InlineData("int size = Size", "size: number = Search.size")]
    [InlineData("int least = Least", "least: number = 5")]
    [InlineData("int least = Quotas.Least", "least: number = 5")]
    [InlineData("Order first = First", "= 'highestPrice'")]
    [InlineData("System.Guid id = default", "= '00000000-0000-0000-0000-000000000000'")]
    [InlineData("System.DateTime since = default", "= $eq$")]
    [InlineData("System.TimeSpan every = default", "= $eq$")]
    public void AParametersDefault_IsWhatACallThatLeavesItOutSends(string parameter, string written)
    {
        var stub = Stub($"Task Run({parameter}) => Task.CompletedTask;");

        Assert.Contains(written, stub);
        Assert.Contains($"invoke('Search/Run', [{parameter.Split(' ')[1]}])", stub);
    }

    /// <summary>C# reads a partial method's defaults off its definition, and none the half with the body states.</summary>
    [Theory]
    [InlineData("int page = 1", "int page", "page: number = 1")]
    [InlineData("string? sort = \"name\"", "string? sort", "sort: string | null = 'name'")]
    [InlineData("int page", "int page", "async run(page: number) {")]
    public void APartialActionsDefault_IsItsDefinitions(string defined, string implemented, string written)
    {
        var stub = Stub($"partial Task Run({defined}); public partial Task Run({implemented}) => Task.CompletedTask;");

        Assert.Contains(written, stub);
        Assert.Contains($"invoke('Search/Run', [{implemented.Split(' ')[1]}])", stub);
    }
}
