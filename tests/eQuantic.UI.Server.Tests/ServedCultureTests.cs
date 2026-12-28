using System.Globalization;
using System.Net;
using System.Text;
using System.Text.Json;
using eQuantic.UI.Primitives;
using eQuantic.UI.Server.Authorization;
using FluentAssertions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace eQuantic.UI.Server.Tests;

/// <summary>
/// A server formats a culture as .NET ships it, whatever account it runs under (#2398). Each case asks in the culture of
/// the account the tests run under, the one culture Windows gives its own regional settings, with ASP.NET's options as an
/// app writes them. On Linux and macOS an account has none, and the cases hold that nothing changed there.
/// </summary>
public class ServedCultureTests
{
    /// <summary>The account's own culture, or American English where the account names none.</summary>
    private static readonly string Account = CultureInfo.CurrentCulture.Name is { Length: > 0 } name ? name : "en-US";

    private const string Body = """{"actionId":"eQuantic.UI.Server.Tests.ServedCultureTests+Formats/Read","arguments":[]}""";

    public sealed class Formats : StatelessComponent
    {
        [ServerAction]
        public Task<string> Read() => Task.FromResult(Written(CultureInfo.CurrentCulture));

        public override VisualNode Build(ComponentContext context) => new Column(gap: 0);
    }

    /// <summary>Text the account's settings write another way than .NET's own data: a number's own digits, the words of a
    /// morning, and a long date.</summary>
    private static string Written(CultureInfo culture)
    {
        var morning = new DateTime(2026, 12, 28, 9, 5, 0);
        return $"{1234.5m.ToString("N", culture)}|{morning.ToString("tt", culture)}|{culture.DateTimeFormat.LongDatePattern}";
    }

    private sealed class AlwaysAllowed : IServerActionAuthorizationService
    {
        public Task<ServerActionAuthorizationResult> AuthorizeAsync(HttpContext context, ServerActionDescriptor descriptor) =>
            Task.FromResult(ServerActionAuthorizationResult.Success());
    }

