using FluentAssertions;

namespace eQuantic.UI.Compiler.Tests.ReferencedProjects;

/// <summary>
/// A component that takes an app's own service through its constructor gets it in the browser as it
/// does on the server and on Photon (#1335). The app writes the ordinary .NET registration once, in
/// <c>Program.cs</c>, and eqc reads the same line for the browser: every place browser code resolves
/// the service builds the class the registration names.
/// <para>
/// Before, the browser's container held the SDK's capabilities and nothing of the app's, so the
/// Wallet's screens rendered on the server and threw at hydration with "WalletApp needs
/// IWalletLedger, and this target has none", a message pointing at a host API that did not exist.
/// </para>
/// </summary>
public sealed class AnAppsOwnServiceTests : IClassFixture<AnAppsOwnServiceTests.BuiltOnce>
{
    private const string Rates =
        """
        namespace Wallet;

        public interface IRates
        {
            decimal Of(string currency);
        }

        public sealed class Rates : IRates
        {
            public decimal Of(string currency) => currency == "EUR" ? 1m : 0.9m;
        }
        """;

    private const string Ledger =
        """
        namespace Wallet;

        public interface ILedger
        {
            decimal Balance { get; }
        }

        public sealed class Ledger(IRates rates) : ILedger
        {
            public decimal Balance => 120m * rates.Of("EUR");
        }
        """;

    /// <summary>A second class of the ledger's interface, for an app that registers two.</summary>
    private const string OtherLedger =
        """

        public sealed class OtherLedger : ILedger
        {
            public decimal Balance => 0m;
        }
        """;

    /// <summary>Server code behind an interface of the app's: it writes a file.</summary>
    private const string Mail =
        """
        namespace Wallet;

        public interface IMail
        {
            void Send(string to);
        }

        public sealed class SmtpMail : IMail
        {
            public void Send(string to) => File.AppendAllText("outbox.txt", to);
        }
        """;

    /// <summary>A component of the library that takes the service itself, placed by the page.</summary>
    private const string BalanceCard =
        """
        using eQuantic.UI.Primitives;

        namespace Wallet;

        public sealed class BalanceCard(ILedger ledger) : StatelessComponent
        {
            public override VisualNode Build(ComponentContext context) =>
                Text(ledger.Balance.ToString(), TypeRole.Title, context.Theme.TextPrimary, maxLines: 1);
        }
        """;

    private const string Home =
        """
        using eQuantic.UI.Components;
        using eQuantic.UI.Primitives;
        using Wallet;

        namespace App.Screens;

        public sealed class Home(ILedger ledger) : StatelessComponent
        {
            public override VisualNode Build(ComponentContext context) =>
                Column(gap: Space.S4, children: [
                    Text(ledger.Balance > 0 ? "in credit" : "overdrawn", TypeRole.BodyM, context.Theme.TextPrimary, maxLines: 1),
                    new BalanceCard(ledger),
                ]);
        }
        """;

    /// <summary>The registrations, as an app writes them: top-level statements in Program.cs.</summary>
    private const string Program =
        """
        using Microsoft.Extensions.DependencyInjection;
        using Wallet;

        var services = new ServiceCollection();
        services.AddSingleton<ILedger, Ledger>();
        services.AddTransient<IRates, Rates>();
        services.AddScoped<IMail, SmtpMail>();
        """;

    private static Solution Solution(string program = Program, string home = Home, string? ledger = null) =>
        new Solution()
            .Library("Wallet", globalUsings: SharedLibrary.Factories, files:
            [
                ("Rates.cs", Rates),
                ("Ledger.cs", ledger ?? Ledger),
                ("Mail.cs", Mail),
                ("BalanceCard.cs", BalanceCard),
            ])
            .App("App", references: ["Wallet"], globalUsings: SharedLibrary.Factories, files:
            [
                ("Program.cs", program),
                ("Screens/Home.cs", home),
            ]);

    private readonly Built _built;

    public AnAppsOwnServiceTests(BuiltOnce once) => _built = once.Built;

    /// <summary>The solution built once for the class, and removed after its last test.</summary>
    public sealed class BuiltOnce : IDisposable
    {
        private readonly Solution _solution = Solution();

        public BuiltOnce() => Built = _solution.Build();

        internal Built Built { get; }

        public void Dispose() => _solution.Dispose();
    }

    [Fact]
    public void TheBuildSucceeds_AndSaysNothing()
    {
        _built.Failed.Should().BeFalse(_built.Errors);
        _built.Errors.Should().BeEmpty();
    }

    [Fact]
    public void ThePage_BuildsTheClassTheRegistrationNames_WithItsOwnDependencies()
    {
        _built.Module("Home").Should().Contain(
            "$eq.services.resolve($eq.services.provide('ILedger', () => new Ledger("
            + "$eq.services.resolve($eq.services.provide('IRates', () => new Rates(), 'transient'))), 'singleton'))",
            "the ledger is built as the container builds it, its rates resolved the same way, each with its lifetime");
    }

    [Fact]
    public void TheImplementation_IsAModuleThePageImports()
    {
        _built.SiblingImportsOf("Home").Should().Contain(["Ledger", "Rates"]);
        _built.Module("Ledger").Should().Contain("export class Ledger");
        _built.Module("Rates").Should().Contain("export class Rates");
    }

    [Fact]
    public void EveryPlaceThatResolvesIt_CarriesTheRegistration()
    {
        // The card resolves the ledger itself, and whichever of the two constructs first registers
        // it: neither depends on the other having run.
        _built.Module("BalanceCard").Should().Contain("$eq.services.provide('ILedger', () => new Ledger(");
        _built.SiblingImportsOf("BalanceCard").Should().Contain("Ledger");
    }

