using FluentAssertions;

namespace eQuantic.UI.Compiler.Tests.ReferencedProjects;

/// <summary>
/// A served eqc compiles again only the files a save can have changed (#1281): after a save that changed
/// bodies alone, the files it changed and the files whose last compile read one of them, and after any
/// other save, every file. Every case holds the warm build to what a cold build writes after the same
/// edit, byte for byte, and the cases whose dependency is a read first prove that the read matters: the
/// module a cold build writes changes with the edit, so a build that forgot the read would leave it stale.
/// </summary>
public class ASaveCompilesWhatItTouchedTests
{
    private const string Prices =
        """
        namespace Shop;

        public static class Prices
        {
            public const string Label = "Ten coins";
        }
        """;

    private const string Tag =
        """
        using eQuantic.UI.Primitives;

        namespace Shop;

        public sealed class Tag : StatelessComponent
        {
            public override VisualNode Build(ComponentContext context) => Text(Prices.Label, TypeRole.BodyM);
        }
        """;

    private const string Banner =
        """
        using eQuantic.UI.Primitives;

        namespace Shop;

        public sealed class Banner : StatelessComponent
        {
            public override VisualNode Build(ComponentContext context) => Text("Welcome", TypeRole.BodyM);
        }
        """;

    private static Solution Shop(params (string Path, string Source)[] more) => new Solution()
        .App("Shop", globalUsings: SharedLibrary.Factories,
            files: [("Prices.cs", Prices), ("Components/Tag.cs", Tag), ("Components/Banner.cs", Banner), .. more]);

    private static string CompilerErrors(Built built) =>
        string.Join('\n', built.Errors.Split('\n').Where(line => line.Contains(": error ", StringComparison.Ordinal)));

    private static Dictionary<string, string> ModulesOf(Built built) =>
        built.Modules.ToDictionary(name => name, name => built.Module(name)!);

    private static IEnumerable<string> Names(IEnumerable<string> files) => files.Select(Path.GetFileName)!;

    /// <summary>The warm build after <paramref name="edit"/>, and the cold one after it, which it must equal.</summary>
    private static (Built Warm, Dictionary<string, string> WarmModules, Dictionary<string, string> Cold) Save(
        Solution solution, Built before, Action edit)
    {
        edit();
        var (warm, wasWarm) = solution.Rebuild(before);
        wasWarm.Should().BeTrue("only the text of a file changed");
        CompilerErrors(warm).Should().BeEmpty();
        var warmModules = ModulesOf(warm);
        return (warm, warmModules, ModulesOf(solution.Build()));
    }

    [Fact]
    public void ABodyOfOneScreen_CompilesThatFileAlone()
    {
        using var solution = Shop();
        var cold = solution.Build();
        CompilerErrors(cold).Should().BeEmpty();

        var (warm, modules, coldAgain) = Save(solution, cold,
            () => solution.Write("Shop", "Components/Banner.cs", Banner.Replace("Welcome", "Hello there")));

        Names(warm.AppBuild.CompiledFiles).Should().Equal(["Banner.cs"],
            "the save changed a body of Banner.cs, and no other file's compile read it");
        modules["Banner"].Should().Contain("Hello there");
        modules.Should().Equal(coldAgain, "a warm build writes what a cold build writes after the same edit");
        warm.Output.Should().Contain("Compiled 1 of 3 file(s)");
    }

