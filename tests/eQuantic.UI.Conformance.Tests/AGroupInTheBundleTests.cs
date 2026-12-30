using System.Text.Json;
using System.Text.RegularExpressions;
using eQuantic.UI.Compiler;
using eQuantic.UI.Compiler.Services;
using eQuantic.UI.Compiler.Tests.ReferencedProjects;
using eQuantic.UI.Conformance.Tests.Infrastructure;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Conformance.Tests;

/// <summary>
/// An app whose pages meet a class and its base in different orders, over a base that makes the class (#2915), built as the SDK
/// builds it, with the REAL bun and its shared chunks: one page names the base alone and another makes the derived class, and a
/// visit goes from either to the other. The classes are a referenced project's, whose modules are written with the app's.
/// </summary>
public class AGroupInTheBundleTests
{
    private const string Shapes =
        """
        namespace Shapes;

        public abstract record Shape(int N)
        {
            public static int Sides = 4;
            public static Shape Default() => new Square(1);
            public string Says() => this is Square ? "square " + N : "shape " + N;
        }
        """;

    private const string Square =
        """
        namespace Shapes;

        public record Square(int N) : Shape(N)
        {
            public Square Grown(int by)
            {
                if (by < 0)
                    throw new System.InvalidOperationException("a square grows");
                return this with { N = N + by };
            }
        }
        """;

    /// <summary>What each page reads, in the app's root, which makes each function an entry point of the bundle once a component
    /// calls it.</summary>
    private const string Cases =
        """
        using Shapes;

        namespace App;

        public static class Cases
        {
            public static int ReadsTheBase() => Shape.Sides;
            public static Shape MakesTheDerived() => new Square(3).Grown(2);
            public static string Judges(Shape made) => made.Says() + (made is Square ? ", one class" : ", another class");
        }
        """;

    private static string Page(string name, string route, string body) =>
        $$"""
        using eQuantic.UI.Primitives;

        namespace App.Pages;

        [Page("{{route}}")]
        public sealed class {{name}} : StatelessComponent
        {
            public override VisualNode Build(ComponentContext context) => new Text({{body}}, TypeRole.BodyM);
        }
        """;

    private static Solution App() => new Solution()
        .Library("Shapes", files: [("Shape.cs", Shapes), ("Square.cs", Square)])
        .App("App", ["Shapes"], files:
        [
            ("Cases.cs", Cases),
            ("Pages/ByTheBase.cs", Page("ByTheBase", "/base", "\"\" + Cases.ReadsTheBase()")),
            ("Pages/ByTheDerived.cs", Page("ByTheDerived", "/derived", "Cases.Judges(Cases.MakesTheDerived())")),
        ]);

    [SkippableTheory]
    [InlineData("readsTheBase", "makesTheDerived")]
    [InlineData("makesTheDerived", "readsTheBase")]
    public void AVisitMeetsOneClass_WhicheverPageItStartsFrom(string first, string then)
    {
        var bun = JsExecutor.RequireBun();
        using var solution = App();
        var built = solution.Build(bun: bun);
        built.Failed.Should().BeFalse($"the app builds and bundles:\n{built.Errors}");
        ProvideTheRuntime(solution);

        string Url(string function) => new Uri(Path.Combine(built.OutputDirectory, $"Cases${function}.js")).AbsoluteUri;
        var driver = Path.Combine(solution.Root, "visit.mjs");
        File.WriteAllText(driver,
            $$"""
            const pages = {};
            for (const [name, url] of [['{{first}}', '{{Url(first)}}'], ['{{then}}', '{{Url(then)}}'], ['judges', '{{Url("judges")}}']])
              pages[name] = (await import(url))['Cases$' + name];
            console.log(pages.readsTheBase() + '|' + pages.judges(pages.makesTheDerived()));
            """);
        var (code, stdout, stderr) = JsExecutor.RunProcess(bun, ["run", driver], 30000);

        code.Should().Be(0, $"the visit that starts from {first} loads both pages:\n{stderr}");
        stdout.Trim().Should().Be("4|square 5, one class", "and what one page makes is what the other page knows");
    }

    /// <summary>The graph the server preloads names the files that hold the classes, and none that is not there.</summary>
    [SkippableFact]
    public void APagesGraph_NamesTheFilesThatHoldTheClasses()
    {
        var bun = JsExecutor.RequireBun();
        using var solution = App();
        var built = solution.Build(bun: bun);
        built.Failed.Should().BeFalse($"the app builds and bundles:\n{built.Errors}");

        using var graph = JsonDocument.Parse(File.ReadAllText(Path.Combine(built.OutputDirectory, "modules.graph.json")));
        foreach (var page in new[] { "ByTheBase", "ByTheDerived" })
        {
            var files = graph.RootElement.GetProperty("modules").GetProperty(page).GetProperty("app").EnumerateArray()
                .Select(file => file.GetString()!).ToList();
            files.Should().OnlyContain(file => File.Exists(Path.Combine(built.OutputDirectory, file)), $"{page} preloads what is served");
            foreach (var type in new[] { "Shape", "Square" })
                files.Where(file => Declares(File.ReadAllText(Path.Combine(built.OutputDirectory, file)), type))
                    .Should().ContainSingle($"{page} loads {type}, once");
        }
    }

