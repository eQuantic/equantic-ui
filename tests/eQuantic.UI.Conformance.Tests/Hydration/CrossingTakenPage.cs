using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Conformance.Tests.Hydration;

/// <summary>A Server Action that takes a date, a time and each collection the browser holds as a class of its own, and
/// answers them all (#3166).</summary>
[Page("/crossing-taken")]
public sealed class CrossingTakenPage : StatefulComponent
{
    private CrossingTaken? _taken;
    private string _kept = "";

    [ServerAction]
    public Task<CrossingTaken> Taken(DateOnly day, TimeOnly at, HashSet<DateOnly> off, SortedSet<int> ranks, Queue<long> waiting,
        LinkedList<string> walk, SortedDictionary<string, decimal> prices, IReadOnlyList<DateOnly> days, IReadOnlyDictionary<int, string> names,
        int[,] grid, ISet<int> seats, IReadOnlyCollection<long> some, SortedList<string, TimeSpan> places) =>
        Task.FromResult(new CrossingTaken(day.AddDays(1), at.AddMinutes(30), off, ranks, waiting, walk, prices, days, names, grid, seats,
            some, places, new Uri("https://app.test/a%20b"), new Version(10, 0, 9)));

    /// <summary>Takes back what the server sent the page, the two types a page builds none of.</summary>
    [ServerAction]
    public Task<string> Kept(Uri home, Version running, List<Uri> pages) => Task.FromResult($" kept {home.Host} {running.Build} {pages.Count}");

    public async Task Keep()
    {
        if (_taken is { } taken) _kept = await Kept(taken.Home, taken.Running, [taken.Home]);
    }

    public async Task Take() => _taken = await Taken(new DateOnly(2026, 12, 31), new TimeOnly(9, 30), [new DateOnly(2026, 12, 25)], [3, 1, 2],
        new Queue<long>(new[] { 9007199254740993, 1L }), new LinkedList<string>(new[] { "b", "a" }), new() { ["b"] = 2.50m, ["a"] = 0.1m },
        [new DateOnly(2027, 2, 28)], new Dictionary<int, string> { [3] = "c", [1] = "a" }, new[,] { { 1, 2, 3 }, { 4, 5, 6 } },
        new HashSet<int> { 4, 2 }, new List<long> { 9007199254740993 }, new() { ["b"] = TimeSpan.FromMinutes(90), ["a"] = TimeSpan.Zero });

    public override VisualNode Build(ComponentContext context)
    {
        var page = new Column();
        if (_taken is not { } taken) return page;
        page.Add(new Text($"day {taken.Day.Year} {taken.At.Hour}", TypeRole.BodyM));
        page.Add(new Text($"off {taken.Off.Contains(new DateOnly(2026, 12, 25))} ranks {string.Join(",", taken.Ranks)}", TypeRole.BodyM));
        page.Add(new Text($"waiting {taken.Waiting.Peek() + 1} {taken.Waiting.Count} walk {taken.Walk.First!.Value}", TypeRole.BodyM));
        page.Add(new Text($"prices {string.Join(",", taken.Prices.Select(one => $"{one.Key} {one.Value * 2}"))}", TypeRole.BodyM));
        page.Add(new Text($"days {taken.Days[0].AddDays(1).Month} names {string.Join(",", taken.Names.Select(one => one.Key + one.Value))}", TypeRole.BodyM));
        page.Add(new Text($"grid {taken.Grid[1, 2]} of {taken.Grid.GetLength(0)}", TypeRole.BodyM));
        page.Add(new Text($"seats {taken.Seats.Contains(2)} some {taken.Some.First() + 1}", TypeRole.BodyM));
        page.Add(new Text($"places {string.Join(",", taken.Places.Select(one => $"{one.Key} {one.Value.TotalHours}"))}", TypeRole.BodyM));
        page.Add(new Text($"home {taken.Home} running {taken.Running}{_kept}", TypeRole.BodyM));
        return page;
    }
}
