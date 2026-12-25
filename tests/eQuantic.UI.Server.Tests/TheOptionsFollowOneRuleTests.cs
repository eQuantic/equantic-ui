using System.Reflection;
using eQuantic.UI.Gtm;
using eQuantic.UI.Images;
using eQuantic.UI.Server;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace eQuantic.UI.Server.Tests;

/// <summary>
/// The rule <see cref="UIOptions"/> states in its summary, over every class an app configures its UI with (#2367). Three
/// settings had two doors each, turning one off was said five ways (<c>WithSsr(false)</c>, <c>WithoutThemeCookie()</c>,
/// <c>DisablePoweredByHeader = true</c>, <c>HotReload = false</c>), and three classes of settings could be said in code
/// alone. The members are read by reflection, so one added against the rule fails here by its name.
/// </summary>
public class TheOptionsFollowOneRuleTests
{
    private const BindingFlags Declared = BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly;

    /// <summary>What an app writes its <c>AddUI</c> with: switches, and methods that choose, add or configure.</summary>
    private static readonly Type[] Builders = [typeof(UIOptions), typeof(HtmlShellOptions)];

    /// <summary>The methods whose name is no idea of the rule's, with what each does instead.</summary>
    private static readonly Dictionary<string, string> Actions = new()
    {
        [nameof(UIOptions.ScanAssembly)] = "reads an assembly for its pages, its actions and its asset providers",
        [nameof(UIOptions.RegisterServices)] = "hands a package the host's service collection",
        [nameof(UIOptions.RegisterEndpoints)] = "hands a package the host's endpoint builder",
    };

    /// <summary>The properties that are read and not set, with who reads each.</summary>
    private static readonly Dictionary<string, string> ReadBack = new()
    {
        [nameof(HtmlShellOptions.HeadTags)] = "a package leaves out the script the app already brings",
    };

    /// <summary>Every class whose settings are read from a section of the app's configuration, which it names itself.</summary>
    private static IEnumerable<Type> SettingsClasses =>
        new[] { typeof(UIOptions), typeof(GtmOptions), typeof(ImageOptimizationOptions) }
            .SelectMany(type => type.Assembly.GetExportedTypes())
            .Where(type => type.GetField("SectionName") is { IsLiteral: true })
            .Except(Builders);

    public static TheoryData<Type> BuilderTypes => new(Builders);

    public static TheoryData<Type> SettingsTypes => new(SettingsClasses);

    private static IEnumerable<MethodInfo> MethodsOf(Type type) =>
        type.GetMethods(Declared).Where(method => !method.IsSpecialName);

    [Theory]
    [MemberData(nameof(BuilderTypes))]
    public void AMethod_ChoosesAFeature_AddsToAList_OrConfiguresAnObject(Type type)
    {
        string[] verbs = ["Use", "Add", "Allow", "Configure"];

        MethodsOf(type).Select(method => method.Name).Distinct()
            .Where(name => !Actions.ContainsKey(name) && !verbs.Any(name.StartsWith))
            .Should().BeEmpty("a feature is chosen with Use…, a list is added to with Add… or Allow…, and an object of settings "
                + "is configured with Configure…");
    }

    /// <summary>A method that takes nothing turns something on or off, and a switch is a property: configuration can say
    /// it, and nothing says it twice.</summary>
    [Theory]
    [MemberData(nameof(BuilderTypes))]
    public void AMethodThatTakesNothing_IsASwitch_AndASwitchIsAProperty(Type type) =>
        MethodsOf(type).Where(method => method.GetParameters().Length == 0 && !method.IsGenericMethod)
            .Select(method => method.Name).Should().BeEmpty();

    [Theory]
    [MemberData(nameof(BuilderTypes))]
    public void NoMethod_SpellsAPropertyAgain(Type type)
    {
        var properties = type.GetProperties(Declared).Select(property => property.Name).ToList();

        MethodsOf(type).Select(method => method.Name)
            .Where(name => properties.Any(property => name.EndsWith(property, StringComparison.Ordinal)))
            .Should().BeEmpty("one setting has one door");
    }

    /// <summary>
    /// A property is one value the app says. A list the class hands out is a second way of adding to it, and an object it
    /// hands out a second way of configuring it.
    /// </summary>
    [Theory]
    [MemberData(nameof(BuilderTypes))]
    public void AProperty_IsOneValueTheAppSets(Type type)
    {
        static bool IsOneValue(Type value)
        {
            var bare = Nullable.GetUnderlyingType(value) ?? value;
            return bare.IsPrimitive || bare.IsEnum || bare == typeof(string) || bare == typeof(TimeSpan);
        }

        type.GetProperties(Declared).Where(property => !ReadBack.ContainsKey(property.Name))
            .Where(property => !IsOneValue(property.PropertyType) || property.SetMethod is not { IsPublic: true })
            .Select(property => property.Name)
            .Should().BeEmpty();
    }

