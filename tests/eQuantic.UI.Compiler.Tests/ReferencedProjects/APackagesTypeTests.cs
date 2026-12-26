using FluentAssertions;

namespace eQuantic.UI.Compiler.Tests.ReferencedProjects;

/// <summary>
/// A type of an assembly the build has no source for, a package, has no module and no twin, so the
/// browser has no name for it (#822). A call of one of its members was refused (EQ2004), and every
/// other way of naming the class built with no diagnostic and wrote it: a static read was
/// <c>Status.label</c> and a construction <c>new Gauge('a')</c>, a ReferenceError at the page's first
/// render. Each is now the refusal a call gets, naming the member, the type and the assembly, built as
/// the SDK builds a solution that references a package (<see cref="Solution.Package"/>). What names no
/// class keeps building: a constant and an enum's member, which are their values, and <c>nameof</c>.
/// </summary>
public class APackagesTypeTests
{
    private const string Vendor =
        """
        namespace Vendor;

        public static class Status
        {
            public static string Label => "label";
            public static string Field = "field";
            public static readonly string Ready = "ready";
            public const int Answer = 42;
            public static int Count => 7;
            public static int MaxValue => 7;
            public static string Empty => "s";
            public static string Make() => "made";
            public static System.Globalization.CultureInfo Culture() => System.Globalization.CultureInfo.InvariantCulture;
            public static System.Globalization.CultureInfo Locale => System.Globalization.CultureInfo.InvariantCulture;
        }

        public class Gauge
        {
            public Gauge(string name) { Name = name; }
            public Gauge() { Name = "w"; }
            public string Name { get; set; }
            public static Gauge Default { get; } = new("d");
            public class Inner { public static string Value => "inner"; }
        }

        public record Money(decimal Amount, string Currency);

        public struct Spot
        {
            public Spot(int x) { X = x; }
            public int X { get; }
        }

        public delegate int Scale(int __target);

        public class GaugeCollection<T> { }

        public interface IStatus { public static string Label => "ready"; }

        public static class Guid { public static string Empty => "e"; }

        public static class DateTime { public static string Now => "n"; }

        public enum Level { Low, High }

        public class Box<T> { public static string Empty => "empty"; }

        public class Refused(string message) : System.Exception(message);
        """;

    private static string Home(string expression, string usings = "using Vendor;", string members = "") =>
        $$"""
        using eQuantic.UI.Primitives;
        {{usings}}
        namespace App.Screens;

        public sealed class Home : StatelessComponent
        {
            public override VisualNode Build(ComponentContext context) =>
                Text({{expression}}, TypeRole.BodyM, context.Theme.TextPrimary, maxLines: 1);
        {{members}}
        }
        """;

    private static Solution With(string home) =>
        new Solution()
            .Package("Vendor", ("Vendor.cs", Vendor))
            .App("App", references: ["Vendor"], globalUsings: SharedLibrary.Factories, files: [("Screens/Home.cs", home)]);