    private static async Task<WebApplication> Start(Action<RequestLocalizationOptions> localization, bool accountFormats = false)
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            WebRootPath = Directory.CreateTempSubdirectory("eq-served-culture-").FullName,
        });
        builder.WebHost.UseTestServer();
        builder.Services.AddUI(options =>
        {
            options.ScanAssembly(typeof(ServedCultureTests).Assembly);
            options.ServerRendering = false;
            if (accountFormats) options.ServerAccountFormats = true;
        });
        builder.Services.AddSingleton<IServerActionAuthorizationService, AlwaysAllowed>();
        var app = builder.Build();
        app.UseRequestLocalization(localization);
        app.MapUI();
        await app.StartAsync();
        return app;
    }

    /// <summary>The overload the template writes, which reads no option registered with the services.</summary>
    private static void AsAnAppWritesIt(RequestLocalizationOptions options) =>
        options.AddSupportedCultures(Account).AddSupportedUICultures(Account);

    private static async Task<(string? Url, bool Written)> Page(WebApplication app)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/");
        request.Headers.Add("Accept-Language", Account);
        var html = await (await app.GetTestClient().SendAsync(request)).Content.ReadAsStringAsync();
        const string slot = "window.__EQ_CULTURE__ = ";
        var from = html.IndexOf(slot, StringComparison.Ordinal) + slot.Length;
        var reader = new Utf8JsonReader(Encoding.UTF8.GetBytes(html[from..]));
        using var data = JsonDocument.ParseValue(ref reader);
        data.RootElement.GetProperty("formatName").GetString().Should().Be(Account);
        return (ShellSheet.CultureDataUrl(html), data.RootElement.TryGetProperty("format", out _));
    }

    private static async Task<string> Action(WebApplication app)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post,
            $"/api/_equantic/actions?culture={Account}&ui-culture={Account}")
        {
            Content = new StringContent(Body, Encoding.UTF8, "application/json"),
        };
        var response = await app.GetTestClient().SendAsync(request);
        var text = await response.Content.ReadAsStringAsync();
        response.StatusCode.Should().Be(HttpStatusCode.OK, text);
        return JsonDocument.Parse(text).RootElement.GetProperty("result").GetString()!;
    }

    [Fact]
    public async Task APageInTheAccountsCulture_LinksThatCulturesFile()
    {
        await using var app = await Start(AsAnAppWritesIt);

        var (url, written) = await Page(app);

        url.Should().StartWith($"/_equantic/shell/culture.{Account}.");
        written.Should().BeFalse("the file every page in the culture shares holds the data");
    }

    [Fact]
    public async Task AServerAction_FormatsAsDotNetShipsTheCulture()
    {
        await using var app = await Start(AsAnAppWritesIt);

        (await Action(app)).Should().Be(Written(CultureInfo.GetCultureInfo(Account)));
    }

    /// <summary>An app that states its formats on a culture it built the plain way, which took the account's settings
    /// too, keeps every one of them: one the browser reads, and one only the server does.</summary>
    [Theory]
    [InlineData("the currency's symbol")]
    [InlineData("what is not a number")]
    [InlineData("a day's name")]
    [InlineData("the year two digits turn at")]
    public async Task ACultureTheAppChanged_StaysAsTheAppWroteIt(string what)
    {
        var own = new CultureInfo(Account);
        if (what == "the currency's symbol") own.NumberFormat.CurrencySymbol = "XX";
        else if (what == "what is not a number") own.NumberFormat.NaNSymbol = "none";
        else if (what == "the year two digits turn at") own.DateTimeFormat.Calendar.TwoDigitYearMax -= 20;
        else own.DateTimeFormat.DayNames = ["D0", "D1", "D2", "D3", "D4", "D5", "D6"];
        await using var app = await Start(options =>
        {
            options.SupportedCultures = [own];
            options.SupportedUICultures = [own];
        });

        ServedCulture.Of(own).Should().BeSameAs(own);
        (await Action(app)).Should().Be(Written(own));
    }

    /// <summary>The app that sets its formats in its server's regional settings asks for them.</summary>
    [Fact]
    public async Task AnAppThatAsksForTheAccountsFormats_GetsThem()
    {
        await using var app = await Start(AsAnAppWritesIt, accountFormats: true);
        var account = new CultureInfo(Account);

        (await Action(app)).Should().Be(Written(account));
        var differs = Web.CultureFormatBridge.SerializeJson(account)
            != Web.CultureFormatBridge.SerializeJson(CultureInfo.GetCultureInfo(Account));
        (await Page(app)).Written.Should().Be(differs, "a culture that is not .NET's own travels in the document");
        using var switched = JsonDocument.Parse(await app.GetTestClient().GetStringAsync($"/_equantic/culture/{Account}.json"));
        switched.RootElement.GetProperty("format").GetRawText().Should().Be(Web.CultureFormatBridge.SerializeJson(account),
            "a page switched to the culture reads as one loaded in it");
    }

    /// <summary>A sort order asked for by the culture's name is the app's, and .NET ships it: Chinese by its strokes puts
    /// one before three, which its default order, by their sound, does not.</summary>
    [Fact]
    public void ACultureWithASortOrderOfItsOwn_KeepsIt()
    {
        var asked = new CultureInfo("zh-CN_stroke");

        var served = ServedCulture.Of(asked);

        asked.Name.Should().Be("zh-CN", "the name alone does not say the order");
        served.UseUserOverride.Should().BeFalse();
        served.CompareInfo.Should().Be(asked.CompareInfo);
        served.CompareInfo.Compare("\u4e09", "\u4e00").Should().Be(asked.CompareInfo.Compare("\u4e09", "\u4e00"));
    }

    [Fact]
    public void OnlyACultureThatTookTheAccountsSettings_IsServedAsAnother()
    {
        var shipped = CultureInfo.GetCultureInfo(Account);
        var copy = (CultureInfo)shipped.Clone();

        ServedCulture.Of(shipped).Should().BeSameAs(shipped);
        ServedCulture.Of(copy).Should().BeSameAs(copy);
        ServedCulture.Of(CultureInfo.InvariantCulture).Should().BeSameAs(CultureInfo.InvariantCulture);
        ServedCulture.Of(new CultureInfo(Account)).Should().BeSameAs(shipped);
    }

    /// <summary>Every endpoint the SDK maps runs in the served culture, the packages' included: one mapped without it would
    /// format as the account does, and only there. Asked in production: what development adds answers the tools.</summary>
    [Fact]
    public async Task EveryEndpointOfTheSdk_RunsInTheServedCulture()
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = "Production" });
        builder.WebHost.UseTestServer();
        builder.Services.AddUI(options => options
            .ScanAssembly(typeof(ServedCultureTests).Assembly)
            .UseServerEvents(_ => { })
            .UseUploads(uploads => uploads.Accept(new UploadPolicy("models", [new FileFilter("Models", "stl")], 10))));
        await using var app = builder.Build();
        app.MapUI();
        await app.StartAsync();

        var endpoints = ((IEndpointRouteBuilder)app).DataSources.SelectMany(source => source.Endpoints)
            .OfType<RouteEndpoint>().ToArray();

        foreach (var kind in new[] { "/add-ui-twice", "/api/_equantic/actions", "/api/_equantic/uploads", "/_equantic/events" })
            endpoints.Should().Contain(endpoint => endpoint.RoutePattern.RawText!.StartsWith(kind, StringComparison.Ordinal),
                "the pages', the actions', the uploads' and the events' are all asked");
        endpoints.Where(endpoint => endpoint.Metadata.GetMetadata<ServedCulture.Marker>() is null)
            .Select(endpoint => endpoint.RoutePattern.RawText).Should().BeEmpty();
    }
}
