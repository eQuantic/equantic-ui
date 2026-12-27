using System.Text.Json;
using eQuantic.UI.Tests;
using FluentAssertions;

namespace eQuantic.UI.Design.Tests;

/// <summary>
/// <c>eqdesign</c>, the stdio host the VS Code extension starts (#2587): a real process, one request per line in and
/// one response per line out, and nothing else on stdout. It carries lines to the engine and owns <c>shutdown</c>.
/// </summary>
public sealed class TheStdioHostAnswersTests
{
    [Fact]
    public void TheHost_AnswersEachLine_AndShutdownEndsIt()
    {
        var host = Path.Combine(AppContext.BaseDirectory, "eqdesign.dll");
        File.Exists(host).Should().BeTrue($"the host project's output lands beside the tests, at {host}");

        var (exitCode, output, error) = ChildProcess.Run("dotnet", [host], TimeSpan.FromMinutes(2), input:
            """
            {"id":1,"method":"theme"}
            {"id":2,"method":"levitate"}
            {"id":3,"method":"shutdown"}

            """);

        exitCode.Should().Be(0, error);
        var lines = output.Split('\n', StringSplitOptions.RemoveEmptyEntries);
        lines.Should().HaveCount(3, "one response per request, and nothing else on stdout");

        var responses = lines.Select(line => JsonDocument.Parse(line).RootElement).ToArray();
        responses.Select(r => r.GetProperty("id").GetInt32()).Should().Equal(1, 2, 3);
        responses[0].GetProperty("result").GetString().Should().NotBeNullOrEmpty("the theme the preview hands the page");
        responses[1].GetProperty("error").GetString().Should().Contain("levitate");
        responses[2].GetProperty("result").GetString().Should().Be("bye");
    }
}