    /// <summary>Each way a page names a member or a construction of a package's type, and the member the
    /// refusal names.</summary>
    [Theory]
    // A static property, a field and a read-only field, through a using and qualified.
    [InlineData("Status.Label", "using Vendor;", "'Vendor.Status.Label'")]
    [InlineData("Vendor.Status.Label", "", "'Vendor.Status.Label'")]
    [InlineData("Status.Field", "using Vendor;", "'Vendor.Status.Field'")]
    [InlineData("Status.Ready", "using Vendor;", "'Vendor.Status.Ready'")]
    [InlineData("Gauge.Default.Name", "using Vendor;", "'Vendor.Gauge.Default'")]
    // A nested type's static, and a generic type's.
    [InlineData("Gauge.Inner.Value", "using Vendor;", "'Vendor.Gauge.Inner.Value'")]
    [InlineData("Box<int>.Empty", "using Vendor;", "'Vendor.Box<int>.Empty'")]
    // Reached bare through `using static`: a read and a call.
    [InlineData("Label", "using static Vendor.Status;", "'Vendor.Status.Label'")]
    [InlineData("Make()", "using static Vendor.Status;", "'Vendor.Status.Make'")]
    // A construction: explicit, qualified, with an initializer, a record and a struct.
    [InlineData("new Gauge(\"a\").Name", "using Vendor;", "'Vendor.Gauge'")]
    [InlineData("new Vendor.Gauge(\"a\").Name", "", "'Vendor.Gauge'")]
    [InlineData("new Gauge { Name = \"x\" }.Name", "using Vendor;", "'Vendor.Gauge'")]
    [InlineData("new Money(1m, \"EUR\").Currency", "using Vendor;", "'Vendor.Money'")]
    [InlineData("new Spot(1).X.ToString()", "using Vendor;", "'Vendor.Spot'")]
    // A collection of the package's, which no spelling makes the browser's array.
    [InlineData("new GaugeCollection<int>().ToString()", "using Vendor;", "'Vendor.GaugeCollection<int>'")]
    // A static named Count, which no collection's table answers, and an interface's static (Copilot's second
    // review of #958).
    [InlineData("Status.Count.ToString()", "using Vendor;", "'Vendor.Status.Count'")]
    [InlineData("IStatus.Label", "using Vendor;", "'Vendor.IStatus.Label'")]
    // A static named like a member a shortcut answers by its name, Guid.Empty and DateTime.Now (#961).
    [InlineData("Vendor.Guid.Empty", "", "'Vendor.Guid.Empty'")]
    [InlineData("Vendor.DateTime.Now", "", "'Vendor.DateTime.Now'")]
    // Through an alias named like a type a strategy claims by its spelling: the numeric constants, an instant's
    // statics, string.Empty, and the member access's Guid.Empty and DateTime.Now (#964).
    [InlineData("Int32.MaxValue.ToString()", "using Int32 = Vendor.Status;", "'Vendor.Status.MaxValue'")]
    [InlineData("DateTimeOffset.Now", "using DateTimeOffset = Vendor.DateTime;", "'Vendor.DateTime.Now'")]
    [InlineData("String.Empty", "using String = Vendor.Status;", "'Vendor.Status.Empty'")]
    [InlineData("Guid.Empty", "using Guid = Vendor.Guid;", "'Vendor.Guid.Empty'")]
    [InlineData("DateTime.Now", "using DateTime = Vendor.DateTime;", "'Vendor.DateTime.Now'")]
    // A static method's group.
    [InlineData("((System.Func<string>)Status.Make)()", "using Vendor;", "'Vendor.Status.Make'")]
    // A chain rooted in a refused static is told once, at its root, as a chain from GetType is (Copilot's third
    // review of #964): through GetType, through a member of the platform no value carries, and through members
    // that translate, a call's chain and a read's.
    [InlineData("Status.Make().GetType().Name", "using Vendor;", "'Vendor.Status.Make'")]
    [InlineData("Make().GetType().Name", "using static Vendor.Status;", "'Vendor.Status.Make'")]
    [InlineData("Status.Culture().Name", "using Vendor;", "'Vendor.Status.Culture'")]
    [InlineData("Status.Make().ToString().Length.ToString()", "using Vendor;", "'Vendor.Status.Make'")]
    [InlineData("Status.Locale.Name", "using Vendor;", "'Vendor.Status.Locale'")]
    [InlineData("Status.Label.Length.ToString()", "using Vendor;", "'Vendor.Status.Label'")]
    // And so is a chain from a refused construction.
    [InlineData("new Gauge(\"a\").GetType().Name", "using Vendor;", "'Vendor.Gauge'")]
    public void ANameOfAPackagesType_FailsTheBuild_NamingTheMemberAndTheAssembly(string expression, string usings, string member)
    {
        using var solution = With(Home(expression, usings));
        var built = solution.Build();

        built.Failed.Should().BeTrue("the browser has no name for a package's type");
        built.ErrorsIn("App").Should().ContainSingle()
            .Which.Should().StartWith(solution.FileOf("App", "Screens/Home.cs") + "(")
            .And.Contain("error EQ2004").And.Contain(member).And.Contain("'Vendor'");
        built.Module("Home").Should().BeNull("a refused page writes no module");
    }

