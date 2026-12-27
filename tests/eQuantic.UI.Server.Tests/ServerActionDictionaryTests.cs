using eQuantic.UI.Primitives;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Xunit;

namespace eQuantic.UI.Server.Tests;

/// <summary>
/// A dictionary crosses a Server Action both ways in the order it enumerates (#437). The request is the
/// one the browser's runtime writes for these arguments, pinned in a file that the runtime's own spec
/// (<c>dictionary.spec.ts</c>) writes the same bytes against, so the two halves are held to one text.
/// </summary>
public class ServerActionDictionaryTests
{
    private const string Fixture = "src/eQuantic.UI.Runtime/src/utils/__fixtures__/action-arguments.json";

    public sealed class OrderActions : StatelessComponent
    {
        [ServerAction]
        public Task<string> Echo(Dictionary<int, string> scores, IDictionary<string, int> codes) =>
            Task.FromResult($"{string.Join(",", scores.Keys)} | {string.Join(",", codes.Keys)}");

        [ServerAction]
        public Task<Dictionary<int, string>> Scores() =>
            Task.FromResult(new Dictionary<int, string> { [3] = "c", [1] = "a" });

        public override VisualNode Build(ComponentContext context) => new Column(gap: 0);
    }

    [Fact]
    public async Task TheArgumentsTheBrowserWrites_ArriveInTheOrderTheBrowserHeldThem()
    {
        var (status, body) = await Invoke("Echo", File.ReadAllText(Path.Combine(RepoRoot.Find(), Fixture)));

        status.Should().Be(StatusCodes.Status200OK, body);
        body.Should().Be("""{"success":true,"result":"3,1 | b,10,9"}""");
    }

    [Fact]
    public async Task ADictionaryAnswered_IsWrittenAsItsPairs_InTheOrderItEnumerates()
    {
        var (status, body) = await Invoke("Scores", """{"actionId":"eQuantic.UI.Server.Tests.ServerActionDictionaryTests+OrderActions/Scores","arguments":[]}""");

        status.Should().Be(StatusCodes.Status200OK, body);
        body.Should().Be("""{"success":true,"result":[[3,"c"],[1,"a"]]}""");
    }

    private static Task<(int Status, string Body)> Invoke(string method, string request) =>
        ServerActionCall.InvokeAsync(typeof(OrderActions), method, request);
}
