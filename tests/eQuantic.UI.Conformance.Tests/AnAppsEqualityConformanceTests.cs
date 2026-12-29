using eQuantic.UI.Conformance.Tests.Infrastructure;
using Xunit;

namespace eQuantic.UI.Conformance.Tests;

/// <summary>
/// An <c>Equals</c> the app wrote is asked every time .NET asks it, a value compared with itself included: only a
/// record's synthesized <c>Equals</c> checks the reference first, so an identity check anywhere else answers for
/// code that never ran. The counters show the calls, and <c>Refuses</c>, which is unequal to itself, the answer (#979).
/// </summary>
public class AnAppsEqualityConformanceTests
{
    private const string Source = """
        using System;
        using System.Collections.Generic;
        using System.Linq;
        public class Counted { public static int Calls; public override bool Equals(object o) { Calls++; return ReferenceEquals(this, o); } public override int GetHashCode() => 1; }
        public class Refuses { public override bool Equals(object o) => false; public override int GetHashCode() => 1; }
        public class Plain { }
        public class Derived : Plain { public override bool Equals(object o) { Counted.Calls++; return ReferenceEquals(this, o); } public override int GetHashCode() => 1; }
        public class Typed : IEquatable<Typed> { public static int Calls; public bool Equals(Typed o) { Calls++; return ReferenceEquals(this, o); } public override bool Equals(object o) => false; public override int GetHashCode() => 1; }
        public class Asks { public override bool Equals(object o) { Counted.Calls++; return base.Equals(o); } public override int GetHashCode() => 1; }
        public class Below : Counted { public override bool Equals(object o) => base.Equals(o); public override int GetHashCode() => 1; }
        public record AsksRecord(int V) { public virtual bool Equals(AsksRecord o) => o != null && V == o.V; public override int GetHashCode() => V; }
        public record Lower(int A);
        public record Upper(int A, int B) : Lower(A)
        {
            public bool Same(object o) => base.Equals(o);
            public bool SameBase(Lower o) => base.Equals(o);
            public bool Handed(object o) { Func<object, bool> same = base.Equals; return same(o); }
        }
        public record Holder(Counted C);
        public struct Box { public Counted C; public Box(Counted c) { C = c; } }
        public record struct Wrap(Typed T);
        public class Multi : IEquatable<int>, IEquatable<string>, IEquatable<Plain>
        {
            public bool Equals(int o) => o == 1;
            public bool Equals(string o) => o == "a";
            public bool Equals(Plain o) => o is Derived;
            public override bool Equals(object o) => false;
            public override int GetHashCode() => 1;
        }
        public enum Tone { Soft, Loud }
        public interface IShape { }
        public class Square : IShape { }
        public class Nest { public class Egg { } }
        public class Priced : IEquatable<decimal>, IEquatable<string>, IEquatable<DateTime>
        {
            public bool Equals(decimal o) => o == 5m;
            public bool Equals(string o) => o == "a";
            public bool Equals(DateTime o) => o.Year == 2026;
            public override bool Equals(object o) => false;
            public override int GetHashCode() => 1;
        }
        public class Ranked : IEquatable<double>, IEquatable<int>, IEquatable<Plain>, IEquatable<Derived>, IEquatable<Nest.Egg>, IEquatable<IShape>, IEquatable<Tone>
        {
            public static string Asked = "";
            public bool Equals(double o) { Asked += "double "; return true; }
            public bool Equals(int o) { Asked += "int "; return true; }
            public bool Equals(Plain o) { Asked += "plain "; return true; }
            public bool Equals(Derived o) { Asked += "derived "; return true; }
            public bool Equals(Nest.Egg o) { Asked += "egg "; return true; }
            public bool Equals(IShape o) { Asked += "shape "; return true; }
            public bool Equals(Tone o) { Asked += "tone "; return true; }
            public override bool Equals(object o) { Asked += "object "; return true; }
            public override int GetHashCode() => 1;
        }
        public record struct Tag(int V) : IEquatable<string>, IEquatable<decimal>
        {
            public bool Equals(Tag o) => V == o.V;
            public bool Equals(string o) => o == "tag";
            public bool Equals(decimal o) => o == V;
            public override int GetHashCode() => V;
        }
        public class Owner : IShape, IEquatable<Owner>, IEquatable<IShape>, IEquatable<string>
        {
            public bool Equals(Owner o) => false;
            public bool Equals(IShape o) => true;
            public bool Equals(string o) => o == "owner";
            public override bool Equals(object o) => false;
            public override int GetHashCode() => 1;
        }
        public record Labelled(int V) : IEquatable<string>
        {
            public bool Equals(string o) => o == "label";
        }
        public class Figure : IEquatable<Figure>, IEquatable<Round>, IEquatable<Boxy>
        {
            public static string Asked = "";
            public bool Equals(Figure o) { Asked += "figure "; return true; }
            public bool Equals(Round o) { Asked += "round "; return true; }
            public bool Equals(Boxy o) { Asked += "boxy "; return true; }
            public override bool Equals(object o) { Asked += "object "; return true; }
            public override int GetHashCode() => 1;
        }
        public class Round : Figure { }
        public class Rounder : Round, IShape { }
        public class Boxy : Figure { }
        public abstract record Aspect(int V) { public Badge Mark() => new Badge(); public static int Made = 2; }
        public record Disc(int V) : Aspect(V);
        public class Badge : IEquatable<Disc>, IEquatable<int>
        {
            public bool Equals(Disc o) => o.V == 1;
            public bool Equals(int o) => o == 2;
            public override bool Equals(object o) => false;
            public override int GetHashCode() => 1;
        }
        public static class Gen { public static bool Same<T, U>(T a, U b) where T : IEquatable<U> => a.Equals(b); }
        public record struct Own(int V) { public static int Calls; public bool Equals(Own o) { Calls++; return V == o.V; } public override int GetHashCode() => V; }
        """;