    /// <summary>A debugger that stands in a class of the group is led to the C# file the class was written in. The two are
    /// classes here, because a record's module has no map, in a group or out of one.</summary>
    [SkippableFact]
    public void AClassOfTheGroup_LeadsToTheFileItWasWrittenIn()
    {
        var bun = JsExecutor.RequireBun();
        using var solution = App();
        solution.Write("Shapes", "Shape.cs",
            """
            namespace Shapes;

            public abstract class Shape(int n)
            {
                public static int Sides = 4;
                public int N { get; } = n;
                public static Shape Default() => new Square(1);
                public string Says() => this is Square ? "square " + N : "shape " + N;
            }
            """);
        solution.Write("Shapes", "Square.cs",
            """
            namespace Shapes;

            public class Square(int n) : Shape(n)
            {
                public Square Grown(int by)
                {
                    if (by < 0)
                        throw new System.InvalidOperationException("a square grows");
                    return new Square(N + by);
                }
            }
            """);
        var built = solution.Build(bun: bun, sourceMaps: SourceMapMode.Full);
        built.Failed.Should().BeFalse($"the app builds and bundles:\n{built.Errors}");

        var maps = Directory.GetFiles(built.OutputDirectory, "*.js.map")
            .Select(file => JsonDocument.Parse(File.ReadAllText(file)).RootElement)
            .Where(map => Sources(map).Any(source => source.EndsWith("Square.cs", StringComparison.Ordinal))).ToList();

        var shared = maps.Should().ContainSingle("the two classes are in one chunk, which both pages import").Subject;
        Sources(shared).Should().Contain(source => source.EndsWith("Shape.cs", StringComparison.Ordinal))
            .And.NotContain(source => source.EndsWith(".ts", StringComparison.Ordinal), "every source is the C# a developer wrote");
        shared.GetProperty("sourcesContent").EnumerateArray().Select(text => text.GetString())
            .Should().Contain(text => text!.Contains("a square grows"), "the class's own file is there to be read");
    }

    /// <summary>
    /// An import that only an annotation names is gone before a browser reads the module, so it closes no cycle: a base that
    /// names the derived class as a type alone is loaded without it. A property of that type is more than an annotation: a
    /// record's twin names it to read a value back from JSON.
    /// </summary>
    [SkippableFact]
    public void ABaseThatOnlyNamesTheDerivedClass_IsLoadedWithoutIt()
    {
        var bun = JsExecutor.RequireBun();
        using var solution = App();
        solution.Write("Shapes", "Shape.cs",
            """
            namespace Shapes;

            public abstract record Shape(int N)
            {
                public static int Sides = 4;
                public bool IsAsBigAs(Square other) => other.N == N;
                public string Says() => "shape " + N;
            }
            """);
        var built = solution.Build(bun: bun);
        built.Failed.Should().BeFalse($"the app builds and bundles:\n{built.Errors}");

        built.Module("Shape").Should().Contain("./Square", "its annotation names the derived class, so its module imports it");
        built.Modules.Should().NotContain(name => name.Contains('.'), "and the browser follows no such import, so there is no cycle to order");
        using var graph = JsonDocument.Parse(File.ReadAllText(Path.Combine(built.OutputDirectory, "modules.graph.json")));
        graph.RootElement.GetProperty("modules").GetProperty("ByTheBase").GetProperty("app").EnumerateArray()
            .Select(file => File.ReadAllText(Path.Combine(built.OutputDirectory, file.GetString()!)))
            .Should().NotContain(text => Declares(text, "Square"), "the page of the base downloads nothing of what extends it");
    }

    /// <summary>Whether a bundled file holds the class: an app's bundle keeps a class's name.</summary>
    private static bool Declares(string file, string type) => Regex.IsMatch(file, $@"\bclass {type}\b");

    private static List<string> Sources(JsonElement map) =>
        map.GetProperty("sources").EnumerateArray().Select(source => source.GetString()!).ToList();

    /// <summary>The runtime a module imports by its bare name, resolved the way a page's import map does.</summary>
    private static void ProvideTheRuntime(Solution solution)
    {
        var shim = Path.Combine(solution.Root, "node_modules", "@equantic", "runtime");
        Directory.CreateDirectory(shim);
        File.WriteAllText(Path.Combine(shim, "package.json"), """{ "name": "@equantic/runtime", "type": "module", "main": "index.js" }""");
        File.WriteAllText(Path.Combine(shim, "index.js"), $"export * from '{ConformanceRunner.RuntimeJsUrl()}';\n");
    }
}
