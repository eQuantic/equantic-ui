using System.Text.RegularExpressions;
using FluentAssertions;

namespace eQuantic.UI.Compiler.Tests.ReferencedProjects;

/// <summary>
/// An app that registers its own class for a capability of the SDK's (<c>AddSingleton&lt;IConsent, ShopConsent&gt;()</c>) gets
/// that class in the browser too, for the code it writes and for the components of the library that ask for the capability
/// themselves (#2967). The line replaced the SDK's answer on the server and on Photon, and the browser went on answering with
/// its own class, with nothing said.
/// <para>
/// The manifest is a set as the runtime's build writes one: the consent banner reaches the browser's class through a chunk the
/// two share, which is where a component that asks by itself is read from.
/// </para>
/// </summary>
public sealed class AnAppsOwnCapabilityTests : IDisposable
{
    private const string Manifest =
        """
        {
          "set": "0123456789abcdef",
          "core": ["$eq$starts", "$eq$equals", "$eq$json", "$eq$withPatch", "$eq$hash$combine", "$eq$hash$of", "$eq$text$plain", "$eq$text$record",
                   "$eq$services$provide", "$eq$services$resolve", "$eq$exceptions$create", "$eq$exceptions$raise",
                   "Text", "Column", "StatelessComponent", "VisualNode", "BuildContext"],
          "entries": {
            "CookieConsent": "CookieConsent", "WebConsent": "WebConsent", "WebAppStorage": "WebAppStorage",
            "WebClock": "WebClock", "WebTextClipboard": "WebTextClipboard"
          },
          "closure": ["runtime.js"],
          "devClosure": ["runtime.dev.js"],
          "imports": {
            "CookieConsent.js": ["runtime.js", "chunks/consent.js"], "WebConsent.js": ["runtime.js", "chunks/consent.js"],
            "WebAppStorage.js": [], "WebClock.js": [], "WebTextClipboard.js": [], "chunks/consent.js": ["runtime.js"], "runtime.js": []
          },
          "capabilities": {
            "IAppStorage": { "class": "WebAppStorage", "file": "WebAppStorage.js" },
            "IClock": { "class": "WebClock", "file": "WebClock.js" },
            "IConsent": { "class": "WebConsent", "file": "chunks/consent.js" },
            "ITextClipboard": { "class": "WebTextClipboard", "file": "WebTextClipboard.js" }
          }
        }
        """;

    /// <summary>What an app's server calls to register the SDK's answers, declared here as an app's build sees it, since this
    /// suite references no server (the conformance suite binds the real one).</summary>
    private const string Server =
        """
        using Microsoft.Extensions.DependencyInjection;

        namespace eQuantic.UI.Server;

        public static class UIExtensions
        {
            public static IServiceCollection AddUI(this IServiceCollection services) => services;
        }
        """;

    private const string Consent =
        """
        using eQuantic.UI.Primitives;

        namespace App;

        public sealed class ShopConsent : IConsent
        {
            public ConsentState State { get; private set; }
            public void Grant() => State = ConsentState.Granted;
            public void Deny() => State = ConsentState.Denied;
        }
        """;

    /// <summary>A page that asks for the consent, and one that draws the banner, which asks for it itself.</summary>
    private const string Pages =
        """
        using eQuantic.UI.Components;
        using eQuantic.UI.Primitives;

        namespace App.Screens;

        [Page("/asks")]
        public sealed class Asks(IConsent consent) : StatelessComponent
        {
            public override VisualNode Build(ComponentContext context) =>
                new Text(consent.State == ConsentState.Granted ? "yes" : "no", TypeRole.BodyM);
        }

        [Page("/draws")]
        public sealed class Draws : StatelessComponent
        {
            public override VisualNode Build(ComponentContext context) => new CookieConsent();
        }
        """;

    private readonly string _manifest = Path.Combine(Path.GetTempPath(), $"eq-own-capability-{Guid.NewGuid():N}.json");
    private readonly List<Solution> _solutions = [];

