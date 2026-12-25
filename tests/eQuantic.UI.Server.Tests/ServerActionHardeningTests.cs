using System.Text;
using eQuantic.UI.Primitives;
using eQuantic.UI.Server.Authorization;
using eQuantic.UI.Web;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace eQuantic.UI.Server.Tests;

/// <summary>
/// The smaller gaps the security review found at the Server Action endpoint (#1291), each one where the
/// endpoint behaves: what it answers, what it logs, and what it writes.
/// </summary>
public class ServerActionHardeningTests
{
    public record Note(string Text, UploadedFile? Attachment);

    /// <summary>A value of the app's own that carries fills, declared by a base of the closed set and by one kind.</summary>
    public record Panel(Gradient? Title = null, LinearGradient? Edge = null, ImagePattern? Tile = null);

    /// <summary>A model of the app's that holds a type style, which is how one reaches an action.</summary>
    public record Look(TypeStyle Style);

    public class Summary
    {
        public string Title { get; set; } = "";
    }

    public sealed class Detail : Summary
    {
        public string Secret { get; set; } = "";
    }

    public sealed class HardenedActions : StatelessComponent
    {
        public override VisualNode Build(ComponentContext context) => new Text(string.Empty);

        [ServerAction]
        public int Add(int a, int b) => a + b;

        [ServerAction]
        public string Keep(Note note) => note.Text;

        [ServerAction]
        public string Paint(Panel panel) => $"{panel.Title?.BrushKind} {panel.Edge?.Stops.Count}";

        [ServerAction]
        public float Grow(Look look) => look.Style.Size;

        [ServerAction]
        public Summary Read() => new Detail { Title = "open", Secret = "never sent" };
    }

    [Fact]
    public async Task ABodyThatIsNotJson_IsRefusedWith415_BeforeTheActionRuns()
    {
        var (status, body, _) = await Invoke("""{"actionId":"Add","arguments":[1,2]}""", contentType: "text/plain");

        status.Should().Be(StatusCodes.Status415UnsupportedMediaType);
        body.Should().NotContain("\"result\"");
    }

    [Fact]
    public async Task AnUnknownAction_IsNotEchoed_AndItsIdIsLoggedOnOneLine()
    {
        var (status, body, log) = await Invoke("""{"actionId":"Nowhere\r\nForged entry","arguments":[]}""");

        status.Should().Be(StatusCodes.Status404NotFound);
        body.Should().NotContain("Nowhere");
        log.Should().ContainSingle().Which.Message.Should().Contain("NowhereForged entry").And.NotContainAny("\r", "\n");
    }

    [Fact]
    public async Task MalformedArguments_AreTheCallersFault_400AndAWarning()
    {
        var (status, _, log) = await Invoke("""{"actionId":"Add","arguments":["one",2]}""");

        status.Should().Be(StatusCodes.Status400BadRequest);
        log.Should().NotContain(entry => entry.Level >= LogLevel.Error);
        log.Should().Contain(entry => entry.Level == LogLevel.Warning);
    }

    /// <summary>
    /// What a fill refuses is the caller's fault, whatever type the member that holds it declares (#2528): a kind the
    /// base does not have, a gradient with no stop, a tile with no size. Each answered 500 and logged an error.
    /// </summary>
    [Theory]
    [InlineData("title", """{"brushKind":"grid","cell":8,"color":{"light":{"r":0,"g":0,"b":0,"a":255}}}""")]
    [InlineData("title", """{"brushKind":"radial","stops":[]}""")]
    [InlineData("edge", """{"brushKind":"linear","stops":[]}""")]
    [InlineData("tile", """{"brushKind":"image","source":"/tile.png"}""")]
    public async Task AFillItsTypeRefuses_IsTheCallersFault_400AndAWarning(string member, string fill)
    {
        var (status, _, log) = await Invoke($$"""{"actionId":"Paint","arguments":[{"{{member}}":{{fill}}}]}""");

        status.Should().Be(StatusCodes.Status400BadRequest);
        log.Should().NotContain(entry => entry.Level >= LogLevel.Error);
        log.Should().Contain(entry => entry.Level == LogLevel.Warning);
    }

    [Fact]
    public async Task AFillDeclaredByABaseOrByItsKind_ReachesTheAction()
    {
        var gradient = System.Text.Json.JsonSerializer.Serialize<Brush>(
            Brush.Linear(GradientDirection.ToRight, new ColorToken(Color.Black), new ColorToken(Color.White)), Json.EqJson.Options);

        var (status, body, _) = await Invoke($$"""{"actionId":"Paint","arguments":[{"title":{{gradient}},"edge":{{gradient}}}]}""");

        status.Should().Be(StatusCodes.Status200OK);
        body.Should().Contain("Linear 2");
    }

