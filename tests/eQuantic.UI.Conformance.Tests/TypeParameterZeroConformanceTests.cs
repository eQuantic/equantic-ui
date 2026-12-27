using eQuantic.UI.Conformance.Tests.Infrastructure;
using Xunit;

namespace eQuantic.UI.Conformance.Tests;

/// <summary>
/// What a generic FUNCTION answers of its type parameter's zero, both sides executed (#2961). C# decides <c>default(T)</c>
/// and a slot of <c>new T[n]</c> by the type argument, which JavaScript carries no trace of, so each answered null whatever
/// <c>T</c> was. A row prints the value itself, since <c>null + 1</c> is 1 in JavaScript and would hide one.
/// </summary>
public class TypeParameterZeroConformanceTests
{
    private const string Source = """
        using System;
        using System.Collections.Generic;
        using System.Linq;
        public enum Tone { Calm, Loud }
        public struct Cell { public int Value; public string Name; public void Up() => Value++; }
        public struct Pair<T> { public T First; public int Count; public T Blank() => default!; }
        public class Node { public int Id; }
        public class Wrap<T> { public Lister<T> Held = new(); public void Deconstruct(out Lister<T> held, out int n) { held = Held; n = 7; } }
        public class Crate<T> { public Pair<T> Held; public void Deconstruct(out Pair<T> held, out int n) { held = Held; n = 3; } }
        public class Lister<T> { public List<T> All = new(); }
        public static class Zeros
        {
            public static T Of<T>() => default!;
            public static T First<T>(this List<T> all, int at) => at < all.Count ? all[at] : default!;
            public static T Kept<T>(this List<T> one, int n, Lister<T>? from) => n == 1 && from is null ? default! : one[0];
            public static T FirstOr<T>(List<T> all) => all.FirstOrDefault()!;
            public static bool IsZero<T>(T value) => EqualityComparer<T>.Default.Equals(value, default!);
            public static T Deep<T>(int n) => n == 0 ? default! : Deep<T>(n - 1);
            public static (T, int) Tupled<T>() => Of<(T, int)>();
            public static Pair<T> Paired<T>() => Of<Pair<T>>();
            public static List<T> Listed<T>() => Of<List<T>>();
            public static T? Maybe<T>() where T : struct => Of<T?>();
            public static T[] Many<T>(int n) => new T[n];
            public static Pair<T>[] Pairs<T>(int n) => new Pair<T>[n];
            public static Func<T> Later<T>() => () => default!;
            public static T Local<T>() { T In() => default!; return In(); }
            public static T LocalLater<T>() { T In() => default!; Func<T> f = In; return f(); }
            public static IEnumerable<T> Yielded<T>() { yield return default!; yield return Of<T>(); }
            public static T Grouped<T>() { Func<T> f = Of<T>; return f(); }
            public static T Found<T>(Dictionary<string, T> all) => all.TryGetValue("no", out var it) ? it : it!;
            public static T Outed<T>() { Out(out T it); return it; }
            public static void Out<T>(out T it) => it = default!;
            public static T Refd<T>(T one) { Reset(ref one); return one; }
            public static void Reset<T>(ref T one) => one = default!;
            public static T Assigned<T>(T one) { one = default!; return one; }
            public static T Coalesced<T>(Lister<T>? one) => one is null ? default! : one.All.FirstOrDefault()!;
            public static string Two<A, B>() => $"[{default(A)}] [{default(B)}]";
            public static string Swapped<A, B>() => Two<B, A>();
            public static T Constrained<T>() where T : class => default!;
            public static T Params<T>(params T[] all) => all.Length > 0 ? all[0] : default!;
            public static T Last<T>(IEnumerable<T> all) { T kept = default!; foreach (var one in all) kept = one; return kept; }
            public static T Switched<T>(int n, T one) => n switch { 1 => one, _ => default! };
            public static int Counted<T>(List<T> all) => all.Count(one => IsZero(one));
            public static T Named<T>(int skip, T other) => default!;
            public static T Optional<T>(T other = default!) => other;
            public static T[] Grown<T>(T[] all, int n) { Array.Resize(ref all, n); return all; }
            public static T[] Cleared<T>(T[] all) { Array.Clear(all); return all; }
            public static T LocalOwn<T>() { U In<U>() => default!; return In<T>(); }
            public static T Searched<T>(List<T> all, Func<T, bool> of) => all.Find(one => of(one))!;
            public static T[,] Grid<T>(int n) => new T[n, n];
            public static T Peeked<T>(Queue<T> all) { all.TryDequeue(out var one); return one!; }
            public static T Valued<T>(T? value) where T : struct => value.GetValueOrDefault();
            public static T Padded<T>(List<T> all) => all.DefaultIfEmpty().Single()!;
            public static T Removed<T>(Dictionary<string, T> all) { all.Remove("no", out var it); return it!; }
            public static T Sectioned<T>(int n, T one) { switch (n) { case 1: T kept; kept = one; return kept; case 2: T other = one; return other; default: return one; } }
            public static void Same<T>(T from, out T it) => it = from;
            public static T Passed<T>(T one) { Same(one, out T it); return it; }
            public static int Held<T>(T one) { Pair<T> held; held.First = one; held.Count = 4; return held.Count; }
            public static T HeldBlank<T>(T one) { Pair<T> held; held.First = one; held.Count = 4; return held.Blank(); }
            public static T HeldInASwitch<T>(int n, T one) { switch (n) { case 1: Pair<T> held; held.First = one; held.Count = 4; return held.Blank(); case 2: held.First = one; held.Count = 2; return held.Blank(); default: return one; } }
            public static string Parted<T>(Lister<T> from) { var (one, two) = from; return $"[{one}] [{two}]"; }
            public static string PartedEach<T>(List<Lister<T>> all) { var said = ""; foreach (var (one, two) in all) said += $"[{one}] [{two}]"; return said; }
            public static string PartedDeep<T>(Wrap<T> from) { var ((one, two), n) = from; return $"[{one}] [{two}] {n}"; }
            public static string Uncrated<T>(Crate<T> from) { var (held, n) = from; return $"{held.First} [{held.Blank()}] {n}"; }
            public static string CrateMatched<T>(Crate<T> from) => from is ({ Count: 2 } held, var n) ? $"{held.First} [{held.Blank()}] {n}" : "none";
            public static string HandedOut<T>(Pair<T> from) { Copy(from, out Pair<T> held); return $"{held.First} [{held.Blank()}]"; }
            public static void Copy<T>(Pair<T> from, out Pair<T> held) => held = from;
            public static Pair<T> Made<T>() => new Pair<T>();
            public static int Tagged<T>() { var made = new Marked<T>(); return made.Up() + new Marked<T>().N; }
            public static string Matched<T>(Lister<T> from) => from is (var one, var two) ? $"[{one}] [{two}]" : "none";
        }

        public struct Marked<T> { public int N; public static string Name => "marked"; public int Up() => N + 1; }
        public static partial class Halves
        {
            public static partial T Of<T>(int n);
            public static partial T Of<T>(int n) => n > 0 ? default! : throw new ArgumentException("n");
            public static partial string Or<T>(int n, T other = default!);
            public static partial string Or<T>(int n, T other) => n > 0 ? $"[{other}]" : $"[{default(T)}]";
            public static T Through<T>() => Of<T>(1);
        }
        public static class Kit { public static void Bump(ref Cell one) { one.Up(); one.Value += 2; } }
        public static class More
        {
            extension<T>(Lister<T> from)
            {
                public T Head() => from.All.Count > 0 ? from.All[0] : default!;
                public T Tail => from.All.Count > 0 ? from.All[^1] : default!;
                public U Other<U>() => default!;
                public static T Blank() => default!;
                public static T Nil => default!;
                public T this[int at] => at < from.All.Count ? from.All[at] : default!;
            }
            public static void Deconstruct<T>(this Lister<T> from, out T one, out T two) { one = default!; two = from.All.Count > 0 ? from.All[0] : default!; }
        }

        public interface IAsked { T Ask<T>(T other = default!); string Say<T>(string? text = null, T other = default!); }
        public class Asked : IAsked { public T Ask<T>(T other = default!) => other; public string Say<T>(string? text = null, T other = default!) => $"{text is null} {other}"; }
        public static class Asks { public static T Open<T>(IAsked asked) => asked.Ask<T>(); public static string Said<T>(IAsked asked) => asked.Say<T>(); public static string Named<T>(IAsked asked) => asked.Say<T>(text: "a"); }
        """;

