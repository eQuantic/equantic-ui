using eQuantic.UI.Conformance.Tests.Infrastructure;
using Xunit;

namespace eQuantic.UI.Conformance.Tests;

/// <summary>
/// The ways C# reaches code that asks a type parameter's zero, and the types that hold one, beside a plain call and a plain
/// <c>new</c> (#2961): the static form of an extension block's member, a delegate, an operator or a conversion nothing in the
/// C# spells, a struct declared in a generic type, and two type arguments the browser holds alike.
/// </summary>
public class TypeParameterZeroReachConformanceTests
{
    private const string Source = """
        using System;
        using System.Collections.Generic;
        using System.Linq;
        public class Lister<T> { public List<T> All = new(); }
        public static class Blocks
        {
            extension<T>(Lister<T> from)
            {
                public T Head() => from.All.Count > 0 ? from.All[0] : default!;
                public bool Has<U>(U one) => EqualityComparer<U>.Default.Equals(one, default!);
                public string Both<U>() => $"[{default(T)}] [{default(U)}]";
                public int Size() => from.All.Count;
                public static T Nil() => default!;
            }
            public static string Inside<T>() { Func<Lister<T>, T> head = Head; return $"[{Head(new Lister<T>())}] [{Nil<T>()}] [{head(new Lister<T>())}] {Both<T, bool>(new Lister<T>())}"; }
        }

        public class Named<T>
        {
            public static string Own() => $"{default(T)}";
            public static string Two<T>() => $"[{default(T)}] [{Own()}]";
            public string Three<T>() => $"[{default(T)}] [{Two<T>()}]";
        }
        public class Outer<T>
        {
            public struct Small { public T Of; public int N; }
            public struct Twin<T> { public T Of; public int N; }
            public Twin<int> Make() => default;
            public (Small, Twin<T>) Both() => default;
        }
        public class Holds<T> { public Outer<T>.Small One; public Outer<T>.Small Two { get; set; } }
        public static class Smalls
        {
            public static int Many<T>() { var all = new Outer<T>.Small[2]; all[0].N = 4; return all[1].N; }
            public static string Of<T>() { var one = default(Outer<T>.Small); var two = new Outer<T>.Small(); return $"[{one.Of}] {one.N} [{two.Of}]"; }
        }

        public class Bell
        {
            public static int Heard;
            public event Action<int>? Rang;
            public static void Hear<T>(T one) { Heard += EqualityComparer<T>.Default.Equals(one, default!) ? 10 : 1; }
            public void Own<T>(T one) { Heard += EqualityComparer<T>.Default.Equals(one, default!) ? 100 : 1; }
            public static void Quiet<T>() { T held = default!; Heard += held is null ? 0 : 1; }
            public static Action<T> Of<T>() => Bell.Hear;
            public void Ring() => Rang?.Invoke(0);
        }

        public class Kept<T> { public static int Heard; public static void Quiet() { T held = default!; Heard += held is null ? 0 : 1; } }

        public struct Money<T>
        {
            public int N; public T Zero;
            public static implicit operator Money<T>(int n) => new Money<T> { N = n, Zero = default! };
            public static bool operator ==(Money<T> a, Money<T> b) => EqualityComparer<T>.Default.Equals(a.Zero, default!) && a.N == b.N;
            public static bool operator !=(Money<T> a, Money<T> b) => !(a == b);
            public override bool Equals(object? other) => other is Money<T> one && this == one;
            public override int GetHashCode() => N;
            public static Money<T> operator +(Money<T> a, Money<T> b) => new Money<T> { N = a.N + b.N, Zero = default! };
            public static Money<T> operator &(Money<T> a, Money<T> b) => new Money<T> { N = Math.Min(a.N, b.N), Zero = default! };
            public static bool operator true(Money<T> a) => a.N > 0 && EqualityComparer<T>.Default.Equals(a.Zero, default!);
            public static bool operator false(Money<T> a) => !(a.N > 0 && EqualityComparer<T>.Default.Equals(a.Zero, default!));
        }
        public struct Mark<T>
        {
            public int N;
            public Mark(int n) { N = n; }
            public static Mark<T> operator &(Mark<T> a, Mark<T> b) => a.N < b.N ? a : b;
            public static Mark<T> operator |(Mark<T> a, Mark<T> b) => a.N > b.N ? a : b;
            public static bool operator true(Mark<T> a) => a.N > 0;
            public static bool operator false(Mark<T> a) => a.N <= 0 || default(T) is null;
        }
        public class Two { public void Deconstruct(out int a, out int b) { a = 1; b = 2; } }
        public static class Sums
        {
            public static string Each<T>(List<int> all) { var said = ""; foreach (Money<T> one in all) said += $"{one.N}[{one.Zero}]"; return said; }
            public static string Asked<T>(Mark<T> a, Mark<T> b) => a && b ? $"{(a && b).N}" : "none";
            public static string Either<T>(Mark<T> a, Mark<T> b) => a || b ? $"{(a || b).N}" : "none";
            public static bool Alike<T>(Money<T> a, Money<T> b) => (a, 1) == (b, 1);
            public static bool AlikeDeep<T>(Money<T> a, Money<T> b) => (3, (a, 1)) == (3, (b, 1));
            public static bool Same<T>() { Money<T> a = 1, b = 2; return (a, b) == (a, b); }
            public static bool SameDeep<T>() { Money<T> a = 1, b = 2; return (3, (a, b)) != (3, (a, a)); }
            public static string Apart<T>(Two two) { (Money<T> a, Money<T> b) = two; return $"{a.N}{b.N} [{b.Zero}]"; }
            public static string And<T>() { Money<T> a = 1, b = 2; return a && b ? "both" : "not both"; }
            public static string Grown<T>() { Money<T> a = 1; a += 4; return $"{a.N} [{a.Zero}]"; }
            public static string Spread<T>(List<int> all) { List<Money<T>> made = [.. all]; return string.Join(" ", made.Select(one => $"{one.N}[{one.Zero}]")); }
        }

        public static class Rows { public static T[] None<T>() => new T[0]; public static int Count<T>() => None<T>().Length + new T[0].Length; public static string Stacked<T>() where T : unmanaged { Span<T> all = stackalloc T[2]; return $"[{all[0]}] [{all[1]}] {all.Length}"; } }
        public class Pool<T> { private static readonly T[] Empty = new T[0]; private T[] _all = Empty; public int Count => _all.Length; public void Add(T one) => _all = _all.Append(one).ToArray(); }

        public struct Pair<T> { public T First; public int N; }
        public class Slot<T> { public T Held = default!; }
        public static class Slots { public static Slot<T> New<T>() => new Slot<T>(); }
        """;

