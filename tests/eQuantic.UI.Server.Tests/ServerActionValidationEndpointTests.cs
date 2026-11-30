using System.ComponentModel.DataAnnotations;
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
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace eQuantic.UI.Server.Tests;

/// <summary>
/// The Server Action endpoint refuses arguments that break their DataAnnotations before the action runs (#1984),
/// answering <c>400</c> with .NET's own validation problem, <c>HttpValidationProblemDetails</c>, its messages
/// written in the culture the page names. Driven through a real host and an HTTP client, the path a page's call
/// takes: the localization middleware, the endpoint, the deserialization and the walk.
/// </summary>
public class ServerActionValidationEndpointTests
{
    private const string Id = "eQuantic.UI.Server.Tests.ServerActionValidationEndpointTests+Clinic";

    /// <summary>The actions that ran, which a refused call never joins.</summary>
    private static readonly List<string> Ran = [];

    /// <summary>A message in the culture of the request, as a resx's designer class answers it: .NET ships its
    /// own DataAnnotations messages in English alone, so an app's culture reaches them through its resources.</summary>
    public static class Messages
    {
        public static string Required => CultureInfo.CurrentUICulture.Name == "pt-BR"
            ? "O campo {0} é obrigatório."
            : "The {0} field is required.";
    }

    public sealed class Patient
    {
        [Required(ErrorMessageResourceType = typeof(Messages), ErrorMessageResourceName = nameof(Messages.Required))]
        public string Name { get; set; } = "";

        [Range(0, 150)] public int Age { get; set; }
        public Address Address { get; set; } = new();
    }

    public sealed class Address
    {
        [RegularExpression("^[0-9]{8}$")] public string PostalCode { get; set; } = "";
    }

    /// <summary>A model that carries no DataAnnotations: what every action took before validation existed.</summary>
    public sealed class Memo
    {
        public string Text { get; set; } = "";
        public int Priority { get; set; }
        public List<Memo> Replies { get; set; } = [];
    }

    public sealed class Clinic : StatelessComponent
    {
        [ServerAction]
        public Task<string> Echo(Memo memo, string? tag, int count) =>
            Task.FromResult($"{memo.Text}|{memo.Priority}|{memo.Replies.Count}|{tag ?? "none"}|{count}");

        [ServerAction]
        public Task<string> Save(Patient patient)
        {
            lock (Ran) Ran.Add($"{nameof(Save)}:{patient.Name}");
            return Task.FromResult("saved");
        }

        [ServerAction]
        public Task<int> Admit(List<Patient> patients) => Task.FromResult(patients.Count);

        [ServerAction]
        public Task<int> Load([Range(1, 100)] int page)
        {
            lock (Ran) Ran.Add($"{nameof(Load)}:{page}");
            return Task.FromResult(page);
        }

        public override VisualNode Build(ComponentContext context) => new Column(gap: 0);
    }

    private sealed class AlwaysAllowed : IServerActionAuthorizationService
    {
        public Task<ServerActionAuthorizationResult> AuthorizeAsync(HttpContext context, ServerActionDescriptor descriptor) =>
            Task.FromResult(ServerActionAuthorizationResult.Success());
    }

    private static async Task<HttpResponseMessage> Call(string action, string arguments, string query = "")
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Services.AddUI(options => options.ScanAssembly(typeof(ServerActionValidationEndpointTests).Assembly));
        builder.Services.AddSingleton<IServerActionAuthorizationService, AlwaysAllowed>();