    public AnAppsOwnCapabilityTests() => File.WriteAllText(_manifest, Manifest);

    public void Dispose()
    {
        foreach (var solution in _solutions) solution.Dispose();
        File.Delete(_manifest);
    }

    private static string Program(string registrations) =>
        $$"""
        using App;
        using eQuantic.UI.Primitives;
        using eQuantic.UI.Server;
        using Microsoft.Extensions.DependencyInjection;
        using Microsoft.Extensions.DependencyInjection.Extensions;

        var services = new ServiceCollection();
        {{registrations}}
        """;

    private Built Build(string registrations, string types = Consent, string pages = Pages) =>
        Build(new Solution().App("App", files:
            [("Program.cs", Program(registrations)), ("Server.cs", Server), ("Types.cs", types), ("Pages.cs", pages)]));

    private Built Build(Solution solution)
    {
        _solutions.Add(solution);
        return solution.Build(runtimeModules: _manifest);
    }

    private static string Module(Built built, string name) =>
        built.Module(name) ?? throw new InvalidOperationException($"the build wrote no module {name}: {built.Errors}");

    /// <summary>What the module runs as it loads: the lines between its imports and what it declares.</summary>
    private static string Opening(string module) =>
        string.Join('\n', module.Split('\n').TakeWhile(line => !line.StartsWith("export ", StringComparison.Ordinal))
            .Where(line => line.Length > 0 && !line.StartsWith("import ", StringComparison.Ordinal)));

    private const string AppsConsent = "$eq$services$provide('IConsent', () => new ShopConsent(), 'singleton')";
    private const string BrowsersConsent = "$eq$services$provide('IConsent', () => new $WebConsent(), 'singleton')";

    /// <summary>The app's class answers in the browser: the page builds it, imports it, and brings nothing of the browser's.</summary>
    private static void TheAppsAnswers(Built built)
    {
        built.Errors.Should().NotContain("error EQ");
        Module(built, "Asks").Should().Contain(AppsConsent).And.Contain("import { ShopConsent } from \"./ShopConsent\";")
            .And.NotContain("WebConsent");
        built.Module("ShopConsent").Should().NotBeNull("the page imports it");
        Opening(Module(built, "Draws")).Should().Be(AppsConsent + ";");
    }

    /// <summary>The browser's own class answers, and the module that draws the banner says nothing, since the banner builds it.</summary>
    private static void TheBrowsersAnswers(Built built)
    {
        built.Errors.Should().NotContain("error EQ");
        Module(built, "Asks").Should().Contain(BrowsersConsent).And.Contain("import { WebConsent as $WebConsent } from \"@equantic/runtime/WebConsent.js\";");
        built.Module("ShopConsent").Should().BeNull("no module of the browser's names it");
        Opening(Module(built, "Draws")).Should().BeEmpty();
    }

    private static void IsRefused(Built built, string says)
    {
        built.Errors.Should().Contain("error EQ2116").And.Contain(says).And.Contain("[ServerOnly]");
        built.Failed.Should().BeTrue();
    }

    [Theory]
    [InlineData("services.AddUI(); services.AddSingleton<IConsent, ShopConsent>();")]
    [InlineData("services.AddSingleton<IConsent, ShopConsent>(); services.AddUI();")]
    [InlineData("services.AddUI().AddSingleton<IConsent, ShopConsent>();")]
    [InlineData("services.AddUI(); services.AddSingleton(typeof(IConsent), typeof(ShopConsent));")]
    [InlineData("services.TryAddSingleton<IConsent, ShopConsent>(); services.AddUI();")]
    [InlineData("services.TryAddSingleton<IConsent, ShopConsent>();")]
    [InlineData("services.AddUI(); Register(services); static void Register(IServiceCollection to) => to.AddSingleton<IConsent, ShopConsent>();")]
    public void TheClassTheAppRegisters_AnswersInTheBrowserToo(string registrations) => TheAppsAnswers(Build(registrations));

