using eQuantic.UI.Images;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using SkiaSharp;

namespace eQuantic.UI.Images.Tests;

public class ImageExtensionsTests
{
    private sealed class Host : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = "Production";
        public string ApplicationName { get; set; } = "Shop/Web";
        public string ContentRootPath { get; set; } = Path.Combine(Path.GetTempPath(), "shop");
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }

    /// <summary>What an application's own builder registers and the options read: its configuration, written here as
    /// <c>appsettings.json</c> flattens it, and where it runs.</summary>
    private static ServiceCollection Services(params (string Key, string Value)[] configuration)
    {
        var services = new ServiceCollection();
        services.AddSingleton<IConfiguration>(new ConfigurationBuilder()
            .AddInMemoryCollection(configuration.ToDictionary(entry => entry.Key, entry => (string?)entry.Value))
            .Build());
        services.AddSingleton<IHostEnvironment>(new Host());
        return services;
    }

    private static ImageOptimizationOptions Read(
        Action<ImageOptimizationOptions>? configure, params (string Key, string Value)[] configuration) =>
        Services(configuration).AddImageOptimization(configure).BuildServiceProvider().GetRequiredService<ImageOptimizationOptions>();

    [Fact]
    public void Configuration_SaysEachSetting_UnderTheCode()
    {
        // Whole on every system: a folder said from the root alone is, on Windows, of the drive the app runs on.
        var folder = Path.Combine(Path.GetTempPath(), "cache", "shop");
        var options = Read(images => images.CacheTtlSeconds = 60,
            ("Eq:Images:CacheTtlSeconds", "3600"), ("Eq:Images:MaxCacheSize", "1048576"), ("Eq:Images:CacheDirectory", folder));

        options.CacheTtlSeconds.Should().Be(60, "what Program.cs says stands over configuration");
        options.MaxCacheSize.Should().Be(1048576);
        options.CacheDirectory.Should().Be(folder);
    }

    /// <summary>A library and the app each register the optimizer: the second call read configuration again, over what the
    /// first one's code said.</summary>
    [Fact]
    public void ASecondCall_LeavesWhatTheFirstOnesCodeSaid()
    {
        var options = Services(("Eq:Images:CacheTtlSeconds", "3600"), ("Eq:Images:MaxCacheSize", "1048576"), ("Eq:Images:Formats:0", "image/png"))
            .AddImageOptimization(images => images.CacheTtlSeconds = 60)
            .AddImageOptimization()
            .AddImageOptimization(images => images.MaxCacheSize = 2097152)
            .BuildServiceProvider().GetRequiredService<ImageOptimizationOptions>();

        options.CacheTtlSeconds.Should().Be(60);
        options.MaxCacheSize.Should().Be(2097152, "the last call's code is heard too");
        options.Formats.Should().Equal("image/png");
    }

    /// <summary>.NET's binder adds to an array that already has elements, so a section naming PNG alone went on answering
    /// WebP, the default it was added after.</summary>
    [Fact]
    public void AListConfigurationNames_TakesThePlaceOfTheDefaultOne()
    {
        var options = Read(null,
            ("Eq:Images:Formats:0", "image/png"),
            ("Eq:Images:Qualities:0", "75"), ("Eq:Images:Qualities:1", "80"),
            ("Eq:Images:DeviceSizes:0", "1200"), ("Eq:Images:ImageSizes:0", "64"));

        options.Formats.Should().Equal("image/png");
        options.Qualities.Should().Equal(75, 80);
        options.AllowedWidths.Should().Equal(64, 1200);
    }

    [Fact]
    public void AListConfigurationDoesNotName_IsTheDefaultOne() =>
        Read(null, ("Eq:Images:Formats:0", "image/png")).Qualities.Should().Equal(new ImageOptimizationOptions().Qualities);

    /// <summary>The default was a folder of the project's own <c>obj</c>, which a published app does not have.</summary>
    [Fact]
    public void ByDefault_TheCopiesAreCachedUnderTheSystemsTemporaryFolder_InOneOfTheAppsOwn() =>
        Read(null).CacheDirectory.Should().Be(OwnFolder.Of("Shop/Web")).And.EndWith("Shop-Web").And.StartWith(Path.GetTempPath());

    [Fact]
    public void ARelativeFolder_IsUnderTheAppsContentRoot() =>
        Read(images => images.CacheDirectory = "cache/images").CacheDirectory
            .Should().Be(Path.Combine(Path.GetTempPath(), "shop", "cache", "images"));

    [Fact]
    public void ASettingTheOptimizerCannotUse_StopsTheAppNamingItsKey()
    {
        var start = () => Services(("Eq:Images:Formats:0", "image/avif")).AddImageOptimization().BuildServiceProvider()
            .GetRequiredService<IStartupValidator>().Validate();

        start.Should().Throw<OptionsValidationException>().WithMessage("*Eq:Images:Formats*image/avif*");
    }

    [Fact]
    public void AddImageOptimization_RegistersAllServices()
    {
        var services = Services();

        services.AddImageOptimization();

        var provider = services.BuildServiceProvider();

        provider.GetService<ImageOptimizationOptions>().Should().NotBeNull();
        provider.GetService<ImageOptimizer>().Should().NotBeNull();
        provider.GetService<ImageCache>().Should().NotBeNull();
        provider.GetService<BlurPlaceholderGenerator>().Should().NotBeNull();
    }

    [Fact]
    public void AddImageOptimization_WithConfiguration_AppliesOptions()
    {
        var services = Services();

        services.AddImageOptimization(opts =>
        {
            opts.DefaultQuality = 90;
            opts.CacheTtlSeconds = 86400;
            opts.Formats = ["image/png", "image/webp"];
        });

        var provider = services.BuildServiceProvider();
        var options = provider.GetRequiredService<ImageOptimizationOptions>();

        options.DefaultQuality.Should().Be(90);
        options.CacheTtlSeconds.Should().Be(86400);
        options.Formats.Should().BeEquivalentTo(["image/png", "image/webp"]);
    }

    [Fact]
    public void AddImageOptimization_DefaultOptions_HasCorrectDefaults()
    {
        var services = Services();

        services.AddImageOptimization();

        var provider = services.BuildServiceProvider();
        var options = provider.GetRequiredService<ImageOptimizationOptions>();

        options.DefaultQuality.Should().Be(75);
        options.CacheTtlSeconds.Should().Be(14400);
        options.Formats.Should().BeEquivalentTo(["image/webp"]);
        options.MaxSourceSize.Should().Be(10 * 1024 * 1024);
        options.DeviceSizes.Should().BeEquivalentTo([640, 750, 828, 1080, 1200, 1920, 2048, 3840]);
        options.ImageSizes.Should().BeEquivalentTo([32, 48, 64, 96, 128, 256, 384]);
    }

    [Fact]
    public void AddImageOptimization_NullConfigure_UsesDefaults()
    {
        var services = Services();

        services.AddImageOptimization(null);

        var provider = services.BuildServiceProvider();
        var options = provider.GetRequiredService<ImageOptimizationOptions>();

        options.DefaultQuality.Should().Be(75);
    }

    [Fact]
    public async Task AddImageOptimization_TheServicesReadTheAppsMaxSourceSize()
    {
        var services = Services();
        services.AddImageOptimization(opts => opts.MaxSourceSize = 64 * 1024);
        using var provider = services.BuildServiceProvider();
        var jpeg = TestImages.WithPaddingSegments(TestImages.Solid(64, 32, SKColors.Red), 16);

        var optimize = () => provider.GetRequiredService<ImageOptimizer>()
            .OptimizeAsync(TestImages.Stream(jpeg), 32, 75, "image/jpeg");
        var placeholder = () => provider.GetRequiredService<BlurPlaceholderGenerator>()
            .GenerateAsync(TestImages.Stream(jpeg));

        await optimize.Should().ThrowAsync<InvalidDataException>().WithMessage("*MaxSourceSize*");
        await placeholder.Should().ThrowAsync<InvalidDataException>().WithMessage("*MaxSourceSize*");
    }
}