    [SkippableTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void AGenericFunction_AnswersTheZeroOfItsTypeArgument(bool typeAnnotations) =>
        ModuleGraph.AssertSameAsDotNet(Source, typeAnnotations,
            ("of", "return $\"[{Zeros.Of<int>()}] [{Zeros.Of<bool>()}] [{Zeros.Of<decimal>()}] [{Zeros.Of<long>()}] [{Zeros.Of<double>()}] [{Zeros.Of<Tone>()}] [{(int)Zeros.Of<char>()}]\";"),
            ("of, a reference or a nullable", "return $\"[{Zeros.Of<string>() is null}] [{Zeros.Of<Node>() is null}] [{Zeros.Of<int?>() is null}] [{Zeros.Of<List<int>>() is null}]\";"),
            ("of, a struct", "var c = Zeros.Of<Cell>(); c.Value++; return $\"{c.Value} {Zeros.Of<Cell>().Value} {c.Name is null}\";"),
            ("of, a tuple", "var t = Zeros.Of<(int, string)>(); return $\"[{t.Item1}] [{t.Item2 is null}]\";"),
            ("of, a date", "return $\"{Zeros.Of<DateTime>().Year} {Zeros.Of<TimeSpan>().Ticks} {Zeros.Of<Guid>()}\";"),
            ("extension", "return $\"[{new List<int>().First(3)}] [{new List<Tone>().First(0)}] [{new List<int> { 7 }.First(0)}]\";"),
            ("extension, as a static", "return $\"[{Zeros.First(new List<int>(), 3)}]\";"),
            ("extension, as a group", "Func<int, bool> f = new List<bool>().First; return $\"[{f(1)}]\";"),
            ("extension, as a group with a parameter left", "Func<int, Lister<int>?, int> f = new List<int> { 5 }.Kept; return $\"[{f(1, null)}] [{f(2, null)}]\";"),
            ("first or default", "return $\"[{Zeros.FirstOr(new List<int>())}] [{Zeros.FirstOr(new List<int> { 4 })}] [{Zeros.FirstOr(new List<string>()) is null}]\";"),
            ("is zero", "return $\"{Zeros.IsZero(0)} {Zeros.IsZero(1)} {Zeros.IsZero(false)} {Zeros.IsZero(\"\")} {Zeros.IsZero<string>(null!)} {Zeros.IsZero(Tone.Calm)} {Zeros.IsZero(new Cell())} {Zeros.IsZero(0m)} {Zeros.IsZero(0L)}\";"),
            ("deep", "return $\"[{Zeros.Deep<int>(3)}]\";"),
            ("tupled", "return $\"[{Zeros.Tupled<bool>()}]\";"),
            ("paired", "return $\"[{Zeros.Paired<bool>().First}] [{Zeros.Paired<int>().Count}]\";"),
            ("listed and maybe", "return $\"{Zeros.Listed<int>() is null} {Zeros.Maybe<int>() is null}\";"),
            ("many", "return string.Join(\",\", Zeros.Many<int>(2)) + string.Join(\",\", Zeros.Many<bool>(2)) + Zeros.Many<string>(1)[0];"),
            ("many are apart", "var a = Zeros.Many<Cell>(2); a[0].Value = 5; return $\"{a[0].Value} {a[1].Value}\";"),
            ("many, one changed by its own method", "var a = Zeros.Many<Cell>(2); a[0].Up(); var b = Zeros.Pairs<Cell>(2); b[0].First.Up(); return $\"{a[0].Value} {a[1].Value} {b[0].First.Value} {b[1].First.Value}\";"),
            ("many are apart by ref", "var a = Zeros.Many<Cell>(3); Kit.Bump(ref a[0]); Array.Resize(ref a, 5); Kit.Bump(ref a[3]); Array.Clear(a, 0, 2); Kit.Bump(ref a[0]); var g = Zeros.Grown(new Cell[1], 3); Kit.Bump(ref g[1]); var c = Zeros.Cleared(new Cell[2]); Kit.Bump(ref c[0]); return string.Join(\",\", a.Concat(g).Concat(c).Select(x => x.Value));"),
            ("pairs", "var a = Zeros.Pairs<int>(2); a[0].First = 5; return $\"{a[0].First} {a[1].First}\";"),
            ("later", "return $\"[{Zeros.Later<int>()()}]\";"),
            ("local", "return $\"[{Zeros.Local<int>()}] [{Zeros.LocalLater<bool>()}]\";"),
            ("yielded", "return string.Join(\",\", Zeros.Yielded<int>());"),
            ("grouped", "Func<int> f = Zeros.Of<int>; return $\"[{Zeros.Grouped<int>()}] [{f()}]\";"),
            ("group handed on", "return string.Join(\",\", new[] { 1, 2 }.Select(Zeros.Assigned));"),
            ("found", "return $\"[{Zeros.Found(new Dictionary<string, int>())}]\";"),
            ("out", "return $\"[{Zeros.Outed<int>()}]\";"),
            ("ref", "return $\"[{Zeros.Refd(4)}] [{Zeros.Assigned(4)}]\";"),
            ("coalesced", "return $\"[{Zeros.Coalesced<int>(null)}] [{Zeros.Coalesced(new Lister<int>())}]\";"),
            ("two", "return Zeros.Two<int, string>() + Zeros.Swapped<int, string>() + Zeros.Two<string, bool>();"),
            ("constrained", "return $\"{Zeros.Constrained<string>() is null}\";"),
            ("params", "return $\"[{Zeros.Params<int>()}] [{Zeros.Params(3, 4)}]\";"),
            ("last", "return $\"[{Zeros.Last(new int[0])}] [{Zeros.Last(new[] { 1, 2 })}]\";"),
            ("switched", "return $\"[{Zeros.Switched(2, 5)}] [{Zeros.Switched(1, 5)}]\";"),
            ("counted", "return $\"{Zeros.Counted(new List<int> { 0, 1, 0 })}\";"),
            ("named", "return $\"[{Zeros.Named(other: 3, skip: 1)}]\";"),
            ("optional", "return $\"[{Zeros.Optional<int>()}] [{Zeros.Optional(3)}] [{Zeros.Optional<Tone>()}]\";"),
            ("block method", "return $\"[{new Lister<int>().Head()}] [{new Lister<int> { All = { 3 } }.Head()}]\";"),
            ("block property", "return $\"[{new Lister<int>().Tail}] [{new Lister<bool>().Tail}]\";"),
            ("block, a parameter of its own", "return $\"[{new Lister<string>().Other<string, int>()}]\";"),
            ("block, static", "return $\"[{Lister<int>.Blank()}] [{Lister<bool>.Nil}]\";"),
            ("block indexer", "return $\"[{new Lister<int>()[2]}] [{new Lister<int> { All = { 3 } }[0]}]\";"),
            ("a partial method", "return $\"[{Halves.Of<int>(1)}] [{Halves.Through<bool>()}] {Halves.Or<int>(1)} {Halves.Or<bool>(0)} {Halves.Or(1, 7)}\";"),
            ("a struct made in place", "return $\"[{Zeros.Made<int>().First}] [{Zeros.Made<bool>().First}] {Zeros.Tagged<int>()}\";"),
            ("block group", "Func<int> f = new Lister<int>().Head; return $\"[{f()}]\";"),
            ("deconstruct", "var (a, b) = new Lister<int>(); return $\"[{a}] [{b}]\";"),
            ("local, a parameter of its own", "return $\"[{Zeros.LocalOwn<int>()}]\";"),
            ("searched", "return $\"[{Zeros.Searched(new List<int> { 1 }, one => one > 4)}]\";"),
            ("a grid", "return $\"[{Zeros.Grid<int>(2)[1, 1]}]\";"),
            ("a queue", "return $\"[{Zeros.Peeked(new Queue<int>())}]\";"),
            ("a nullable's value", "return $\"[{Zeros.Valued<int>(null)}]\";"),
            ("an empty one padded", "return $\"[{Zeros.Padded(new List<int>())}] [{Zeros.Padded(new List<int> { 4 })}]\";"),
            ("removed", "return $\"[{Zeros.Removed(new Dictionary<string, int>())}]\";"),
            ("a local of a switch", "return $\"[{Zeros.Sectioned(1, 5)}] [{Zeros.Sectioned(2, 6)}]\";"),
            ("an out its function fills", "return $\"[{Zeros.Passed(5)}]\";"),
            ("a struct filled by its fields", "return $\"[{Zeros.Held(5)}] [{Zeros.HeldBlank(5)}] [{Zeros.HeldInASwitch(1, 5)}] [{Zeros.HeldInASwitch(2, 5)}] [{Zeros.HeldInASwitch(3, 5)}]\";"),
            ("taken apart inside another", "return Zeros.PartedDeep(new Wrap<int>()) + Zeros.PartedDeep(new Wrap<bool> { Held = new Lister<bool> { All = { true } } });"),
            ("a struct taken out", "var one = new Pair<int> { First = 6, Count = 2 }; return Zeros.Uncrated(new Crate<int> { Held = one }) + Zeros.CrateMatched(new Crate<int> { Held = one }) + Zeros.HandedOut(one);"),
            ("taken apart", "return Zeros.Parted(new Lister<int>()) + Zeros.PartedEach(new List<Lister<bool>> { new() }) + Zeros.Matched(new Lister<int> { All = { 3 } });"),
            ("grown", "return string.Join(\",\", Zeros.Grown(new[] { 1 }, 3));"),
            ("cleared", "return string.Join(\",\", Zeros.Cleared(new[] { 1, 2 }));"),
            ("left out, over an interface", "IAsked a = new Asked(); return $\"[{a.Ask<int>()}] [{a.Ask(4)}] {a.Say<bool>()}\";"),
            ("left out in a generic body, over an interface", "IAsked a = new Asked(); return $\"[{Asks.Open<int>(a)}] {Asks.Said<int>(a)} {Asks.Named<bool>(a)}\";"));
}
