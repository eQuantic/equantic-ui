using eQuantic.UI.Primitives;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace eQuantic.UI.Server.Tests;

/// <summary>
/// The server half of <see cref="IThemeController"/>: a component that offers the switch is handed one while its page
/// is drawn, and nothing it applies there reaches another visitor. The mode the page is drawn in is the request's
/// (<see cref="TheModeAPageIsServedInTests"/>).
/// </summary>
public class SsrThemeControllerTests
{
    [Fact]
    public void AddUI_ResolvesAThemeController()
    {
        var services = new ServiceCollection();
        services.AddUI();

        services.BuildServiceProvider().GetService<IThemeController>().Should().BeOfType<SsrThemeController>();
    }

    /// <summary>An app that brings its own keeps it.</summary>
    [Fact]
    public void AnAppsOwnController_Wins()
    {
        var own = new OwnController();
        var services = new ServiceCollection();
        services.AddSingleton<IThemeController>(own);
        services.AddUI(options => options.UseInitialThemeMode(ThemeMode.Light));

        services.BuildServiceProvider().GetRequiredService<IThemeController>().Should().BeSameAs(own);
    }

    private sealed class OwnController : IThemeController
    {
        public void Apply(ThemeMode? mode)
        {
        }
    }
}
