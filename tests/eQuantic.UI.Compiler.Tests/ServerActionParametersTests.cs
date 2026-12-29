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
        var search = Compile(action, mark);
        Assert.True(search.Success, string.Join("; ", search.Errors.Select(e => e.Message)));
        var lines = search.TypeScript!.Split('\n').Select(line => line.Trim()).ToArray();
        var at = System.Array.FindIndex(lines, line => line.StartsWith("async run("));
        var stub = $"{lines[at]} {lines[at + 1]}";
        // A default the SDK's helpers write is of no use to a module that never imports them.
        if (stub.Contains("$eq.")) Assert.Contains(lines, line => line.StartsWith("import ") && line.Contains("$eq"));
        return stub;
    }

    private static CompilationResult Compile(string action, string mark = "[ServerAction]")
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
        return new ComponentCompiler().CompileSource(source, "Search.cs").Single(r => r.ComponentName == "Search");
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
        "async run(stop: CancellationToken = $eq.cancellation.none, new$: CancellationToken = $eq.cancellation.none) {",
        "invoke('Search/Run', [], { cancellationTokens: [stop, new$] })")]
    [InlineData("Task Run(string word, in CancellationToken stop) => Task.CompletedTask;",
        "async run(word: string, stop: { v: CancellationToken }) {", "invoke('Search/Run', [word], { cancellationTokens: [stop.v] })")]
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
    [InlineData("decimal least = 1.50m", "= $eq.num.dec(")]
    [InlineData("int page", "async run(page: number) {")]
    [InlineData("string quote = \"it's\"", "= 'it\\'s'")]
    [InlineData("int most = Limits.Most", "most: number = 50")]
    [InlineData("int size = Size", "size: number = Search.size")]
    [InlineData("int least = Least", "least: number = 5")]
    [InlineData("int least = Quotas.Least", "least: number = 5")]
    [InlineData("Order first = First", "= 'highestPrice'")]
    [InlineData("System.Guid id = default", "= '00000000-0000-0000-0000-000000000000'")]
    [InlineData("System.DateTime since = default", "= $eq.")]
    [InlineData("System.TimeSpan every = default", "= $eq.")]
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

    /// <summary>What an action leaves in a parameter has no way back to the page: an answer carries its result alone
    /// (#3027). It built with no word, and the server refused every call of it.</summary>
    [Theory]
    [InlineData("Task<bool> Run(string word, out string label) { label = word; return Task.FromResult(true); }", "out string label")]
    [InlineData("Task<bool> Run(ref int count) { count++; return Task.FromResult(true); }", "ref int count")]
    [InlineData("bool Run(ref CancellationToken stop) { stop = default; return true; }", "ref CancellationToken stop")]
    [InlineData("partial bool Run(out int count); public partial bool Run(out int count) { count = 1; return true; }", "out int count")]
    public void AParameterThatGivesBack_IsRefusedWhereItIsWritten(string action, string parameter)
    {
        var search = Compile(action);

        Assert.False(search.Success);
        var error = Assert.Single(search.Errors);
        Assert.Equal("EQ2022", error.Code);
        Assert.Contains($"'Search.Run' is a [ServerAction] that takes '{parameter}'", error.Message);
        Assert.Contains("a record or a tuple", error.Message);
        Assert.Equal("Search.cs", error.SourcePath);
        // The parameter itself, in the half of a partial method that has the body.
        Assert.Equal(21, error.Line);
        Assert.Equal("    public ".Length + action.LastIndexOf(parameter, System.StringComparison.Ordinal) + 1, error.Column);
    }

    /// <summary>A result is a value too: the place it is kept in crosses no wire.</summary>
    [Theory]
    [InlineData("ref int Run() => ref _count; private int _count;", "ref int")]
    [InlineData("ref readonly int Run() => ref _count; private int _count;", "ref readonly int")]
    public void AResultByReference_IsRefusedWhereItIsWritten(string action, string answers)
    {
        var search = Compile(action);

        Assert.False(search.Success);
        var error = Assert.Single(search.Errors);
        Assert.Equal("EQ2022", error.Code);
        Assert.Contains($"'Search.Run' is a [ServerAction] that answers '{answers}'", error.Message);
        Assert.Equal((21, "    public ".Length + 1), (error.Line, error.Column));
    }

    /// <summary>The message names the parameter on one line, whatever is written around it.</summary>
    [Fact]
    public void AParameterWrittenOverLines_IsNamedOnOne()
    {
        var search = Compile("void Run([System.ComponentModel.Description(\"d\")] out\n // the count\n System.Collections.Generic.Dictionary<string,\n int> count) => count = [];");

        Assert.Contains("takes 'out System.Collections.Generic.Dictionary<string, int> count'.", Assert.Single(search.Errors).Message);
    }

    /// <summary>A component declared inside another has its own actions: the outer one was charged with them, and with what
    /// is wrong with them.</summary>
    [Theory]
    [InlineData("public Task<int> Theirs() => Task.FromResult(2);", true)]
    [InlineData("public void Theirs(out string label) => label = \"\";", false)]
    public void ANestedComponentsAction_IsItsOwn(string theirs, bool builds)
    {
        var results = new ComponentCompiler().CompileSource($$"""
            using System.Threading.Tasks;
            using eQuantic.UI.Primitives;

            [Page("/outer")]
            public sealed class Outer : StatefulComponent
            {
                [ServerAction]
                public Task<int> Mine() => Task.FromResult(1);

                public override VisualNode Build(ComponentContext context) => new Text("o");

                public sealed class Inner : StatefulComponent
                {
                    [ServerAction]
                    {{theirs}}

                    public override VisualNode Build(ComponentContext context) => new Text("i");
                }
            }
            """, "Outer.cs").ToList();

        var outer = results.Single(result => result.ComponentName == "Outer");
        Assert.True(outer.Success);
        Assert.DoesNotContain("/Theirs", outer.TypeScript);
        Assert.Contains("Outer/Mine", outer.TypeScript);
        var inner = results.Single(result => result.ComponentName == "Outer$Inner");
        if (builds) Assert.Contains("/Theirs", inner.TypeScript);
        else Assert.Contains("'Outer.Inner.Theirs' is a [ServerAction]", Assert.Single(inner.Errors).Message);
    }

    [Fact]
    public void EachParameterThatGivesBack_IsNamed()
    {
        var search = Compile("void Run(out int first, string word, ref int second) { first = 1; }");

        Assert.Equal(["out int first", "ref int second"], search.Errors.Where(error => error.Code == "EQ2022").Select(error => error.Message.Split('\'')[3]));
    }

    /// <summary>One that is only read gives nothing back, so its value is sent as any other. The stub holds a reference to it, as
    /// every other method does: a call through an interface does not say whose method it runs (#3279).</summary>
    [Theory]
    [InlineData("Task Run(in int count) => Task.CompletedTask;", "async run(count: { v: number }) {", "invoke('Search/Run', [count.v])")]
    [InlineData("Task Run(ref readonly int count) => Task.CompletedTask;", "async run(count: { v: number }) {", "invoke('Search/Run', [count.v])")]
    [InlineData("Task Run(string word, ref readonly CancellationToken stop) => Task.CompletedTask;",
        "async run(word: string, stop: { v: CancellationToken }) {", "invoke('Search/Run', [word], { cancellationTokens: [stop.v] })")]
    public void AParameterThatIsOnlyRead_SendsItsValue(string action, string signature, string invoke)
    {
        var stub = Stub(action);

        Assert.Contains(signature, stub);
        Assert.Contains(invoke, stub);
    }

    /// <summary>A method that never leaves the server is no call over the wire, and keeps every shape C# has.</summary>
    [Fact]
    public void AMethodThatStaysOnTheServer_KeepsItsReferences()
    {
        var search = Compile("bool Run(string word, out string label, ref int count) { label = word; return count++ > 0; }", "[ServerOnly]");

        Assert.True(search.Success, string.Join("; ", search.Errors.Select(e => e.Message)));
        Assert.DoesNotContain("run(", search.TypeScript);
    }
}
