using System.Collections.Concurrent;
using System.Reflection;
using System.Runtime.Loader;
using System.Text.Json;
using System.Text.RegularExpressions;
using eQuantic.UI.Primitives;
using eQuantic.UI.Server.Rendering;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.TestHost;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace eQuantic.UI.Server.Tests;

/// <summary>
/// What a base of another project loads crosses with the page (#2958). The assembly of the app says what the app's own types
/// declare, and what the library's do is in the file the app's build wrote beside its bundle
/// (<c>_equantic/hydration.json</c>): the document and a client navigation send both, each value once. Two assemblies are
/// compiled here, as two projects of a solution are, with the entries the SDK's generator writes into the app's.
/// </summary>
public class WhatALibrarysBaseCarriesTests
{
    /// <summary>A project no generator of the SDK's runs in: a base that loads, and a component that does.</summary>
    private const string Library = """
        using System;
        using System.Threading;
        using System.Threading.Tasks;
        using eQuantic.UI.Primitives;

        namespace Common;

        public abstract class Loading : StatelessComponent, IServerPrefetch
        {
            private string _data = "none";
            protected string Data => _data;
            public long At { get; private set; }

            [ServerOnly]
            public Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken)
            {
                _data = "LOADED";
                At = 9007199254740993;
                return Task.CompletedTask;
            }
        }

        public sealed class Clock : Loading
        {
            public override VisualNode Build(ComponentContext context) => new Text("clock " + Data, TypeRole.BodyM);
        }
        """;

    /// <summary>The app, with what the SDK's generator writes of it: the mark, and the members its own types declare.</summary>
    private const string App = """
        using eQuantic.UI.Primitives;

        [assembly: System.Reflection.AssemblyMetadata("eQuantic.HydrationManifest", "written")]
        [assembly: HydratedMember("App.RowPage", "App.RowPage", "_own", HydratedMemberKind.Field)]
        [assembly: HydratedMember("App.SeenPage", "Common.Loading", "At", HydratedMemberKind.Property)]

        namespace App;

        [Page("/row")]
        public sealed class RowPage : Common.Loading
        {
            private readonly int _own = 7;
            public override VisualNode Build(ComponentContext context)
            {
                var column = new Column();
                column.Add(new Text(Data + At + _own, TypeRole.BodyM));
                column.Add(new Common.Clock());
                return column;
            }
        }

        [Page("/seen")]
        public sealed class SeenPage : Common.Loading
        {
            public override VisualNode Build(ComponentContext context) => new Text("" + At, TypeRole.BodyM);
        }
        """;

    /// <summary>The file, as eqc writes it for the two components over <c>Loading</c>.</summary>
    private static string Bundle(params string[] members)
    {
        var loading = members.ToDictionary(member => member.Split(' ')[0], member => new { kind = member.Split(' ')[1] });
        return JsonSerializer.Serialize(new
        {
            components = new Dictionary<string, object>
            {
                ["App:App.RowPage"] = new Dictionary<string, object> { ["Common.Loading"] = loading },
                ["Common:Common.Clock"] = new Dictionary<string, object> { ["Common.Loading"] = loading },
            },
        });
    }

    private static readonly string[] OfLoading = ["At Property", "_data Field"];

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task TheMembersOfTheLibrarysBase_CrossBesideTheAppsOwn(bool navigating)
    {
        await using var site = await Site.Start(Bundle(OfLoading));

        var state = await site.StateOf("/row", navigating);

        var page = state.GetProperty("App.RowPage#0");
        Members(page).Should().Equal("_data: LOADED", "_own: 7", "at: 9007199254740993");
        var clock = state.EnumerateObject().Should().ContainSingle(entry => entry.Name.Contains("Common.Clock", StringComparison.Ordinal)).Subject;
        Members(clock.Value).Should().Equal("_data: LOADED", "at: 9007199254740993");
        site.Warnings.Should().BeEmpty();
    }