    [Fact]
    public void AServerOnlyService_NoBrowserCodeResolves_IsNeverCompiled()
    {
        // SmtpMail writes a file, and compiling it for the browser would fail the build. Nothing in
        // the browser resolves IMail, so its registration never crosses.
        _built.Module("SmtpMail").Should().BeNull();
        _built.Errors.Should().NotContain("SmtpMail");
    }

    [Fact]
    public void AClassRegisteredUnderItself_IsHandedToTheConstructorThatTakesIt()
    {
        // .NET's container builds Ledger with the LedgerOptions it holds: so does the browser.
        using var solution = Solution(
            program: Program + "services.AddSingleton<LedgerOptions>();\nservices.AddSingleton<IOpening, Opening>();\n",
            ledger: """
                namespace Wallet;

                public interface ILedger
                {
                    decimal Balance { get; }
                }

                public interface IOpening
                {
                    decimal Amount { get; }
                }

                public sealed class Opening : IOpening
                {
                    public decimal Amount => 120m;
                }

                public sealed class LedgerOptions(IOpening opening)
                {
                    public decimal Opening => opening.Amount;
                }

                public sealed class Ledger(IRates rates, LedgerOptions options) : ILedger
                {
                    public decimal Balance => options.Opening * rates.Of("EUR");
                }
                """);
        var built = solution.Build();
        built.Errors.Should().NotContain("EQ2116");
        built.Module("Home").Should().Contain(
            "$eq.services.resolve($eq.services.provide('LedgerOptions', () => new LedgerOptions("
            + "$eq.services.resolve($eq.services.provide('IOpening', () => new Opening(), 'singleton'))), 'singleton'))");
        // What the class registered under itself takes comes with it, or its module would not load.
        built.SiblingImportsOf("Home").Should().Contain(["LedgerOptions", "Opening"]);
    }

    [Fact]
    public void TwoConstructorsTheContainerCannotChooseBetween_AreAnErrorAtTheBuild()
    {
        using var solution = Solution(ledger: """
            namespace Wallet;

            public interface ILedger
            {
                decimal Balance { get; }
            }

            public sealed class Ledger : ILedger
            {
                public Ledger(IRates rates) => Balance = rates.Of("EUR");
                public Ledger(decimal opening) => Balance = opening;
                public decimal Balance { get; }
            }
            """);
        var built = solution.Build();
        built.Errors.Should().Contain("error EQ2116").And.Contain("cannot choose between them");
    }

    [Fact]
    public void TwoInterfacesOfOneName_AreNamedAsSuch_NotAsOneRegisteredTwice()
    {
        using var solution = Solution(program: Program + """
            services.AddSingleton<Other.ILedger, Other.OtherLedger>();

            namespace Other
            {
                public interface ILedger { }
                public sealed class OtherLedger : ILedger { }
            }
            """);
        var built = solution.Build();
        built.Errors.Should().Contain("error EQ2116").And.Contain("more than one interface of that name");
    }

    [Fact]
    public void AServiceAPageOnlyMentions_BringsNoImplementation()
    {
        // Home names IMail as a parameter's type and never resolves it: SmtpMail, which writes a file,
        // must not be compiled for the browser because of a mention.
        using var solution = Solution(home: Home.Replace(
            "public override VisualNode Build",
            "private static string Who(IMail? mail) => mail is null ? \"none\" : \"some\";\n\n    public override VisualNode Build"));
        var built = solution.Build();
        built.Module("SmtpMail").Should().BeNull();
        built.Errors.Should().NotContain("SmtpMail");
    }

    [Fact]
    public void AServiceNobodyRegistered_IsAnErrorAtTheBuild_NamingTheLineToWrite()
    {
        using var solution = Solution(program: "var nothing = 0;\n");
        var built = solution.Build();

        built.Failed.Should().BeTrue();
        built.Errors.Should().Contain("error EQ2116").And.Contain("Home needs ILedger in the browser, and the app registers none")
            .And.Contain("builder.Services.AddSingleton<ILedger, TImplementation>()")
            .And.Contain("mark ILedger with [NotAService]");
    }

    /// <summary>
    /// An app whose pages and components take values by an interface. <c>MapPage&lt;T&gt;</c> is the server's, declared here
    /// as an app's build sees it, since this suite references no server (the conformance suite binds the real one).
    /// </summary>
    private static Solution Marked(string types, string registrations, string map = "") =>
        new Solution().App("App", globalUsings: SharedLibrary.Factories, files:
        [
            ("Program.cs",
                $$"""
                using eQuantic.UI.Primitives;
                using eQuantic.UI.Server;
                using Microsoft.Extensions.DependencyInjection;
                using App;

                var services = new ServiceCollection();
                var app = new object();
                {{registrations}}
                {{map}}
                """),
            ("Server.cs",
                """
                namespace eQuantic.UI.Server;

                public static class UIExtensions
                {
                    public static object MapPage<TPage>(this object endpoints, string route) => endpoints;
                }
                """),
            ("Types.cs",
                $$"""
                using eQuantic.UI.Primitives;

                namespace App;

                [NotAService]
                public interface IMark { string Of(string text); }

                public sealed class Stars : IMark { public string Of(string text) => "*" + text; }

                [Page("/")]
                public sealed class Home : StatelessComponent
                {
                    public override VisualNode Build(ComponentContext context) => new Text("home", TypeRole.BodyM);
                }

                {{types}}
                """),
        ]);