    /// <summary>
    /// The work a save did, as eqc counts it for the edit-to-view measurement (#1909): the files it walked, and the
    /// modules it wrote, which leave out a module whose text was already on disk. A save of one screen writes that
    /// screen's module; the cold build writes every one. A loaded machine moves neither number, which is why the
    /// measurement holds a save to them rather than to the clock alone.
    /// </summary>
    [Fact]
    public void ASaveOfOneScreen_WritesThatScreensModule_AndSaysSo()
    {
        using var solution = Shop();
        var cold = solution.Build();
        CompilerErrors(cold).Should().BeEmpty();
        cold.AppBuild.FilesWalked.Should().Be(3);
        cold.AppBuild.ModulesWritten.Should().Be(cold.Modules.Count(), "a cold build writes every module");

        var (warm, _, _) = Save(solution, cold,
            () => solution.Write("Shop", "Components/Banner.cs", Banner.Replace("Welcome", "Hello there")));

        warm.AppBuild.FilesWalked.Should().Be(3, "the save walked every file, and compiled one of them");
        warm.AppBuild.CompiledFiles.Should().ContainSingle();
        warm.AppBuild.ModulesWritten.Should().Be(1, "the one module whose text the save changed");

        warm.AppBuild.CompileAndBundle().Should().BeFalse();
        warm.AppBuild.ModulesWritten.Should().Be(0, "a second compile with nothing changed writes nothing, and says its own work");
    }

    [Fact]
    public void ADefaultInterfaceMembersBody_CompilesTheClassItIsCopiedInto()
    {
        const string greeter = "namespace Shop;\n\npublic interface IGreeter\n{\n    string Greeting() => \"Hello\";\n}\n";
        const string welcome = "namespace Shop;\n\npublic sealed class Welcome : IGreeter\n{\n}\n";
        const string card =
            """
            using eQuantic.UI.Primitives;

            namespace Shop;

            public sealed class Card : StatelessComponent
            {
                public override VisualNode Build(ComponentContext context) =>
                    Text(((IGreeter)new Welcome()).Greeting(), TypeRole.BodyM);
            }
            """;
        using var solution = Shop(("IGreeter.cs", greeter), ("Welcome.cs", welcome), ("Components/Card.cs", card));
        var cold = solution.Build();
        CompilerErrors(cold).Should().BeEmpty();
        var before = ModulesOf(cold);

        var (warm, modules, coldAgain) = Save(solution, cold,
            () => solution.Write("Shop", "IGreeter.cs", greeter.Replace("Hello", "Hola")));

        coldAgain["Welcome"].Should().NotBe(before["Welcome"], "the default member's body is copied into the class's module");
        Names(warm.AppBuild.CompiledFiles).Should().Contain("Welcome.cs", "its compile read the interface's file");
        Names(warm.AppBuild.CompiledFiles).Should().NotContain("Banner.cs");
        modules.Should().Equal(coldAgain);
    }

    [Fact]
    public void WhatABaseGivesItsMember_IsReadByTheScreenThatPassesItOn()
    {
        // Board.cs passes a member of Shown.cs in a service's place, and whether the code made it is said in Shown.cs.
        const string stars = "namespace Shop;\n\npublic interface IStars { string Of(string text); }\n"
            + "public sealed class Five : IStars { public string Of(string text) => \"*\" + text; }\n";
        const string rated = "using eQuantic.UI.Primitives;\n\nnamespace Shop;\n\npublic sealed class Rated(IStars? stars, string label) : StatelessComponent\n{\n"
            + "    public override VisualNode Build(ComponentContext context) => Text(stars?.Of(label) ?? label, TypeRole.BodyM);\n}\n";
        const string shown = "using eQuantic.UI.Primitives;\n\nnamespace Shop;\n\npublic abstract class Shown : StatelessComponent\n{\n"
            + "    protected readonly IStars? Kept;\n    protected Shown() { Kept = null; }\n}\n";
        const string board = "using eQuantic.UI.Primitives;\n\nnamespace Shop;\n\npublic sealed class Board : Shown\n{\n"
            + "    public override VisualNode Build(ComponentContext context) => new Rated(Kept, \"a\");\n}\n";
        using var solution = Shop(("Stars.cs", stars), ("Components/Rated.cs", rated), ("Components/Shown.cs", shown), ("Components/Board.cs", board));
        var cold = solution.Build();
        CompilerErrors(cold).Should().BeEmpty();

        solution.Write("Shop", "Components/Shown.cs", shown.Replace("Kept = null", "Kept = new Five()"));
        var (warm, wasWarm) = solution.Rebuild(cold);

        wasWarm.Should().BeTrue("only the text of a file changed");
        Names(warm.AppBuild.CompiledFiles).Should().Contain("Board.cs", "its compile read the base's file");
        CompilerErrors(warm).Should().Contain("Board.cs").And.Contain("EQ2116");
        CompilerErrors(solution.Build()).Should().Contain("EQ2116");
    }