    [SkippableTheory]
    // An instance call through a base that overrides nothing, and through object.
    [InlineData("var c = new Counted(); object o = c; return o.Equals(o) + \"|\" + Counted.Calls;")]
    [InlineData("Plain d = new Derived(); return d.Equals(d) + \"|\" + Counted.Calls;")]
    [InlineData("object r = new Refuses(); return r.Equals(r).ToString();")]
    // A member compared inside a twin.
    [InlineData("var c = new Counted(); var a = new Holder(c); var b = new Holder(c); return a.Equals(b) + \"|\" + Counted.Calls + \"|\" + (a == b) + \"|\" + Counted.Calls;")]
    [InlineData("var c = new Counted(); var a = new Box(c); return a.Equals(a) + \"|\" + Counted.Calls;")]
    // A record's synthesized Equals checks the reference first.
    [InlineData("var a = new Holder(new Counted()); return a.Equals(a) + \"|\" + Counted.Calls + \"|\" + (a == a) + \"|\" + Counted.Calls;")]
    // The default comparer over a record struct whose member compares by a typed Equals of the app's.
    [InlineData("var w = new Wrap(new Typed()); return EqualityComparer<Wrap>.Default.Equals(w, w) + \"|\" + Typed.Calls;")]
    [InlineData("var w = new Wrap(new Typed()); return w.Equals(w) + \"|\" + Typed.Calls;")]
    [InlineData("var w = new Own(1); return w.Equals(w) + \"|\" + Own.Calls + \"|\" + EqualityComparer<Own>.Default.Equals(w, w) + \"|\" + Own.Calls;")]
    // A search over a collection.
    [InlineData("var c = new Counted(); return new List<Counted> { c }.Contains(c) + \"|\" + Counted.Calls;")]
    [InlineData("var c = new Counted(); var l = new List<Counted> { c }; return l.IndexOf(c) + \"|\" + l.LastIndexOf(c) + \"|\" + Counted.Calls + \"|\" + l.Remove(c) + \"|\" + Counted.Calls;")]
    [InlineData("var c = new Counted(); return new[] { c }.Contains(c) + \"|\" + Array.IndexOf(new[] { c }, c) + \"|\" + Counted.Calls;")]
    [InlineData("var c = new Counted(); var s = new HashSet<Counted> { c }; var r = s.Contains(c); return r + \"|\" + Counted.Calls;")]
    [InlineData("var c = new Counted(); var d = new Dictionary<Counted, int> { [c] = 1 }; var r = d.ContainsKey(c); return r + \"|\" + Counted.Calls;")]
    [InlineData("var r = new Refuses(); return new List<Refuses> { r }.Contains(r) + \"|\" + new HashSet<Refuses> { r }.Contains(r);")]
    [InlineData("var r = new Refuses(); var d = new Dictionary<Refuses, int> { [r] = 1 }; return d.ContainsKey(r) + \"|\" + d.Count;")]
    [InlineData("var c = new Typed(); return new List<Typed> { c }.Contains(c) + \"|\" + new HashSet<Typed> { c }.Contains(c) + \"|\" + Typed.Calls;")]
    [InlineData("var c = new Counted(); var l = new[] { c, c }; return l.Distinct().Count() + \"|\" + Counted.Calls;")]
    // Composite values compare each member with its type's comparer.
    [InlineData("var c = new Counted(); return (c, 1).Equals((c, 1)) + \"|\" + Counted.Calls;")]
    [InlineData("var c = new Counted(); return new { C = c }.Equals(new { C = c }) + \"|\" + Counted.Calls;")]
    [InlineData("var c = new Counted(); return new KeyValuePair<Counted, int>(c, 1).Equals(new KeyValuePair<Counted, int>(c, 1)).ToString();")]
    // Generic code, which settles it at run time.
    [InlineData("static bool Same<T>(T a, T b) => EqualityComparer<T>.Default.Equals(a, b); var c = new Counted(); return Same(c, c) + \"|\" + Counted.Calls;")]
    [InlineData("static bool Has<T>(List<T> l, T v) => l.Contains(v); var c = new Counted(); return Has(new List<Counted> { c }, c) + \"|\" + Counted.Calls;")]
    // Generic code through IEquatable<U>, over a class that answers it for several other types (#962).
    [InlineData("var m = new Multi(); return Gen.Same(m, 1) + \"|\" + Gen.Same(m, 2) + \"|\" + Gen.Same(m, \"a\") + \"|\" + Gen.Same(m, \"b\");")]
    [InlineData("var m = new Multi(); return Gen.Same<Multi, Plain>(m, new Derived()) + \"|\" + Gen.Same<Multi, Plain>(m, new Plain());")]
    // The class says which of its types a value is, whatever the served runtime calls its own classes (#3065).
    [InlineData("var p = new Priced(); return Gen.Same(p, 5m) + \"|\" + Gen.Same(p, 6m) + \"|\" + Gen.Same(p, \"a\") + \"|\" + Gen.Same(p, \"5\") + \"|\" + Gen.Same(p, new DateTime(2026, 1, 1)) + \"|\" + Gen.Same(p, new DateTime(2025, 1, 1));")]
    [InlineData("Ranked.Asked = \"\"; var r = new Ranked(); Gen.Same(r, 1); Gen.Same(r, 1.5); Gen.Same(r, new Derived()); Gen.Same(r, new Plain()); Gen.Same(r, new Nest.Egg()); Gen.Same<Ranked, IShape>(r, new Square()); Gen.Same(r, Tone.Loud); return Ranked.Asked;")]
    [InlineData("var t = new Tag(5); return Gen.Same(t, 5m) + \"|\" + Gen.Same(t, 6m) + \"|\" + Gen.Same(t, \"tag\") + \"|\" + Gen.Same(t, new Tag(5));")]
    // One that answers for its own type and for others, a record's own, which C# writes, included.
    [InlineData("var o = new Owner(); return Gen.Same(o, new Owner()) + \"|\" + Gen.Same<Owner, IShape>(o, new Square()) + \"|\" + Gen.Same(o, \"owner\") + \"|\" + Gen.Same(o, \"x\");")]
    [InlineData("var l = new Labelled(1); return Gen.Same(l, \"label\") + \"|\" + Gen.Same(l, \"x\") + \"|\" + Gen.Same(l, new Labelled(1)) + \"|\" + Gen.Same(l, new Labelled(2));")]
    // An override that asks its base, which must not ask the override again.
    [InlineData("var a = new Asks(); var b = new Asks(); return a.Equals(a) + \"|\" + a.Equals(b) + \"|\" + new List<Asks> { a }.Contains(a) + \"|\" + Counted.Calls;")]
    [InlineData("var a = new Upper(1, 2); return a.Same(new Upper(1, 2)) + \"|\" + a.Same(new Upper(1, 3)) + \"|\" + a.Same(new Lower(1)) + \"|\" + a.Same(null);")]
    [InlineData("var a = new Upper(1, 2); return a.SameBase(new Upper(1, 2)) + \"|\" + a.SameBase(new Upper(1, 3)) + \"|\" + a.SameBase(new Upper(2, 2)) + \"|\" + a.SameBase(new Lower(1));")]
    [InlineData("var a = new Upper(1, 2); return a.Handed(new Upper(1, 2)) + \"|\" + a.Handed(new Upper(1, 3));")]
    [InlineData("var a = new AsksRecord(1); var b = new AsksRecord(1); return a.Equals(a) + \"|\" + a.Equals(b) + \"|\" + a.Equals(new AsksRecord(2));")]
    [InlineData("var a = new Below(); return a.Equals(a) + \"|\" + a.Equals(new Below()) + \"|\" + Counted.Calls;")]
    public void AnEqualsOfTheApps_IsAskedAsDotNetAsksIt(string statements) =>
        ModuleGraph.AssertSameAsDotNet(Source, false, ("case", "Counted.Calls = 0; Typed.Calls = 0; Own.Calls = 0; " + statements));

    /// <summary>
    /// Classes that answer for others whose modules come back to theirs: a base for the classes derived from it, each asked by the
    /// narrower of what it is, and one for a class whose base's own module reaches it, on a page that enters by that base. A test that
    /// imported the class to ask <c>instanceof</c> evaluated it before there was a base to extend, and the page did not load (#2915). The
    /// modules are written as an app's are, with their types, since what a type alone names is no import there.
    /// </summary>
    [SkippableTheory]
    [InlineData("Figure.Asked = \"\"; var f = new Figure(); Gen.Same(f, new Figure()); Gen.Same(f, new Round()); Gen.Same(f, new Boxy()); Gen.Same<Figure, Round>(f, new Rounder()); Gen.Same<Figure, Round>(new Boxy(), new Round()); return Figure.Asked;")]
    [InlineData("return Aspect.Made + \"|\" + Gen.Same(new Disc(1).Mark(), new Disc(1)) + \"|\" + Gen.Same(new Badge(), new Disc(2)) + \"|\" + Gen.Same(new Badge(), 2);")]
    public void AClassAskedFor_IsNoImportOfTheOneThatAsks(string statements) => ModuleGraph.AssertSameAsDotNet(Source, true, ("case", statements));
}
