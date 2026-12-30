using System.Linq;
using eQuantic.UI.Compiler;
using Xunit;

namespace eQuantic.UI.Compiler.Tests;

/// <summary>
/// An action's parameter has a type the server reads an argument as, or the build refuses it where it is written (#3166). The
/// server's list was its own, so an action that took a <c>StringBuilder</c> built, and each call of it was answered 500.
/// </summary>
public class ServerActionParameterTypesTests
{
    private static CompilationResult Compile(string parameters)
    {
        var source = $$"""
            using System;
            using System.Collections;
            using System.Collections.Generic;
            using System.Collections.ObjectModel;
            using System.Text;
            using System.Text.Json.Serialization;
            using System.Threading;
            using System.Threading.Tasks;
            using eQuantic.UI.Primitives;
            using Notes = System.Text.StringBuilder;

            public enum Order { Name, HighestPrice }
            public interface IShape { int Sides { get; } }
            public sealed record Trip(DateOnly Day, List<string> Stops);
            public sealed class Draft { public string Text { get; set; } = ""; }
            public struct Spot { public int X { get; set; } }
            public delegate void Told(string word);
            public sealed class Scan() : UploadedFile("1", "a", "b", 1, "c");
            public abstract record Step(int At);
            public sealed class ReadsAttribute : JsonConverterAttribute { }
            [Reads] public abstract record Mark;
            public sealed class Page<T> : List<T>;
            [JsonDerivedType(typeof(Walk), "walk")] public abstract record Move;
            public sealed record Walk(int Metres) : Move;
            public ref struct Row { public int At; }

            [Page("/search")]
            public sealed partial class Search : StatefulComponent
            {
                [ServerAction]
                public Task Run({{parameters}}) => Task.CompletedTask;

                public override VisualNode Build(ComponentContext context) => new Text("r");
            }

            namespace Microsoft.Contoso.Shop { public sealed record Basket(string Name); }
            namespace System.Shop { public struct Till { public int Number { get; set; } } }
            """;
        var compiler = new ComponentCompiler();
        compiler.SetProjectCompilation(GeneratedProject.Of(source, "Search.cs"));
        return compiler.CompileSource(source, "Search.cs").Single(r => r.ComponentName == "Search");
    }

    [Theory]
    [InlineData("DateOnly day, TimeOnly at, Uri home, Version running")]
    [InlineData("DateOnly? day, int? count, Order? order, DayOfWeek weekday")]
    [InlineData("HashSet<string> tags, SortedSet<int> ranks, ISet<Guid> ids")]
    [InlineData("Queue<int> waiting, Stack<int> undo, LinkedList<string> walk, IReadOnlyCollection<int> some, IReadOnlyList<DateOnly> days")]
    [InlineData("SortedDictionary<string, decimal> prices, SortedList<int, string> places, IReadOnlyDictionary<DateOnly, Trip> trips")]
    [InlineData("(DateOnly Day, List<(string, TimeOnly)> Stops) plan, KeyValuePair<string, Uri> link")]
    [InlineData("(int, int, int, int, int, int, int, DateOnly, Uri) nine")]
    [InlineData("int[] ids, Trip[] trips, int[,] grid, params string[] tags")]
    [InlineData("Trip trip, Draft draft, Spot spot, List<Trip>? trips, Dictionary<string, Spot?> spots")]
    [InlineData("in DateOnly day, ref readonly long id")]
    [InlineData("Mark mark, List<Mark> marks")]
    [InlineData("Page<Trip> page, Page<Page<int>> book")]
    // The app's own, whatever its namespace says, and one of an assembly the app may have opted in: the server asks the assembly.
    [InlineData("Microsoft.Contoso.Shop.Basket basket, List<System.Shop.Till> tills")]
    [InlineData("System.Text.Json.JsonElement raw, List<System.Text.Json.Nodes.JsonObject> many")]
    [InlineData("ObservableCollection<int> live, System.Collections.Immutable.ImmutableList<int> ids")]
    [InlineData("UploadedFile scan, CancellationToken stop")]
    [InlineData("UploadedFile? scan, CancellationToken? stop = null")]
    public void WhatTheServerReads_Builds(string parameters)
    {
        var search = Compile(parameters);

        Assert.True(search.Success, string.Join("; ", search.Errors.Select(e => e.Message)));
    }