    [Theory]
    [InlineData("services.AddUI();")]
    // The server registered its own before, so the line registers nothing there either.
    [InlineData("services.AddUI(); services.TryAddSingleton<IConsent, ShopConsent>();")]
    // The code says no more than the interface.
    [InlineData("services.AddUI(); services.AddSingleton<IConsent>(Made); static IConsent Made(System.IServiceProvider from) => new ShopConsent();")]
    public void WhereTheAppRegistersNoClassTheBuildKnows_TheBrowsersAnswers(string registrations) => TheBrowsersAnswers(Build(registrations));

    /// <summary>The one way to have two answers: the class that keeps the answer in the person's session is the server's alone.</summary>
    [Fact]
    public void AClassMarkedServerOnly_AnswersOnTheServerAlone() =>
        TheBrowsersAnswers(Build("services.AddUI(); services.AddScoped<IConsent, ShopConsent>();",
            """
            using eQuantic.UI.Primitives;

            namespace App;

            [ServerOnly]
            public sealed class ShopConsent : IConsent
            {
                public ConsentState State => File.Exists("consent") ? ConsentState.Granted : ConsentState.Unknown;
                public void Grant() => File.WriteAllText("consent", "yes");
                public void Deny() => File.Delete("consent");
            }
            """));

    /// <summary>A class that reads a file answered on the server alone until now, and its module says what keeps it there.</summary>
    [Fact]
    public void AClassOnlyTheServerCanRun_FailsTheBuildWhereItDoesIt_AndIsToldTheMark()
    {
        var built = Build("services.AddUI(); services.AddScoped<IConsent, ShopConsent>();",
            """
            using eQuantic.UI.Primitives;

            namespace App;

            public sealed class ShopConsent : IConsent
            {
                public ConsentState State => File.Exists("consent") ? ConsentState.Granted : ConsentState.Unknown;
                public void Grant() { }
                public void Deny() { }
            }
            """);

        built.Failed.Should().BeTrue();
        built.ErrorsIn("App").Should().Contain(line => line.Contains("Types.cs(7,")
            && line.Contains("The app registers ShopConsent for IConsent, so it answers in the browser too.")
            && line.Contains("Mark ShopConsent with [ServerOnly]"));
    }

    [Theory]
    [InlineData("services.AddSingleton<IConsent>(_ => new ShopConsent());")]
    [InlineData("services.AddSingleton<IConsent>(_ => { var made = new ShopConsent(); return made; });")]
    [InlineData("services.AddSingleton<IConsent>(_ => (IConsent)new ShopConsent());")]
    [InlineData("services.AddSingleton<IConsent>(Made); static ShopConsent Made(System.IServiceProvider from) => new ShopConsent();")]
    [InlineData("services.AddSingleton<IConsent>(new ShopConsent());")]
    [InlineData("services.AddSingleton<IConsent, ShopConsent>(_ => new ShopConsent());")]
    [InlineData("services.AddSingleton(typeof(IConsent), new ShopConsent());")]
    [InlineData("services.AddSingleton<ShopConsent>(); services.AddSingleton<IConsent>(from => from.GetRequiredService<ShopConsent>());")]
    public void AClassOfTheAppsTheServerBuildsItself_IsRefused(string registrations) =>
        IsRefused(Build("services.AddUI(); " + registrations), "Register the class itself, builder.Services.AddSingleton<IConsent, ShopConsent>()");

    [Fact]
    public void TwoClassesForOneCapability_AreRefused() =>
        IsRefused(Build("services.AddUI(); services.AddSingleton<IConsent, ShopConsent>(); services.AddSingleton<IConsent, OtherConsent>();",
            Consent + Other()), "The app registers IConsent more than once");

    [Fact]
    public void TwoClassesOfWhichOneIsTheServers_AreTwoAnswers() =>
        TheAppsAnswers(Build("services.AddUI(); services.AddSingleton<IConsent, ShopConsent>(); services.AddSingleton<IConsent, OtherConsent>();",
            Consent + Other("[ServerOnly]")));