    private static string Takes(string name, string parameters, string shows) =>
        $$"""
        public sealed class {{name}}({{parameters}}) : StatelessComponent
        {
            public override VisualNode Build(ComponentContext context) => new Text({{shows}}, TypeRole.BodyM);
        }
        """;

    [Theory]
    [InlineData("[Page(\"/marked\")]", "")]
    [InlineData("[Route(\"/marked\")]", "")]
    [InlineData("", "app.MapPage<Marked>(\"/marked\");")]
    public void APageThatTakesAValueByItsInterface_IsBuiltWithTheOneTheAppRegisters(string attribute, string map)
    {
        // A page MapPage<T> routes carries no attribute: read by the attribute alone, it was a component whose caller
        // passes the value, and the router, its only caller, passes nothing.
        using var solution = Marked(
            "public sealed class RouteAttribute(string route) : PageAttribute(route);\n" + attribute + "\n"
            + Takes("Marked", "string text = \"a\", IMark? mark = null", "mark is null ? text : mark.Of(text)"),
            "services.AddSingleton<IMark, Stars>();", map);
        var built = solution.Build();

        built.Errors.Should().NotContain("error EQ");
        built.Module("Marked").Should()
            .Contain("const mark = $eq.services.resolve($eq.services.provide('IMark', () => new Stars(), 'singleton'));")
            .And.Contain("return new this(undefined, mark);").And.Contain("static $fromServices()");
        built.SiblingImportsOf("Marked").Should().Contain("Stars");
    }

    [Fact]
    public void AComponentThatIsNoPage_IsBuiltByWhoeverDrawsIt()
    {
        // The same component, which nothing routes: the app registers the interface, and the container is not its caller.
        using var solution = Marked(Takes("Marked", "IMark mark", "mark.Of(\"a\")"), "services.AddSingleton<IMark, Stars>();");
        var built = solution.Build();

        built.Errors.Should().NotContain("error EQ");
        built.Module("Marked").Should().NotContain("$fromServices").And.NotContain("$eq.services");
    }

    [Fact]
    public void AnInterfaceOfTheSdkThatIsAValue_IsTheAppsToRegister()
    {
        // Only the interfaces an app declares were read from its registrations: the SDK's browser registers its own
        // services. It registers no value, so one of those was never carried, and nothing said so.
        using var solution = Marked(
            """
            public sealed class Kept : ITextInputFormatter
            {
                public TextEditingValue Format(TextEditingValue current, TextEdit edit) => current;
                public TextEditingValue? Command(TextEditingValue current, TextCommand command) => null;
                public bool Prose => false;
                public bool Overwriting => true;
                public bool IsLiteral(string text, int index) => false;
            }

            [Page("/ruled")]
            """ + "\n" + Takes("Ruled", "ITextInputFormatter rule", "rule.Overwriting ? \"over\" : \"insert\""),
            "services.AddSingleton<ITextInputFormatter, Kept>();");
        var built = solution.Build();

        built.Errors.Should().NotContain("error EQ");
        built.Module("Ruled").Should().Contain("$eq.services.provide('ITextInputFormatter', () => new Kept(), 'singleton')");
    }

    [Fact]
    public void AClassOfTheSdkRegisteredForAValue_IsBuiltFromTheRuntime()
    {
        // Its own source is no part of the build, and its twin is the runtime's: read as a class the browser cannot build,
        // a page that can do without one was handed none, and one that cannot was told to write the line it had written.
        using var solution = Marked("[Page(\"/spoken\")]\n"
            + Takes("Spoken", "eQuantic.UI.Code.ICodeLanguage language", "language.Name"),
            "services.AddSingleton<eQuantic.UI.Code.ICodeLanguage, eQuantic.UI.Code.JsonLanguage>();");
        var built = solution.Build();

        built.Errors.Should().NotContain("error EQ");
        built.Module("Spoken").Should().Contain("$eq.services.provide('ICodeLanguage', () => new JsonLanguage(), 'singleton')")
            .And.MatchRegex("import \\{[^}]*JsonLanguage[^}]*\\} from [\"']@equantic/runtime");
    }

    [Theory]
    [InlineData("app?.MapPage<Marked>(\"/m\");")]
    [InlineData("Section<Marked>(\"/m\"); void Section<T>(string route) => app.MapPage<T>(route);")]
    [InlineData("Outer<Marked, Home>(); void Outer<T, U>() => Inner<U, T>(); void Inner<U, T>() => app.MapPage<T>(\"/m\");")]
    public void APageRoutedThroughAMethodOfTheApps_IsBuiltAsOneRoutedDirectly(string map)
    {
        using var solution = Marked(Takes("Marked", "IMark mark", "mark.Of(\"a\")"), "services.AddSingleton<IMark, Stars>();", map);
        var built = solution.Build();

        built.Errors.Should().NotContain("error EQ");
        built.Module("Marked").Should().Contain("static $fromServices()");
        built.Module("Home").Should().NotContain("$fromServices");
    }

    [Fact]
    public void ALocalFunctionThatRoutesNothing_IsNotTheRouterOfItsName()
    {
        // The two read the same, name and signature, and only the first hands its type to MapPage.
        using var solution = Marked(Takes("Marked", "IMark mark", "mark.Of(\"a\")") + "\n[NotAService] public interface IInk { string Of(); }\n" + Takes("Tile", "IInk ink", "ink.Of()"),
            "services.AddSingleton<IMark, Stars>();",
            "One(); Two(); void One() { Show<Marked>(\"/m\"); void Show<T>(string route) => app.MapPage<T>(route); } "
            + "void Two() { Show<Tile>(\"/t\"); void Show<T>(string route) => System.Console.WriteLine(route + typeof(T).Name); }");
        var built = solution.Build();

        built.Errors.Should().NotContain("error EQ");
        built.Module("Marked").Should().Contain("static $fromServices()");
        built.Module("Tile").Should().NotContain("$fromServices");
    }

