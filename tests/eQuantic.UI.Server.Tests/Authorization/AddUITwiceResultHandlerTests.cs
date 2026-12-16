using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Policy;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace eQuantic.UI.Server.Tests.Authorization;

/// <summary>
/// An app that calls <c>AddUI</c> twice still resolves its authorization result handler (#2383). The handler that answers
/// a refused client navigation is put in front of the app's, which moves under a key the front one resolves it by, and
/// the second call took the front handler for the app's: it moved it under that same key, where it resolved itself, and
/// resolving the handler never returned. Every resolution here runs on a thread of its own and is abandoned after
/// <see cref="Bound"/>, so a hang fails this test instead of holding the suite.
/// </summary>
public class AddUITwiceResultHandlerTests
{
    /// <summary>Where the app registers a handler of its own, if anywhere.</summary>
    public enum AppHandler
    {
        None,
        BeforeAddUI,
        BetweenTheTwoCalls,
        AfterAddUI,
    }

    /// <summary>Far longer than a resolution takes, and short enough that a hang does not hold the suite.</summary>
    private static readonly TimeSpan Bound = TimeSpan.FromSeconds(10);

    /// <summary>The app's own handler: a refusal is a 418, so the test can tell who answered.</summary>
    private sealed class TeapotHandler : IAuthorizationMiddlewareResultHandler
    {
        public Task HandleAsync(RequestDelegate next, HttpContext context, AuthorizationPolicy policy,
            PolicyAuthorizationResult authorizeResult)
        {
            if (authorizeResult.Succeeded) return next(context);
            context.Response.StatusCode = StatusCodes.Status418ImATeapot;
            return Task.CompletedTask;
        }
    }

    private static IServiceCollection Register(AppHandler appHandler)
    {
        var services = new ServiceCollection();
        if (appHandler == AppHandler.BeforeAddUI) services.AddSingleton<IAuthorizationMiddlewareResultHandler, TeapotHandler>();
        services.AddUI();
        if (appHandler == AppHandler.BetweenTheTwoCalls)
            services.AddSingleton<IAuthorizationMiddlewareResultHandler, TeapotHandler>();
        services.AddUI();
        if (appHandler == AppHandler.AfterAddUI) services.AddSingleton<IAuthorizationMiddlewareResultHandler, TeapotHandler>();
        return services;
    }

    private static async Task<IAuthorizationMiddlewareResultHandler> ResolveWithinTheBound(IServiceProvider provider)
    {
        var resolution = Task.Factory.StartNew(provider.GetRequiredService<IAuthorizationMiddlewareResultHandler>,
            CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default);
        var first = await Task.WhenAny(resolution, Task.Delay(Bound));
        first.Should().BeSameAs(resolution,
            "resolving the authorization result handler after a second AddUI returns, rather than resolving itself forever");
        return await resolution;
    }

    /// <summary>
    /// What the handler answers a refused request: a client navigation when <paramref name="navigation"/>, refused to a
    /// visitor who is signed in and lacks the policy when <paramref name="forbidden"/>, to an anonymous one otherwise.
    /// </summary>
    private static async Task<(int Status, bool Marked)> RefuseAsync(IAuthorizationMiddlewareResultHandler handler,
        bool navigation, bool forbidden = false)
    {
        var context = new DefaultHttpContext();
        if (navigation) context.Request.Headers["X-EQ-Navigate"] = "1";
        await handler.HandleAsync(_ => Task.CompletedTask, context,
            new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build(),
            forbidden ? PolicyAuthorizationResult.Forbid() : PolicyAuthorizationResult.Challenge());
        return (context.Response.StatusCode, context.Response.Headers.ContainsKey("X-EQ-Navigate"));
    }

