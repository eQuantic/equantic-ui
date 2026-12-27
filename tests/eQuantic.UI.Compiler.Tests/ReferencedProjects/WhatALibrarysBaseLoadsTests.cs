using System.Text.Json;
using System.Text.RegularExpressions;
using FluentAssertions;

namespace eQuantic.UI.Compiler.Tests.ReferencedProjects;

/// <summary>
/// What a base class loads reaches the browser wherever the base is declared (#2958): the app, a project it references, a
/// package that ships its sources. The source generator of the app writes its manifest from the app's own compilation, where a
/// library is an assembly whose private members it cannot see, so a component standing on one was drawn with what the
/// server loaded and lost it as the browser started, with nothing said. eqc holds the library's source: it writes the
/// adoption of those members on the twin and lists them beside the bundle (<c>hydration.json</c>), where the server reads
/// them.
/// </summary>
public class WhatALibrarysBaseLoadsTests
{
    /// <summary>A base that loads, keeping what it loads in a private field, a protected one and a property only it sets,
    /// beside a handler, which the browser makes for itself.</summary>
    private const string Loading =
        """
        using System.Threading;
        using eQuantic.UI.Primitives;

        namespace Common;

        public abstract class Loading : StatelessComponent, IServerPrefetch
        {
            private string _private = "default";
            protected decimal Kept;
            public DateTimeOffset At { get; private set; }
            private Action? _pressed;

            protected string Loaded => _private;
            protected Action Pressed => _pressed ??= () => Kept = 0;

            [ServerOnly]
            public Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken)
            {
                (_private, Kept, At) = ("LOADED", 1.5m, DateTimeOffset.UtcNow);
                return Task.CompletedTask;
            }
        }
        """;

    /// <summary>What a component standing on <see cref="Loading"/> carries of it.</summary>
    private static readonly string[] OfLoading =
        ["Common.Loading.At Property", "Common.Loading.Kept Field", "Common.Loading._private Field"];

    /// <summary>A row of the app over it, with a member of its own.</summary>
    private const string Row =
        """
        using Common;
        using eQuantic.UI.Primitives;

        namespace App;

        public sealed class Row : Loading
        {
            private int _own;

            public Row() => _own = 1;

            public override VisualNode Build(ComponentContext context) => 
                new Pressable(new Text(Loaded + Kept + At + _own, TypeRole.BodyM), Pressed);
        }
        """;

    /// <summary>A screen that places a component by name, so the build writes the module of one a library declares.</summary>
    private static string Placing(string component) =>
        $$"""
        using eQuantic.UI.Primitives;

        namespace App;

        public sealed class Home : StatelessComponent
        {
            public override VisualNode Build(ComponentContext context) => new {{component}}();
        }
        """;

    [Theory]
    [InlineData("a plain class library")]
    [InlineData("a library built with the SDK")]
    [InlineData("a package that ships its sources")]
    [InlineData("a library another one references")]
    public void ItsBaseCrosses_WithTheAppsComponent(string declared)
    {
        using var solution = new Solution();
        if (declared.StartsWith("a package", StringComparison.Ordinal)) solution.SourcePackage("Common", files: ("Loading.cs", Loading));
        else solution.Library("Common", files: ("Loading.cs", Loading));
        if (declared.EndsWith("references", StringComparison.Ordinal)) solution.Library("Between", ["Common"], files: ("Between.cs", "namespace Between; public static class Nothing;"));
        solution.App("App", [declared.EndsWith("references", StringComparison.Ordinal) ? "Between" : "Common"], files: ("Screens/Row.cs", Row)).WithTheSdk("App");
        if (declared.EndsWith("the SDK", StringComparison.Ordinal)) solution.WithTheSdk("Common");

        var built = solution.Build();

        built.Failed.Should().BeFalse(built.Errors);
        Adopted(built, "Row").Should().Equal("_own: 'declared'", "at: $eq$hydrate$dateTimeOffset", "kept: $eq$hydrate$decimal", "_private: 'declared'");
        Said(built, "App:App.Row").Should().Equal(OfLoading, "the app's own assembly says what the app's own type holds, and this the rest");
    }