    private static string Other(string mark = "") =>
        $$"""


        {{mark}}
        public sealed class OtherConsent : IConsent
        {
            public ConsentState State => ConsentState.Denied;
            public void Grant() { }
            public void Deny() { }
        }
        """;

    /// <summary>Which runs first decides whether it registers anything, and the build does not follow the calls.</summary>
    [Fact]
    public void ATryAddWhoseTurnTheBuildCannotTell_IsRefused_WithTheLineThatAnswersEitherWay() =>
        IsRefused(Build("services.AddUI(); Register(services); static void Register(IServiceCollection to) => to.TryAddScoped<IConsent, ShopConsent>();"),
            "Write AddScoped, which answers whichever runs first");

    [Theory]
    [InlineData("AddScoped", "scoped")]
    [InlineData("AddTransient", "transient")]
    public void TheLifetimeIsTheOneTheAppWrites(string method, string lifetime)
    {
        var built = Build($"services.AddUI(); services.{method}<IConsent, ShopConsent>();");

        var written = $"$eq$services$provide('IConsent', () => new ShopConsent(), '{lifetime}')";
        Module(built, "Asks").Should().Contain(written);
        Opening(Module(built, "Draws")).Should().Be(written + ";");
    }

    /// <summary>Each shape of module is written by a path of its own, and any of them may draw the banner.</summary>
    [Theory]
    [InlineData("Shell")]
    [InlineData("Section")]
    [InlineData("Sections$banner")]
    [InlineData("Row")]
    public void EveryShapeOfModuleThatDrawsTheBanner_RegistersTheAppsClass(string name)
    {
        var built = Build("services.AddUI(); services.AddSingleton<IConsent, ShopConsent>();", pages:
            """
            using eQuantic.UI.Components;
            using eQuantic.UI.Primitives;

            namespace App.Screens;

            public sealed record Row(string Title)
            {
                public VisualNode Banner() => new CookieConsent();
            }

            public sealed class Section
            {
                public VisualNode Banner() => new CookieConsent();
            }

            public static class Sections
            {
                public static VisualNode Banner() => new CookieConsent();
            }

            [Page("/shell")]
            public sealed class Shell : StatelessComponent
            {
                public override VisualNode Build(ComponentContext context) => new Column(gap: Space.S1)
                {
                    new Row("a").Banner(), new Section().Banner(), Sections.Banner(), new CookieConsent(),
                };
            }
            """);

        built.Errors.Should().NotContain("error EQ");
        var module = Module(built, name);
        Opening(module).Should().Be(AppsConsent + ";");
        module.Should().Contain("import { ShopConsent } from \"./ShopConsent\";");
        Regex.Matches(module, "from \"@equantic/runtime\";").Should().HaveCount(1, "a module is imported from once");
        module.IndexOf("ShopConsent(), 'singleton');", StringComparison.Ordinal).Should().BeGreaterThan(module.LastIndexOf("import ", StringComparison.Ordinal))
            .And.BeLessThan(module.IndexOf("export ", StringComparison.Ordinal));
    }

    /// <summary>What the class takes is built with it, a capability of the browser's own included, and its modules are imported.</summary>
    [Fact]
    public void WhatTheClassTakes_ComesWithIt()
    {
        var built = Build("services.AddUI(); services.AddSingleton<IConsent, ShopConsent>(); services.AddSingleton<ICountry, Country>();",
            """
            using eQuantic.UI.Primitives;

            namespace App;

            public interface ICountry { bool Asks { get; } }

            public sealed class Country : ICountry { public bool Asks => true; }

            public sealed class ShopConsent(IAppStorage storage, ICountry country) : IConsent
            {
                public ConsentState State => country.Asks && storage.Get("consent") is null ? ConsentState.Unknown : ConsentState.Granted;
                public void Grant() => storage.Set("consent", "yes");
                public void Deny() => storage.Remove("consent");
            }
            """);

        built.Errors.Should().NotContain("error EQ");
        var draws = Module(built, "Draws");
        Opening(draws).Should().Be("$eq$services$provide('IConsent', () => new ShopConsent("
            + "$eq$services$resolve($eq$services$provide('IAppStorage', () => new $WebAppStorage(), 'singleton')), "
            + "$eq$services$resolve($eq$services$provide('ICountry', () => new Country(), 'singleton'))), 'singleton');");
        draws.Should().Contain("import { WebAppStorage as $WebAppStorage } from \"@equantic/runtime/WebAppStorage.js\";")
            .And.Contain("import { Country } from \"./Country\";");
        built.Module("Country").Should().NotBeNull();
    }