    [Theory]
    [InlineData(AppHandler.None)]
    [InlineData(AppHandler.BeforeAddUI)]
    [InlineData(AppHandler.BetweenTheTwoCalls)]
    [InlineData(AppHandler.AfterAddUI)]
    public async Task AfterASecondAddUI_TheResultHandlerResolves_AndARefusedNavigationIsAnsweredAsBefore(
        AppHandler appHandler)
    {
        // Not disposed when the resolution hangs: disposing a provider whose resolution never returned could wait too.
        var provider = Register(appHandler).BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true });

        var handler = await ResolveWithinTheBound(provider);

        // A handler the app registers after the first AddUI replaces the SDK's and answers every refusal itself, whether
        // a second call follows it or not (only the call that made the options decorates, #2366); one registered before
        // the first is wrapped, and a refused navigation is the SDK's 401.
        var replaced = appHandler is AppHandler.AfterAddUI or AppHandler.BetweenTheTwoCalls;
        (await RefuseAsync(handler, navigation: true)).Should().Be(replaced
            ? (StatusCodes.Status418ImATeapot, false)
            : (StatusCodes.Status401Unauthorized, true));
        (await RefuseAsync(handler, navigation: true, forbidden: true)).Should().Be(replaced
            ? (StatusCodes.Status418ImATeapot, false)
            : (StatusCodes.Status403Forbidden, true));
        if (appHandler != AppHandler.None)
            (await RefuseAsync(handler, navigation: false)).Status.Should().Be(StatusCodes.Status418ImATeapot,
                "the app's own handler still answers every refusal that is not a navigation");
        await provider.DisposeAsync();
    }

    /// <summary>The app's decorator of the handler it finds registered, which passes every refusal on.</summary>
    private sealed class PassingHandler(IAuthorizationMiddlewareResultHandler inner) : IAuthorizationMiddlewareResultHandler
    {
        public Task HandleAsync(RequestDelegate next, HttpContext context, AuthorizationPolicy policy,
            PolicyAuthorizationResult authorizeResult) => inner.HandleAsync(next, context, policy, authorizeResult);
    }

    /// <summary>
    /// An app that decorates the handler <c>AddUI</c> registered, between two calls, the way a decorator does: it takes
    /// the registration out and registers its own over the factory it found. The second call wraps the app's decorator,
    /// which builds the SDK's handler from that factory, and each of the two resolves its inner handler by a key of its
    /// own decoration: under one key the SDK's handler resolved the app's decorator, which built the SDK's handler again,
    /// and the resolution never returned (round 1 of the review of #2387).
    /// </summary>
    [Fact]
    public async Task AnAppsDecoratorOfTheSdksHandler_BetweenTheTwoCalls_Resolves_AndARefusedNavigationIsAnswered()
    {
        IServiceCollection services = new ServiceCollection();
        services.AddUI();
        var sdks = services.Last(d => d.ServiceType == typeof(IAuthorizationMiddlewareResultHandler) && !d.IsKeyedService);
        services.Remove(sdks);
        var factory = sdks.ImplementationFactory!;
        services.Add(new ServiceDescriptor(typeof(IAuthorizationMiddlewareResultHandler),
            provider => new PassingHandler((IAuthorizationMiddlewareResultHandler)factory(provider)), sdks.Lifetime));
        services.AddUI();
        var provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true });

        var handler = await ResolveWithinTheBound(provider);

        (await RefuseAsync(handler, navigation: true)).Should().Be((StatusCodes.Status401Unauthorized, true),
            "the SDK's handler in front answers a refused navigation");
        await provider.DisposeAsync();
    }

    /// <summary>
    /// A second <c>AddUI</c> wraps nothing it already wrapped: with no handler of the app's in between, the handler's
    /// registrations are the ones a single call leaves.
    /// </summary>
    [Theory]
    [InlineData(AppHandler.None)]
    [InlineData(AppHandler.BeforeAddUI)]
    public void ASecondAddUI_LeavesTheHandlersRegistrationsAsOneCallLeftThem(AppHandler appHandler)
    {
        var once = new ServiceCollection();
        if (appHandler == AppHandler.BeforeAddUI) once.AddSingleton<IAuthorizationMiddlewareResultHandler, TeapotHandler>();
        once.AddUI();

        Handlers(Register(appHandler)).Should().Equal(Handlers(once));
    }

    /// <summary>Each registration of the handler, keyed or not, with its lifetime, in order.</summary>
    private static IEnumerable<string> Handlers(IServiceCollection services) => services
        .Where(d => d.ServiceType == typeof(IAuthorizationMiddlewareResultHandler))
        .Select(d => $"{(d.IsKeyedService ? "keyed" : "unkeyed")} {d.Lifetime}");
}