    /// <summary>A component whose library's base holds nothing that crosses is in the file with nothing, which is how the server
    /// knows the base was read: one in neither is one it cannot answer for.</summary>
    [Fact]
    public void ABaseThatHoldsNothing_IsListedWithNothing()
    {
        var idle = Loading.Replace("private string _private = \"default\";", "", StringComparison.Ordinal)
            .Replace("protected decimal Kept;", "", StringComparison.Ordinal)
            .Replace("public DateTimeOffset At { get; private set; }", "", StringComparison.Ordinal)
            .Replace("(_private, Kept, At) = (\"LOADED\", 1.5m, DateTimeOffset.UtcNow);", "", StringComparison.Ordinal)
            .Replace("protected string Loaded => _private;", "", StringComparison.Ordinal)
            .Replace("() => Kept = 0", "() => { }", StringComparison.Ordinal);
        using var solution = new Solution().Library("Common", files: ("Loading.cs", idle))
            .App("App", ["Common"], files: ("Screens/Row.cs", Row.Replace("Loaded + Kept + At + _own", "\"\" + _own", StringComparison.Ordinal)))
            .WithTheSdk("App");

        var built = solution.Build();

        built.Failed.Should().BeFalse(built.Errors);
        Adopted(built, "Row").Should().Equal("_own: 'declared'");
        Hydration(built).Should().Contain("\"App:App.Row\"");
        Said(built, "App:App.Row").Should().BeEmpty();
    }

    /// <summary>
    /// A base says the same of itself wherever it is declared: the slot of a property an override has a store of its own
    /// for, the one of a captured parameter whose name its base has too (#2772), whether it crosses or is only handed, and
    /// an object of the app's whose code the browser runs (#2922).
    /// </summary>
    [Fact]
    public void WhatABaseHolds_IsAdoptedAlike_InALibraryAndInTheApp()
    {
        const string stock =
            """
            using System.Threading;
            using eQuantic.UI.Primitives;

            namespace Common;

            public sealed class Basket
            {
                private readonly List<string> _lines = [];
                public IReadOnlyList<string> Lines => _lines;
                public void Add(string line) => _lines.Add(line);
            }

            public abstract class Shell(string title, FocusNode focus) : StatelessComponent
            {
                public string Title { get; set; } = title;
                public virtual string Note { get; protected set; } = "none";
                protected bool IsOutside => focus.HasFocus;
            }

            public abstract class Stock(string title, FocusNode focus) : Shell(title + "!", new FocusNode()), IServerPrefetch
            {
                private readonly Basket _basket = new();
                private Basket? _found;
                public override string Note { get; protected set; } = "mine";
                protected string Shown => title + focus.HasFocus + string.Join('+', _basket.Lines) + (_found?.Lines.Count ?? 0);
                protected void Take() => _basket.Add("salt");

                [ServerOnly]
                public Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken)
                {
                    _basket.Add("tea");
                    _found = new Basket();
                    (title, Note) = ("LOADED", "found");
                    return Task.CompletedTask;
                }
            }
            """;
        const string shelf =
            """
            using Common;
            using eQuantic.UI.Primitives;

            namespace App;

            public sealed class Shelf() : Stock("tea", new FocusNode())
            {
                public override VisualNode Build(ComponentContext context) =>
                    new Pressable(new Text(Shown + Title + Note + IsOutside, TypeRole.BodyM), Take);
            }
            """;
        using var apart = new Solution().Library("Common", files: ("Stock.cs", stock)).App("App", ["Common"], files: ("Screens/Shelf.cs", shelf)).WithTheSdk("App");
        using var together = new Solution().App("App", files: [("Screens/Stock.cs", stock), ("Screens/Shelf.cs", shelf)]).WithTheSdk("App");

        var library = apart.Build();
        var app = together.Build();

        library.Failed.Should().BeFalse(library.Errors);
        app.Failed.Should().BeFalse(app.Errors);
        Adopted(app, "Shelf").Should().Contain(entry => entry.StartsWith("title$Stock:", StringComparison.Ordinal))
            .And.Contain(entry => entry.StartsWith("$note$Stock:", StringComparison.Ordinal))
            .And.Contain(entry => entry.StartsWith("$note:", StringComparison.Ordinal))
            .And.Contain(entry => entry.StartsWith("_basket: { same:", StringComparison.Ordinal));
        Adopted(library, "Shelf").Should().BeEquivalentTo(Adopted(app, "Shelf"));
        Handed(app, "Shelf").Should().Contain(["'focus$Stock'", "'focus'", "'title$Stock'"]);
        Handed(library, "Shelf").Should().BeEquivalentTo(Handed(app, "Shelf"));
    }

