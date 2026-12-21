using System.Diagnostics;
using System.Text.Json;
using FluentAssertions;

namespace eQuantic.UI.Design.Tests;

/// <summary>
/// <c>eqdesign</c>, the stdio host the VS Code extension starts (#2587): a real process, one request per line in and
/// one response per line out, and nothing else on stdout. It carries lines to the engine and owns <c>shutdown</c>.
/// </summary>
public sealed class TheStdioHostAnswersTests
{
    [Fact]
    public async Task TheHost_AnswersEachLine_AndShutdownEndsIt()
    {
        var host = Path.Combine(AppContext.BaseDirectory, "eqdesign.dll");
        File.Exists(host).Should().BeTrue($"the host project's output lands beside the tests, at {host}");

        var info = new ProcessStartInfo("dotnet")
        {
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true,
        };
        info.ArgumentList.Add(host);
        using var process = Process.Start(info)!;
        var output = process.StandardOutput.ReadToEndAsync();
        var error = process.StandardError.ReadToEndAsync();

        await process.StandardInput.WriteLineAsync("""{"id":1,"method":"theme"}""");
        await process.StandardInput.WriteLineAsync("""{"id":2,"method":"levitate"}""");
        await process.StandardInput.WriteLineAsync("""{"id":3,"method":"shutdown"}""");
        await process.StandardInput.FlushAsync();

        using var deadline = new CancellationTokenSource(TimeSpan.FromMinutes(2));
        try
        {
            await process.WaitForExitAsync(deadline.Token);
        }
        catch (OperationCanceledException)
        {
            process.Kill(entireProcessTree: true);
            throw new TimeoutException($"eqdesign did not exit after shutdown. stderr: {await error}");
        }

        process.ExitCode.Should().Be(0, await error);
        var lines = (await output).Split('\n', StringSplitOptions.RemoveEmptyEntries);
        lines.Should().HaveCount(3, "one response per request, and nothing else on stdout");

        var responses = lines.Select(line => JsonDocument.Parse(line).RootElement).ToArray();
        responses.Select(r => r.GetProperty("id").GetInt32()).Should().Equal(1, 2, 3);
        responses[0].GetProperty("result").GetString().Should().NotBeNullOrEmpty("the theme the preview hands the page");
        responses[1].GetProperty("error").GetString().Should().Contain("levitate");
        responses[2].GetProperty("result").GetString().Should().Be("bye");
    }
}
