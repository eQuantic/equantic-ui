using System.Reflection;
using System.Text.Json;
using eQuantic.UI.Compiler.Tests.ReferencedProjects;
using eQuantic.UI.Conformance.Tests.Infrastructure;
using eQuantic.UI.Server.Json;
using FluentAssertions;
using Microsoft.Extensions.FileProviders;
using Xunit;

namespace eQuantic.UI.Conformance.Tests;

/// <summary>
/// A value read in .NET and read in the browser after it crossed says the same, with both halves the shipped ones: eqc
/// builds an app over a project and a package it references and writes what each twin computes, the server writes each
/// value of the app's by that list, and the page's module rebuilds it (#2357). The list decides what the server may leave
/// out, so each case names the members it left, and a member the browser needed would read as undefined here.
/// <para>
/// Each value also crosses as the wire wrote it before, with every member: a record over a base that holds a long or a
/// decimal was rebuilt with the base's members as the text the wire carries them in, whatever the server left out (#2980).
/// </para>
/// </summary>
public class WhatATwinComputesDoesNotCrossTests
{
    private const string Domain =
        """
        namespace Domain;

        public record Entry(long Id, decimal Price)
        {
            public decimal Twice => Price * 2;
            public Mark Mark { get; init; } = new(1);
        }

        public record Mark(long At) { public long Next => At + 1; }

        public record Boxed<T>(T Value) { public string Kind => "box"; }

        public abstract record Shape(string Name)
        {
            public string Label => Name + "!";
            public abstract double Area { get; }
            public virtual int Sides => 0;
        }
        """;

    private const string Package =
        """
        namespace Pack;

        public record Money(long Units) { public long Cents => Units * 100; }
        """;

    /// <summary>A package that carries its sources, whose types the app's build compiles as it compiles the app's own.</summary>
    private const string PackageOfSources =
        """
        namespace Stamps;

        public record Stamped { public long At { get; init; } = 41; public int Half => 20; }
        """;

