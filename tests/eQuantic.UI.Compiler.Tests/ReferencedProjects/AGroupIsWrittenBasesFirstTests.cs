using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using eQuantic.UI.Compiler.Services;
using FluentAssertions;

namespace eQuantic.UI.Compiler.Tests.ReferencedProjects;

/// <summary>
/// The files an app's build writes for modules that import each other and hold a class and its base (#2915): each one's text in a
/// file of its own, one file that names them all bases first, and under each module's name a file that asks for that order and
/// hands the module on. What each way into them answers in a browser is ABaseIsEvaluatedFirstConformanceTests'; this holds
/// which modules are written so, and that nothing else of the build changed.
/// </summary>
public class AGroupIsWrittenBasesFirstTests
{
    /// <summary>A base whose code makes a class derived from it, and a class that extends neither.</summary>
    private const string Shapes =
        """
        namespace Shapes;

        public abstract class Shape
        {
            public abstract string Name();
            public static Shape Default() => new Circle();
        }

        public sealed class Circle : Shape
        {
            public override string Name() => new Ink().Colour + " circle";
        }

        public sealed class Ink
        {
            public string Colour { get; init; } = "red";
        }
        """;

    private const string Tag =
        """
        using eQuantic.UI.Primitives;
        using Shapes;

        namespace Shop;

        public sealed class Tag : StatelessComponent
        {
            public override VisualNode Build(ComponentContext context) => new Text(Shape.Default().Name(), TypeRole.BodyM);
        }
        """;

    private static Solution Shop(string shapes, string tag = Tag) => new Solution()
        .Library("Shapes", files: [("Shapes.cs", shapes)])
        .App("Shop", ["Shapes"], files: [("Parts/Tag.cs", tag)]);

    [Fact]
    public void ABaseThatMakesAClassDerivedFromIt_IsWrittenBesideIt_AndBothAreHandedOnBasesFirst()
    {
        using var solution = Shop(Shapes);
        var built = solution.Build();

        built.Failed.Should().BeFalse(built.Errors);
        built.Modules.Should().BeEquivalentTo(
            ["Tag", "Ink", "Shape", "Shape.own", "Shape.order", "Circle", "Circle.own"],
            "the two that import each other are a group, and every other module is the file it always was");
        built.Module("Shape.order").Should().Be("export * from \"./Shape.own\";\nexport * from \"./Circle.own\";\n",
            "the base is evaluated before what extends it, though the names are the other way round");
        built.Module("Shape").Should().Be("import \"./Shape.order\";\nexport * from \"./Shape.own\";\n",
            "whoever imports the base goes by the order");
        built.Module("Circle").Should().Be("import \"./Shape.order\";\nexport * from \"./Circle.own\";\n");
        built.SiblingImportsOf("Circle.own").Should().Equal(["Ink", "Shape.own"],
            "a class takes its base from the base's own file, and a module outside the group is asked for as before");
        built.SiblingImportsOf("Shape.own").Should().Equal(["Shape.order"],
            "what the base's code makes is read when that code runs, through the file that has no code of its own");
        built.SiblingImportsOf("Tag").Should().Equal(["Shape"], "who uses the group knows nothing of it");
    }

    /// <summary>Two classes that name each other are evaluated in any order, so nothing of them changes, and neither does a base
    /// that names nothing derived from it.</summary>
    [Theory]
    [InlineData("a cycle with no base in it",
        "namespace Shapes; public class Shape { public string Name() => new Circle().Round(); public static Shape Default() => new(); } public class Circle { public string Round() => \"round\"; public string Back() => Shape.Default().Name(); }")]
    [InlineData("a base that names nothing of what extends it",
        "namespace Shapes; public class Shape { public string Name() => \"shape\"; public static Circle Default() => throw new System.NotSupportedException(); } public class Circle : Shape { }")]
    public void WhatTheOrderCannotBreak_IsWrittenAsItWas(string what, string shapes)
    {
        using var solution = Shop(shapes);
        var built = solution.Build();

        built.Failed.Should().BeFalse($"{what}: {built.Errors}");
        built.Modules.Should().NotContain(name => name.Contains('.'), $"{what} needs no order");
    }

    /// <summary>The order is by the modules' names and their bases, and not by the order their files were compiled in.</summary>
    [Fact]
    public void TheSameModules_AreWrittenTheSameWay_WhateverOrderTheyWereCompiledIn()
    {
        var modules = new[]
        {
            Module("Zed", null, "Mid", "Bee"),
            Module("Mid", "Zed", "Ann"),
            Module("Ann", "Mid"),
            Module("Bee", "Zed"),
            Module("Alone", null, "Zed"),
        };

        var one = ModuleFiles.Of(modules).ToDictionary(file => file.Name, file => file.Text);
        var other = ModuleFiles.Of(modules.Reverse().ToList()).ToDictionary(file => file.Name, file => file.Text);

        other.Should().BeEquivalentTo(one);
        Regex.Matches(one["Zed.order"], """from "\./(\w+)\.own";""").Select(match => match.Groups[1].Value)
            .Should().Equal(["Zed", "Mid", "Ann", "Bee"], "each class after the one it extends, and by name where that says nothing");
        one["Alone"].Should().Be(modules[4].TypeScript, "a module that only leads into the group is in none");
    }