    /// <summary>
    /// Two files call the method, and whether it writes its value is read once and kept: the second
    /// compile takes the answer the first one computed, and must note the body the first one read.
    /// </summary>
    [Fact]
    public void AStructMethodsBody_CompilesEveryFileThatCallsIt()
    {
        const string counter =
            "namespace Shop;\n\npublic struct Counter\n{\n    public int Count;\n\n    public void Bump() { Count++; }\n}\n";
        const string tally =
            """
            using eQuantic.UI.Primitives;

            namespace Shop;

            public sealed class Tally : StatelessComponent
            {
                private readonly Counter _counter = new();

                public override VisualNode Build(ComponentContext context)
                {
                    _counter.Bump();
                    return Text($"{_counter.Count}", TypeRole.BodyM);
                }
            }
            """;
        using var solution = Shop(("Counter.cs", counter), ("Components/Tally.cs", tally),
            ("Components/Recount.cs", tally.Replace("class Tally", "class Recount")));
        var cold = solution.Build();
        CompilerErrors(cold).Should().BeEmpty();
        var before = ModulesOf(cold);

        var (warm, modules, coldAgain) = Save(solution, cold,
            () => solution.Write("Shop", "Counter.cs", counter.Replace("{ Count++; }", "{ }")));

        coldAgain["Tally"].Should().NotBe(before["Tally"],
            "a call on a readonly field copies the value only when the method writes it, which its body says");
        coldAgain["Recount"].Should().NotBe(before["Recount"]);
        Names(warm.AppBuild.CompiledFiles).Should().Contain(["Tally.cs", "Recount.cs"],
            "each compile read the method's body, the second through the answer the first one kept");
        modules.Should().Equal(coldAgain);
    }

    /// <summary>
    /// Two files call a method that stands beside an explicit implementation of its name, and whether that one hands
    /// back what the method answers, which its body says, decides the name both calls are written with. Every module
    /// of a build is bound in one compilation, so the second compile takes what the first one settled (#2729).
    /// </summary>
    [Fact]
    public void AnExplicitImplementationsBody_CompilesEveryFileThatCallsTheMethodBesideIt()
    {
        const string basket =
            """
            namespace Shop;

            public interface ICounted { int Count(); }

            public sealed class Basket : ICounted
            {
                public int Count() => 1;

                int ICounted.Count() => Count();
            }
            """;
        const string stock =
            "namespace Shop;\n\npublic static class Stock\n{\n    public static Basket Take() => new();\n}\n";
        using var solution = Shop(("Basket.cs", basket), ("Stock.cs", stock),
            ("Components/Total.cs", Counting("Total", "Taken", "private int Taken => Stock.Take().Count();")),
            ("Components/Again.cs", Counting("Again", "Taken", "private int Taken => Stock.Take().Count();")));
        ABodyBothRead(solution, "Basket.cs", basket.Replace("ICounted.Count() => Count();", "ICounted.Count() => 2;"), "Total", "Again");
    }