    /// <summary>The browser answered before the app wrote its class, so a class that needs what no browser has would trade an
    /// answer for a page that throws.</summary>
    [Theory]
    [InlineData("Http.IRequest request", "Http.IRequest", true)]
    [InlineData("ISecretStore secrets", "ISecretStore", true)]
    [InlineData("string cookie", "string cookie", true)]
    [InlineData("Http.IRequest? request", "", false)]
    public void AClassThatTakesWhatNoBrowserHas_IsRefused(string parameter, string names, bool refused)
    {
        var solution = new Solution()
            .Package("Http", ("Request.cs", "namespace Http;\n\npublic interface IRequest { string? Cookie { get; } }\n"))
            .App("App", references: ["Http"], files:
            [
                ("Program.cs", Program("services.AddUI(); services.AddScoped<IConsent, ShopConsent>();")),
                ("Server.cs", Server),
                ("Pages.cs", Pages),
                ("Types.cs",
                    $$"""
                    #nullable enable
                    using eQuantic.UI.Primitives;

                    namespace App;

                    public sealed class ShopConsent({{parameter}}) : IConsent
                    {
                        public ConsentState State => {{parameter.Split(' ')[1]}} is null ? ConsentState.Unknown : ConsentState.Granted;
                        public void Grant() { }
                        public void Deny() { }
                    }
                    """),
            ]);
        var built = Build(solution);

        if (refused) IsRefused(built, names.Split('.')[^1]);
        else built.Errors.Should().NotContain("error EQ");
    }

    /// <summary>A class over a package's, or one that takes a class of the server's, has no module that loads (#2958), and it
    /// answered on the server alone until the app's own classes answered here: each reason says the mark that leaves it there.</summary>
    [Theory]
    [InlineData("ShopConsent : Http.Session, IConsent", "error EQ2004: 'Http.Session'")]
    [InlineData("ShopConsent(Vault vault) : IConsent", "error EQ2010: 'App.Vault'")]
    public void AClassNoModuleCouldLoadFor_IsRefused_AndIsToldTheMark(string declared, string reason)
    {
        var built = Build(new Solution()
            .Package("Http", ("Session.cs", "namespace Http;\n\npublic class Session { public string? Id { get; set; } }\n"))
            .App("App", references: ["Http"], files:
            [
                ("Program.cs", Program("services.AddUI(); services.AddSingleton<Vault>(); services.AddScoped<IConsent, ShopConsent>();")),
                ("Server.cs", Server),
                ("Pages.cs", Pages),
                ("Types.cs",
                    $$"""
                    using eQuantic.UI.Primitives;

                    namespace App;

                    [ServerOnly]
                    public sealed class Vault { }

                    public sealed class {{declared}}
                    {
                        public ConsentState State => ConsentState.Unknown;
                        public void Grant() { }
                        public void Deny() { }
                    }
                    """),
            ]));

        built.Failed.Should().BeTrue();
        built.ErrorsIn("App").Should().Contain(line => line.Contains("Pages.cs(") && line.Contains(reason))
            .And.OnlyContain(line => line.Contains("Mark ShopConsent with [ServerOnly] if it is the server's answer alone"));
    }