    [Theory]
    [InlineData("", true)]
    [InlineData("[System.AttributeUsage(System.AttributeTargets.Class)]", true)]
    [InlineData("[System.AttributeUsage(System.AttributeTargets.Class, Inherited = false)]", false)]
    public void ABasesAttribute_MakesAPageOfWhatExtendsIt_WhereTheAttributeIsInherited(string usage, bool page)
    {
        using var solution = Marked(usage + " public sealed class RouteAttribute(string route) : PageAttribute(route);\n"
            + """
            [Route("/based")]
            public abstract class Based(IMark mark) : StatelessComponent
            {
                public override VisualNode Build(ComponentContext context) => new Text(mark.Of("a"), TypeRole.BodyM);
            }

            public sealed class Marked(IMark mark) : Based(mark);
            """, "services.AddSingleton<IMark, Stars>();");
        var built = solution.Build();

        built.Errors.Should().NotContain("error EQ");
        built.Module("Marked")!.Contains("static $fromServices()").Should().Be(page);
    }

    [Fact]
    public void APageWhoseBaseCarriesTheAttribute_IsAPage()
    {
        using var solution = Marked("""
            [Page("/based")]
            public abstract class Based(IMark mark) : StatelessComponent
            {
                public override VisualNode Build(ComponentContext context) => new Text(mark.Of("a"), TypeRole.BodyM);
            }

            public sealed class Marked(IMark mark) : Based(mark);
            """, "services.AddSingleton<IMark, Stars>();");
        var built = solution.Build();

        built.Errors.Should().NotContain("error EQ");
        built.Module("Marked").Should().Contain("static $fromServices()");
        built.Module("Based").Should().NotContain("$fromServices");
    }

    private const string Posts = """
        public interface IPosts { string First(); }
        public sealed class Posts : IPosts { public string First() => System.IO.File.ReadAllText("posts.txt"); }
        """;

    /// <summary>
    /// A page written as DOM keeps every interface in its constructor, so its container's call asks for each one its browser
    /// code reads. One only the prefetch reads was asked for too: its class was compiled for the browser and refused there, or
    /// the page threw at the boot over a service of another package, where the server had built it (#2070).
    /// </summary>
    [Theory]
    [InlineData("(IPosts posts)", "", "posts", "_first")]
    [InlineData("", "private readonly IPosts _posts; public Blog(IPosts posts) { _posts = posts!; }", "_posts", "_first")]
    [InlineData("(IPosts posts)", "private IPosts Kept { get; } = posts;", "this.Kept", "_first")]
    [InlineData("(IPosts posts)", "[ServerOnly] private IPosts Load() => posts;", "Load()", "_first")]
    public void AServiceOnlyThePrefetchOfADomPageReads_StaysOnTheServer(string primary, string members, string read, string shown)
    {
        using var solution = Marked(Posts + Dom(primary, members, read, shown), "services.AddSingleton<IPosts, Posts>();");
        var built = solution.Build();

        built.Errors.Should().NotContain("error EQ");
        built.Module("Blog").Should().NotContain("$fromServices");
    }

    [Theory]
    [InlineData("(IPosts posts)", "", "posts", "posts.First()")]
    [InlineData("", "private readonly IPosts _posts; public Blog(IPosts posts) { _posts = posts; }", "_posts", "_posts.First()")]
    [InlineData("(IPosts posts)", "public IPosts Kept { get; } = posts;", "Kept", "_first")]
    [InlineData("", "private readonly IPosts _posts; public Blog(IPosts posts) { _posts = posts ?? throw new System.ArgumentNullException(nameof(posts)); }", "_posts", "_first")]
    [InlineData("", "private readonly IPosts _posts; public Blog(IPosts posts) => _posts = posts ?? throw new System.ArgumentNullException(nameof(posts));", "_posts", "_first")]
    [InlineData("", "private IPosts Kept { get; set { field = value; _first = value.First(); } } public Blog(IPosts posts) { Kept = posts; }", "Kept", "_first")]
    public void AServiceTheBrowserCodeOfADomPageReads_IsAskedFor(string primary, string members, string read, string shown)
    {
        using var solution = Marked(Posts.Replace("System.IO.File.ReadAllText(\"posts.txt\")", "\"first\"")
            + Dom(primary, members, read, shown), "services.AddSingleton<IPosts, Posts>();");
        var built = solution.Build();

        built.Errors.Should().NotContain("error EQ");
        built.Module("Blog").Should().Contain("$eq.services.provide('IPosts', () => new Posts(), 'singleton')");
    }

    /// <summary>
    /// The constructor crosses, and its guard with it, so the browser's page has to be handed what it guards. A class only the
    /// server can run is refused at the build, where the page used to throw as it opened.
    /// </summary>
    [Fact]
    public void AServiceADomPageGuards_IsRefusedWhereTheBrowserCannotBuildIt()
    {
        using var solution = Marked(Posts + Dom("", "private readonly IPosts _posts; public Blog(IPosts posts) { _posts = posts ?? throw new "
            + "System.ArgumentNullException(nameof(posts)); }", "_posts", "_first"), "services.AddSingleton<IPosts, Posts>();");
        var built = solution.Build();

        built.Failed.Should().BeTrue();
        built.Errors.Should().Contain("error EQ").And.Contain("System.IO");
    }