    /// <summary>What a base of the app's own project loads, its assembly says, so the file says nothing and is not written.</summary>
    [Fact]
    public void TheAppsOwnBase_IsSaidByItsAssemblyAlone()
    {
        using var solution = new Solution()
            .App("App", files: [("Screens/Loading.cs", Loading), ("Screens/Row.cs", Row)]).WithTheSdk("App");

        var built = solution.Build();

        built.Failed.Should().BeFalse(built.Errors);
        Adopted(built, "Row").Should().HaveCount(4);
        Hydration(built).Should().BeNull();
    }

    /// <summary>The base of a base, and one that a type argument closes: a decimal the server writes as text is read as one.</summary>
    [Fact]
    public void AGenericBase_CrossesAsItsClosingTypesIt()
    {
        const string generic =
            """
            using System.Threading;
            using eQuantic.UI.Primitives;

            namespace Common;

            public abstract class Page<T>(T first) : StatelessComponent, IServerPrefetch
            {
                private List<T> _items = [];

                protected string Shown => string.Join(",", _items) + first;

                [ServerOnly]
                public Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken)
                {
                    _items = [first];
                    return Task.CompletedTask;
                }
            }

            public abstract class Prices(decimal first) : Page<decimal>(first)
            {
                private int _count = 0;

                protected int Count => _count;
            }
            """;
        const string list =
            """
            using eQuantic.UI.Primitives;

            namespace App;

            public sealed class PriceList() : Common.Prices(2.5m)
            {
                public override VisualNode Build(ComponentContext context) => new Text(Shown + Count, TypeRole.BodyM);
            }
            """;
        using var solution = new Solution().Library("Common", files: ("Prices.cs", generic))
            .App("App", ["Common"], files: ("Screens/PriceList.cs", list)).WithTheSdk("App");

        var built = solution.Build();

        built.Failed.Should().BeFalse(built.Errors);
        Adopted(built, "PriceList").Should().Equal("_items: [$eq$hydrate$decimal]", "first: $eq$hydrate$decimal", "_count: 'declared'");
        Said(built, "App:App.PriceList").Should().Equal("Common.Page`1._items Field", "Common.Page`1.first CapturedParameter", "Common.Prices._count Field");
    }

    /// <summary>A component a plain class library declares whole has no manifest at all, since nothing of the SDK ran over its
    /// project: eqc says all of it, under the library's own assembly.</summary>
    [Fact]
    public void AComponentAPlainLibraryDeclares_IsSaidWhole()
    {
        var clock = Loading.Replace("abstract class Loading", "sealed class Clock").Replace("protected ", "private ")
            .Replace("[ServerOnly]", "public override VisualNode Build(ComponentContext context) => new Text(Loaded + Kept + At, TypeRole.BodyM);\n\n    [ServerOnly]");
        using var solution = new Solution().Library("Common", files: ("Clock.cs", clock))
            .App("App", ["Common"], files: ("Screens/Home.cs", Placing("Common.Clock"))).WithTheSdk("App");

        var built = solution.Build();

        built.Failed.Should().BeFalse(built.Errors);
        Adopted(built, "Clock").Should().Equal("at: $eq$hydrate$dateTimeOffset", "kept: $eq$hydrate$decimal", "_private: 'declared'");
        Said(built, "Common:Common.Clock").Should().Equal(OfLoading.Select(entry => entry.Replace("Loading", "Clock")));
    }

    /// <summary>One the SDK built has said it all in its own assembly, so what eqc adopts is what the library's build
    /// wrote, and the file repeats none of it: a value would be written to the page twice.</summary>
    [Fact]
    public void AComponentTheSdkBuiltInALibrary_IsSaidByItsAssemblyAlone()
    {
        var clock = Loading.Replace("abstract class Loading", "sealed class Clock").Replace("protected ", "private ")
            .Replace("[ServerOnly]", "public override VisualNode Build(ComponentContext context) => new Text(Loaded + Kept + At, TypeRole.BodyM);\n\n    [ServerOnly]");
        using var solution = new Solution().Library("Common", files: ("Clock.cs", clock))
            .App("App", ["Common"], files: ("Screens/Home.cs", Placing("Common.Clock"))).WithTheSdk("App", "Common");

        var built = solution.Build();

        built.Failed.Should().BeFalse(built.Errors);
        Adopted(built, "Clock").Should().Equal("at: $eq$hydrate$dateTimeOffset", "kept: $eq$hydrate$decimal", "_private: 'declared'");
        Hydration(built).Should().BeNull();
    }