    /// <summary>The interface of the app's own domain that carries a capability's name is another service, beside the one the
    /// app registers for the capability.</summary>
    [Fact]
    public void AnInterfaceOfTheAppsWithTheNameOfACapability_IsAnotherService()
    {
        var built = Build("""
            services.AddUI();
            services.AddSingleton<eQuantic.UI.Primitives.IClock, App.Ticks>();
            services.AddSingleton<App.Shifts.IClock, App.Shifts.ShiftClock>();
            """,
            """
            using System;
            using eQuantic.UI.Primitives;

            namespace App
            {
                public sealed class Ticks : IClock
                {
                    public IDisposable Every(TimeSpan interval, Action onTick) => throw new NotSupportedException();
                }
            }

            namespace App.Shifts
            {
                public interface IClock { int Hour { get; } }

                public sealed class ShiftClock(eQuantic.UI.Primitives.IClock ticks) : IClock
                {
                    public int Hour => ticks is null ? 0 : 8;
                }
            }
            """,
            """
            using eQuantic.UI.Primitives;

            namespace App.Screens;

            [Page("/shift")]
            public sealed class Shift(App.Shifts.IClock clock) : StatelessComponent
            {
                public override VisualNode Build(ComponentContext context) => new Text(clock.Hour > 7 ? "open" : "closed", TypeRole.BodyM);
            }
            """);

        built.Errors.Should().NotContain("error EQ");
        Module(built, "Shift").Should().Contain("$eq$services$provide('global::App.Shifts.IClock', () => new ShiftClock("
            + "$eq$services$resolve($eq$services$provide('IClock', () => new Ticks(), 'singleton'))), 'singleton')")
            .And.NotContain("WebClock");
    }

    /// <summary>A class that wraps the answer it replaces needs itself, in .NET's container as in the browser's.</summary>
    [Fact]
    public void AClassThatTakesTheCapabilityItAnswers_IsRefused() =>
        IsRefused(Build("services.AddUI(); services.AddSingleton<IConsent, ShopConsent>();",
            """
            using eQuantic.UI.Primitives;

            namespace App;

            public sealed class ShopConsent(IConsent inner) : IConsent
            {
                public ConsentState State => inner.State;
                public void Grant() => inner.Grant();
                public void Deny() => inner.Deny();
            }
            """), "its registration depends on itself through IConsent → IConsent");

    private const string Banner =
        """
        using eQuantic.UI.Components;
        using eQuantic.UI.Primitives;

        namespace Shop;

        public sealed class Banner : StatelessComponent
        {
            public override VisualNode Build(ComponentContext context) => new CookieConsent();
        }
        """;

    /// <summary>A referenced project draws the banner and the app registers its class, which no module of the app's names.</summary>
    [Fact]
    public void ABannerDrawnByAReferencedProject_BringsTheAppsClass()
    {
        var built = Build(new Solution().Library("Shop", files: [("Banner.cs", Banner)]).App("App", references: ["Shop"], files:
        [
            ("Program.cs", Program("services.AddUI(); services.AddSingleton<IConsent, ShopConsent>();")),
            ("Server.cs", Server),
            ("Types.cs", Consent),
            ("Pages.cs", """
                using eQuantic.UI.Primitives;

                namespace App.Screens;

                [Page("/")]
                public sealed class Home : StatelessComponent
                {
                    public override VisualNode Build(ComponentContext context) => new Shop.Banner();
                }
                """),
        ]));

        built.Errors.Should().NotContain("error EQ");
        Opening(Module(built, "Banner")).Should().Be(AppsConsent + ";");
        built.Module("ShopConsent").Should().NotBeNull("a module of the library's imports it, and none of the app's does");
        Opening(Module(built, "Home")).Should().BeEmpty("the module that imports the banner is the library's");
    }