    /// <summary>
    /// What <c>IConfiguration</c> is to an app: a service neither the app nor the SDK declares. The build cannot tell the code
    /// only a prefetch runs from the rest, so a page written as DOM is built without it, and never refused with a line that
    /// tells its author to register what they registered.
    /// </summary>
    [Fact]
    public void AServiceOfAPackages_NeverStopsADomPageAsItIsBuilt()
    {
        using var solution = Marked(Dom("(Microsoft.Extensions.DependencyInjection.IServiceScopeFactory scopes)",
            "private string Load() => scopes is null ? \"none\" : \"some\";", "Load", "_first").Replace("Load.First()", "Load()"), "");
        var built = solution.Build();

        built.Errors.Should().NotContain("error EQ");
        built.Module("Blog").Should().Contain("$eq.services.resolve('IServiceScopeFactory')").And.NotContain("nothing provides one in the browser");
    }

    private static string Dom(string primary, string members, string read, string shown) =>
        $$"""

        [Page("/blog")]
        public sealed class Blog{{primary}} : eQuantic.UI.Web.HtmlElement, IServerPrefetch
        {
            {{members}}
            private string _first = "";

            [ServerOnly]
            public System.Threading.Tasks.Task PrefetchAsync(System.IServiceProvider services, System.Threading.CancellationToken token)
            {
                _first = {{read}}.First();
                return System.Threading.Tasks.Task.CompletedTask;
            }

            public override eQuantic.UI.Web.HtmlNode Render() { return new eQuantic.UI.Web.HtmlNode { Tag = "p", TextContent = {{shown}} }; }
        }
        """;

    [Theory]
    [InlineData("", "the app registers none")]
    [InlineData("services.AddSingleton<IMark>(provider => new Stars());", "only the server can run")]
    public void APageWhoseValueTheBrowserCannotBuild_IsAnErrorAtTheBuild(string registrations, string says)
    {
        using var solution = Marked(Takes("Marked", "IMark mark", "mark.Of(\"a\")"), registrations,
            "app.MapPage<Marked>(\"/marked\");");
        var built = solution.Build();

        built.Failed.Should().BeTrue();
        // The mark is no answer here: the interface carries it, and the container is the page's only caller.
        built.Errors.Should().Contain("error EQ2116").And.Contain(says).And.NotContain("[NotAService]");
    }

    [Theory]
    [InlineData("public sealed class {0}(IClockwork clock) : StatelessComponent", "", true)]
    [InlineData("[Page(\"/x\")] public sealed class {0}(IClockwork clock) : StatelessComponent", "", false)]
    [InlineData("public sealed class {0}(IClockwork clock) : StatelessComponent", "app.MapPage<Wound>(\"/x\");", false)]
    public void TheMarkIsAdvised_OnlyWhereSomeoneCouldPassTheValue(string declaration, string map, bool advised)
    {
        using var solution = Marked("public interface IClockwork { string Ticks(); }\n" + declaration.Replace("{0}", "Wound")
            + "\n{\n    public override VisualNode Build(ComponentContext context) => new Text(clock.Ticks(), TypeRole.BodyM);\n}\n",
            "", map);
        var built = solution.Build();

        built.Errors.Should().Contain("error EQ2116").And.Contain("the app registers none");
        built.Errors.Contains("mark IClockwork with [NotAService]").Should().Be(advised);
    }

    [Fact]
    public void AServicesImplementation_IsNotToldToMarkWhatItTakes()
    {
        // Ledger is built by the container, so what it needs can only be registered.
        using var solution = Solution(program: Program.Replace("services.AddTransient<IRates, Rates>();", ""));
        var built = solution.Build();

        built.Errors.Should().Contain("error EQ2116").And.Contain("IRates").And.NotContain("[NotAService]");
    }

    [Fact]
    public void AServiceTheComponentCanDoWithout_IsHandedOverAsItComes()
    {
        using var solution = Solution(program: "var nothing = 0;\n", home: Home.Replace("Home(ILedger ledger)", "Home(ILedger? ledger)")
            .Replace("ledger.Balance > 0", "ledger is not null").Replace("new BalanceCard(ledger),", ""));
        var built = solution.Build();

        built.Failed.Should().BeFalse(built.Errors);
        built.Module("Home").Should().Contain("$eq.services.resolve('ILedger')");
    }

    private const string Stars =
        """
        public interface IStars { string Of(string text); }
        public interface IGoldStars : IStars { }
        public sealed class Five : IStars { public string Of(string text) => "*****" + text; }
        public sealed record Gold(string Mark) : IStars { public string Of(string text) => Mark + text; }
        """ + "\n";

    private const string ItsRegistration = "services.AddSingleton<IStars, Five>();";

    /// <summary>A card that can do without its rating, drawn by a component whose members are <paramref name="members"/> and
    /// which passes it <paramref name="passed"/>.</summary>
    private static Solution Rated(string passed, string registrations, string parameters = "", string members = "", string before = "") =>
        Marked(
            Stars + Takes("Rated", "IStars? stars, string label", "stars?.Of(label) ?? label") +
            $$"""

            public sealed class Board({{parameters}}) : StatelessComponent
            {
                {{members}}

                public override VisualNode Build(ComponentContext context)
                {
                    {{before}}
                    return new Rated({{passed}}, "a");
                }
            }
            """, registrations);

