using eQuantic.UI.Conformance.Tests.Infrastructure;
using Xunit;

namespace eQuantic.UI.Conformance.Tests;

/// <summary>
/// What an instance of a generic TYPE, and its statics, hold where nobody gave a value: the zero of the type argument, both
/// sides executed (#2961). The class of each closed type answers it, wherever the type's own code or its base's asks.
/// </summary>
public class GenericTypeZeroConformanceTests
{
    private const string Source = """
        using System;
        using System.Collections.Generic;
        using System.Linq;
        public enum Tone { Calm, Loud }
        public struct Cell { public int Value; public void Up() => Value++; }
        public class Slot<T> { public T Held; public T Zero => default!; public bool Empty() => EqualityComparer<T>.Default.Equals(Held, default!); public Slot<T> Next() => new Slot<T>(); public void Clear() => Held = default!; }
        public class Kept<T> : Slot<T> { public T Own; public int N = 3; public T Both() => Own; }
        public class Fixed : Kept<int> { public string S = "s"; }
        public class Handed<T> { public T A; public T B; public Handed(T a, T b) { A = a; B = b; } public Handed(T a) : this(a, default!) { } public Handed() : this(default!, default!) { } }
        public class Below<T> : Handed<T> { public T Mine; public T Late = default!; public T[] Row = new T[2]; public Func<T> F = () => default!; public Slot<T> In = new(); public Below() : base(default!) { } }
        public class Primary<T>(T one) { public T Given => one; public T Two = default!; }
        public class Outer<T> { public T Mine; public class Inner { public T Held; public T Zero() => default!; } public Inner Make() => new Inner(); public struct Small { public T Of; } public Small One() => new Small(); public Small Two() => default; }
        public interface IMaker { T Make<T>(); T Made<T>() => default!; }
        public class Maker : IMaker { public T Make<T>() => default!; }
        public class Plain : IMaker { public T Make<T>() => throw new Exception(); }
        public class Hidden : IMaker { T IMaker.Make<T>() => default!; }
        public abstract class Shape { public abstract T Of<T>(); public virtual T Or<T>(T one) => one; }
        public class Square : Shape { public override T Of<T>() => default!; public override T Or<T>(T one) => default!; }
        public class Round : Shape { public override T Of<T>() => base.Or<T>(default!); }
        public static class Through { public static T Of<T>(Shape shape) => shape.Of<T>(); public static T Or<T>(IChoose way, T one) => way.Or(one); }
        public interface IChoose { T Or<T>(T one); }
        public class Echo : IChoose { public T Or<T>(T one) => one; }
        public class Blank : IChoose { public T Or<T>(T one) => default!; }
        public class Same<T> : Slot<T> { public int N = 1; }
        public class Automatic<T> { public T Value { get; set; } }
        public interface IHolds<T> { T Get(); T Blank() => default!; T Named => default!; }
        public class Holds<T> : IHolds<T> { public T Get() => default!; }
        public class HoldsInt : IHolds<int> { public int Get() => 5; }
        public struct Money<T> { public T Amount; public int N; public static Money<T> operator +(Money<T> a, Money<T> b) => new Money<T> { N = a.N + b.N, Amount = default! }; public static implicit operator Money<T>(int n) => new Money<T> { N = n }; public T Zero() => default!; public Money(int n) { N = n; Amount = default!; } }
        public record Box<T>(T One) { public T More { get; init; } public T Zero() => default!; }
        public record struct Tag<T>(T One, int N);
        public static class Cache<T> { public static T Last; public static int Hits; public static T Zero => default!; public static T Get() { Hits++; return Last; } public static readonly T Start = default!; }
        public static class Lone<T> { public static T Last; }
        public interface IKeeps<T> { static T Last; static int Count; static T Keep(T v) { var before = Last; Last = v; Count++; return before; } }
        public record Copied<T>(T Value) { public T More { get; init; } = default!; public int N = 3; public string Seen = "none"; protected Copied(Copied<T> from) { Seen = $"[{Value}] [{More}] {N}"; Value = from.Value; } public T Zero() => default!; }
        public record Dropped<T>(T Value) { public int N = 3; protected Dropped(Dropped<T> from) { N = from.N + 1; } }
        public record Farther<T>(T Value, T Own) : Copied<T>(Value) { public string Said = "none"; }
        public class Stat<T> { public static T Zero() => default!; public static int Count; public static Slot<T> New() => new Slot<T>(); }
        public class Factory { public static Slot<T> New<T>() => new Slot<T>(); public static Box<T> Boxed<T>(T one) => new Box<T>(one); public static Pairing<A, B> Two<A, B>() => new Pairing<A, B>(); }
        public class Pairing<A, B> { public A First; public B Second; public Pairing<B, A> Flip() => new Pairing<B, A>(); }
        public class Lazy2<T> { private T _it; public T It { get => _it; set => _it = value; } public T Auto { get; set; } public T[] Row = new T[2]; public Func<T> F = () => default!; }
        public class Ring<T> { private T[] _all = new T[2]; public T At(int i) => _all[i]; }
        public class IntRing : Ring<int> { }
        public record Noted<T>(T Value, T Other = default!) { public T More { get; init; } }
        """;

