using System.Reflection;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Xunit;

namespace eQuantic.UI.Server.Tests;

/// <summary>
/// The sections the SDK binds live under one root, <c>Eq</c> (#2375), and an app whose configuration still has the
/// old root, <c>EQuantic</c>, stops at start naming each section and its new key. The binder ignores a key no
/// property matches and binds an absent section as defaults, so renaming a section is a silent change unless
/// someone checks: an app that kept <c>EQuantic:ServerActions:AllowedOrigins</c> would refuse its own partner's
/// calls and say nothing about why. The check is the mechanism the five sections use for a malformed origin,
/// <c>ValidateOnStart</c>, so the failure arrives where those do.
/// </summary>
[Collection(ProcessEnvironmentCollection.Name)]
public class ARetiredConfigurationRootFailsTheStartTests
{
    private static async Task<WebApplication> StartAsync(IDictionary<string, string?>? configuration = null)
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = Environments.Production });
        builder.WebHost.UseTestServer();
        if (configuration is not null) builder.Configuration.AddInMemoryCollection(configuration);
        builder.Services.AddUI(options => options.ScanAssembly(Assembly.GetExecutingAssembly()));
        var app = builder.Build();
        app.MapUI();
        await app.StartAsync();
        return app;
    }

    [Theory]
    [InlineData("ServerActions")]
    [InlineData("FrameHost")]
    [InlineData("ServerEvents")]
    [InlineData("Uploads")]
    [InlineData("ContentSecurityPolicy")]
    public async Task AnOldSection_StopsTheApp_NamingTheNewKey(string section)
    {
        var start = () => StartAsync(new Dictionary<string, string?> { [$"EQuantic:{section}:Anything:0"] = "x" });

        var failure = await start.Should().ThrowAsync<OptionsValidationException>();
        failure.Which.Message.Should().Contain($"EQuantic:{section}").And.Contain($"Eq:{section}");
    }

    [Fact]
    public async Task AnAppsOwnSectionUnderTheOldRoot_IsNotTheSdks_AndStartsFine()
    {
        // The root was the company's name and an app may keep its own sections under it: only the five the SDK
        // bound are refused, since the rest were never read by the SDK and nothing of the app's is lost by them.
        await using var app = await StartAsync(new Dictionary<string, string?>
        {
            ["EQuantic:Billing:ApiKey"] = "x",
            ["equantic:Mine"] = "y",
        });

        app.Configuration["EQuantic:Billing:ApiKey"].Should().Be("x");
    }

    [Fact]
    public async Task EverySectionLeftBehind_IsNamed_InOneFailure()
    {
        var start = () => StartAsync(new Dictionary<string, string?>
        {
            ["EQuantic:Uploads:MaxUnfinished"] = "2",
            ["EQuantic:FrameHost:AllowedOrigins:0"] = "http://localhost:5001",
        });

        var failure = await start.Should().ThrowAsync<OptionsValidationException>();
        failure.Which.Message.Should().Contain("Eq:Uploads").And.Contain("Eq:FrameHost");
    }

    [Fact]
    public async Task TheOldRootInTheEnvironment_StopsTheAppToo()
    {
        const string name = "EQuantic__Uploads__MaxUnfinished";
        var before = Environment.GetEnvironmentVariable(name);
        Environment.SetEnvironmentVariable(name, "2");
        try
        {
            var start = () => StartAsync();

            var failure = await start.Should().ThrowAsync<OptionsValidationException>();
            failure.Which.Message.Should().Contain("EQuantic:Uploads").And.Contain("Eq:Uploads");
        }
        finally
        {
            Environment.SetEnvironmentVariable(name, before);
        }
    }

    [Fact]
    public async Task TheNewRoot_Starts_AndIsRead()
    {
        await using var app = await StartAsync(new Dictionary<string, string?>
        {
            ["Eq:ServerActions:AllowedOrigins:0"] = "https://partner.example",
            ["eq:Uploads:MaxUnfinished"] = "3",
        });

        app.Services.GetRequiredService<IOptions<ServerActionsOptions>>().Value.AllowedOrigins
            .Should().Contain("https://partner.example", "the root is read whatever the case of its key");
    }

    [Fact]
    public void TheSectionsConstants_AreUnderTheOneRoot()
    {
        new[]
        {
            ServerActionsOptions.SectionName, FrameHostOptions.SectionName, ServerEventsOptions.SectionName,
            UploadsOptions.SectionName, ContentSecurityPolicyOptions.SectionName,
        }.Should().OnlyContain(name => name.StartsWith("Eq:", StringComparison.Ordinal));
    }
}