    /// <summary>What a build says of <paramref name="types"/>, the app's own beside <see cref="Stars"/> and the card that takes
    /// them, where nobody registers the service and where <see cref="ItsRegistration"/> does.</summary>
    private static (string Nobodys, string Registered) Said(string types)
    {
        using var nobodys = Marked(Stars + Takes("Rated", "IStars? stars, string label", "stars?.Of(label) ?? label") + "\n" + types, "");
        using var registered = Marked(Stars + Takes("Rated", "IStars? stars, string label", "stars?.Of(label) ?? label") + "\n" + types, ItsRegistration);
        return (nobodys.Build().Errors, registered.Build().Errors);
    }

    [Theory]
    [InlineData("new Five()", "", "", "")]
    [InlineData("context.AppMode == ThemeMode.Dark ? new Five() : null", "", "", "")]
    [InlineData("context.AppMode switch { ThemeMode.Dark => new Five(), _ => null }", "", "", "")]
    [InlineData("context.AppMode == ThemeMode.Dark ? stars : new Five()", "IStars? stars", "", "")]
    [InlineData("gold with { Mark = \"+\" }", "", "", "var gold = new Gold(\"*\");")]
    [InlineData("local", "", "", "var local = new Five();")]
    [InlineData("local", "IStars? stars", "", "var local = stars; if (context.AppMode == ThemeMode.Dark) local = new Five();")]
    [InlineData("_kept", "", "private readonly IStars _kept = new Five();", "")]
    [InlineData("_kept", "", "private readonly IStars _kept = (new Five())!;", "")]
    [InlineData("_kept ??= new Five()", "", "private IStars? _kept;", "")]
    [InlineData("_kept", "", "private IStars? _kept;", "Board? other = this; other?._kept = new Five();")]
    [InlineData("Kept", "", "private IStars? Kept { get; set; }", "Kept ??= new Five();")]
    [InlineData("stars", "IStars? stars", "", "stars = new Five();")]
    // What a property or a method answers, and what a private method is handed.
    [InlineData("Kept", "", "private IStars Kept => new Five();", "")]
    [InlineData("Kept", "", "private IStars Kept => field ??= new Five();", "")]
    [InlineData("Made()", "", "private static IStars Made() { var made = new Five(); return made; }", "")]
    [InlineData("null", "", "private static VisualNode Of(IStars? given) => new Rated(given, \"b\");", "Of(new Five());")]
    [InlineData("null", "", "", "VisualNode Of(IStars? given) => new Rated(given, \"b\"); Of(new Five());")]
    // The container's, of another service.
    [InlineData("gold", "IGoldStars? gold", "", "")]
    [InlineData("GetService<IGoldStars>()", "", "", "")]
    [InlineData("GetService<Five>()", "", "", "")]
    public void AnArgumentTheCodeMade_InAServicesPlace_IsAnErrorAtTheBuild(string passed, string parameters, string members, string before)
    {
        // The browser takes the service from its container, so what was passed was dropped there, and drawn with on the server.
        using var nobodys = Rated(passed, "", parameters, members, before);
        var refused = nobodys.Build();
        refused.Failed.Should().BeTrue();
        refused.Errors.Should().Contain("error EQ2116").And.Contain("'stars' of Rated is IStars").And.Contain("the build reads no registration of it")
            .And.Contain("mark IStars with [NotAService]").And.Contain("builder.Services.AddSingleton<IStars, TImplementation>()");

        using var registered = Rated(passed, ItsRegistration, parameters, members, before);
        refused = registered.Build();
        refused.Failed.Should().BeTrue();
        refused.Errors.Should().Contain("error EQ2116").And.Contain("pass the container's").And.Contain("mark IStars with [NotAService]")
            .And.NotContain("no registration of it");
    }

    [Theory]
    [InlineData("null", "", "", "")]
    [InlineData("default", "", "", "")]
    [InlineData("stars", "IStars? stars", "", "")]
    [InlineData("stars ?? throw new System.InvalidOperationException()", "IStars? stars", "", "")]
    [InlineData("context.GetService<IStars>()", "", "", "")]
    [InlineData("local", "", "", "var local = GetService<IStars>();")]
    [InlineData("local", "", "", "var local = (GetService<IStars>())!;")]
    [InlineData("_kept", "IStars? stars", "private readonly IStars? _kept = stars;", "")]
    [InlineData("_kept ??= GetService<IStars>()", "", "private IStars? _kept;", "")]
    [InlineData("Kept", "", "private IStars? Kept { get; set; }", "Kept ??= GetService<IStars>();")]
    [InlineData("Kept", "", "private IStars? Kept => GetService<IStars>();", "")]
    [InlineData("null", "IStars? stars", "private static VisualNode Of(IStars? given) => new Rated(given, \"b\");", "Of(stars); Of(null);")]
    [InlineData("null", "IStars? stars", "", "if (stars is { } known) return new Rated(known, \"b\");")]
    public void TheContainersOwn_OrNone_IsPassedInAServicesPlace(string passed, string parameters, string members, string before)
    {
        foreach (var registrations in new[] { "", ItsRegistration })
        {
            using var solution = Rated(passed, registrations, parameters, members, before);
            var built = solution.Build();
            built.Failed.Should().BeFalse(built.Errors);
            built.Errors.Should().NotContain("EQ2116");
            built.Module("Board").Should().Contain("new Rated('a')");
        }
    }

