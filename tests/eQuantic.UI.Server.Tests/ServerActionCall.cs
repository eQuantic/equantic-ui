using System.Text;
using eQuantic.UI.Server.Authorization;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace eQuantic.UI.Server.Tests;

/// <summary>A Server Action called as the browser calls it: the request's text through the endpoint an app maps,
/// over a registry the assembly's scan filled, and the status and the text it answered.</summary>
internal static class ServerActionCall
{
    public static async Task<(int Status, string Body)> InvokeAsync(Type actions, string method, string request)
    {
        // Registered as an app's actions are, by the scan, so the descriptor is the one the scan builds.
        var registry = new ServerActionRegistry();
        registry.ScanAssembly(actions.Assembly);
        registry.GetAction($"{actions.FullName}/{method}").Should().NotBeNull();

        var root = new ServiceCollection().AddSingleton<IServerActionAuthorizationService>(new AlwaysAllowed()).BuildServiceProvider(validateScopes: true);
        var options = new UIOptions();
        options.ScanAssembly(actions.Assembly);
        var endpoint = new ServerActionsEndpoint(
            registry: registry,
            options: options,
            actions: new FixedOptions<ServerActionsOptions>(new ServerActionsOptions()),
            logger: NullLogger<ServerActionsEndpoint>.Instance);

        using var scope = root.CreateScope();
        var context = new DefaultHttpContext { RequestServices = scope.ServiceProvider };
        context.Request.Path = "/api/_equantic/actions";
        context.Request.Method = "POST";
        context.Request.ContentType = "application/json";
        context.Request.Body = new MemoryStream(Encoding.UTF8.GetBytes(request));
        var response = new MemoryStream();
        context.Response.Body = response;

        await endpoint.HandleAsync(context);

        return (context.Response.StatusCode, Encoding.UTF8.GetString(response.ToArray()));
    }

    private sealed class AlwaysAllowed : IServerActionAuthorizationService
    {
        public Task<ServerActionAuthorizationResult> AuthorizeAsync(
            HttpContext context, ServerActionDescriptor descriptor) =>
            Task.FromResult(ServerActionAuthorizationResult.Success());
    }
}