    private const string App =
        """
        using System.Text.Json.Serialization;
        using Domain;
        using eQuantic.UI.Primitives;
        using Pack;
        using Stamps;

        namespace App;

        public record Row(int Qty, int Price)
        {
            public int Total => Qty * Price;
            public string Label { get { return Qty + "x"; } }
            public static int Zero => 0;
        }

        public readonly record struct Cell(int At) { public bool First => At == 0; }

        public record Order(string Name, System.DateOnly Day, List<Row> Rows, Dictionary<string, Row> ByName)
        {
            public int Count => Rows.Count;
            public System.DateOnly Next => Day.AddDays(1);
        }

        public record Priced(decimal Discount) : Entry(41, 1.10m) { public decimal Net => Price - Discount; }
        public record Deep(System.DateOnly Day) : Priced(0.10m);
        public record Plain() : Entry(41, 1.10m);
        public record LongBox(string Name) : Boxed<long>(41) { public long Next => Value + 1; }
        public record Circle(double Radius) : Shape("circle")
        {
            public override double Area => Radius * 2;
            public override int Sides => 1;
        }

        public record Kept(int Given)
        {
            public int Made { get; } = 7;
            public string Trimmed { get; init => field = value.Trim(); } = "";
            public int Both => Given + Made;
        }

        // Its base is a package's, which carries its sources: the build writes the base a twin from another assembly, and
        // what it computes stays on the server as what the app's own type does.
        public record Tagged(string Tag) : Stamped { public string Upper => Tag + "!"; }

        // What an attribute says of the app's own JSON says nothing here: each is a member under its own name (#2988, #2990).
        public record Named([property: JsonPropertyName("sku_code")] long ID, [property: JsonPropertyName("line")] Row Row)
        {
            [JsonPropertyName("sum")] public int Total => Row.Total + 1;
            [JsonExtensionData] public Dictionary<string, object>? More { get; init; }
        }

        public class Outer { public record Inner(int A) { public int B => A + 1; } }

        public class Box { public Row? Row { get; set; } }
        public record Holder(Box Box, Money Money, Row Row) { public int Sum => Row.Total; }

        [Page("/board")]
        public sealed class Board : StatefulComponent
        {
            public override VisualNode Build(ComponentContext context) => new Text("board", TypeRole.BodyM);

            [ServerAction] public Task<Row> LoadRow() => Task.FromResult(new Row(2, 3));
            public string SayRow(Row v) => $"{v.Qty} {v.Price} {v.Total} {v.Label} {v}";

            [ServerAction] public Task<List<Row>> LoadRows() => Task.FromResult(new List<Row> { new(2, 3), new(4, 5) });
            public string SayRows(List<Row> v) => $"{v.Sum(row => row.Total)} {v[1].Label} {v.Contains(new Row(4, 5))}";

            [ServerAction] public Task<HashSet<Row>> LoadSet() => Task.FromResult(new HashSet<Row> { new(2, 3) });
            public string SaySet(HashSet<Row> v) => $"{v.Contains(new Row(2, 3))} {v.First().Total}";

            [ServerAction] public Task<Cell?> LoadCell() => Task.FromResult<Cell?>(new Cell(0));
            public string SayCell(Cell? v) => $"{v!.Value.At} {v.Value.First}";

            [ServerAction] public Task<Order> LoadOrder() =>
                Task.FromResult(new Order("one", new System.DateOnly(2026, 12, 25), [new(2, 3)], new() { ["a"] = new(4, 5) }));
            public string SayOrder(Order v) => $"{v.Name} {v.Count} {v.Rows[0].Total} {v.ByName["a"].Total} {v.Next.Day} {v.Next.Month}";

            [ServerAction] public Task<Priced> LoadPriced() => Task.FromResult(new Priced(0.10m));
            public string SayPriced(Priced v) => $"{v.Id + 1} {v.Price + 1} {v.Twice} {v.Net} {v.Mark.At + 1} {v.Mark.Next}";

            [ServerAction] public Task<Deep> LoadDeep() => Task.FromResult(new Deep(new System.DateOnly(2026, 12, 25)));
            public string SayDeep(Deep v) => $"{v.Id + 1} {v.Price + 1} {v.Discount + 1} {v.Net} {v.Day.AddDays(1).Day} {v.Mark.Next}";

            [ServerAction] public Task<Plain> LoadPlain() => Task.FromResult(new Plain());
            public string SayPlain(Plain v) => $"{v.Id + 1} {v.Twice} {v.Mark.Next}";

            [ServerAction] public Task<LongBox> LoadLongBox() => Task.FromResult(new LongBox("n"));
            public string SayLongBox(LongBox v) => $"{v.Name} {v.Value + 1} {v.Next} {v.Kind}";

            [ServerAction] public Task<Boxed<Row>> LoadBoxed() => Task.FromResult(new Boxed<Row>(new(2, 3)));
            public string SayBoxed(Boxed<Row> v) => $"{v.Kind} {v.Value.Total}";

            [ServerAction] public Task<Circle> LoadCircle() => Task.FromResult(new Circle(2));
            public string SayCircle(Circle v) => $"{v.Name} {v.Label} {v.Area} {v.Sides}";

            [ServerAction] public Task<Kept> LoadKept() => Task.FromResult(new Kept(1) { Trimmed = " a " });
            public string SayKept(Kept v) => $"{v.Given} {v.Made} {v.Trimmed} {v.Both}";

            [ServerAction] public Task<Tagged> LoadTagged() => Task.FromResult(new Tagged("t"));
            public string SayTagged(Tagged v) => $"{v.Tag} {v.At + 1} {v.Half + 1} {v.Upper}";

            [ServerAction] public Task<Named> LoadNamed() => Task.FromResult(new Named(41, new(2, 3)) { More = new() { ["iD"] = "x" } });
            public string SayNamed(Named v) => $"{v.ID + 1} {v.Row.Total} {v.Total} {v.More!.Count} {v.More["iD"]}";

            [ServerAction] public Task<Outer.Inner> LoadInner() => Task.FromResult(new Outer.Inner(1));
            public string SayInner(Outer.Inner v) => $"{v.A} {v.B}";

            [ServerAction] public Task<Holder> LoadHolder() =>
                Task.FromResult(new Holder(new Box { Row = new(2, 3) }, new Money(4), new(5, 6)));
            public string SayHolder(Holder v) => $"{v.Box.Row!.Total} {v.Money.Units + 1} {v.Money.Cents} {v.Row.Total} {v.Sum}";
        }
        """;

    /// <summary>Each value, and the members the server leaves out of it, in the order they stood.</summary>
    private static readonly (string Name, string LeftOut)[] Cases =
    [
        ("Row", "total label"),
        ("Rows", "total label total label"),
        ("Set", "total label"),
        ("Cell", "first"),
        ("Order", "count next total label total label"),
        ("Priced", "net twice next"),
        ("Deep", "net twice next"),
        ("Plain", "twice next"),
        ("LongBox", "next kind"),
        ("Boxed", "kind total label"),
        ("Circle", "area sides label"),
        ("Kept", "both"),
        ("Tagged", "upper half"),
        ("Named", "total total label"),
        ("Inner", "b"),
        // The box is a class's and the money a package's, which the browser reads as the JSON they arrive as.
        ("Holder", "sum total label"),
    ];