    /// <summary>The class is a referenced project's, and the module that builds it is found by what wrote it.</summary>
    [Fact]
    public void AClassOfAReferencedProject_AnswersTheAppsBanner()
    {
        var built = Build(new Solution().Library("Shop", files: [("Consent.cs", Consent.Replace("namespace App;", "namespace Shop;"))])
            .App("App", references: ["Shop"], files:
            [
                ("Program.cs", Program("services.AddUI(); services.AddSingleton<IConsent, Shop.ShopConsent>();")),
                ("Server.cs", Server),
                ("Pages.cs", Pages),
                ("Types.cs", "namespace App;\n\npublic static class None { }\n"),
            ]));

        TheAppsAnswers(built);
    }

    /// <summary>The library draws its own <c>Order</c>, and the app has an entity of that name no page uses: the import is the
    /// library's, and the app's stays on the server.</summary>
    [Fact]
    public void ALibrarysOwnType_IsNotTheAppsOfTheSameName()
    {
        var built = Build(new Solution().Library("Shop", files:
            [
                ("Order.cs", "namespace Shop;\n\npublic sealed record Order(string Number);\n"),
                ("Card.cs", """
                    using eQuantic.UI.Primitives;

                    namespace Shop;

                    public sealed class Card : StatelessComponent
                    {
                        public override VisualNode Build(ComponentContext context) => new Text(new Order("7").Number, TypeRole.BodyM);
                    }
                    """),
            ]).App("App", references: ["Shop"], files:
            [
                ("Order.cs", "namespace App.Data;\n\npublic sealed class Order\n{\n    public string Read() => System.IO.File.ReadAllText(\"orders\");\n}\n"),
                ("Pages.cs", """
                    using eQuantic.UI.Primitives;

                    namespace App.Screens;

                    [Page("/")]
                    public sealed class Home : StatelessComponent
                    {
                        public override VisualNode Build(ComponentContext context) => new Shop.Card();
                    }
                    """),
            ]));

        built.Errors.Should().NotContain("error EQ");
        Module(built, "Order").Should().Contain("number");
    }

    /// <summary>The container hands out the last line on the server, and the browser would build the only class it can name.</summary>
    [Theory]
    [InlineData("services.AddSingleton<IConsent, Vendor.CloudConsent>(); services.AddSingleton<IConsent, ShopConsent>();")]
    [InlineData("services.AddSingleton<IConsent, ShopConsent>(); services.AddSingleton<IConsent>(Vendor.CloudConsent.Made);")]
    public void AClassTheBuildCannotName_BesideTheApps_IsASecondAnswer(string registrations)
    {
        var built = Build(new Solution()
            .Package("Vendor", ("Cloud.cs", """
                namespace Vendor;

                public sealed class CloudConsent : eQuantic.UI.Primitives.IConsent
                {
                    public eQuantic.UI.Primitives.ConsentState State => default;
                    public void Grant() { }
                    public void Deny() { }
                    public static eQuantic.UI.Primitives.IConsent Made(System.IServiceProvider from) => new CloudConsent();
                }
                """))
            .App("App", references: ["Vendor"], files:
                [("Program.cs", Program("services.AddUI(); " + registrations)), ("Server.cs", Server), ("Types.cs", Consent), ("Pages.cs", Pages)]));

        IsRefused(built, "The app registers IConsent more than once");
    }

    /// <summary>A library's extension registers the class, and the app that calls it writes the line again.</summary>
    [Fact]
    public void OneClassRegisteredByTheLibraryAndByTheApp_IsOneAnswer()
    {
        var built = Build(new Solution()
            .Package("Http", ("Request.cs", "namespace Http;\n\npublic interface IRequest { string? Cookie { get; } }\n"))
            .Library("Shop", references: ["Http"], files:
            [
                ("Consent.cs", Consent.Replace("namespace App;", "namespace Shop;")),
                ("Uses.cs", "namespace Shop;\n\npublic static class Uses { public static Http.IRequest? Last; }\n"),
                ("Services.cs", """
                    using eQuantic.UI.Primitives;
                    using Microsoft.Extensions.DependencyInjection;

                    namespace Shop;

                    public static class ShopServices
                    {
                        public static IServiceCollection AddShop(this IServiceCollection services) => services.AddSingleton<IConsent, ShopConsent>();
                    }
                    """),
            ]).App("App", references: ["Shop"], files:
            [
                ("Program.cs", Program("services.AddUI(); Shop.ShopServices.AddShop(services); services.AddSingleton<IConsent, Shop.ShopConsent>();")),
                ("Server.cs", Server), ("Pages.cs", Pages), ("Types.cs", "namespace App;\n\npublic static class None { }\n"),
            ]));

        TheAppsAnswers(built);
    }

