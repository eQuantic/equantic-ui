using System.Net;
using System.Runtime.Loader;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using eQuantic.UI.Compiler.Tests.ReferencedProjects;
using eQuantic.UI.Conformance.Tests.Infrastructure;
using eQuantic.UI.Server;
using FluentAssertions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Logging;
using Xunit;

namespace eQuantic.UI.Conformance.Tests.Held;

/// <summary>
/// An app whose pages hold values as an <c>object</c> (<see cref="HeldRows"/>), built whole as the SDK builds one and served from the
/// web root its build wrote: eqc says in it which types each page builds, and the server writes those and no other (#3165).
/// </summary>
public sealed class HeldApp : IAsyncLifetime
{
    private Solution? _solution;
    private Built? _built;
    private WebApplication? _app;

    /// <summary>Everything the server logged.</summary>
    internal List<string> Logged { get; } = [];

    public async Task InitializeAsync()
    {
        if (!JsExecutor.IsAvailable) return;
        var bun = JsExecutor.RequireBun();
        _solution = new Solution().App("App", files:
        [
            ("Model/Types.cs", Head + HeldRows.Types),
            ("Model/Vault.cs", Head + HeldPages.Vault),
            ("Pages/Pages.cs", Head + string.Join("\n\n", HeldRows.Pages.Select(page => HeldPages.Of(page.Key, page.Value)))),
            ("Pages/Others.cs", Head + HeldPages.Others),
        ]).WithTheSdk("App");
        _built = _solution.Build(bun: bun);
        _built.Failed.Should().BeFalse($"the app builds and bundles:\n{_built.Errors}");
        WriteTheRuntimesShim(_solution.Root);

        var app = new AssemblyLoadContext("HeldApp").LoadFromStream(new MemoryStream(File.ReadAllBytes(_solution.AssemblyOf("App"))));
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { WebRootPath = Path.GetDirectoryName(_built.OutputDirectory) });
        builder.WebHost.UseTestServer();
        builder.Logging.AddProvider(new Lines(Logged));
        builder.Services.AddUI(options => options.ScanAssembly(app));
        _app = builder.Build();
        _app.MapUI();
        await _app.StartAsync();
    }

    /// <summary>What a page writes on each side, a line for each text it draws: in .NET, in the browser on a load, and in the browser when a
    /// link leads to it.</summary>
    internal async Task<(string[] Server, string[] Loaded, string[] Navigated)> DrawnAsync(string page)
    {
        var (html, loaded, navigated) = await ServedAsync(page);
        var server = Regex.Matches(html, ">([a-zA-Z]+\\.[a-zA-Z0-9]+=[^<]*)<").Select(line => WebUtility.HtmlDecode(line.Groups[1].Value)).ToArray();
        var drawn = Drawn(page, $$"""
            for (const payload of [{{loaded}}, {{navigated}}]) {
              globalThis.__INITIAL_STATE__ = payload;
              show(new {{page}}());
            }
            """);
        return (server, drawn[0], drawn[1]);
    }

    /// <summary>The document of a page, the state it carries, and the state a client's navigation to it is answered with.</summary>
    internal async Task<(string Html, string Loaded, string Navigated)> ServedAsync(string page)
    {
        var client = _app!.GetTestClient();
        var html = await client.GetStringAsync("/" + page.ToLowerInvariant());
        var state = Regex.Match(html, @"window\.__INITIAL_STATE__\s*=\s*(\{.*?\});", RegexOptions.Singleline);
        state.Success.Should().BeTrue("a page whose state crosses carries it in the document");

        using var request = new HttpRequestMessage(HttpMethod.Get, "/" + page.ToLowerInvariant());
        request.Headers.Add("X-EQ-Navigate", "1");
        var answer = await client.SendAsync(request);
        answer.StatusCode.Should().Be(HttpStatusCode.OK);
        using var navigation = JsonDocument.Parse(await answer.Content.ReadAsStringAsync());
        return (html, state.Groups[1].Value, navigation.RootElement.GetProperty("state").GetRawText());
    }

    /// <summary>The bytes the server answers a page's action with, called as the browser calls it.</summary>
    internal async Task<(HttpStatusCode Status, string Body)> AnsweredAsync(string page, string action)
    {
        using var request = new StringContent($$"""{"actionId":"App.{{page}}/{{action}}","arguments":[]}""", Encoding.UTF8, "application/json");
        var answer = await _app!.GetTestClient().PostAsync("/api/_equantic/actions", request);
        return (answer.StatusCode, await answer.Content.ReadAsStringAsync());
    }

    /// <summary>What a page writes once <paramref name="handler"/> has run in it, whose one request is answered <paramref name="answer"/>.</summary>
    internal string[] DrawnAfter(string page, string handler, string answer) => Drawn(page, $$"""
        globalThis.fetch = async () => new Response({{JsonSerializer.Serialize(answer)}}, { headers: { 'content-type': 'application/json' } });
        const page = new {{page}}();
        await page.{{handler}}();
        show(page);
        """).Single();

    private string[][] Drawn(string page, string steps)
    {
        var driver = Path.Combine(_solution!.Root, $"draw-{Guid.NewGuid():N}.mjs");
        File.WriteAllText(driver, $$"""
            import { {{page}} } from '{{new Uri(_built!.ModulePath(page)).AbsoluteUri}}';
            globalThis.window = globalThis;
            globalThis.location = new URL('https://app.test/{{page.ToLowerInvariant()}}');
            const draw = (node, into) => {
              if (!node) return into;
              if (node.tag === '#text') into.push(node.textContent);
              for (const child of node.children ?? []) draw(child, into);
              return into;
            };
            const show = (built) => console.log('=' + JSON.stringify(draw(built.render(), [])));
            {{steps}}
            """);
        var (code, stdout, stderr) = JsExecutor.RunProcess(JsExecutor.RequireBun(), ["run", driver], 60_000);
        code.Should().Be(0, $"the page's module runs:\n{stderr}\n{stdout}\n{_built.Module(page)}");
        return stdout.Split('\n').Where(line => line.StartsWith('=')).Select(line => JsonSerializer.Deserialize<string[]>(line.TrimEnd('\r')[1..])!).ToArray();
    }

    /// <summary>The runtime a module imports by its bare name, resolved the way a page's import map does.</summary>
    private static void WriteTheRuntimesShim(string root)
    {
        var shim = Path.Combine(root, "node_modules", "@equantic", "runtime");
        Directory.CreateDirectory(shim);
        File.WriteAllText(Path.Combine(shim, "package.json"), """{ "name": "@equantic/runtime", "type": "module", "main": "index.js" }""");
        File.WriteAllText(Path.Combine(shim, "index.js"), $"export * from '{ConformanceRunner.RuntimeJsUrl()}';\n");
    }

    public async Task DisposeAsync()
    {
        if (_app is not null) await _app.DisposeAsync();
        _solution?.Dispose();
    }

    private const string Head =
        """
        using System;
        using System.Collections.Generic;
        using System.Linq;
        using System.Text.Json.Nodes;
        using System.Threading;
        using System.Threading.Tasks;
        using eQuantic.UI.Primitives;

        namespace App;


        """;

    private sealed class Lines(List<string> lines) : ILoggerProvider, ILogger
    {
        public ILogger CreateLogger(string categoryName) => this;

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => logLevel >= LogLevel.Warning;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            lock (lines) lines.Add($"{formatter(state, exception)} {exception}");
        }

        public void Dispose()
        {
        }
    }
}