    /// <summary>An argument its own type refuses is as malformed as text that is not JSON (#343): the scaling's factories, the
    /// number parser and the style's constructor refuse in exceptions of their own, which answered 500 and logged an error.</summary>
    [Theory]
    [InlineData("a negative growth", """{"kind":"linear","growth":-1,"ceiling":2,"table":[]}""")]
    [InlineData("a kind there is none of", """{"kind":"square"}""")]
    [InlineData("a growth that is not a number", """{"kind":"linear","growth":"much"}""")]
    [InlineData("a table that contradicts the size", """{"kind":"stops","table":[{"scale":1,"size":20,"lineHeight":24},{"scale":2,"size":30,"lineHeight":36}]}""")]
    public async Task ATypeStyleItsOwnTypeRefuses_IsTheCallersFault_400AndAWarning(string what, string scaling)
    {
        var (status, body, log) = await Invoke(
            $$"""{"actionId":"Grow","arguments":[{"style":{"size":17,"lineHeight":22,"weight":"regular","tracking":0,"scaling":{{scaling}} } }]}""");

        status.Should().Be(StatusCodes.Status400BadRequest, what);
        body.Should().NotContain("\"result\"");
        log.Should().NotContain(entry => entry.Level >= LogLevel.Error, what);
        log.Should().Contain(entry => entry.Level == LogLevel.Warning).Which.Message.Should().NotContainAny("\r", "\n");
    }

    [Fact]
    public async Task ATypeStyleItsTypeAccepts_ReachesTheAction()
    {
        var (status, body, _) = await Invoke(
            """{"actionId":"Grow","arguments":[{"style":{"size":17,"lineHeight":22,"weight":"regular","tracking":0,"scaling":{"kind":"linear","growth":1,"ceiling":2,"table":[]}}}]}""");

        status.Should().Be(StatusCodes.Status200OK);
        body.Should().Contain("17");
    }

    [Fact]
    public async Task AnUploadedFileInsideAValue_IsRefused_ForItWouldBeWhatTheCallerWrote()
    {
        var (status, body, _) = await Invoke(
            """{"actionId":"Keep","arguments":[{"text":"hi","attachment":{"id":"x","name":"a.exe","mimeType":"image/png","size":1,"policy":"avatars"}}]}""");

        status.Should().Be(StatusCodes.Status400BadRequest);
        body.Should().NotContain("hi");
    }

    [Fact]
    public async Task AValueWhoseFileIsNull_StillCrosses()
    {
        var (status, body, _) = await Invoke("""{"actionId":"Keep","arguments":[{"text":"hi","attachment":null}]}""");

        status.Should().Be(StatusCodes.Status200OK);
        body.Should().Contain("hi");
    }

    [Fact]
    public async Task ABodyPastTheConfiguredCap_IsRefused_WithNoContentLengthToRead()
    {
        var padding = new string(' ', 200);
        var (status, _, _) = await Invoke($$"""{"actionId":"Add","arguments":[1,2]}{{padding}}""", cap: 64);

        status.Should().Be(StatusCodes.Status413PayloadTooLarge);
    }

    [Fact]
    public async Task TheResult_IsWrittenAsTheTypeTheActionDeclares()
    {
        var (status, body, _) = await Invoke("""{"actionId":"Read","arguments":[]}""");

        status.Should().Be(StatusCodes.Status200OK);
        body.Should().Contain("open").And.NotContain("never sent");
    }

    private static async Task<(int Status, string Body, List<(LogLevel Level, string Message)> Log)> Invoke(
        string request, string contentType = "application/json", long cap = 1_048_576)
    {
        var registry = new ServerActionRegistry();
        foreach (var method in new[] { nameof(HardenedActions.Add), nameof(HardenedActions.Keep), nameof(HardenedActions.Paint), nameof(HardenedActions.Grow), nameof(HardenedActions.Read) })
        {
            var info = typeof(HardenedActions).GetMethod(method)!;
            registry.RegisterAction(method, new ServerActionDescriptor
            {
                ActionId = method,
                ComponentType = typeof(HardenedActions),
                Method = info,
                ParameterTypes = info.GetParameters().Select(parameter => parameter.ParameterType).ToArray(),
            });
        }
        var options = new UIOptions().ScanAssembly(typeof(ServerActionHardeningTests).Assembly);
        var log = new Recorder();
        var endpoint = new ServerActionsEndpoint(
            registry: registry,
            options: options,
            actions: new FixedOptions<ServerActionsOptions>(new ServerActionsOptions { MaxRequestBodySize = cap }),
            logger: log);

        var context = new DefaultHttpContext { RequestServices = new ServiceCollection().AddSingleton<IServerActionAuthorizationService>(new AlwaysAllowed()).BuildServiceProvider() };
        context.Request.Path = "/api/_equantic/actions";
        context.Request.Method = "POST";
        context.Request.ContentType = contentType;
        context.Request.Body = new MemoryStream(Encoding.UTF8.GetBytes(request));
        var response = new MemoryStream();
        context.Response.Body = response;

        await endpoint.HandleAsync(context);

        return (context.Response.StatusCode, Encoding.UTF8.GetString(response.ToArray()), log.Entries);
    }

    private sealed class AlwaysAllowed : IServerActionAuthorizationService
    {
        public Task<ServerActionAuthorizationResult> AuthorizeAsync(HttpContext context, ServerActionDescriptor descriptor) =>
            Task.FromResult(ServerActionAuthorizationResult.Success());
    }

    private sealed class Recorder : ILogger<ServerActionsEndpoint>
    {
        public List<(LogLevel Level, string Message)> Entries { get; } = [];

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => logLevel >= LogLevel.Information;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            if (IsEnabled(logLevel)) Entries.Add((logLevel, formatter(state, exception)));
        }
    }
}
