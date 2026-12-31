using eQuantic.UI.Compiler.Tests.ReferencedProjects;
using eQuantic.UI.Conformance.Tests.Infrastructure;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Conformance.Tests;

/// <summary>
/// The app's registration of a capability reaches the bundle the browser loads (#2967), through eqc's own build, the REAL
/// bun and the runtime's real set. The module of a page that only draws the SDK's banner opens with a registration nothing
/// imports from it, and an app whose <c>package.json</c> says <c>"sideEffects": false</c> tells the bundler to drop what a
/// module does as it loads when none of its exports is used: the registration has to survive that, since without it the
/// browser's own class answers and nothing says so.
/// </summary>
public class AnAppsOwnCapabilityInTheBundleTests
{
    private const string Program =
        """
        using App;
        using eQuantic.UI.Primitives;
        using eQuantic.UI.Server;
        using Microsoft.Extensions.DependencyInjection;

        var services = new ServiceCollection();
        services.AddUI();
        services.AddSingleton<IConsent, ShopConsent>();
        """;

    private const string Consent =
        """
        using eQuantic.UI.Primitives;

        namespace App;

        public sealed class ShopConsent : IConsent
        {
            public ConsentState State { get; private set; } = ConsentState.Denied;
            public void Grant() => State = ConsentState.Granted;
            public void Deny() => State = ConsentState.Denied;
        }
        """;

    /// <summary>The banner is drawn by a part the page imports, so its module is one the bundler could call unused.</summary>
    private const string Pages =
        """
        using eQuantic.UI.Components;
        using eQuantic.UI.Primitives;

        namespace App.Pages;

        [Page("/")]
        public sealed class Draws : StatelessComponent
        {
            public override VisualNode Build(ComponentContext context) => new CookieConsent();
        }

        [Page("/plain")]
        public sealed class Plain : StatelessComponent
        {
            public override VisualNode Build(ComponentContext context) => new Text("plain", TypeRole.BodyM);
        }
        """;

    [SkippableTheory]
    [InlineData(null)]
    [InlineData("""{ "name": "shop", "sideEffects": false }""")]
    public void ThePageThatDrawsTheBanner_LoadsTheAppsRegistration(string? package)
    {
        var bun = JsExecutor.RequireBun();
        var set = Path.Combine(RepoRoot.Find()!, "src", "eQuantic.UI.Server", "wwwroot", "runtime");
        using var solution = new Solution().App("App", files:
            [("Program.cs", Program), ("ShopConsent.cs", Consent), ("Pages.cs", Pages)]);
        if (package is not null) solution.Write("App", "package.json", package);

        var built = solution.Build(bun: bun, runtimeModules: Path.Combine(set, "runtime.modules.json"));

        built.Failed.Should().BeFalse($"the app builds and bundles:\n{built.Errors}");
        var draws = File.ReadAllText(Path.Combine(built.OutputDirectory, "Draws.js"));
        draws.Should().MatchRegex(@"\$eq\$services\$provide\([""']IConsent[""']", "the module registers the app's class as it loads");
        File.ReadAllText(Path.Combine(built.OutputDirectory, "Plain.js")).Should().NotContain("IConsent",
            "a page that reaches no banner says nothing of it");
    }
}
