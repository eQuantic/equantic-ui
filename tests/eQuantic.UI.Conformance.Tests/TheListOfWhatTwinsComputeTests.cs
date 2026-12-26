using System.Reflection;
using System.Text.Json;
using eQuantic.UI.Compiler.Tests.ReferencedProjects;
using eQuantic.UI.Conformance.Tests.Infrastructure;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Conformance.Tests;

/// <summary>
/// <c>derived-members.json</c>, which eqc writes beside the bundle and the server leaves members out by (#2357), read as
/// the build of an app over a project and a package writes it, and compared with the classes the same build wrote: a
/// member is on it exactly where the browser would throw what arrives for it away.
/// </summary>
public class TheListOfWhatTwinsComputeTests
{
    private const string Domain =
        """
        namespace Domain;

        public abstract record Shape(string Name)
        {
            public string Label => Name + "!";
            public abstract double Area { get; }
            public virtual int Sides => 0;
            public virtual int Weight { get => field; set => field = value; }
        }

        public record Boxed<T>(T Value) { public string Kind => "box"; }

        // Nothing of the app reads it, so no module of it is written and no value of it is rebuilt.
        public record Unread(int A) { public int B => A; }
        """;

    private const string Package = "namespace Pack; public record Money(long Units) { public long Cents => Units * 100; }";

    private const string Values =
        """
        using Domain;
        using Pack;

        namespace App;

        public record Row(int Qty, int Price)
        {
            private readonly int _given = Qty;
            public int Total => Qty * Price;
            public string Label { get { return Qty + "x"; } }
            public int Made { get; } = 7;
            public int Set { get; set; }
            public int Init { get; init; }
            public int Shaped { get => field; init => field = value + 1; }
            public int Both { get => _given; init => _given = value; }
            public static int Zero => 0;
            internal int Hidden => 1;
            public int Field;
            public int this[int at] => at;
        }

        // A parameter the type declares again: the twin is built with it, whatever the property's own body says.
        public record Named(int A) { public int A { get; } = A; public int Twice => A * 2; }

        public readonly record struct Cell(int At) { public bool First => At == 0; }
        public struct Point { public int X; public int Y { get; set; } public readonly int Sum => X + Y; }

        public record Circle(double Radius) : Shape("circle")
        {
            public override double Area => Radius * 2;
            public override int Weight => 3;
        }

        // It stores what its base computes, and computes nothing of its own.
        public record Square(double Side) : Shape("square")
        {
            public override double Area { get; } = Side * Side;
            public override int Sides { get; } = 4;
        }

        public record Empty;
        public class Outer { public record Inner(int A) { public int B => A + 1; } }
        public class Plain { public int A { get; set; } public int B => A; }
        public record Holder(Row Row, Named Named, Cell Cell, Point Point, Circle Circle, Square Square, Empty Empty, Outer.Inner Inner,
            Boxed<int> Boxed, Plain Plain, Money Money);
        """;

    private const string Page =
        """
        using eQuantic.UI.Primitives;

        namespace App;

        [Page("/board")]
        public sealed class Board : StatefulComponent
        {
            [ServerAction] public Task<Holder?> Load() => Task.FromResult<Holder?>(null);
            public override VisualNode Build(ComponentContext context) => new Text("board", TypeRole.BodyM);
        }
        """;

    private const string List =
        """
        {
          "App": {
            "App.Cell": ["First"],
            "App.Circle": ["Area", "Label", "Sides"],
            "App.Empty": [],
            "App.Holder": [],
            "App.Named": ["Twice"],
            "App.Outer+Inner": ["B"],
            "App.Point": ["Sum"],
            "App.Row": ["Label", "Total"],
            "App.Square": ["Label"]
          },
          "Domain": {
            "Domain.Boxed`1": ["Kind"],
            "Domain.Shape": ["Label", "Sides"]
          }
        }
        """;

    [SkippableFact]
    public void TheBuildListsEachTwin_WithTheMembersItAnswersAndNeverAdopts()
    {
        var bun = JsExecutor.RequireBun();
        using var solution = App(Page);
        var built = solution.Build(bun: bun);
        built.Failed.Should().BeFalse($"the app builds and bundles:\n{built.Errors}");

        Lines(ListOf(built)).Should().Be(Lines(List));
        AnsweredByTheTwins(bun, solution, built).Should().Be(Lines(List), "each is a getter the twin has no setter for, and no other member is");
    }