    [SkippableTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void AGenericType_HoldsTheZeroOfItsTypeArgument(bool typeAnnotations) =>
        ModuleGraph.AssertSameAsDotNet(Source, typeAnnotations,
            ("statics over a reference", "Cache<string>.Get(); Cache<int?>.Get(); return $\"[{Cache<string>.Last}] {Cache<string>.Hits} [{Cache<int?>.Last}] [{Cache<string>.Zero}] [{Lone<object>.Last}]\";"),
            ("statics of an interface", "var a = IKeeps<int>.Keep(4); var b = IKeeps<string>.Keep(\"b\"); return $\"[{a}] [{b}] {IKeeps<int>.Last} {IKeeps<string>.Last} {IKeeps<int>.Count} [{IKeeps<bool>.Last}]\";"),
            ("a copy constructor", "var c = new Copied<int>(4) { More = 5 } with { }; var d = new Copied<string>(\"d\") with { More = \"m\" }; return $\"[{c.Value}] [{c.More}] {c.N} {c.Seen} [{c.Zero()}] [{d.Value}] [{d.More}] {d.Seen}\";"),
            ("a copy constructor that copies nothing", "var c = new Dropped<int>(4) with { }; var d = new Dropped<string>(\"d\") with { }; return $\"[{c.Value}] {c.N} [{d.Value}] {d.N}\";"),
            ("a base's copy constructor", "var c = new Farther<bool>(true, true) { More = true } with { }; return $\"[{c.Value}] [{c.More}] [{c.Own}] {c.N} {c.Seen} {c.Said}\";"),
            ("slot", "var s = new Slot<int>(); return $\"[{s.Held}] [{s.Zero}] {s.Empty()} [{s.Next().Held}]\";"),
            ("slot of bool, enum, struct", "var c = new Slot<Cell>(); c.Held.Value++; return $\"[{new Slot<bool>().Held}] [{new Slot<Tone>().Held}] {c.Held.Value} {c.Empty()} {new Slot<Cell>().Held.Value}\";"),
            ("row of structs", "var h = new Below<Cell>(); h.Row[0].Value++; var l = new Lazy2<Cell>(); l.Row[0].Up(); return $\"{h.Row[0].Value} {h.Row[1].Value} {l.Row[0].Value} {l.Row[1].Value}\";"),
            ("slot of a reference", "return $\"{new Slot<string>().Held is null} {new Slot<string>().Empty()} {new Slot<int?>().Held is null}\";"),
            ("slot cleared", "var s = new Slot<int> { Held = 4 }; s.Clear(); return $\"[{s.Held}]\";"),
            ("kept", "var s = new Kept<int>(); return $\"[{s.Held}] [{s.Own}] {s.N} [{s.Zero}] [{s.Both()}]\";"),
            ("fixed", "var s = new Fixed(); return $\"[{s.Held}] [{s.Own}] {s.N} [{s.Zero}] {s.S}\";"),
            ("handed", "var h = new Handed<int>(); var k = new Handed<int>(3); return $\"[{h.A}] [{h.B}] [{k.A}] [{k.B}]\";"),
            ("below", "var h = new Below<int>(); return $\"[{h.A}] [{h.B}] [{h.Mine}] [{h.Late}] [{h.Row[1]}] [{h.F()}] [{h.In.Held}]\";"),
            ("primary", "var h = new Primary<int>(3); return $\"[{h.Given}] [{h.Two}]\";"),
            ("outer", "var o = new Outer<int>(); return $\"[{o.Mine}] [{o.Make().Held}] [{o.Make().Zero()}] [{new Outer<bool>.Inner().Held}] [{o.One().Of}] [{o.Two().Of}]\";"),
            ("interface method", "IMaker m = new Maker(); IMaker h = new Hidden(); return $\"[{m.Make<int>()}] [{new Maker().Make<bool>()}] [{h.Make<int>()}]\";"),
            ("interface default", "IMaker m = new Plain(); return $\"[{m.Made<int>()}]\";"),
            ("virtual", "Shape s = new Square(); Shape r = new Round(); return $\"[{s.Of<int>()}] [{s.Or(4)}] [{r.Of<int>()}] [{r.Or(4)}]\";"),
            ("through a generic body", "return $\"[{Through.Of<int>(new Square())}] [{Through.Of<int>(new Round())}] [{Through.Or(new Echo(), 4)}] [{Through.Or(new Blank(), 4)}] [{new Echo().Or(5)}]\";"),
            ("a base's alone", "var s = new Same<int>(); return $\"[{s.Held}] [{s.Zero}] {s.N}\";"),
            ("an automatic property alone", "return $\"[{new Automatic<int>().Value}] [{new Automatic<Tone>().Value}]\";"),
            ("generic interface", "IHolds<int> h = new Holds<int>(); IHolds<int> n = new HoldsInt(); return $\"[{h.Get()}] [{h.Blank()}] [{h.Named}] [{n.Get()}] [{n.Blank()}] [{n.Named}]\";"),
            ("operators", "Money<int> m = 3; var n = m + 4; return $\"{m.N} [{m.Amount}] {n.N} [{n.Amount}] [{default(Money<bool>).Zero()}] [{new Money<int>(2).Amount}] [{new Money<int>().Amount}]\";"),
            ("struct copies", "var a = new Money<int>(2); var b = a; b.N++; return $\"{a.N} {b.N} [{b.Zero()}] {a.Equals(b)} {a.Equals(new Money<int>(2))}\";"),
            ("struct in an array", "var a = new Money<int>[2]; a[0].N = 1; return $\"[{a[1].Amount}] [{a[1].Zero()}] {a[0].N}\";"),
            ("record", "var b = new Box<int>(1); var c = b with { One = 2 }; return $\"{b} {c} [{c.Zero()}] {b == new Box<int>(1)} {b.Equals(c)} {b.GetHashCode() == new Box<int>(1).GetHashCode()}\";"),
            ("record struct", "var t = default(Tag<int>); var u = new Tag<bool>(true, 2) with { N = 3 }; return $\"{t} {u} {t == new Tag<int>(0, 0)}\";"),
            ("statics", "var a = Cache<int>.Get(); Cache<int>.Last = 4; return $\"[{a}] [{Cache<int>.Get()}] [{Cache<bool>.Get()}] {Cache<int>.Hits} {Cache<bool>.Hits} [{Cache<int>.Zero}] [{Cache<int>.Start}] [{Cache<Tone>.Start}]\";"),
            ("a static alone", "var before = Lone<int>.Last; Lone<int>.Last = 4; return $\"[{before}] [{Lone<int>.Last}] [{Lone<bool>.Last}]\";"),
            ("static of a class", "Stat<int>.Count++; return $\"[{Stat<int>.Zero()}] [{Stat<int>.New().Held}]\";"),
            ("factory", "var p = Factory.Two<int, bool>(); var f = p.Flip(); return $\"[{Factory.New<int>().Held}] [{p.First}] [{p.Second}] [{f.First}] [{f.Second}]\";"),
            ("members", "var l = new Lazy2<int>(); return $\"[{l.It}] [{l.Auto}] [{l.Row[1]}] [{l.F()}]\";"),
            ("types told apart", "var a = new Slot<int>(); var b = new Slot<string>(); object o = a; return $\"{o is Slot<int>} {a.GetType() == typeof(Slot<int>)} {a.GetType() == typeof(Slot<string>)} {new Slot<int>().GetType() == a.GetType()} {b.GetType() == typeof(Slot<string>)}\";"),
            ("keys", "var set = new HashSet<Box<int>> { new(1), new(1), new(2) }; var d = new Dictionary<Tag<int>, int> { [new(1, 2)] = 3, [default] = 4 }; var g = Factory.Boxed(1); return $\"{set.Count} {set.Contains(g)} {d[new Tag<int>(1, 2)]} {d[new Tag<int>(0, 0)]} {new[] { new Box<int>(1), g }.Distinct().Count()} {g.Equals(new Box<int>(1))} {new Box<int>(1).Equals(g)} {g == new Box<int>(1)}\";"),
            ("keys by reference", "var a = new Slot<int>(); var set = new HashSet<Slot<int>> { a, a, new() }; var d = new Dictionary<Slot<int>, int> { [a] = 3 }; return $\"{set.Count} {d[a]} {d.ContainsKey(new Slot<int>())} {new List<Slot<int>> { a }.Contains(a)} {new List<Slot<int>> { a }.IndexOf(new Slot<int>())}\";"),
            ("made in a generic body", "var g = Factory.Boxed(1); object o = Factory.New<int>(); return $\"{g} [{g.More}] [{g.Zero()}] {o is Slot<int>} {(g with { One = 4 }).Zero()}\";"),
            ("types matched", "object a = new Kept<int>(); return a switch { Fixed => \"fixed\", Kept<int> k => $\"kept {k.Own}\", _ => \"other\" };"),
            ("an array of its own", "return $\"[{new Ring<int>().At(1)}] [{new IntRing().At(1)}]\";"),
            ("a record's parameter left out", "return $\"[{new Noted<int>(1).Other}] [{new Noted<int>(1).More}]\";"));
}
