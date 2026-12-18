using System.Net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using SkiaSharp;
using eQuantic.UI.Server;

namespace eQuantic.UI.Images.Tests;

/// <summary>
/// A library and the app each call <c>UseImageOptimization</c> in their own <c>AddUI</c> (#2366): both write into one
/// <see cref="UIOptions"/>, and the route of the image endpoint is mapped once. Mapped twice, every request to it is
/// ambiguous and answers 500.
/// </summary>
public class ImageEndpointTwiceTests : IDisposable
{
    private readonly string _webRoot = Path.Combine(Path.GetTempPath(), $"equantic-webroot-{Guid.NewGuid():N}");
    private readonly string _cache = Path.Combine(Path.GetTempPath(), $"equantic-cache-{Guid.NewGuid():N}");

    public ImageEndpointTwiceTests()
    {
        Directory.CreateDirectory(Path.Combine(_webRoot, "images"));
        File.WriteAllBytes(Path.Combine(_webRoot, "images", "test.jpg"), TestImages.Solid(1920, 1080, SKColors.Red));
    }

    public void Dispose()
    {
        if (Directory.Exists(_webRoot)) Directory.Delete(_webRoot, true);
        if (Directory.Exists(_cache)) Directory.Delete(_cache, true);
    }

    [Fact]
    public async Task TwoCallsThatUseImageOptimization_MapTheEndpointOnce_AndAnImageIsServed()
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { WebRootPath = _webRoot });
        builder.WebHost.UseTestServer();
        builder.Services.AddUI(options => options.UseImageOptimization(images => images.CacheDirectory = _cache));
        builder.Services.AddUI(options => options.UseImageOptimization(images => images.CacheDirectory = _cache));
        await using var app = builder.Build();
        app.MapUI();
        await app.StartAsync();

        var patterns = ((IEndpointRouteBuilder)app).DataSources.SelectMany(source => source.Endpoints)
            .OfType<RouteEndpoint>().Select(endpoint => endpoint.RoutePattern.RawText);
        patterns.Count(pattern => pattern == "/_equantic/image").Should().Be(1);

        using var request = new HttpRequestMessage(HttpMethod.Get, "/_equantic/image?url=/images/test.jpg&w=640");
        request.Headers.TryAddWithoutValidation("Accept", "image/webp,image/*");
        var response = await app.GetTestClient().SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.OK, "two endpoints of one route answer every request 500");
    }

    [Fact]
    public void TheSameSettingsNamedTwice_RegisterTheServicesOnce_AndAnotherSettingIsRefused()
    {
        var once = new ServiceCollection();
        once.AddUI(options => options.UseImageOptimization(images => images.DefaultQuality = 80));
        var twice = new ServiceCollection();
        twice.AddUI(options => options.UseImageOptimization(images => images.DefaultQuality = 80));
        twice.AddUI(options => options.UseImageOptimization(images => images.DefaultQuality = 80));

        twice.Count.Should().Be(once.Count, "a second call that says the same adds nothing, the options object included");

        var other = () => twice.AddUI(options => options.UseImageOptimization(images => images.DefaultQuality = 60));
        other.Should().Throw<ArgumentException>().WithMessage("*DefaultQuality*");
    }
}