    [Theory]
    [InlineData("stars ?? new Five()", "")]
    [InlineData("_kept", "private static readonly IStars None = new Five(); private readonly IStars _kept = stars ?? None;")]
    public void WhatStandsBehindTheContainersOwn_IsRefusedOnlyWhereNobodyRegistersIt(string passed, string members)
    {
        // Registered, the container hands it over on both sides and the fallback never runs. Where nobody does, it always
        // runs on the server and never in the browser.
        using var nobodys = Rated(passed, "", "IStars? stars", members);
        nobodys.Build().Errors.Should().Contain("error EQ2116");

        using var registered = Rated(passed, ItsRegistration, "IStars? stars", members);
        var built = registered.Build();
        built.Errors.Should().NotContain("error EQ");
        built.Module("Board").Should().Contain("new Rated('a')");
    }

    [Theory]
    // A method anyone may call, and a member written in a way the build does not follow.
    [InlineData("null", "public static VisualNode Of(IStars? given) => new Rated(given, \"b\");", "Of(null);")]
    [InlineData("_kept", "private IStars? _kept; private string _mark = \"\"; private int _count;", "((_kept, _mark), _count) = ((new Five(), \"b\"), 1);")]
    [InlineData("local", "private static bool Has(out IStars? found) { found = new Five(); return true; }", "Has(out var local);")]
    [InlineData("_kept", "private IStars? _kept;", "ref var alias = ref _kept; alias = new Five();")]
    [InlineData("Kept", "public IStars? Kept { get; set; }", "")]
    public void AnArgumentTheBuildCannotTellOf_IsRefusedOnlyWhereItReadsNoRegistration(string passed, string members, string before)
    {
        using var nobodys = Rated(passed, "", "", members, before);
        nobodys.Build().Errors.Should().Contain("error EQ2116").And.Contain("cannot tell that what is passed here is always null");

        using var registered = Rated(passed, ItsRegistration, "", members, before);
        registered.Build().Errors.Should().NotContain("EQ2116");
    }

    [Fact]
    public void AMemberADerivedClassAnswers_IsOneTheBuildCannotTellOf()
    {
        var (nobodys, registered) = Said(
            "public abstract class Board : StatelessComponent\n{\n    protected abstract IStars? Stars { get; }\n"
            + "    public override VisualNode Build(ComponentContext context) => new Rated(Stars, \"a\");\n}\n"
            + "public sealed class Golden : Board { protected override IStars? Stars { get; } = new Five(); }");
        nobodys.Should().Contain("error EQ2116").And.Contain("cannot tell");
        registered.Should().NotContain("EQ2116");
    }

    [Fact]
    public void AMemberOfAGenericBase_IsFollowedToWhatItsConstructorGivesIt()
    {
        var (nobodys, registered) = Said(
            "public abstract class Shown<T> : StatelessComponent\n{\n    protected readonly IStars? Kept;\n    protected Shown() { Kept = new Five(); }\n}\n"
            + "public sealed class Board : Shown<int>\n{\n    public override VisualNode Build(ComponentContext context) => new Rated(Kept, \"a\");\n}");
        nobodys.Should().Contain("error EQ2116").And.Contain("on the server alone");
        registered.Should().Contain("error EQ2116").And.Contain("on the server alone");
    }

    [Fact]
    public void AConstructorIsHandedTheContainersService_AsAComponentIs()
    {
        // The base's twin takes its service from the container too, and the twin of a component with two constructors has one,
        // so what either was handed was dropped the same way.
        const string shown = "public abstract class Shown(IStars? stars, string label) : StatelessComponent\n{\n"
            + "    public override VisualNode Build(ComponentContext context) => new Text(stars?.Of(label) ?? label, TypeRole.BodyM);\n}\n";
        foreach (var made in new[] { "public sealed class Made() : Shown(new Five(), \"a\");", "public sealed class Made : Shown { public Made() : base(new Five(), \"a\") { } }" })
            Said(shown + made).Registered.Should().Contain("error EQ2116").And.Contain("'stars' of Shown is IStars");
        Said(shown + "public sealed class Handed(IStars? stars) : Shown(stars, \"a\");").Registered.Should().NotContain("EQ2116");

        const string chained = "public sealed class Chained : StatelessComponent\n{\n    private readonly IStars? _stars;\n    private readonly string _label;\n"
            + "    public Chained(IStars? stars, string label) { _stars = stars; _label = label; }\n    public Chained(string label) : this(@PASSED@, label) { }\n"
            + "    public override VisualNode Build(ComponentContext context) => new Text(_stars?.Of(_label) ?? _label, TypeRole.BodyM);\n}";
        Said(chained.Replace("@PASSED@", "new Five()")).Registered.Should().Contain("error EQ2116").And.Contain("'stars' of Chained is IStars");
        Said(chained.Replace("@PASSED@", "null")).Registered.Should().NotContain("EQ2116");
    }

    [Fact]
    public void AGenericServicesWaysOut_AreTheCSharpToWrite()
    {
        var (nobodys, _) = Said(
            "public interface IRepo<T> { T? First(); }\npublic sealed class Texts : IRepo<string> { public string? First() => \"a\"; }\n"
            + Takes("Row", "IRepo<string>? repo, string label", "repo?.First() ?? label")
            + "\npublic sealed class Board : StatelessComponent\n{\n    public override VisualNode Build(ComponentContext context) => new Row(new Texts(), \"a\");\n}");
        nobodys.Should().Contain("'repo' of Row is IRepo<string>").And.Contain("AddSingleton<IRepo<string>, TImplementation>()")
            .And.Contain("GetService<IRepo<string>>()");
    }