    /// <summary>A settings class is what a section of <c>appsettings.json</c> holds: its properties, each one the binder
    /// sets, or a list it adds to, and nothing else.</summary>
    [Theory]
    [MemberData(nameof(SettingsTypes))]
    public void ASettingsClass_IsPropertiesAlone(Type type)
    {
        MethodsOf(type).Select(method => method.Name).Should().BeEmpty("a method would say again what a property says");
        type.GetProperties(Declared)
            .Where(property => property.SetMethod is not { IsPublic: true } && property.PropertyType != typeof(IList<string>))
            .Select(property => property.Name).Should().BeEmpty("configuration sets each one");
    }

    [Fact]
    public void TheSettingsClasses_AreTheOnesTheRuleWasWrittenFor() =>
        SettingsClasses.Should().Contain([typeof(ThemeCookieOptions), typeof(GtmOptions), typeof(ImageOptimizationOptions)]);

    [Fact]
    public void AMemberListedAsAnException_IsStillThere()
    {
        MethodsOf(typeof(UIOptions)).Select(method => method.Name).Should().Contain(Actions.Keys);
        typeof(HtmlShellOptions).GetProperties(Declared).Select(property => property.Name).Should().Contain(ReadBack.Keys);
    }

    // ---- Configuration says every switch, and the code's word stands over it.

    public static TheoryData<string> Switches =>
        new(typeof(UIOptions).GetProperties(Declared).Select(property => property.Name));

    [Theory]
    [MemberData(nameof(Switches))]
    public void EverySwitch_IsReadFromConfiguration_UnderTheCode(string name)
    {
        var property = typeof(UIOptions).GetProperty(name)!;
        var unsaid = (bool?)property.GetValue(ConfiguredOptions.Of()) ?? false;
        var key = $"{UIOptions.SectionName}:{name}";

        property.GetValue(ConfiguredOptions.Of(null, (key, (!unsaid).ToString()))).Should().Be(!unsaid,
            $"{key} says it where the code says nothing");
        property.GetValue(ConfiguredOptions.Of(options => property.SetValue(options, unsaid), (key, (!unsaid).ToString())))
            .Should().Be(unsaid, "what Program.cs says stands over configuration");
    }

    /// <summary>A value that is none stops the app as it starts, by its key: read as the default, an app that meant to turn
    /// server rendering off would go on rendering.</summary>
    [Fact]
    public void ASwitchThatIsNeitherOnNorOff_StopsTheAppNamingItsKey()
    {
        var start = () => ConfiguredOptions.Services(null, ("Eq:UI:ServerRendering", "no thanks"))
            .GetRequiredService<IStartupValidator>().Validate();

        start.Should().Throw<InvalidOperationException>().WithMessage("*Eq:UI:ServerRendering*");
    }

    // ---- The theme's cookie.

    [Fact]
    public void TheThemesCookie_IsReadFromConfiguration_UnderTheCode()
    {
        var configured = ConfiguredOptions.Of(null, ("Eq:ThemeCookie:Name", "acme-theme"), ("Eq:ThemeCookie:Days", "30"));
        var said = ConfiguredOptions.Of(options => options.ConfigureThemeCookie(cookie => cookie.Days = 7),
            ("Eq:ThemeCookie:Name", "acme-theme"), ("Eq:ThemeCookie:Days", "30"));

        (configured.ThemeCookie!.Name, configured.ThemeCookie.Days).Should().Be(("acme-theme", 30));
        (said.ThemeCookie!.Name, said.ThemeCookie.Days).Should().Be(("acme-theme", 7));
        ConfiguredOptions.Of(null, ("Eq:ThemeCookie:Enabled", "false")).ThemeCookie.Should().BeNull();
    }

    [Theory]
    [InlineData("Eq:ThemeCookie:Name", "acme theme")]
    [InlineData("Eq:ThemeCookie:Name", "theme;")]
    [InlineData("Eq:ThemeCookie:Name", "")]
    [InlineData("Eq:ThemeCookie:Days", "0")]
    public void ACookieNoBrowserWouldKeep_StopsTheAppNamingItsKey(string key, string value)
    {
        var start = () => ConfiguredOptions.Services(null, (key, value)).GetRequiredService<IStartupValidator>().Validate();

        start.Should().Throw<OptionsValidationException>().WithMessage($"*{key}*");
    }

