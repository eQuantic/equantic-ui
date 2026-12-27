using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace eQuantic.UI.Design.Tests;

/// <summary>
/// The engine inside a server's own process (#2587): an ASP.NET Core app composes it with <c>AddDesignEngine()</c>,
/// answers the protocol on an endpoint of its own, and a native frame is still drawn by a child process. The test
/// goes through the real pipeline, model binding and JSON on both sides, as a server's client would.
/// </summary>
public sealed class AServerHostsTheEngineTests : IDisposable
{
    private readonly ProbeProject _probe = new();

    public void Dispose() => _probe.Dispose();

    [Fact]
    public async Task AServer_AnswersInitializeAndRenderNative_WithAFrameAChildProcessDrew()
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        // The server's workspace is the one directory its callers may name: they are not the machine's user.
        builder.Services.AddDesignEngine(options =>
        {
            options.Roots.Add(_probe.Directory);
            options.FrameDeadline = Sessions.Patience;
        });
        await using var app = builder.Build();

        // One engine per project: a server that edits several holds one for each.
        var engine = app.Services.GetRequiredService<DesignEngine>();
        app.MapPost("/design", (DesignRequest request) => engine.Handle(request));
        await app.StartAsync();
        using var client = app.GetTestClient();

        var elsewhere = await Answer(client, new DesignRequest(9, "initialize", new DesignParams { ProjectDir = "/" }));
        elsewhere.GetProperty("error").GetString().Should().Contain("outside the directories",
            "a caller of the server names no directory outside its workspace");

        var initialized = await Answer(client, _probe.Initialize(1));
        initialized.GetProperty("id").GetInt32().Should().Be(1);
        initialized.GetProperty("error").ValueKind.Should().Be(JsonValueKind.Null, initialized.ToString());
        initialized.GetProperty("result").GetProperty("assemblyName").GetString().Should().Be("Probe");

        var request = new DesignRequest(2, "renderNative", new DesignParams
        {
            Path = _probe.Page, Text = ProbeProject.Source, Width = 320, Height = 240, Density = "comfortable",
        });
        var frame = (await Answer(client, request)).GetProperty("result");

        frame.GetProperty("success").GetBoolean().Should().BeTrue(frame.ToString());
        var png = Convert.FromBase64String(frame.GetProperty("png").GetString()!);
        png.Take(8).Should().Equal(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A });
        frame.GetProperty("nodes").GetArrayLength().Should().BeGreaterThan(0,
            "the frame's hit map came back from the child process, through the server");
    }

    private static async Task<JsonElement> Answer(HttpClient client, DesignRequest request)
    {
        using var response = await client.PostAsJsonAsync("/design", request);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }
}