    /// <summary>An app deployed without its bundle, or with another build's: what the assembly says still crosses, and the log
    /// names what does not, once for a component however often it is served: the base of one the assembly half describes, and
    /// one of the library itself, which nothing describes.</summary>
    [Fact]
    public async Task WithNoFile_TheLogNamesWhatIsLost_Once()
    {
        await using var site = await Site.Start(bundle: null);

        Members((await site.StateOf("/row")).GetProperty("App.RowPage#0")).Should().Equal("_own: 7");
        await site.StateOf("/row");

        site.Warnings.Should().ContainSingle(said => said.Contains("App.RowPage", StringComparison.Ordinal))
            .Which.Should().Contain("Common.Loading").And.Contain(BundleHydration.Path);
        site.Warnings.Should().ContainSingle(said => said.Contains("Common.Clock", StringComparison.Ordinal))
            .Which.Should().Contain("carries no state").And.Contain(BundleHydration.Path);
    }

    /// <summary>A save under hot reload writes the file again, and the next document sends what it says now. Caught halfway, it
    /// says what it did before the save.</summary>
    [Fact]
    public async Task AFileTheBuildWritesAgain_IsReadAgain()
    {
        await using var site = await Site.Start(Bundle("_data Field"));
        Members((await site.StateOf("/row")).GetProperty("App.RowPage#0")).Should().Equal("_data: LOADED", "_own: 7");

        site.Write(Bundle(OfLoading)[..40]);
        Members((await site.StateOf("/row")).GetProperty("App.RowPage#0")).Should().Equal("_data: LOADED", "_own: 7");

        site.Write(Bundle(OfLoading));
        Members((await site.StateOf("/row")).GetProperty("App.RowPage#0")).Should().Equal("_data: LOADED", "_own: 7", "at: 9007199254740993");
        site.Warnings.Should().BeEmpty();
    }

    /// <summary>A file of another build, which names a member the base no longer has: the member is left out, and named.</summary>
    [Fact]
    public async Task AMemberTheBaseNoLongerHas_IsLeftOut_AndNamed()
    {
        await using var site = await Site.Start(Bundle([.. OfLoading, "_gone Field"]));

        Members((await site.StateOf("/row")).GetProperty("App.RowPage#0")).Should().Equal("_data: LOADED", "_own: 7", "at: 9007199254740993");

        site.Warnings.Should().Contain(said => said.Contains("App.RowPage", StringComparison.Ordinal) && said.Contains("_gone", StringComparison.Ordinal));
    }

    /// <summary>A library's property that both the app's assembly and the file name, as one that holds a server value is: the file
    /// says the whole of it, the store it crosses as included, so it crosses once, as the file says.</summary>
    [Fact]
    public async Task AMemberBothSay_CrossesOnce_AsTheFileSaysIt()
    {
        await using var site = await Site.Start("""{"components":{"App:App.SeenPage":{"Common.Loading":{"At":{"kind":"BackingField"}}}}}""");

        Members((await site.StateOf("/seen")).GetProperty("App.SeenPage#0")).Should().Equal("$at: 9007199254740993");
    }

    /// <summary>What the bundle says of a type is read once for each reading of the file, and a type its own assembly says whole
    /// is never asked of it.</summary>
    [Fact]
    public void AComponentItsAssemblySaysWhole_IsNotAskedOfTheBundle()
    {
        HydrationContract.For(typeof(HydrationNamesTests.NamesPage), BundleHydration.None)!.Values.Should().HaveCount(3);

        BundleHydration.None.Contracts.Keys.Should().NotContain(typeof(HydrationNamesTests.NamesPage));
    }

    /// <summary>What an entry carries, by name.</summary>
    private static IReadOnlyList<string> Members(JsonElement entry) =>
        entry.EnumerateObject().Select(member => $"{member.Name}: {member.Value}").Order(StringComparer.Ordinal).ToList();

