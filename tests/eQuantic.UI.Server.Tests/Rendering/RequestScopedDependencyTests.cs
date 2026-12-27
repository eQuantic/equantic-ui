using eQuantic.UI.Web;
using eQuantic.UI.Primitives;
using eQuantic.UI.Server.Rendering;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;
using StatelessComponent = eQuantic.UI.Primitives.StatelessComponent;

namespace eQuantic.UI.Server.Tests.Rendering;

/// <summary>
/// A page is built from THIS REQUEST's services.
/// <para>
/// The distinction is not academic: a scoped registration is most of what a page actually depends
/// on — the DbContext it queries, the unit of work it commits, the tenant it belongs to — and .NET
/// refuses to resolve any of them from the root provider, because a scoped service resolved there
/// outlives the request and is then shared by every later one.
/// </para>
/// </summary>
public class RequestScopedDependencyTests
{
    /// <summary>The shape every real per-request dependency has.</summary>
    private interface ICurrentTenant
    {
        string Name { get; }
    }

    private sealed class Tenant : ICurrentTenant
    {
        public string Name => "acme";
    }

    [Page("/scoped-dependency-test")]
    private sealed class TenantPage(ICurrentTenant tenant) : StatelessComponent
    {
        public override VisualNode Build(ComponentContext context) =>
            new Text($"Tenant: {tenant.Name}", TypeRole.Heading);
    }

    /// <summary>A page whose own constructor throws — the failure the bare catch used to erase.</summary>
    [Page("/broken-constructor-test")]
    private sealed class BrokenPage : StatelessComponent
    {
        public BrokenPage()
        {
            throw new InvalidOperationException("the page's own constructor is wrong");
        }

        public override VisualNode Build(ComponentContext context) => new Text("x", TypeRole.BodyM);
    }

    /// <summary>The page that made this necessary: it takes a browser capability, and it has to be
    /// server-renderable anyway.</summary>
    [Page("/capability-test")]
    private sealed class StoragePage(IAppStorage storage) : StatelessComponent
    {
        public override VisualNode Build(ComponentContext context) =>
            new Text(storage.Get("greeting") ?? "(nothing stored)", TypeRole.Heading);
    }

    /// <summary>
    /// A page taking a DEVICE capability renders on the server. Without a registration there is no
    /// constructor the container can satisfy, so the request ends in a 500 — meaning the one page
    /// that does something is the one page a crawler never sees, and the visitor waits for
    /// JavaScript just to be told the page exists.
    /// <para>
    /// It resolves to an ABSENT one, not a simulated one: there is no camera in a datacenter and
    /// the visitor's localStorage is on the visitor's machine. So the page takes the branch it
    /// already has to have, and the client boot's real capability replaces it on the first client
    /// render.
    /// </para>
    /// </summary>
    [Fact]
    public async Task APageTakingADeviceCapability_StillRendersOnTheServer()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<IConfiguration>(new ConfigurationBuilder().Build());
        services.AddUI(o => o.ScanAssembly(typeof(RequestScopedDependencyTests).Assembly));
        var root = services.BuildServiceProvider(validateScopes: true);

        using var scope = root.CreateScope();
        var context = new DefaultHttpContext { RequestServices = scope.ServiceProvider };
        var service = scope.ServiceProvider.GetRequiredService<IServerRenderingService>();

        var result = await service.RenderPageAsync(typeof(StoragePage), context);