        // Disposed however the call ends, so a failing test leaves no host running behind it.
        await using var app = builder.Build();
        app.UseRequestLocalization(options =>
        {
            options.AddSupportedUICultures("en", "pt-BR");
            options.AddSupportedCultures("en", "pt-BR");
        });
        app.UseServerActions();
        await app.StartAsync();

        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/_equantic/actions" + query)
        {
            Content = new StringContent($$"""{"actionId":"{{Id}}/{{action}}","arguments":{{arguments}}}""", Encoding.UTF8,
                "application/json"),
        };
        using var client = app.GetTestClient();
        var response = await client.SendAsync(request);
        await response.Content.LoadIntoBufferAsync();
        return response;
    }

    [Fact]
    public async Task AnInvalidModel_IsRefusedWithDotNetsValidationProblem_AndTheActionNeverRuns()
    {
        int before;
        lock (Ran) before = Ran.Count;
        var response = await Call("Save", """[{"name":"","age":200,"address":{"postalCode":"0131"}}]""",
            "?culture=pt-BR&ui-culture=pt-BR");
        var text = await response.Content.ReadAsStringAsync();

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest, text);
        response.Content.Headers.ContentType!.MediaType.Should().Be("application/problem+json");
        var problem = JsonDocument.Parse(text).RootElement;
        problem.GetProperty("status").GetInt32().Should().Be(400);
        problem.GetProperty("title").GetString().Should().NotBeNullOrEmpty();
        var errors = problem.GetProperty("errors");
        errors.EnumerateObject().Select(e => e.Name).Should().BeEquivalentTo(["Name", "Age", "Address.PostalCode"]);
        errors.GetProperty("Name")[0].GetString().Should().Be("O campo Name é obrigatório.",
            "the messages are written in the culture the page names");
        lock (Ran) Ran.Should().HaveCount(before, "an invalid call never reaches the action");
    }

    [Fact]
    public async Task TheMessages_FollowTheCultureThePageNames()
    {
        var response = await Call("Save", """[{"name":"","age":30,"address":{"postalCode":"01310100"}}]""",
            "?culture=en&ui-culture=en");
        var errors = JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement.GetProperty("errors");

        errors.GetProperty("Name")[0].GetString().Should().Be("The Name field is required.");
    }

    [Fact]
    public async Task AScalarParameter_IsRefusedByItsName()
    {
        var response = await Call("Load", "[0]");
        var errors = JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement.GetProperty("errors");

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        errors.EnumerateObject().Select(e => e.Name).Should().Equal("page");
        lock (Ran) Ran.Should().NotContain("Load:0");
    }

    [Fact]
    public async Task AValidCall_Runs_AndTheAnswerCarriesNothingOfTheValidation()
    {
        var name = Guid.NewGuid().ToString("N");
        var response = await Call("Save", $$$"""[{"name":"{{{name}}}","age":30,"address":{"postalCode":"01310100"}}]""");
        var text = await response.Content.ReadAsStringAsync();

        response.StatusCode.Should().Be(HttpStatusCode.OK, text);
        response.Content.Headers.ContentType!.MediaType.Should().Be("application/json");
        JsonDocument.Parse(text).RootElement.EnumerateObject().Select(p => p.Name).Should().Equal("success", "result");
        lock (Ran) Ran.Should().Contain($"Save:{name}");
    }

    /// <summary>An action whose arguments carry no DataAnnotations runs exactly as it did before validation
    /// existed: an empty text, a negative number and a null are no refusal, because no rule says so.</summary>
    [Fact]
    public async Task AnActionWithNoDataAnnotations_RunsExactlyAsBefore()
    {
        var response = await Call("Echo", """[{"text":"","priority":-5,"replies":[{"text":""},{}]},null,0]""");
        var text = await response.Content.ReadAsStringAsync();

        response.StatusCode.Should().Be(HttpStatusCode.OK, text);
        JsonDocument.Parse(text).RootElement.GetProperty("result").GetString().Should().Be("|-5|2|none|0");
    }

    /// <summary>A body of thousands of empty models is answered with the first errors MVC would carry, not with
    /// one per model.</summary>
    [Fact]
    public async Task AFloodOfInvalidModels_IsAnsweredWithABoundedRefusal()
    {
        var response = await Call("Admit", "[[" + string.Join(",", Enumerable.Repeat("{}", 5000)) + "]]");
        var errors = JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement.GetProperty("errors");

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        errors.EnumerateObject().Sum(e => e.Value.GetArrayLength()).Should().Be(ServerActionArgumentValidator.MaxErrors);
        errors.EnumerateObject().First().Name.Should().Be("patients[0].Name");
    }
}