    /// <summary>
    /// Two components reach themselves through a function of a file neither names, once its body calls them, and a
    /// function that reaches itself declares its return. That function's calls are read once for the build (#2729).
    /// </summary>
    [Fact]
    public void ABodyThatClosesALoop_CompilesEveryFileOnIt()
    {
        const string steps =
            "namespace Shop;\n\npublic static class Steps\n{\n    public static int Next(int n) => Stairs.Climb(n);\n}\n";
        const string stairs =
            "namespace Shop;\n\npublic static class Stairs\n{\n    public static int Climb(int n) { return n; }\n}\n";
        using var solution = Shop(("Steps.cs", steps), ("Stairs.cs", stairs),
            ("Components/Walk.cs", Counting("Walk", "From(3)", "public static int From(int n) => Steps.Next(n);")),
            ("Components/Ride.cs", Counting("Ride", "From(4)", "public static int From(int n) => Steps.Next(n);")));
        ABodyBothRead(solution, "Stairs.cs", stairs.Replace("return n;", "return n > 0 ? Walk.From(n - 1) + Ride.From(n - 1) : n;"), "Walk", "Ride");
    }

    /// <summary>
    /// Two components call a method that writes its value only through the method of a value it holds, declared in a file
    /// neither names. Whether it writes is read once for the build (#2729). The call stands in a property here too.
    /// </summary>
    [Fact]
    public void AStructMethodsBodyReachedThroughAnother_CompilesEveryFileThatCallsTheFirst()
    {
        const string dial =
            "namespace Shop;\n\npublic struct Dial\n{\n    public int At;\n\n    public void Step() { At++; }\n}\n";
        const string meter =
            "namespace Shop;\n\npublic struct Meter\n{\n    public Dial Dial;\n\n    public void Bump() { Dial.Step(); }\n\n    public int Read() => Dial.At;\n}\n";
        string Reading(string name) => Counting(name, "Taken",
            "private readonly Meter _meter = new();\n\n    private int Taken { get { _meter.Bump(); return _meter.Read(); } }");
        using var solution = Shop(("Dial.cs", dial), ("Meter.cs", meter),
            ("Components/First.cs", Reading("First")), ("Components/Second.cs", Reading("Second")));
        ABodyBothRead(solution, "Dial.cs", dial.Replace("{ At++; }", "{ }"), "First", "Second");
    }

    private static string Counting(string name, string value, string member = "") =>
        $$"""
        using eQuantic.UI.Primitives;

        namespace Shop;

        public sealed class {{name}} : StatelessComponent
        {
            {{member}}

            public override VisualNode Build(ComponentContext context) => Text($"{{{value}}}", TypeRole.BodyM);
        }
        """;

    /// <summary>Saves <paramref name="file"/> with a body changed that two components' modules were written from, one of
    /// them through an answer the other's compile kept.</summary>
    private static void ABodyBothRead(Solution solution, string file, string edited, string one, string other)
    {
        var cold = solution.Build();
        CompilerErrors(cold).Should().BeEmpty();
        var before = ModulesOf(cold);

        var (warm, modules, coldAgain) = Save(solution, cold, () => solution.Write("Shop", file, edited));

        coldAgain[one].Should().NotBe(before[one], "the module is written from what that body says");
        coldAgain[other].Should().NotBe(before[other]);
        Names(warm.AppBuild.CompiledFiles).Should().Contain([one + ".cs", other + ".cs"],
            "each compile read the body, the second through the answer the first one kept");
        Names(warm.AppBuild.CompiledFiles).Should().NotContain("Banner.cs");
        modules.Should().Equal(coldAgain);
    }

    [Fact]
    public void AConstant_CompilesEveryFile()
    {
        using var solution = Shop();
        var cold = solution.Build();

        var (warm, modules, coldAgain) = Save(solution, cold,
            () => solution.Write("Shop", "Prices.cs", Prices.Replace("Ten coins", "Eleven coins")));

        warm.AppBuild.CompiledFiles.Should().HaveCount(3, "a declaration changed, which another file binds to");
        warm.Output.Should().Contain("A declaration changed in");
        modules["Tag"].Should().Contain("Eleven coins");
        modules.Should().Equal(coldAgain);
    }