    private const string Secrets =
        """
        using eQuantic.UI.Primitives;

        namespace App.Screens;

        [Page("/asks")]
        public sealed class Asks(ISecretStore secrets) : StatelessComponent
        {
            public override VisualNode Build(ComponentContext context) => new Text(secrets.Get("token") ?? "none", TypeRole.BodyM);
        }
        """;

    private static string Vault(string mark, string body) =>
        $$"""
        using eQuantic.UI.Primitives;

        namespace App;

        {{mark}}
        public sealed class Vault : ISecretStore
        {
            public string? Get(string key) => {{body}};
            public void Set(string key, string value) { }
            public void Remove(string key) { }
        }
        """;

    /// <summary>No browser keeps a secret, so the runtime has no class for it: the app's answers all the same.</summary>
    [Fact]
    public void ACapabilityNoBrowserHas_IsTheAppsToAnswer()
    {
        var built = Build("services.AddUI(); services.AddSingleton<ISecretStore, Vault>();", Vault("", "null"), Secrets);

        built.Errors.Should().NotContain("error EQ");
        Module(built, "Asks").Should().Contain("$eq$services$provide('ISecretStore', () => new Vault(), 'singleton')")
            .And.Contain("import { Vault } from \"./Vault\";");
    }

    [Fact]
    public void AVaultOnlyTheServerCanRead_IsToldTheMark_AndWithItStaysThere()
    {
        const string Reads = "System.IO.File.ReadAllText(key)";
        IsRefusedAtTheClass(Build("services.AddUI(); services.AddSingleton<ISecretStore, Vault>();", Vault("", Reads), Secrets));

        var marked = Build("services.AddUI(); services.AddSingleton<ISecretStore, Vault>();", Vault("[ServerOnly]", Reads), Secrets);
        marked.Errors.Should().NotContain("error EQ");
        marked.Module("Vault").Should().BeNull();

        static void IsRefusedAtTheClass(Built built)
        {
            built.Failed.Should().BeTrue();
            built.Errors.Should().Contain("The app registers Vault for ISecretStore").And.Contain("[ServerOnly]");
        }
    }

    /// <summary>A save that registers another class changes a method's body and no declaration, so the files it did not touch
    /// would be kept as they were, and every module says who answers.</summary>
    [Fact]
    public void AServedBuildWritesTheClassASaveRegisters()
    {
        var solution = new Solution().App("App", files:
            [("Startup.cs", Startup("ShopConsent")), ("Server.cs", Server), ("Types.cs", Consent + Other()), ("Pages.cs", Pages)]);
        var before = Build(solution);
        TheAppsAnswers(before);

        solution.Write("App", "Startup.cs", Startup("OtherConsent"));
        var (after, warm) = solution.Rebuild(before);

        warm.Should().BeTrue("only a body changed");
        after.Errors.Should().NotContain("error EQ");
        Module(after, "Asks").Should().Contain("new OtherConsent()").And.NotContain("ShopConsent");
        Opening(Module(after, "Draws")).Should().Contain("new OtherConsent()");
    }

    private static string Startup(string @class) =>
        $$"""
        using eQuantic.UI.Primitives;
        using eQuantic.UI.Server;
        using Microsoft.Extensions.DependencyInjection;

        namespace App;

        public static class Startup
        {
            public static void Register(IServiceCollection services)
            {
                services.AddUI();
                services.AddSingleton<IConsent, {{@class}}>();
            }
        }
        """;
}