    [Theory]
    [InlineData("StringBuilder text", null)]
    [InlineData("Notes text", null)]
    [InlineData("object value", null)]
    [InlineData("dynamic value", null)]
    [InlineData("IEnumerable items", null)]
    [InlineData("System.Numerics.BigInteger total", null)]
    [InlineData("Int128 total", null)]
    [InlineData("Half part", null)]
    [InlineData("nint handle", null)]
    [InlineData("Range part", null)]
    [InlineData("Index? at", "Index")]
    [InlineData("PriorityQueue<string, int> waiting", null)]
    [InlineData("IReadOnlySet<int> seen", null)]
    [InlineData("Collection<int> all", null)]
    [InlineData("Func<int, bool> keep", null)]
    [InlineData("Told told", null)]
    [InlineData("IShape shape", null)]
    [InlineData("Step step", null)]
    [InlineData("Step[] steps", "Step")]
    [InlineData("Row row", null)]
    [InlineData("params ReadOnlySpan<int> ids", null)]
    [InlineData("Page<IShape> page", "IShape")]
    [InlineData("Move move", null)]
    [InlineData("List<Move> moves", "Move")]
    [InlineData("System.Collections.Immutable.ImmutableList<StringBuilder> texts", "StringBuilder")]
    [InlineData("System.Collections.Immutable.ImmutableArray<UploadedFile> scans", "UploadedFile")]
    [InlineData("System.Collections.Immutable.ImmutableDictionary<string, int> counts", null)]
    [InlineData("System.Collections.Concurrent.ConcurrentDictionary<string, int> counts", null)]
    [InlineData("ValueTuple<int, int, int, int, int, int, int, int> eight", null)]
    [InlineData("in Range part", null)]
    [InlineData("int* at", null)]
    [InlineData("delegate*<int, void> told", null)]
    [InlineData("List<object> values", "object")]
    [InlineData("object[] values", "object")]
    [InlineData("params object[] values", "object")]
    [InlineData("Dictionary<string, object> values", "object")]
    [InlineData("(string Word, Range Part) asked", "Range")]
    [InlineData("(int, int, int, int, int, int, int, string, Range) asked", "Range")]
    [InlineData("KeyValuePair<string, StringBuilder> note", "StringBuilder")]
    [InlineData("List<Dictionary<int, (string, IShape)[]>> deep", "IShape")]
    [InlineData("Scan scan", null)]
    [InlineData("List<UploadedFile> scans", "UploadedFile")]
    public void WhatTheServerRefuses_IsRefusedWhereItIsWritten(string parameter, string? held)
    {
        var search = Compile("int first, " + parameter);

        Assert.False(search.Success);
        var error = Assert.Single(search.Errors);
        Assert.Equal("EQ2023", error.Code);
        Assert.StartsWith($"'Search.Run' is a [ServerAction] that takes '{parameter}', and the server refuses an argument ", error.Message);
        Assert.Contains(held is null ? "of that type" : $"that holds a '{held}'", error.Message);
        Assert.Contains(parameter.Contains("Scan") || parameter.Contains("Uploaded") ? "a parameter of its own"
            : new[] { "Step", "Move", "IShape" }.FirstOrDefault(parameter.Contains) is { } none ? $"'{none}' says no class to build"
            : "Take the app's own class", error.Message);
        Assert.Equal("Search.cs", error.SourcePath);
        Assert.Equal((31, "    public Task Run(int first, ".Length + 1), (error.Line, error.Column));
    }
}