    /// <summary>A class of the app's between the two: the library's base is as far from what the app's generator reads, and
    /// what the class between holds is still the assembly's to say.</summary>
    [Fact]
    public void ABaseOfTheAppsBetweenThem_LeavesTheLibrarysCrossing()
    {
        const string between =
            """
            namespace App;

            public abstract class Between : Common.Loading
            {
                protected int Middle = 2;
            }
            """;
        using var solution = new Solution().Library("Common", files: ("Loading.cs", Loading))
            .App("App", ["Common"], files: [("Screens/Between.cs", between), ("Screens/Row.cs", Row.Replace("Row : Loading", "Row : Between").Replace("At + _own", "At + _own + Middle"))])
            .WithTheSdk("App");

        var built = solution.Build();

        built.Failed.Should().BeFalse(built.Errors);
        Adopted(built, "Row").Should().BeEquivalentTo("_own: 'declared'", "middle: 'declared'", "at: $eq$hydrate$dateTimeOffset", "kept: $eq$hydrate$decimal", "_private: 'declared'");
        Said(built, "App:App.Row").Should().Equal(OfLoading);
    }

    /// <summary>What a parent hands a component stays the parent's, a member of the library's base included, so what was
    /// loaded for another one is not put over it. The library names it its own way, so nothing of the app's says it. A focus
    /// node it is handed never crosses, and tells the component all the same.</summary>
    [Fact]
    public void WhatAParentHandsTheLibrarysBase_IsHandedInTheTwin()
    {
        var titled = Loading.Replace("public abstract class Loading :", "public abstract class Loading(string heading, FocusNode focus) :")
            .Replace("protected string Loaded => _private;", "protected string Loaded => _private + heading + focus.HasFocus;");
        var row = Row.Replace("sealed class Row : Loading", "sealed class Row(string title) : Loading(title, new FocusNode())").Replace("    public Row() => _own = 1;\n", "");
        using var solution = new Solution().Library("Common", files: ("Loading.cs", titled))
            .App("App", ["Common"], files: ("Screens/Row.cs", row)).WithTheSdk("App");

        var built = solution.Build();

        built.Failed.Should().BeFalse(built.Errors);
        Said(built, "App:App.Row").Should().BeEquivalentTo([.. OfLoading, "Common.Loading.heading CapturedParameter"]);
        Handed(built, "Row").Should().Contain(["'heading'", "'focus'"]);
    }

    /// <summary>A page of a plain library, which holds a service the container hands it.</summary>
    private static string Report(string shown) =>
        $$"""
        using eQuantic.UI.Primitives;

        namespace Common;

        public sealed class Reports
        {
            public string Title { get; set; } = "";
            public string Secret { get; set; } = "";
        }

        [Page("/report")]
        public sealed class Report(Reports reports) : StatelessComponent
        {
            public override VisualNode Build(ComponentContext context) => new Text({{shown}}, TypeRole.BodyM);
        }
        """;

    /// <summary>A service a page of the library holds crosses as what the browser reads of it, never whole, as one a page of
    /// the app holds does.</summary>
    [Fact]
    public void AServerValueAPlainLibrarysPageHolds_CrossesAsWhatIsReadOfIt()
    {
        using var solution = new Solution().Library("Common", files: ("Report.cs", Report("reports.Title")))
            .App("App", ["Common"], files: ("Screens/Home.cs", Placing("Common.Report").Replace("Report()", "Report(null!)"))).WithTheSdk("App");

        var built = solution.Build();

        built.Errors.Should().NotContain("error EQ", "a page is an entry point, which this solution has no bundler for, and nothing else is amiss");
        Said(built, "Common:Common.Report").Should().Equal("Common.Report.reports CapturedParameter of Title");
    }