    /// <summary>An app's modules can stand in a chain as long as the app, so the cycles are found without a call for each step.</summary>
    [Fact]
    public void AChainOfModulesAsLongAsAnApp_IsWalkedInThePlaceItHas()
    {
        const int length = 60_000;
        var modules = Enumerable.Range(0, length)
            .Select(index => Module($"M{index}", index == length - 1 ? "M0" : null, index < length - 1 ? [$"M{index + 1}"] : []))
            .ToList();

        var files = ModuleFiles.Of(modules);

        files.Should().HaveCount(2 * length + 1, "the last extends the first, which reaches it: one group of them all");
    }

    /// <summary>A build that has an error leaves the modules that compiled, as it did when each was written as it was met.</summary>
    [Fact]
    public void ABuildThatFails_LeavesTheModulesThatCompiled()
    {
        using var solution = Shop(Shapes).Write("Shop", "Parts/Broken.cs",
            """
            using eQuantic.UI.Primitives;

            namespace Shop;

            public sealed class Broken : StatelessComponent
            {
                public override VisualNode Build(ComponentContext context) => new Text(System.IO.File.ReadAllText("x"), TypeRole.BodyM);
            }
            """);
        var built = solution.Build();

        built.Failed.Should().BeTrue("a component that reads a file is refused");
        built.Modules.Should().Contain(["Tag", "Shape", "Shape.own", "Circle"]).And.NotContain("Broken");
    }

    /// <summary>A save that takes the base's use of the derived class away has each module in its own file again, with its map.</summary>
    [Fact]
    public void ASaveThatOpensTheCycle_WritesEachModuleUnderItsOwnNameAgain()
    {
        using var solution = Shop(Shapes);
        var first = solution.Build(sourceMaps: SourceMapMode.Full);
        first.Failed.Should().BeFalse(first.Errors);
        var own = first.Module("Shape.own")!;
        own.Should().EndWith("//# sourceMappingURL=Shape.own.ts.map");
        File.Exists(first.ModulePath("Shape.own") + ".map").Should().BeTrue("the class's text has its map beside it");
        File.Exists(first.ModulePath("Shape") + ".map").Should().BeFalse("a file that hands a module on was written from no C#");

        solution.Write("Shapes", "Shapes.cs", Shapes.Replace("new Circle()", "throw new System.InvalidOperationException()"));
        var (second, _) = solution.Rebuild(first);

        second.Failed.Should().BeFalse(second.Errors);
        second.Module("Shape").Should().Contain("class Shape").And.NotContain(".order").And.EndWith("//# sourceMappingURL=Shape.ts.map");
        File.Exists(second.ModulePath("Shape") + ".map").Should().BeTrue();

        solution.Write("Shapes", "Shapes.cs", Shapes);
        var (third, _) = solution.Rebuild(second);
        third.Module("Shape.own").Should().Be(own, "and a save that closes it again writes the group again");
        File.Exists(third.ModulePath("Shape") + ".map").Should().BeFalse("the map of the text that moved away goes with it");
    }

    /// <summary>
    /// Nothing but its base is read of another module as a module is evaluated, which is what lets the order answer for the bases
    /// alone: every static a twin starts with is a literal. Read over the library's own twins, which hold every kind of static
    /// the compiler writes.
    /// </summary>
    [Fact]
    public void WhatATwinReadsAsItIsEvaluated_IsItsBaseAlone()
    {
        var twins = Directory.GetFiles(Path.Combine(RepoRoot(), "src", "eQuantic.UI.Runtime", "src", "shared", "components"), "*.ts");
        var started = twins.SelectMany(twin => Regex.Matches(File.ReadAllText(twin),
                @"^(?:export const|  static(?: override)?(?: readonly)?) (?<name>[\w$]+)(?:: [^=\n]+)? = (?<value>.+?);?$", RegexOptions.Multiline)
            .Select(field => (Twin: Path.GetFileName(twin), Name: field.Groups["name"].Value, Value: field.Groups["value"].Value))).ToList();

        started.Should().HaveCountGreaterThan(50, "the library's twins start with that many statics");
        started.Where(field => !Regex.IsMatch(field.Value, @"^(?:-?[\d.]+(?:[eE][-+]?\d+)?n?|null|undefined|true|false|(?<text>'(?:[^'\\]|\\.)*')|\[(?:'(?:[^'\\]|\\.)*'(?:, )?)*\])$"))
            .Select(field => $"{field.Twin}: {field.Name} = {field.Value}")
            .Should().BeEmpty("a static that reads anything starts on its first use, so a literal is all a module's evaluation meets");
    }

    private static string RepoRoot([CallerFilePath] string sourcePath = "") =>
        Path.GetFullPath(Path.Combine(Path.GetDirectoryName(sourcePath)!, "..", "..", ".."));

    private static CompilationResult Module(string name, string? extends, params string[] imports)
    {
        var from = extends is null || imports.Contains(extends) ? imports : [extends, .. imports];
        return new CompilationResult
        {
            Success = true,
            ComponentName = name,
            Base = extends,
            TypeScript = string.Concat(from.Select(imported => $"import {{ {imported} }} from \"./{imported}\";\n"))
                + $"\nexport class {name}{(extends is null ? "" : $" extends {extends}")} {{\n}}\n",
        };
    }
}