    [Fact]
    public void AConstructorAFactoryCalls_CompilesEveryFile()
    {
        const string factories =
            "namespace Shop;\n\npublic static class ShopUI\n{\n    public static Badge Badge(string label) => new(label);\n}\n";
        const string badge =
            """
            using eQuantic.UI.Primitives;

            namespace Shop;

            public sealed class Badge(string label) : StatelessComponent
            {
                public override VisualNode Build(ComponentContext context) => Text(label, TypeRole.BodyM);
            }
            """;
        const string shelf =
            """
            using eQuantic.UI.Primitives;

            namespace Shop;

            public sealed class Shelf : StatelessComponent
            {
                public override VisualNode Build(ComponentContext context) => ShopUI.Badge("New");
            }
            """;
        using var solution = Shop(("ShopUI.cs", factories), ("Components/Badge.cs", badge), ("Components/Shelf.cs", shelf));
        var cold = solution.Build();
        CompilerErrors(cold).Should().BeEmpty();

        var (warm, modules, coldAgain) = Save(solution, cold, () => solution.Write("Shop", "Components/Badge.cs",
            badge.Replace("Badge(string label)", "Badge(string label, string suffix = \"!\")").Replace("Text(label", "Text(label + suffix")));

        warm.AppBuild.CompiledFiles.Should().HaveCount(6, "the constructor is a declaration the factory binds to");
        modules.Should().Equal(coldAgain);
    }

    [Fact]
    public void AFileNotCompiledAgain_StillHandsTheCatalogsItsStrings()
    {
        const string title =
            """
            using eQuantic.UI.Primitives;
            using Shop.Resources;

            namespace Shop;

            public sealed class Title : StatelessComponent
            {
                public override VisualNode Build(ComponentContext context) => Text(Strings.Heading, TypeRole.BodyM);
            }
            """;
        using var solution = Shop(
            ("Components/Title.cs", title),
            ("Resources/Strings.Designer.cs", SharedLibrary.Designer("Shop.Resources", "Heading")),
            ("Resources/Strings.resx", SharedLibrary.Resx(("Heading", "The shop"))));
        var cold = solution.Build();
        CompilerErrors(cold).Should().BeEmpty();
        cold.Catalog("neutral").Should().Contain("Strings/Heading", "The shop");

        // Read before the cold build that follows, which writes the catalogs again into the same folder.
        solution.Write("Shop", "Components/Banner.cs", Banner.Replace("Welcome", "Hello there"));
        var (warm, wasWarm) = solution.Rebuild(cold);
        var catalog = warm.Catalog("neutral");

        wasWarm.Should().BeTrue();
        Names(warm.AppBuild.CompiledFiles).Should().NotContain("Title.cs");
        catalog.Should().Contain("Strings/Heading", "The shop",
            "a file taken as the last build compiled it still hands the catalogs the strings it reads");
    }

    [Fact]
    public void AFileWhoseLastCompileFailed_IsCompiledAgain()
    {
        const string broken =
            """
            using eQuantic.UI.Primitives;

            namespace Shop;

            public sealed class Broken : StatelessComponent
            {
                public override VisualNode Build(ComponentContext context) =>
                    Text(System.IO.File.ReadAllText("motd.txt"), TypeRole.BodyM);
            }
            """;
        using var solution = Shop(("Components/Broken.cs", broken));
        var cold = solution.Build();
        CompilerErrors(cold).Should().NotBeEmpty("a component reads a file, which never reaches the browser");

        solution.Write("Shop", "Components/Banner.cs", Banner.Replace("Welcome", "Hello there"));
        var (warm, wasWarm) = solution.Rebuild(cold);

        wasWarm.Should().BeTrue();
        Names(warm.AppBuild.CompiledFiles).Should().BeEquivalentTo(["Banner.cs", "Broken.cs"],
            "a file that failed says so again, from its compile, not from one the build kept");
        CompilerErrors(warm).Should().Contain("Broken.cs");
    }
}