    /// <summary>What the generator would refuse of an app's page, the build refuses of the library's, in the library's file.</summary>
    [Fact]
    public void AServerValueAPlainLibrarysPageLetsGo_IsRefusedInItsFile()
    {
        using var solution = new Solution().Library("Common", files: ("Report.cs", Report("string.Concat(reports)")))
            .App("App", ["Common"], files: ("Screens/Home.cs", Placing("Common.Report").Replace("Report()", "Report(null!)"))).WithTheSdk("App");

        var built = solution.Build();

        built.Failed.Should().BeTrue();
        built.ErrorsIn("Common").Should().ContainSingle().Which.Should().Contain("Report.cs(14,").And.Contain("error EQ2114: 'Report' uses 'reports'");
    }

    /// <summary>A base of the library that fills in a hand of the host on the server loses it on the way, wherever the base is
    /// declared, and the app's generator could not read it. It is said once, however many components stand on it.</summary>
    [Fact]
    public void AHandOfTheHostTheLibrarysBaseFillsIn_IsRefusedInItsFile()
    {
        const string filling =
            """
            using System.Threading;
            using eQuantic.UI.Primitives;

            namespace Common;

            public abstract class Filling : StatelessComponent, IServerPrefetch
            {
                protected FormController Form { get; } = new();

                [ServerOnly]
                public Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken)
                {
                    Form.Validate();
                    return Task.CompletedTask;
                }
            }
            """;
        static string Over(string name) =>
            $$"""
            using eQuantic.UI.Primitives;

            namespace App;

            public sealed class {{name}} : Common.Filling
            {
                public override VisualNode Build(ComponentContext context) => new Text(Form.GetHashCode() > 0 ? "a" : "b", TypeRole.BodyM);
            }
            """;
        using var solution = new Solution().Library("Common", files: ("Filling.cs", filling))
            .App("App", ["Common"], files: [("Screens/First.cs", Over("First")), ("Screens/Second.cs", Over("Second"))]).WithTheSdk("App");

        var built = solution.Build();

        built.Failed.Should().BeTrue();
        built.ErrorsIn("Common").Should().ContainSingle().Which.Should().Contain("Filling.cs(13,").And.Contain("error EQ2117");
    }

    /// <summary>The other way round: the library holds the hand and the app's own code fills it in, which the app's generator
    /// cannot tell from data, since the library is an assembly to it.</summary>
    [Fact]
    public void AHandOfTheLibrarysBaseTheAppFillsIn_IsRefusedInTheAppsFile()
    {
        const string holding =
            """
            using eQuantic.UI.Primitives;

            namespace Common;

            public abstract class Holding : StatelessComponent
            {
                protected FormController Form { get; } = new();
            }
            """;
        const string filling =
            """
            using System.Threading;
            using eQuantic.UI.Primitives;

            namespace App;

            public sealed class Row : Common.Holding, IServerPrefetch
            {
                [ServerOnly]
                public Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken)
                {
                    Form.Validate();
                    return Task.CompletedTask;
                }

                public override VisualNode Build(ComponentContext context) => new Text(Form.GetHashCode() > 0 ? "a" : "b", TypeRole.BodyM);
            }
            """;
        using var solution = new Solution().Library("Common", files: ("Holding.cs", holding))
            .App("App", ["Common"], files: ("Screens/Row.cs", filling)).WithTheSdk("App");

        var built = solution.Build();

        built.Failed.Should().BeTrue();
        built.ErrorsIn("App").Should().ContainSingle().Which.Should().Contain("Row.cs(11,").And.Contain("error EQ2117");
    }

    /// <summary>A page of the app over a library's base that keeps the server value the container hands the page, and what the
    /// library's own code reads of it (<paramref name="read"/>). <paramref name="shown"/> is what the page draws beside it, and
    /// <paramref name="current"/> a member of the library's that answers it.</summary>
    private static Solution Holding(string read, string session = "{ get; set; } = null!;", string shown = "Held()", string current = "") =>
        new Solution().Library("Common", files: ("SessionPage.cs",
            $$"""
            using eQuantic.UI.Primitives;

            namespace Common;

            public sealed class Session
            {
                public string Name { get; set; } = "";
                public string Mail { get; set; } = "";
                public string Describe() => Name + "!";
            }

            public abstract class SessionPage : StatelessComponent
            {
                protected Session Session {{session}}
                protected string Held() => {{read}};
                {{current}}
            }
            """)).App("App", ["Common"], files: ("Screens/Shop.cs",
            $$"""
            using Common;
            using eQuantic.UI.Primitives;

            namespace App;

            [Page("/shop")]
            public sealed class Shop : SessionPage
            {
                public Shop(Session session) { Session = session; }

                public override VisualNode Build(ComponentContext context) => new Text(Session.Name + {{shown}}, TypeRole.BodyM);
            }
            """)).WithTheSdk("App");