        result.Success.Should().BeTrue(result.Error);
        result.Html.Should().Contain("(nothing stored)",
            "the server has nothing to hand back, and says so instead of pretending");
    }

    /// <summary>A sign-in page that offers a passkey where the host can run one.</summary>
    [Page("/passkey-test")]
    private sealed class PasskeyPage(IPasskeys passkeys) : StatelessComponent
    {
        public override VisualNode Build(ComponentContext context) =>
            new Text(passkeys.IsAvailable ? "Sign in with a passkey" : "Sign in with your password",
                TypeRole.Heading);
    }

    /// <summary>
    /// A page taking <see cref="IPasskeys"/> renders on the server, with an absent one: the
    /// authenticator is the visitor's, and the server is the relying party that verifies, not the
    /// device that signs. A ceremony asked of it answers <see cref="PasskeyOutcome.Unavailable"/>
    /// without a credential.
    /// </summary>
    [Fact]
    public async Task APageTakingPasskeys_RendersOnTheServer_WithNoneToOffer()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<IConfiguration>(new ConfigurationBuilder().Build());
        services.AddUI(o => o.ScanAssembly(typeof(RequestScopedDependencyTests).Assembly));
        var root = services.BuildServiceProvider(validateScopes: true);

        using var scope = root.CreateScope();
        var context = new DefaultHttpContext { RequestServices = scope.ServiceProvider };
        var service = scope.ServiceProvider.GetRequiredService<IServerRenderingService>();

        var result = await service.RenderPageAsync(typeof(PasskeyPage), context);

        result.Success.Should().BeTrue(result.Error);
        result.Html.Should().Contain("Sign in with your password", "the server has no passkey to offer");
        var passkeys = scope.ServiceProvider.GetRequiredService<IPasskeys>();
        (await passkeys.AuthenticateAsync("{}")).Should().Be(new PasskeyResult(PasskeyOutcome.Unavailable, null));
        (await passkeys.CreateAsync("{}")).Should().Be(new PasskeyResult(PasskeyOutcome.Unavailable, null));
    }

    /// <summary>A shop's page that offers its address in the person's map.</summary>
    [Page("/maps-test")]
    private sealed class ShopPage(IMaps maps) : StatelessComponent
    {
        public override VisualNode Build(ComponentContext context) =>
            new Text(maps.IsAvailable ? "Open in your map" : "Rua Augusta 1, Lisboa", TypeRole.Heading);
    }

    /// <summary>
    /// A page taking <see cref="IMaps"/> renders on the server, with an absent one (#916): the map is
    /// the visitor's device's, and a shell opens it. Both calls answer false and open nothing.
    /// </summary>
    [Fact]
    public async Task APageTakingMaps_RendersOnTheServer_WithNoneToOpen()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<IConfiguration>(new ConfigurationBuilder().Build());
        services.AddUI(o => o.ScanAssembly(typeof(RequestScopedDependencyTests).Assembly));
        var root = services.BuildServiceProvider(validateScopes: true);

        using var scope = root.CreateScope();
        var context = new DefaultHttpContext { RequestServices = scope.ServiceProvider };
        var service = scope.ServiceProvider.GetRequiredService<IServerRenderingService>();

        var result = await service.RenderPageAsync(typeof(ShopPage), context);

        result.Success.Should().BeTrue(result.Error);
        result.Html.Should().Contain("Rua Augusta 1, Lisboa", "the server has no map to open");
        var maps = scope.ServiceProvider.GetRequiredService<IMaps>();
        (await maps.SearchAsync("Lisbon")).Should().BeFalse();
        (await maps.ShowAsync(38.7, -9.1)).Should().BeFalse();
    }

    /// <summary>A page that offers a file it made, as eQuantic.Auth offers its recovery codes.</summary>
    [Page("/file-saver-test")]
    private sealed class RecoveryCodesPage(IFileSaver saver) : StatelessComponent
    {
        public override VisualNode Build(ComponentContext context) =>
            new Text(saver.IsAvailable ? "Download the codes" : "Copy the codes", TypeRole.Heading);
    }

    /// <summary>
    /// A page taking <see cref="IFileSaver"/> renders on the server, and a call there FAILS with the
    /// reason rather than doing nothing (#1022): a save that answered without a file would tell the
    /// page the person has one they never received.
    /// </summary>
    [Fact]
    public async Task APageTakingTheFileSaver_RendersOnTheServer_AndACallThereSaysWhyItCannot()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<IConfiguration>(new ConfigurationBuilder().Build());
        services.AddUI(o => o.ScanAssembly(typeof(RequestScopedDependencyTests).Assembly));
        var root = services.BuildServiceProvider(validateScopes: true);

        using var scope = root.CreateScope();
        var context = new DefaultHttpContext { RequestServices = scope.ServiceProvider };
        var service = scope.ServiceProvider.GetRequiredService<IServerRenderingService>();

        var result = await service.RenderPageAsync(typeof(RecoveryCodesPage), context);

        result.Success.Should().BeTrue(result.Error);
        result.Html.Should().Contain("Copy the codes", "the server has no person to offer a file to");
        var saver = scope.ServiceProvider.GetRequiredService<IFileSaver>();
        var text = () => saver.SaveTextAsync("codes.txt", "ABCD-1234").AsTask();
        var bytes = () => saver.SaveBytesAsync("codes.bin", [1, 2, 3]).AsTask();
        (await text.Should().ThrowAsync<InvalidOperationException>())
            .WithMessage("A file is offered to a person in their browser, in answer to a press*");
        (await bytes.Should().ThrowAsync<InvalidOperationException>())
            .WithMessage("*Call IFileSaver from a press handler.");
    }

    private static ServerRenderingService CreateService(out ServiceProvider root)
    {
        var options = new UIOptions();
        options.ScanAssembly(typeof(RequestScopedDependencyTests).Assembly);
        // validateScopes: true — what ASP.NET Core itself builds with in Development, and the only
        // setting under which this test says anything. Off (the ServiceCollection default) a scoped
        // service resolves from the root perfectly happily, which is exactly why the bug shipped:
        // it is invisible until the container is asked to check.
        root = new ServiceCollection()
            .AddScoped<ICurrentTenant, Tenant>()
            .BuildServiceProvider(validateScopes: true);
        return new ServerRenderingService(root, options, NullLogger<ServerRenderingService>.Instance);
    }

    [Fact]
    public async Task APageTakingAScopedService_IsBuilt()
    {
        var service = CreateService(out var root);
        using var scope = root.CreateScope();
        var context = new DefaultHttpContext { RequestServices = scope.ServiceProvider };

        var result = await service.RenderPageAsync(typeof(TenantPage), context);

        result.Success.Should().BeTrue(result.Error);
        result.Html.Should().Contain("Tenant: acme",
            "the dependency has to come from the request's container — the root cannot give it at all");
    }

    /// <summary>
    /// A page whose constructor throws says so. The catch here used to be bare: the DI attempt
    /// failed for ANY reason, the page was quietly rebuilt with nothing injected, and it rendered
    /// its empty state as if it had asked for nothing. The dependency was null and the exception
    /// that explained why was gone — which is the hardest kind of bug to find, because the page
    /// looks like it is working.
    /// </summary>
    [Fact]
    public async Task APageWhoseConstructorThrows_DoesNotComeUpEmpty()
    {
        var service = CreateService(out var root);
        using var scope = root.CreateScope();
        var context = new DefaultHttpContext { RequestServices = scope.ServiceProvider };

        var result = await service.RenderPageAsync(typeof(BrokenPage), context);

        result.Success.Should().BeFalse("the page could not be built");
        result.Error.Should().Contain("the page's own constructor is wrong");
    }
}