    /// <summary>
    /// A type test of a package's type has nothing to ask (#951): the runtime holds no twin to test
    /// against, so `is` was a null check, true for any value, and `as` handed the value back.
    /// </summary>
    [Theory]
    [InlineData("(Value is Gauge).ToString()", "using Vendor;", "'Vendor.Gauge'")]
    [InlineData("(Value is Vendor.Gauge).ToString()", "", "'Vendor.Gauge'")]
    [InlineData("(Value is G).ToString()", "using G = Vendor.Gauge;", "'Vendor.Gauge'")]
    [InlineData("(Value is Money).ToString()", "using Vendor;", "'Vendor.Money'")]
    [InlineData("(Value is Spot).ToString()", "using Vendor;", "'Vendor.Spot'")]
    [InlineData("(Value is IStatus).ToString()", "using Vendor;", "'Vendor.IStatus'")]
    [InlineData("(Value is Level).ToString()", "using Vendor;", "'Vendor.Level'")]
    [InlineData("(Value is Box<int>).ToString()", "using Vendor;", "'Vendor.Box<int>'")]
    [InlineData("(Value as Gauge) == null ? \"a\" : \"b\"", "using Vendor;", "'Vendor.Gauge'")]
    [InlineData("Value is Gauge ? \"a\" : \"b\"", "using Vendor;", "'Vendor.Gauge'")]
    [InlineData("Value switch { Gauge => \"a\", _ => \"b\" }", "using Vendor;", "'Vendor.Gauge'")]
    public void ATypeTestOfAPackagesType_FailsTheBuild_NamingTheTypeAndTheAssembly(string expression, string usings, string type)
    {
        using var solution = With(Home(expression, usings, "    private static object Value => \"x\";"));
        var built = solution.Build();

        built.Failed.Should().BeTrue("nothing in the browser can say a value is a package's type");
        built.ErrorsIn("App").Should().ContainSingle()
            .Which.Should().Contain("error EQ2004").And.Contain(type).And.Contain("'Vendor'");
    }

    /// <summary>A class or a record of the app's that derives from a package's (#2958): its module extended a name nothing
    /// defines, or imported a module nobody writes.</summary>
    [Theory]
    [InlineData("public class Dial : Gauge;", "'Vendor.Gauge'")]
    [InlineData("public record Price(string Shown) : Money(1m, \"EUR\");", "'Vendor.Money'")]
    [InlineData("public class Dial : Vendor.Box<int>;", "'Vendor.Box<int>'")]
    public void AClassOverAPackages_FailsTheBuild_NamingTheBaseAndTheAssembly(string declaration, string named)
    {
        var name = declaration.Split(' ', '(')[2];
        using var solution = With(Home($"new {name}({(name == "Price" ? "\"x\"" : "")}).ToString()") + "\n" + declaration + "\n");
        var built = solution.Build();