    /// <summary>The library's own code uses the server value in a way the browser cannot follow. The app's generator reads what
    /// the page does with it and marks the assembly as said, and what the library does is still eqc's to refuse.</summary>
    [Fact]
    public void AServerValueTheLibrarysBaseLosesHoldOf_IsRefusedInTheLibrarysFile()
    {
        using var solution = Holding("Session.Describe()");

        var built = solution.Build();

        built.Failed.Should().BeTrue();
        built.ErrorsIn("Common").Should().ContainSingle().Which.Should().Contain("SessionPage.cs(15,").And.Contain("error EQ2114");
    }

    /// <summary>The page's own code loses the server value behind a member of the library's that answers it. The app's generator
    /// sees that member and no body of it, so it says nothing, and eqc, which follows it, refuses it in the page's file.</summary>
    [Theory]
    [InlineData("Current.Describe()", "protected Session Current => Session;")]
    [InlineData("Current().Describe()", "protected Session Current() => Session;")]
    public void AServerValueLostInThePageBehindAMemberOfTheLibrarys_IsRefusedInThePagesFile(string shown, string current)
    {
        using var solution = Holding("Session.Mail", shown: shown, current: current);

        var built = solution.Build();

        built.Failed.Should().BeTrue();
        built.ErrorsIn("App").Should().ContainSingle().Which.Should().Contain("Shop.cs(11,").And.Contain("error EQ2114");
    }

    /// <summary>What the page reads through that member crosses, as what it reads of the property itself does.</summary>
    [Fact]
    public void WhatThePageReadsBehindAMemberOfTheLibrarys_Crosses()
    {
        using var solution = Holding("\"\"", shown: "Current.Mail", current: "protected Session Current => Session;");

        var built = solution.Build();

        built.Errors.Should().NotContain("error EQ");
        Said(built, "App:App.Shop").Should().ContainSingle().Which.Should().Contain("Name").And.Contain("Mail");
    }

    /// <summary>Two pages lose a server value each in one place of the library's: each is told, since mending one leaves the
    /// other.</summary>
    [Fact]
    public void OnePlaceThatLosesTwoServerValues_IsToldOfBoth()
    {
        const string bases =
            """
            using eQuantic.UI.Primitives;

            namespace Common;

            public sealed class Orders { public int Count { get; set; } }

            public sealed class Clients { public int Count { get; set; } }

            public static class Say { public static string One(object given) => "" + given; }

            public abstract class OrdersPage : StatelessComponent
            {
                protected Orders Orders { get; set; } = null!;
                protected string Shown => Say.One(Orders);
            }

            public abstract class ClientsPage : StatelessComponent
            {
                protected Clients Clients { get; set; } = null!;
                protected string Shown => Say.One(Clients);
            }
            """;
        static string Page(string name) =>
            $$"""
            using Common;
            using eQuantic.UI.Primitives;

            namespace App;

            [Page("/{{name}}")]
            public sealed class {{name}}Home : {{name}}Page
            {
                public {{name}}Home({{name}} given) { {{name}} = given; }

                public override VisualNode Build(ComponentContext context) => new Text(Shown, TypeRole.BodyM);
            }
            """;
        using var solution = new Solution().Library("Common", files: ("Pages.cs", bases))
            .App("App", ["Common"], files: [("Screens/OrdersHome.cs", Page("Orders")), ("Screens/ClientsHome.cs", Page("Clients"))]).WithTheSdk("App");

        var built = solution.Build();

        built.Failed.Should().BeTrue();
        built.ErrorsIn("Common").Should().HaveCount(2).And.OnlyContain(error => error.Contains("error EQ2114"))
            .And.ContainSingle(error => error.Contains("uses 'Orders'")).And.ContainSingle(error => error.Contains("uses 'Clients'"));
    }