    // ---- The shell is written once the app's services are known.

    /// <summary>The order the lambdas were added in is the order they run in, an app's and its packages' alike, and one
    /// that reads a service meets the app's own configuration.</summary>
    [Fact]
    public void TheShellsLambdas_RunInOrder_OverTheAppsServices()
    {
        var options = ConfiguredOptions.Of(ui => ui
                .ConfigureHtmlShell(shell => shell.Title = "first")
                .ConfigureHtmlShell((services, shell) =>
                    shell.Title += ", " + services.GetRequiredService<IOptions<ThemeCookieOptions>>().Value.Name),
            ("Eq:ThemeCookie:Name", "acme-theme"));

        options.HtmlShell.Title.Should().Be("first, acme-theme");
    }

    /// <summary>A package's <c>Use…</c> on the built application adds to the shell the app already has.</summary>
    [Fact]
    public void AShellConfiguredAfterTheAppWasBuilt_IsAddedTo()
    {
        var options = ConfiguredOptions.Of(ui => ui.ConfigureHtmlShell(shell => shell.Title = "The app"));

        options.ConfigureHtmlShell(shell => shell.AddScript("/late.js"));

        options.HtmlShell.Title.Should().Be("The app");
        options.HtmlShell.HeadTags.Should().ContainSingle(tag => tag.Attributes["src"] == "/late.js");
    }

    /// <summary>A container named after the app was built had its settings registered nowhere, and loaded with the defaults.</summary>
    [Fact]
    public void WhatNeedsTheAppsServices_IsRefusedOnceTheyAreBuilt()
    {
        var options = ConfiguredOptions.Of();

        var late = () => options.UseGtm("GTM-ABC1234", gtm => gtm.DataLayerName = "eqData");

        late.Should().Throw<InvalidOperationException>().WithMessage("*AddUI*");
    }

    /// <summary>A provider built on the way, to read one option, does not end what the next <c>AddUI</c> call may say.</summary>
    [Fact]
    public void AnAddUICall_AfterAProviderWasBuiltFromTheServices_IsStillHeard()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<Microsoft.Extensions.Configuration.IConfiguration>(new Microsoft.Extensions.Configuration.ConfigurationBuilder().Build());
        services.AddUI();
        services.BuildServiceProvider().GetRequiredService<UIOptions>();

        services.AddUI(options => options.UseGtm("GTM-ABC1234", gtm => gtm.DataLayerName = "eqData"));

        services.BuildServiceProvider().GetRequiredService<UIOptions>().HtmlShell.HeadTags
            .Should().Contain(tag => tag.Content!.Contains("eqData"));
    }

    // ---- The shell is every page's, so an address in it is the same from each.

    [Theory]
    [InlineData("css/app.css")]
    [InlineData("./app.css")]
    [InlineData("~/css/app.css")]
    [InlineData("localhost:5000/app.css")]
    public void AnAddressReadFromThePageItStandsIn_IsRefused(string address)
    {
        var shell = new HtmlShellOptions();

        shell.Invoking(it => it.AddStylesheet(address)).Should().Throw<ArgumentException>().WithMessage($"*{address}*");
        shell.Invoking(it => it.AddScript(address)).Should().Throw<ArgumentException>().WithMessage($"*{address}*");
    }

    [Theory]
    [InlineData("/css/app.css")]
    [InlineData("//cdn.example/app.css")]
    [InlineData("https://cdn.example/app.css")]
    public void AnAddressThatIsTheSameFromEveryPage_IsWrittenAsItIs(string address)
    {
        var shell = new HtmlShellOptions().AddStylesheet(address).AddScript(address);

        shell.HeadTags.Select(tag => tag.Attributes.GetValueOrDefault("href") ?? tag.Attributes["src"]).Should().Equal(address, address);
    }

    [Theory]
    [InlineData("fonts.gstatic.com")]
    [InlineData("/fonts")]
    public void AnOriginThatNamesNoSite_IsRefused(string origin) =>
        new HtmlShellOptions().Invoking(it => it.AddPreconnect(origin)).Should().Throw<ArgumentException>().WithMessage($"*{origin}*");

    [Fact]
    public void TheShellReadBeforeTheAppsServices_IsRefused_RatherThanAnsweredWithoutWhatTheAppSays()
    {
        var read = () => new UIOptions().ConfigureHtmlShell(shell => shell.Title = "The app").HtmlShell;

        read.Should().Throw<InvalidOperationException>();
    }
}