        built.Failed.Should().BeTrue();
        built.ErrorsIn("App").Should().ContainSingle()
            .Which.Should().Contain($"error EQ2004: {named} has no JavaScript translation").And.Contain("'Vendor'").And.Contain($"`{name}` would extend");
    }

    /// <summary>Each way the code that crosses reaches the class: its construction, one of a class over it, its static, and a
    /// type test, which names the class it asks for.</summary>
    [Theory]
    [InlineData("new Knob().ToString()")]
    [InlineData("Dial.Made().ToString()")]
    [InlineData("(Value is Dial).ToString()")]
    public void AClassOverAPackages_IsRefusedWhereTheBrowsersCodeNamesIt(string expression)
    {
        const string classes = "\npublic class Dial : Gauge { public static int Made() => 1; }\n\npublic class Knob : Dial;\n";
        using var solution = With(Home(expression, members: "    private static object Value => \"x\";") + classes);
        var built = solution.Build();

        built.Failed.Should().BeTrue();
        built.ErrorsIn("App").Should().ContainSingle()
            .Which.Should().Contain("Home.cs(8,").And.Contain("error EQ2004: 'Vendor.Gauge'").And.Contain("`Dial` would extend");
    }

    /// <summary>A record is refused where it is declared, since its class rebuilds every value of it that crosses, and so is a
    /// component, which is there to be drawn: the code that makes one is not refused beside it.</summary>
    [Theory]
    [InlineData("private Price _price = new(\"x\");", "_price.Shown", "public record Price(string Shown) : Money(1m, \"EUR\");", "'Vendor.Money'", "`Price` would extend")]
    [InlineData("private readonly Lamp _lamp = new();", "_lamp.Key ?? \"\"", "public class Lamp : Lit;", "'Vendor.Lit'", "`Lamp` would extend")]
    public void ARecordOrAComponentOverAPackages_IsRefusedOnce_WhereItIsDeclared(string field, string shown, string declaration, string named, string refused)
    {
        using var solution = new Solution()
            .Package("Vendor", ("Vendor.cs", Vendor + "\n\npublic class Lit : eQuantic.UI.Primitives.StatelessComponent\n{\n"
                + "    public override eQuantic.UI.Primitives.VisualNode Build(eQuantic.UI.Primitives.ComponentContext context) => null!;\n}\n"))
            .App("App", references: ["Vendor"], globalUsings: SharedLibrary.Factories, files:
                [("Screens/Home.cs", Home(shown, members: "    " + field)), ("Screens/Declared.cs", $"using Vendor;\n\nnamespace App.Screens;\n\n{declaration}\n")]);
        var built = solution.Build();

        built.Failed.Should().BeTrue();
        built.ErrorsIn("App").Should().ContainSingle().Which.Should().Contain("Declared.cs(5,").And.Contain($"error EQ2004: {named}").And.Contain(refused);
    }

    /// <summary>A service the browser builds for a page is a construction of its class too, though no code of the page's
    /// names it.</summary>
    [Fact]
    public void AServiceOverAPackages_IsRefusedWhereTheBrowserWouldBuildIt()
    {
        const string page =
            """
            using eQuantic.UI.Primitives;

            namespace App.Screens;

            public interface IDial { string Read(); }

            public sealed class Dial : Vendor.Gauge, IDial { public string Read() => Name; }

            [Page("/dial")]
            public sealed class DialPage(IDial dial) : StatelessComponent
            {
                public override VisualNode Build(ComponentContext context) => new Text(dial.Read(), TypeRole.BodyM);
            }
            """;
        const string program =
            """
            using Microsoft.Extensions.DependencyInjection;

            new ServiceCollection().AddSingleton<App.Screens.IDial, App.Screens.Dial>();
            """;
        using var solution = new Solution().Package("Vendor", ("Vendor.cs", Vendor))
            .App("App", references: ["Vendor"], globalUsings: SharedLibrary.Factories, files: [("Program.cs", program), ("Screens/DialPage.cs", page)]);
        var built = solution.Build();

        built.Failed.Should().BeTrue();
        built.ErrorsIn("App").Should().ContainSingle()
            .Which.Should().Contain("DialPage.cs(").And.Contain("error EQ2004: 'Vendor.Gauge'").And.Contain("`Dial` would extend");
    }

    /// <summary>A class of the server's over a package's, as a database context is, which the page keeps for its server
    /// action, and one a server action answers: the browser's code annotates with them and loads neither, so the build has
    /// nothing to refuse.</summary>
    [Fact]
    public void AClassOverAPackagesThatOnlyTheServerUses_Builds()
    {
        const string members =
            """
                private readonly Store _store;
                public Home(Store store) { _store = store; }

                [eQuantic.UI.Primitives.ServerAction]
                public System.Threading.Tasks.Task<System.Collections.Generic.List<Row>> Load() => System.Threading.Tasks.Task.FromResult(_store.Rows());
            """;
        const string classes = "\npublic class Store : Gauge { public System.Collections.Generic.List<Row> Rows() => new(); }\n\npublic class Row : Gauge { public int Id { get; set; } }\n";
        using var solution = With(Home("\"x\"", members: members) + classes);
        var built = solution.Build();

        built.Failed.Should().BeFalse(built.Errors);
        built.Module("Home").Should().NotContain("new Store").And.NotContain("new Row");
    }

    /// <summary>Where the page's code only annotates with such a class, a server action's parameter, a collection's argument and a
    /// cast, the JavaScript holds no trace of it: a page may load one, keep it and send it back.</summary>
    [Theory]
    [InlineData("[eQuantic.UI.Primitives.ServerAction] public System.Threading.Tasks.Task Save(Dial dial) => System.Threading.Tasks.Task.CompletedTask;", "\"x\"")]
    [InlineData("[eQuantic.UI.Primitives.ServerAction] public System.Threading.Tasks.Task Save(Dial? dial, Dial[] dials, System.Collections.Generic.List<Dial> all) => System.Threading.Tasks.Task.CompletedTask;", "\"x\"")]
    [InlineData("private readonly System.Collections.Generic.Dictionary<string, Dial> _by = new();", "_by.Count.ToString()")]
    [InlineData("private readonly System.Collections.Generic.HashSet<Dial> _by = new();", "_by.Count.ToString()")]
    [InlineData("private readonly System.Collections.Generic.Queue<Dial> _by = new();", "_by.Count.ToString()")]
    [InlineData("private static int Of(System.Collections.Generic.Dictionary<string, Dial> by) => by.Count;", "Of(new()).ToString()")]
    [InlineData("private readonly object _value = \"x\";", "((Dial)_value).Name")]
    public void AClassOverAPackages_ThatTheBrowsersCodeOnlyAnnotatesWith_Builds(string member, string shown)
    {
        using var solution = With(Home(shown, members: "    " + member) + "\npublic class Dial : Gauge { public new string Name { get; set; } = \"\"; }\n");
        var built = solution.Build();

        built.Failed.Should().BeFalse(built.Errors);
        built.Module("Home").Should().NotContain("instanceof Dial").And.NotContain("new Dial");
    }

    /// <summary>A class only the server uses may name itself, or another over a package's, in its own body: its module is written
    /// where a page's field is annotated with it, and nothing loads that module.</summary>
    [Theory]
    [InlineData("public static Store Open() => new();")]
    [InlineData("public override bool Equals(object? other) => other is Store; public override int GetHashCode() => 1;")]
    [InlineData("private static int s_opened = 1; public int Opened => s_opened + Store.s_opened;")]
    [InlineData("public Orders Orders => new Orders();")]
    public void AClassOnlyTheServerUses_MayNameOneOverAPackagesInItsOwnBody(string body)
    {
        const string members =
            """
                private readonly Store _store;
                public Home(Store store) { _store = store; }

                [eQuantic.UI.Primitives.ServerAction]
                public System.Threading.Tasks.Task<int> Load() => System.Threading.Tasks.Task.FromResult(_store.GetHashCode());
            """;
        using var solution = With(Home("\"x\"", members: members) + $"\npublic sealed class Store : Gauge {{ {body} }}\n\npublic sealed class Orders : Gauge;\n");
        var built = solution.Build();

        built.Failed.Should().BeFalse(built.Errors);
    }

    /// <summary>A type nested in such a class is a module of its own, which the page can load, so what its body names is asked of
    /// it.</summary>
    [Fact]
    public void ATypeNestedInAClassOverAPackages_IsRefusedWhereItNamesIt()
    {
        const string store = "\npublic class Store : Gauge { public int Rows = 1; public class Reader { public static int Read() => new Store().Rows; } }\n";
        using var solution = With(Home("Store.Reader.Read().ToString()") + store);
        var built = solution.Build();

        built.Failed.Should().BeTrue();
        built.ErrorsIn("App").Should().ContainSingle()
            .Which.Should().Contain("error EQ2004: 'Vendor.Gauge'").And.Contain("`Store` would extend");
    }

    /// <summary>An exception of the app's over a package's stands on the runtime's own exception, which carries the .NET types
    /// it is, the package's among them, so a typed <c>catch</c> asks for either.</summary>
    [Fact]
    public void AnExceptionOverAPackages_Builds()
    {
        const string members =
            """
                private static string Tried()
                {
                    try { throw new QuotaExceeded("over"); }
                    catch (QuotaExceeded e) { return e.Message; }
                }
            """;
        using var solution = With(Home("Tried()", members: members) + "\npublic sealed class QuotaExceeded(string message) : Refused(message);\n");
        var built = solution.Build();

        built.Failed.Should().BeFalse(built.Errors);
        built.Module("QuotaExceeded").Should().Contain("extends $eq.exceptions.Exception").And.Contain("'Vendor.Refused'");
    }

    /// <summary>A target-typed construction names the class as surely as one that spells it.</summary>
    [Fact]
    public void ATargetTypedConstructionOfAPackagesType_FailsTheBuild()
    {
        using var solution = With(Home("Pick(new(\"t\"))", members: "    private static string Pick(Gauge w) => w.Name;"));
        var built = solution.Build();

        built.Failed.Should().BeTrue();
        built.ErrorsIn("App").Should().ContainSingle()
            .Which.Should().Contain("error EQ2004").And.Contain("'Vendor.Gauge'").And.Contain("'Vendor'");
    }

    /// <summary>A package of eQuantic's own that is not the SDK's, the eQuantic.Core family an app may
    /// reference, has no twin either: the browser's names are decided by the assembly the SDK ships, not
    /// by a namespace that starts like the SDK's. Its read, its call and its construction were written as
    /// names, because the fences took every "eQuantic." namespace for the framework.</summary>
    [Theory]
    [InlineData("Clock.Zone", "'eQuantic.Core.Timing.Clock.Zone'")]
    [InlineData("Clock.Now()", "'eQuantic.Core.Timing.Clock.Now'")]
    [InlineData("new Clock(\"a\").Name", "'eQuantic.Core.Timing.Clock'")]
    public void ANameOfAnEQuanticPackageTheSdkDoesNotShip_FailsTheBuild(string expression, string member)
    {
        const string Core =
            """
            namespace eQuantic.Core.Timing;

            public class Clock
            {
                public Clock(string name) { Name = name; }
                public string Name { get; }
                public static string Zone => "UTC";
                public static string Now() => "now";
            }
            """;
        using var solution = new Solution()
            .Package("eQuantic.Core", ("Clock.cs", Core))
            .App("App", references: ["eQuantic.Core"], globalUsings: SharedLibrary.Factories,
                files: [("Screens/Home.cs", Home(expression, "using eQuantic.Core.Timing;"))]);
        var built = solution.Build();

        built.Failed.Should().BeTrue("the browser has no twin of a type the SDK does not ship");
        built.ErrorsIn("App").Should().ContainSingle()
            .Which.Should().Contain("error EQ2004").And.Contain(member).And.Contain("'eQuantic.Core'");
        built.Module("Home").Should().BeNull("a refused page writes no module");
    }

    /// <summary>What names no class keeps building: a constant and an enum's member are their values,
    /// and a value's name is text.</summary>
    [Theory]
    [InlineData("Status.Answer.ToString()", "String(42)")]
    [InlineData("Level.High.ToString()", "'High'")]
    [InlineData("nameof(Gauge)", "'Gauge'")]
    public void AValueAPackagesTypeHolds_Builds(string expression, string written)
    {
        using var solution = With(Home(expression));
        var built = solution.Build();

        built.Failed.Should().BeFalse(built.Errors);
        built.Module("Home").Should().Contain(written).And.NotContain("Status.").And.NotContain("Level.");
    }

    /// <summary>A group of a package delegate's Invoke whose parameter is named like the receiver the speculated
    /// call holds: the call is bound with a receiver named apart from every parameter, so it binds the
    /// group's own method (Copilot's review of #958). The parameter hid the receiver, the call bound
    /// nothing, and the group was refused.</summary>
    [Fact]
    public void AGroupOfADelegatesInvoke_BindsWhateverItsParametersAreNamed()
    {
        using var solution = With(Home("Twice(x => x * 2)",
            members: "    private static string Twice(Scale scale) { System.Func<int, int> f = scale.Invoke; return f(3).ToString(); }"));
        var built = solution.Build();

        built.Failed.Should().BeFalse(built.Errors);
        // The receiver held apart from the parameter, never the parameter called with itself.
        built.Module("Home").Should().NotContain("=> __target(__target)").And.Contain("___target(__target)");
    }

    /// <summary>A target-typed construction of a package's collection is refused as the explicit one is: the
    /// fence asks the symbol, and a type whose name holds <c>Collection&lt;</c> was let through and built as an
    /// empty array (Copilot's review of #958).</summary>
    [Fact]
    public void ATargetTypedConstructionOfAPackagesCollection_FailsTheBuild()
    {
        using var solution = With(Home("Count(new()).ToString()",
            members: "    private static int Count(GaugeCollection<int> items) => 1;"));
        var built = solution.Build();

        built.Failed.Should().BeTrue("a package's collection has no twin, whatever its name says");
        built.ErrorsIn("App").Should().ContainSingle()
            .Which.Should().Contain("error EQ2004").And.Contain("'Vendor.GaugeCollection<int>'").And.Contain("'Vendor'");
    }
}