    /// <summary>The page reads one member of the server value and the library's base another: the generator names the property
    /// with the first, eqc with both, and it crosses once, with both. One that keeps its store through <c>field</c> crosses as
    /// that store alone, though the generator, which sees no body of the library's, takes it for a property.</summary>
    [Theory]
    [InlineData("{ get; set; } = null!;", "session", "Property")]
    [InlineData("{ get => field; set => field = value; } = null!;", "$session", "BackingField")]
    public void AServerValueInALibrarysProperty_CrossesOnce_WithWhatBothRead(string session, string name, string kind)
    {
        using var solution = Holding("Session.Mail", session);

        var built = solution.Build();

        built.Errors.Should().NotContain("error EQ");
        Adopted(built, "Shop").Should().ContainSingle().Which.Should().StartWith($"{name}: ");
        Said(built, "App:App.Shop").Should().ContainSingle().Which.Should().StartWith($"Common.SessionPage.Session {kind} of ")
            .And.Contain("Name").And.Contain("Mail");
    }

    /// <summary>A row whose own members never cross, over a base that loads: what its parent hands it still says which row it
    /// is, so what was loaded follows it as the rows are drawn in another order.</summary>
    [Fact]
    public void AMemberThatNeverCrosses_IsNamedAsHanded_WhereTheLibrarysBaseAloneLoads()
    {
        const string row =
            """
            using Common;
            using eQuantic.UI.Primitives;

            namespace App;

            public sealed class Row(FocusNode focus) : Loading
            {
                public override VisualNode Build(ComponentContext context) => new Text(Loaded + focus.HasFocus, TypeRole.BodyM);
            }
            """;
        using var solution = new Solution().Library("Common", files: ("Loading.cs", Loading))
            .App("App", ["Common"], files: ("Screens/Row.cs", row)).WithTheSdk("App");

        var built = solution.Build();

        built.Failed.Should().BeFalse(built.Errors);
        Said(built, "App:App.Row").Should().Equal(OfLoading);
        built.Module("Row").Should().MatchRegex(@"static get \$handed\(\) \{\s*return \[[^\]]*'focus'");
    }

    /// <summary>One mistake in a base, met by the two components that stand on it in its own file, is told once, and a second
    /// mistake of that file is told beside it.</summary>
    [Theory]
    [InlineData("Form.Validate();", 1)]
    [InlineData("Form.Validate(); Form.Reset();", 2)]
    public void AMistakeInABase_IsSaidOnce_WhereItsComponentsShareItsFile(string filled, int mistakes)
    {
        var filling =
            $$"""
            using System.Threading;
            using eQuantic.UI.Primitives;

            namespace Common;

            public abstract class Filling : StatelessComponent, IServerPrefetch
            {
                protected FormController Form { get; } = new();

                [ServerOnly]
                public Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken)
                {
                    {{filled}}
                    return Task.CompletedTask;
                }

                public override VisualNode Build(ComponentContext context) => new Text(Form.GetHashCode() > 0 ? "a" : "b", TypeRole.BodyM);
            }

            public sealed class One : Filling;

            public sealed class Two : Filling;
            """;
        using var solution = new Solution().Library("Common", files: ("Filling.cs", filling))
            .App("App", ["Common"], files: [("Screens/Home.cs", Placing("Common.One")), ("Screens/Other.cs", Placing("Common.Two").Replace("Home", "Other"))])
            .WithTheSdk("App");

        var built = solution.Build();

        built.Failed.Should().BeTrue();
        built.ErrorsIn("Common").Should().HaveCount(mistakes)
            .And.OnlyContain(error => error.Contains("Filling.cs(13,") && error.Contains("error EQ2117"));
    }

    /// <summary>An app with no library, whose page takes a service only its server action uses: nothing of it crosses and no
    /// base is another project's, so the build has nothing to say to the server.</summary>
    [Fact]
    public void AnAppWhosePagesCarryNothing_WritesNoFile()
    {
        const string me =
            """
            using eQuantic.UI.Primitives;

            namespace App;

            public sealed class Db { public int Count() => 1; }

            [Page("/me")]
            public sealed class Me(Db db) : StatelessComponent
            {
                [ServerAction]
                public Task<int> Load() => Task.FromResult(db.Count());

                public override VisualNode Build(ComponentContext context) => new Text("me", TypeRole.BodyM);
            }
            """;
        using var solution = new Solution().App("App", [], files: ("Screens/Me.cs", me)).WithTheSdk("App");

        var built = solution.Build();

        built.Errors.Should().NotContain("error EQ");
        Hydration(built).Should().BeNull();
    }