    [SkippableFact]
    public void AValueSaysTheSame_OnTheServerAndInTheBrowser_WithoutWhatItsTwinComputes()
    {
        var bun = JsExecutor.RequireBun();
        using var solution = new Solution()
            .Library("Domain", files: [("Domain.cs", Domain)])
            .Package("Pack", files: [("Pack.cs", Package)])
            .SourcePackage("Stamps", files: [("Stamps.cs", PackageOfSources)])
            .App("App", ["Domain", "Pack", "Stamps"], files: [("Pages/Board.cs", App)]);
        var built = solution.Build(bun: bun);
        built.Failed.Should().BeFalse($"the app builds and bundles:\n{built.Errors}");
        built.Module("Plain").Should().NotContain("$hydration", "a record that adds nothing to read back has its base's one map");
        using var files = new PhysicalFileProvider(Path.GetDirectoryName(built.OutputDirectory)!);

        var crossed = OnTheServer(solution, TwinWire.Of(files));
        var said = InTheBrowser(bun, solution, built, crossed);

        string.Join('\n', crossed.Select(value => $"{value.Name}: {string.Join(' ', LeftOut(value.Whole, value.Lean))}")).Should()
            .Be(string.Join('\n', Cases.Select(one => $"{one.Name}: {one.LeftOut}")));
        string.Join('\n', said).Should().Be(string.Join('\n', crossed.SelectMany(value => new[]
        {
            $"{value.Name} whole: {value.Said}", $"{value.Name} lean: {value.Said}",
        })));
    }

    private sealed record Crossed(string Name, string Said, string Whole, string Lean);

    /// <summary>What each value says in .NET, and what the server answers of it, by the wire as it is and by the app's list.</summary>
    private static List<Crossed> OnTheServer(Solution solution, TwinWire wire)
    {
        var context = new System.Runtime.Loader.AssemblyLoadContext("TwinComputes");
        context.Resolving += (loading, name) =>
            name.Name is "Domain" or "Pack" or "Stamps" ? loading.LoadFromStream(new MemoryStream(File.ReadAllBytes(solution.AssemblyOf(name.Name)))) : null;
        var page = context.LoadFromStream(new MemoryStream(File.ReadAllBytes(solution.AssemblyOf("App")))).GetType("App.Board")!;
        var board = Activator.CreateInstance(page)!;
        return Cases.Select(one =>
        {
            var load = page.GetMethod("Load" + one.Name)!;
            var declared = load.ReturnType.GetGenericArguments()[0];
            var value = load.ReturnType.GetProperty("Result")!.GetValue(load.Invoke(board, null));
            return new Crossed(one.Name, (string)page.GetMethod("Say" + one.Name)!.Invoke(board, [value])!,
                JsonSerializer.Serialize(value, declared, EqJson.Options), JsonSerializer.Serialize(value, declared, wire.For(declared)));
        }).ToList();
    }

    /// <summary>What each value says in the browser, called as a page calls its action and answered with each payload.</summary>
    private static string[] InTheBrowser(string bun, Solution solution, Built built, List<Crossed> crossed)
    {
        var shim = Path.Combine(solution.Root, "node_modules", "@equantic", "runtime");
        Directory.CreateDirectory(shim);
        File.WriteAllText(Path.Combine(shim, "package.json"), """{ "name": "@equantic/runtime", "type": "module", "main": "index.js" }""");
        File.WriteAllText(Path.Combine(shim, "index.js"), $"export * from '{ConformanceRunner.RuntimeJsUrl()}';\n");

        var driver = Path.Combine(solution.Root, "cross.mjs");
        File.WriteAllText(driver,
            $$"""
            import { getServerActionsClient } from '@equantic/runtime';
            import { Board } from '{{new Uri(built.ModulePath("Board")).AbsoluteUri}}';
            const board = new Board();
            let payload;
            getServerActionsClient().invoke = async () => JSON.parse(payload);
            for (const [name, whole, lean] of {{JsonSerializer.Serialize(crossed.Select(value => new[] { value.Name, value.Whole, value.Lean }))}})
              for (const [as, text] of [['whole', whole], ['lean', lean]]) {
                payload = text;
                let said;
                try { said = board['say' + name](await board['load' + name]()); } catch (error) { said = 'threw ' + error; }
                console.log(name + ' ' + as + ': ' + said);
              }
            """);
        var (code, stdout, stderr) = JsExecutor.RunProcess(bun, ["run", driver], 30000);
        code.Should().Be(0, $"the page's module runs:\n{stderr}\n{stdout}");
        return stdout.Trim().Split('\n').Select(line => line.TrimEnd('\r')).ToArray();
    }

    /// <summary>The members of <paramref name="whole"/> that <paramref name="lean"/> does not hold, each where it stood.</summary>
    private static IEnumerable<string> LeftOut(string whole, string lean)
    {
        using var all = JsonDocument.Parse(whole);
        using var some = JsonDocument.Parse(lean);
        return Missing(all.RootElement, some.RootElement).ToList();
    }

    private static IEnumerable<string> Missing(JsonElement whole, JsonElement lean)
    {
        whole.ValueKind.Should().Be(lean.ValueKind);
        if (whole.ValueKind == JsonValueKind.Array)
            return whole.EnumerateArray().Zip(lean.EnumerateArray()).SelectMany(pair => Missing(pair.First, pair.Second));
        if (whole.ValueKind != JsonValueKind.Object) return [];
        var kept = whole.EnumerateObject().Where(member => lean.TryGetProperty(member.Name, out _)).ToList();
        return whole.EnumerateObject().Where(member => !kept.Any(one => one.Name == member.Name)).Select(member => member.Name)
            .Concat(kept.SelectMany(member => Missing(member.Value, lean.GetProperty(member.Name))));
    }
}