    /// <summary>A served build compiles the saved file alone and keeps what the others' compile said, so the list still names
    /// every twin, the saved one's as it is now.</summary>
    [SkippableFact]
    public void ASave_LeavesTheListWhole()
    {
        var bun = JsExecutor.RequireBun();
        using var solution = App(Page);
        var first = solution.Build(bun: bun);
        first.Failed.Should().BeFalse(first.Errors);

        solution.Write("App", "Pages/Board.cs", Page.Replace("\"board\"", "\"bord\""));
        var (body, warm) = solution.Rebuild(first);
        warm.Should().BeTrue("the text of one method changed");
        body.Failed.Should().BeFalse(body.Errors);
        Lines(ListOf(body)).Should().Be(Lines(List));

        solution.Write("App", "Values.cs", Values.Replace("public int Made { get; } = 7;", "public int Made => 7;"));
        var (member, _) = solution.Rebuild(body);
        member.Failed.Should().BeFalse(member.Errors);
        Lines(ListOf(member)).Should().Be(Lines(List.Replace("[\"Label\", \"Total\"]", "[\"Label\", \"Made\", \"Total\"]")));
    }

    /// <summary>A build that writes no twin says so, over the list a build before it left: the server would leave out by it.</summary>
    [SkippableFact]
    public void AnAppWithNoTwin_ListsNone()
    {
        var bun = JsExecutor.RequireBun();
        using var solution = App(Page);
        solution.Build(bun: bun).Failed.Should().BeFalse();

        solution.Write("App", "Pages/Board.cs", Page.Replace("Holder?", "string?"));
        var built = solution.Build(bun: bun);

        built.Failed.Should().BeFalse(built.Errors);
        Lines(ListOf(built)).Should().BeEmpty();
    }

    private static Solution App(string page) => new Solution()
        .Library("Domain", files: [("Domain.cs", Domain)])
        .Package("Pack", files: [("Pack.cs", Package)])
        .App("App", ["Domain", "Pack"], files: [("Pages/Board.cs", page), ("Values.cs", Values)]);

    private static string ListOf(Built built) => File.ReadAllText(Path.Combine(built.OutputDirectory, "derived-members.json"));

    /// <summary>The list one type a line, whatever its layout.</summary>
    private static string Lines(string list)
    {
        using var read = JsonDocument.Parse(list);
        return string.Join('\n', read.RootElement.EnumerateObject().SelectMany(assembly => assembly.Value.EnumerateObject().Select(type =>
            $"{assembly.Name} {type.Name}: {string.Join(' ', type.Value.EnumerateArray().Select(member => member.GetString()))}")));
    }

    /// <summary>The same lines from the classes: each public member .NET would write of a listed type, where the class
    /// answers it with a getter and no setter.</summary>
    private static string AnsweredByTheTwins(string bun, Solution solution, Built built)
    {
        var context = new System.Runtime.Loader.AssemblyLoadContext("ListedTwins");
        context.Resolving += (loading, name) =>
            name.Name is "App" or "Domain" or "Pack" ? loading.LoadFromStream(new MemoryStream(File.ReadAllBytes(solution.AssemblyOf(name.Name)))) : null;
        using var read = JsonDocument.Parse(ListOf(built));
        var members = read.RootElement.EnumerateObject().SelectMany(assembly => assembly.Value.EnumerateObject().Select(type =>
        {
            var loaded = context.LoadFromAssemblyName(new AssemblyName(assembly.Name)).GetType(type.Name)!;
            return new object[]
            {
                $"{assembly.Name} {type.Name}", type.Name[(type.Name.LastIndexOf('.') + 1)..].Split('`')[0].Replace('+', '$'),
                loaded.GetProperties(BindingFlags.Public | BindingFlags.Instance).Where(property => property.GetIndexParameters().Length == 0)
                    .Select(property => property.Name).Distinct().Order(StringComparer.Ordinal).ToArray(),
            };
        })).ToList();

        var shim = Path.Combine(solution.Root, "node_modules", "@equantic", "runtime");
        Directory.CreateDirectory(shim);
        File.WriteAllText(Path.Combine(shim, "package.json"), """{ "name": "@equantic/runtime", "type": "module", "main": "index.js" }""");
        File.WriteAllText(Path.Combine(shim, "index.js"), $"export * from '{ConformanceRunner.RuntimeJsUrl()}';\n");
        var driver = Path.Combine(solution.Root, "listed.mjs");
        File.WriteAllText(driver,
            $$"""
            const answers = (twin, name) => {
              for (let at = twin.prototype; at !== null; at = Object.getPrototypeOf(at)) {
                const found = Object.getOwnPropertyDescriptor(at, name);
                if (found !== undefined) return found.get !== undefined && found.set === undefined;
              }
              return false;
            };
            for (const [listed, name, members] of {{JsonSerializer.Serialize(members)}}) {
              const twin = (await import('{{new Uri(Path.GetDirectoryName(built.ModulePath("Row"))! + Path.DirectorySeparatorChar).AbsoluteUri}}' + name + '.ts'))[name];
              console.log(listed + ': ' + members.filter((member) => answers(twin, member[0].toLowerCase() + member.slice(1))).join(' '));
            }
            """);
        var (code, stdout, stderr) = JsExecutor.RunProcess(bun, ["run", driver], 30000);
        code.Should().Be(0, $"every twin loads:\n{stderr}\n{stdout}");
        return string.Join('\n', stdout.TrimEnd().Split('\n').Select(line => line.TrimEnd('\r')));
    }
}