    /// <summary>A base in a package with no source has no twin to stand on: the build names it, where it wrote a class over a
    /// name nothing defines, and what the base loads is never left behind in silence.</summary>
    [Fact]
    public void ABaseWithNoSource_FailsTheBuildByName()
    {
        using var solution = new Solution().Package("Common", ("Loading.cs", Loading))
            .App("App", ["Common"], files: ("Screens/Row.cs", Row)).WithTheSdk("App");

        var built = solution.Build();

        built.Failed.Should().BeTrue();
        built.ErrorsIn("App").Should().ContainSingle()
            .Which.Should().Contain("Row.cs(6,").And.Contain("error EQ2004: 'Common.Loading'").And.Contain("'Common'").And.Contain("`Row` would extend");
    }

    /// <summary>A save under hot reload that has the library's base load one member more, and one after which nothing of the app
    /// stands on it: the server reads the file again, so each says what the bundle of that save adopts.</summary>
    [Fact]
    public void ASaveOfTheLibrarysBase_WritesTheFileAgain()
    {
        using var solution = new Solution().Library("Common", files: ("Loading.cs", Loading))
            .App("App", ["Common"], files: ("Screens/Row.cs", Row)).WithTheSdk("App");
        var built = solution.Build();
        Said(built, "App:App.Row").Should().Equal(OfLoading);

        solution.Write("Common", "Loading.cs", Loading.Replace("protected string Loaded => _private;", "private int _more = 1;\n    protected string Loaded => _private + _more;")
            .Replace("DateTimeOffset.UtcNow);", "DateTimeOffset.UtcNow);\n        _more = 2;"));
        var (more, _) = solution.Rebuild(built);

        more.Failed.Should().BeFalse(more.Errors);
        Said(more, "App:App.Row").Should().BeEquivalentTo([.. OfLoading, "Common.Loading._more Field"]);
        Adopted(more, "Row").Should().Contain("_more: 'declared'");

        solution.Write("App", "Screens/Row.cs", "namespace App;\n\npublic static class Row;\n");
        var (none, _) = solution.Rebuild(more);

        none.Failed.Should().BeFalse(none.Errors);
        using var file = JsonDocument.Parse(Hydration(none)!);
        file.RootElement.GetProperty("components").EnumerateObject().Should().BeEmpty();
    }

    /// <summary>The entries the build wrote for a component beside the bundle: the member, its kind and its projection.</summary>
    private static IReadOnlyList<string> Said(Built built, string component)
    {
        using var file = JsonDocument.Parse(Hydration(built)!);
        return file.RootElement.GetProperty("components").GetProperty(component).EnumerateObject()
            .SelectMany(type => type.Value.EnumerateObject().Select(member =>
                $"{type.Name}.{member.Name} {member.Value.GetProperty("kind").GetString()}"
                + (member.Value.TryGetProperty("projection", out var projection) ? $" of {projection.GetString()}" : "")))
            .ToList();
    }

    /// <summary>What a twin adopts, each member with how it reads it.</summary>
    private static IReadOnlyList<string> Adopted(Built built, string component) =>
        Regex.Match(built.Module(component)!, @"static get \$hydration\(\) \{\s*return \{ (.*) \};").Groups[1].Value
            .Split(", ", StringSplitOptions.RemoveEmptyEntries);

    /// <summary>The slots the twin says its parent hands it.</summary>
    private static IReadOnlyList<string> Handed(Built built, string component) =>
        Regex.Match(built.Module(component)!, @"\$handed\b[^\[]*\[([^\]]*)\]").Groups[1].Value.Split(", ");

    /// <summary>What the build wrote for the server beside the bundle, or null where it wrote nothing.</summary>
    private static string? Hydration(Built built)
    {
        var path = Path.Combine(built.OutputDirectory, "hydration.json");
        return File.Exists(path) ? File.ReadAllText(path) : null;
    }
}