    [SkippableTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void AZero_ReachesTheCodeThatAsksForIt_HoweverCSharpGetsThere(bool typeAnnotations) =>
        ModuleGraph.AssertSameAsDotNet(Source, typeAnnotations,
            ("a block's member by its static form", "return $\"[{Blocks.Head(new Lister<int>())}] {Blocks.Has<bool, int>(new Lister<bool>(), 0)} {Blocks.Has(new Lister<int>(), true)} [{Blocks.Nil<int>()}] {Blocks.Both<int, bool>(new Lister<int>())} {Blocks.Size(new Lister<int>())}\";"),
            ("a group of the static form", "Func<Lister<int>, int> head = Blocks.Head; Func<Lister<bool>, int, bool> has = Blocks.Has; Func<bool> nil = Blocks.Nil<bool>; return $\"[{head(new Lister<int>())}] {has(new Lister<bool>(), 0)} [{nil()}]\";"),
            ("the static form in a generic body", "return Blocks.Inside<int>();"),
            ("a method's parameter named as its type's", "return Named<int>.Two<bool>() + new Named<int>().Three<bool>() + Named<string>.Two<int>();"),
            ("a struct's parameter named as its type's", "var b = new Outer<bool>().Both(); return $\"[{new Outer<string>().Make().Of}] [{default(Outer<string>.Twin<int>).Of}] [{b.Item1.Of}] [{b.Item2.Of}]\";"),
            ("a struct declared in a generic type", "var h = new Holds<int>(); return $\"{Smalls.Many<int>()} {Smalls.Of<int>()} [{h.One.Of}] [{h.Two.Of}] {h.One.N}\";"),
            ("a handler taken off again", "Bell.Heard = 0; var b = new Bell(); b.Rang += Bell.Hear; b.Rang += b.Own; b.Ring(); b.Rang -= Bell.Hear; b.Ring(); b.Rang -= b.Own; b.Ring(); return Bell.Heard;"),
            ("a handler of generic code taken off by name", "Bell.Heard = 0; var b = new Bell(); b.Rang += Bell.Of<int>(); b.Ring(); b.Rang -= Bell.Hear; b.Ring(); return Bell.Heard;"),
            ("equal delegates", "Action<int> a = Bell.Hear; Action<int> b = Bell.Hear; var k = new Bell(); Action<int> c = k.Own; Action<int> d = k.Own; Action<int> e = new Bell().Own; return $\"{a == b} {a.Equals(b)} {a == c} {c == d} {c == e} {a == Bell.Of<int>()}\";"),
            ("delegates over other type arguments", "Action a = Bell.Quiet<int>; Action b = Bell.Quiet<double>; Action c = Bell.Quiet<string>; Action d = Bell.Quiet<int>; return $\"{a == b} {a == c} {a == d}\";"),
            ("delegates over other closed types", "Action a = Kept<int>.Quiet; Action b = Kept<double>.Quiet; Action c = Kept<int>.Quiet; return $\"{a == b} {a == c}\";"),
            ("a conversion of each element", "return Sums.Each<int>([1, 2]) + Sums.Each<bool>([3]);"),
            ("tuples compared", "return $\"{Sums.Same<int>()} {Sums.SameDeep<int>()}\";"),
            ("taken apart into another type", "return Sums.Apart<int>(new Two());"),
            ("the test of a conditional", "return $\"{Sums.And<int>()} {Sums.And<string>()}\";"),
            ("the test of a conditional alone", "return $\"{Sums.Asked(new Mark<int>(1), new Mark<int>(2))} {Sums.Asked(new Mark<string>(1), new Mark<string>(2))} {Sums.Either(new Mark<int>(0), new Mark<int>(2))}\";"),
            ("tuples compared alone", "var a = new Money<int> { N = 1 }; return $\"{Sums.Alike(a, a)} {Sums.AlikeDeep(a, a)} {Sums.Alike(a, new Money<int> { N = 2 })}\";"),
            ("a compound", "return Sums.Grown<int>();"),
            ("spread into another type", "return Sums.Spread<int>([1, 2]);"),
            ("a static of no slots", "var p = new Pool<int>(); p.Add(4); return $\"{p.Count} {new Pool<int>().Count}\";"),
            ("an array of no slots", "return $\"{Rows.None<int>().Length} {Rows.Count<bool>()}\";"),
            ("what a stackalloc holds", "Span<bool> one = stackalloc bool[1]; Span<long> two = stackalloc long[2]; Span<(int, int)> three = stackalloc (int, int)[2]; three[0].Item1 = 5; return $\"{Rows.Stacked<int>()} {Rows.Stacked<bool>()} {one[0]} {two[1]} {three[0].Item1} {three[1].Item1}\";"),
            ("two values held as data", "var a = Slots.New<eQuantic.UI.Primitives.Color>(); var b = Slots.New<eQuantic.UI.Primitives.Curve>(); return $\"{a.Held.R} {b.Held.X1}\";"),
            ("a tuple and a pair", "var a = Slots.New<(int, int)>(); var b = Slots.New<KeyValuePair<int, int>>(); return $\"{a.Held.Item1} {b.Held.Key} {b.Held.Value}\";"),
            ("two closed types of one struct", "var a = Slots.New<Pair<int>>(); var b = Slots.New<Pair<double>>(); return $\"{a.Held.Equals(new Pair<int>())} {b.Held.Equals(new Pair<double>())}\";"));
}