    [Fact]
    public void AMemberOfAReferencedProject_IsFollowedThere()
    {
        using var solution = new Solution()
            .Library("Marks", files: ("Marks.cs", "using eQuantic.UI.Primitives;\nnamespace Marks;\n" + Stars
                + "public static class Every\n{\n    public static IStars Made() => new Five();\n    public static IStars? None() => null;\n}\n"
                + "public sealed class Rated(IStars? stars, string label) : StatelessComponent\n{\n"
                + "    public override VisualNode Build(ComponentContext context) => new Text(stars?.Of(label) ?? label, TypeRole.BodyM);\n}\n"))
            .App("App", references: ["Marks"], globalUsings: SharedLibrary.Factories, files:
            [
                ("Boards.cs", "using eQuantic.UI.Primitives;\nusing Marks;\nnamespace App;\n"
                    + "public sealed class Made : StatelessComponent\n{\n    public override VisualNode Build(ComponentContext context) => new Rated(Every.Made(), \"a\");\n}\n"
                    + "public sealed class Without : StatelessComponent\n{\n    public override VisualNode Build(ComponentContext context) => new Rated(Every.None(), \"a\");\n}\n"),
            ]);
        solution.Build().Errors.Split('\n').Where(line => line.Contains("error EQ2116", StringComparison.Ordinal)).Should().ContainSingle()
            .Which.Should().Contain("Boards.cs(6,");
    }

    [Fact]
    public void AServiceOfTheSdkTheCodeMade_IsRefusedToo_AndIsNotTheAppsToMark()
    {
        using var solution = Marked(
            """
            public sealed class Stopped : IClock
            {
                public System.IDisposable Every(System.TimeSpan interval, System.Action onTick) => throw new System.NotSupportedException();
            }
            """ + "\n" + Takes("Watch", "IClock? clock, string label", "clock is null ? label : \"runs\"") + "\n"
            + "public sealed class Board : StatelessComponent\n{\n"
            + "    public override VisualNode Build(ComponentContext context) => new Watch(new Stopped(), \"a\");\n}\n", "");
        solution.Build().Errors.Should().Contain("error EQ2116").And.Contain("'clock' of Watch is IClock")
            .And.Contain("Pass the container's").And.NotContain("[NotAService]");
    }

    [Fact]
    public void AValuePassedByItsInterface_IsHandedOver()
    {
        using var solution = Marked(Takes("Rated", "IMark? mark, string label", "mark?.Of(label) ?? label")
            + "\npublic sealed class Board : StatelessComponent\n{\n"
            + "    public override VisualNode Build(ComponentContext context) => new Rated(new Stars(), \"a\");\n}\n", "");
        var built = solution.Build();
        built.Errors.Should().NotContain("error EQ");
        built.Module("Board").Should().Contain("new Rated(new Stars(), 'a')");
    }

    [Fact]
    public void AFactoryRegistration_IsServerCode_AndTheBuildSaysWhatToWriteInstead()
    {
        using var solution = Solution(program: Program.Replace(
            "services.AddSingleton<ILedger, Ledger>();", "services.AddSingleton<ILedger>(provider => new Ledger(new Rates()));"));
        var built = solution.Build();

        built.Failed.Should().BeTrue();
        built.Errors.Should().Contain("error EQ2116").And.Contain("only the server can run")
            .And.Contain("Program.cs:5");
    }

    [Fact]
    public void TwoRegistrationsOfTwoClasses_AreAnErrorTheBuildCannotDecide()
    {
        using var solution = Solution(program: Program + "services.AddSingleton<ILedger, OtherLedger>();\n",
            ledger: Ledger + OtherLedger);
        var built = solution.Build();

        built.Failed.Should().BeTrue();
        built.Errors.Should().Contain("error EQ2116").And.Contain("registers it more than once");
    }

    [Fact]
    public void ATryAddBesideAnAdd_IsTheAdd()
    {
        using var solution = Solution(program: Program
            + "Microsoft.Extensions.DependencyInjection.Extensions.ServiceCollectionDescriptorExtensions"
            + ".TryAddSingleton<ILedger, OtherLedger>(services);\n",
            ledger: Ledger + OtherLedger);
        var built = solution.Build();

        built.Failed.Should().BeFalse(built.Errors);
        built.Module("Home").Should().Contain("$eq.services.provide('ILedger', () => new Ledger(",
            "the container ignores a TryAdd of a service already registered");
    }

    [Fact]
    public void AnImplementationThatCannotCross_FailsTheBuildWhereItIsCompiled()
    {
        using var solution = Solution(ledger: Ledger.Replace(
            "public decimal Balance => 120m * rates.Of(\"EUR\");",
            "public decimal Balance => File.Exists(\"ledger.db\") ? 120m * rates.Of(\"EUR\") : 0m;"));
        var built = solution.Build();

        built.Failed.Should().BeTrue("the class the browser would build reads a file, which the client boundary refuses");
        built.ErrorsIn("Wallet").Should().Contain(line => line.Contains("Ledger.cs") && line.Contains("error EQ21"));
    }

    [Fact]
    public void ACapabilityOfTheSdk_IsTheRuntimesToProvide()
    {
        using var solution = Solution(home: Home.Replace("Home(ILedger ledger)", "Home(ILedger ledger, IClock clock)"));
        var built = solution.Build();

        built.Failed.Should().BeFalse(built.Errors);
        built.Module("Home").Should().Contain("$eq.services.resolve('IClock')",
            "the browser registers its own clock, and no registration of the app's is needed or read");
    }
}