    /// <summary>The two assemblies, loaded once: a type is an identity the server caches by.</summary>
    private static readonly Lazy<Assembly> Compiled = new(() =>
    {
        var references = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
            .Split(Path.PathSeparator)
            .Where(path => path.EndsWith(".dll", StringComparison.OrdinalIgnoreCase))
            .Select(TestReferences.Of)
            .ToList();
        var context = new AssemblyLoadContext("app over a library");
        var library = Of("Common", Library, references);
        Load(library);
        return Load(Of("App", App, [.. references, library.ToMetadataReference()]));

        Assembly Load(CSharpCompilation compilation)
        {
            using var image = new MemoryStream();
            compilation.Emit(image).Diagnostics.Where(said => said.Severity == DiagnosticSeverity.Error).Should().BeEmpty();
            image.Position = 0;
            return context.LoadFromStream(image);
        }

        static CSharpCompilation Of(string name, string code, IEnumerable<MetadataReference> references) => CSharpCompilation.Create(
            name, [CSharpSyntaxTree.ParseText(code)], references,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable));
    });

    /// <summary>The app, served from a web root of its own, which holds the bundle's file.</summary>
    private sealed class Site : IAsyncDisposable, ILoggerProvider, ILogger
    {
        private readonly ConcurrentQueue<string> _warnings = new();
        private readonly string _webRoot = Directory.CreateTempSubdirectory("eq-library-base-").FullName;
        private WebApplication? _app;

        /// <summary>What the server warned of about what crosses.</summary>
        public IReadOnlyList<string> Warnings => [.. _warnings.Where(said => said.Contains("[SSR Hydration]", StringComparison.Ordinal))];

        public static async Task<Site> Start(string? bundle)
        {
            var site = new Site();
            var builder = WebApplication.CreateBuilder(new WebApplicationOptions { WebRootPath = site._webRoot });
            builder.WebHost.UseTestServer();
            builder.Logging.AddProvider(site);
            builder.Services.AddUI(options => options.ScanAssembly(Compiled.Value));
            site._app = builder.Build();
            site._app.MapUI();
            await site._app.StartAsync();
            if (bundle is not null) site.Write(bundle);
            return site;
        }

        /// <summary>Writes the file as eqc does, with a time of its own, so a server that read the last one sees a new file.</summary>
        public void Write(string bundle)
        {
            var path = Path.Combine(_webRoot, BundleHydration.Path);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            var stamp = File.Exists(path) ? File.GetLastWriteTimeUtc(path).AddSeconds(2) : DateTime.UtcNow;
            File.WriteAllText(path, bundle);
            File.SetLastWriteTimeUtc(path, stamp);
        }

        /// <summary>The state a page's document carries, or a client navigation to it.</summary>
        public async Task<JsonElement> StateOf(string path, bool navigating = false)
        {
            using var client = _app!.GetTestClient();
            using var request = new HttpRequestMessage(HttpMethod.Get, path);
            if (navigating) request.Headers.Add("X-EQ-Navigate", "1");
            using var response = await client.SendAsync(request);
            var said = await response.EnsureSuccessStatusCode().Content.ReadAsStringAsync();
            if (navigating) return JsonDocument.Parse(said).RootElement.GetProperty("state").Clone();
            var payload = Regex.Match(said, @"window\.__INITIAL_STATE__\s*=\s*(\{.*?\});", RegexOptions.Singleline);
            payload.Success.Should().BeTrue("a page with a component that loads carries its state in the document");
            return JsonDocument.Parse(payload.Groups[1].Value).RootElement.Clone();
        }

        public ILogger CreateLogger(string categoryName) => this;

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => logLevel >= LogLevel.Warning;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            if (IsEnabled(logLevel)) _warnings.Enqueue(formatter(state, exception));
        }

        public void Dispose()
        {
        }

        public async ValueTask DisposeAsync()
        {
            await _app!.StopAsync();
            await _app.DisposeAsync();
            Directory.Delete(_webRoot, recursive: true);
        }
    }
}
