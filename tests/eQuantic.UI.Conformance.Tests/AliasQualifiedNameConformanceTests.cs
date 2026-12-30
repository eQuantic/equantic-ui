using eQuantic.UI.Conformance.Tests.Infrastructure;
using Xunit;

namespace eQuantic.UI.Conformance.Tests;

/// <summary>
/// A type named past an alias, <c>global::Kid.Count</c>, answers what it answers without one, both sides executed. A source
/// generator writes <c>global::</c> before every name, and a type of the global namespace was refused where a member of it was
/// read (#2986).
/// </summary>
public class AliasQualifiedNameConformanceTests
{
    private const string Source = """
        using System;
        using Shelf = App.Model;
        public class Kid
        {
            public static int Count = 3;
            public static int[] All = { 1, 2 };
            public static int Age { get; set; } = 6;
            public const int Most = 4;
            public static int Of(int n) => n * 2;
            public static event Action? Rang;
            public static void Ring() => Rang?.Invoke();
            public class Toy { public static int Made = 7; }
        }
        public enum Tone { Warm, Cool }
        public class Box<T> { public static string Named(T value) => "box" + value; public T? Value; }
        public interface IShape { static int Of(int n) => n + 1; }
        public interface ISquare : IShape { static int Sides => 4; }
        public static class Kit { public static int Twice(this int n) => n * 2; }
        public delegate int Fold(int n);
        namespace App.Model { public class Teen { public static int Count = 30; public enum Size { Small, Large } } }
        """;

    [SkippableTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void ATypeNamedPastAnAlias_IsTheTypeItNames(bool typeAnnotations) =>
        ModuleGraph.AssertSameAsDotNet(Source, typeAnnotations,
            ("a field, a property, a constant and a method", "return global::Kid.Count + global::Kid.Age + global::Kid.Most + global::Kid.Of(5);"),
            ("a field written", "var was = global::Kid.Count; global::Kid.Count = 8; global::Kid.Count += 2; global::Kid.Count++; var n = global::Kid.Count; global::Kid.Count = was; return n;"),
            ("an element and a property written", "global::Kid.All[1] += 3; global::Kid.Age--; return global::Kid.All[1] * 10 + global::Kid.Age++;"),
            ("an event", "var n = 0; global::Kid.Rang += () => n++; global::Kid.Ring(); return n;"),
            ("a type nested in it", "return global::Kid.Toy.Made;"),
            ("an enum's member", "return $\"{(global::Tone.Cool)} {((int)global::Tone.Cool)} {(global::Tone.Warm == global::Tone.Cool)}\";"),
            ("a generic one", "return global::Box<int>.Named(3) + new global::Box<int> { Value = 5 }.Value;"),
            ("an interface's static, and a base interface's", "return global::ISquare.Sides * 10 + global::IShape.Of(1);"),
            ("a method group, and a delegate's type", "global::Fold f = global::Kid.Of; Func<int, int> g = global::Kit.Twice; return f(1) * 10 + g(2) + global::Kit.Twice(4);"),
            ("a type tested, and a member named", "object o = new Kid(); return $\"{(o is global::Kid)} {nameof(global::Kid.Count)}\";"),
            ("one of a namespace", "return global::App.Model.Teen.Count + $\"{(global::App.Model.Teen.Size.Large)}\" + global::System.Math.Max(1, 2);"),
            ("one behind an alias of the file's", "return Shelf::Teen.Count + $\"{(Shelf::Teen.Size.Large)}\";"),
            ("one of the vocabulary's", "return $\"{(global::eQuantic.UI.Primitives.Variant.Primary)}\" + global::eQuantic.UI.Primitives.Color.White.R;"));

    private const string Typed = """
        using System;
        using System.Collections.Generic;
        using System.Linq;
        public class Kid { public int N = 3; }
        public class Son : Kid { }
        public enum Tone { Warm, Cool }
        public class Fault(string message) : Exception(message);
        public record struct Money(int N) { public static Money Zero => new(0); public static Money operator +(Money a, Money b) => new(a.N + b.N); }
        public static class Kit { public const int K = 4; public static T Same<T>(T value) => value; }
        public class Holds
        {
            public global::Kid? Kid;
            public List<global::Kid> All = new();
            public global::Tone Tone = global::Tone.Cool;
            public static global::Kid Made() => new();
        }
        public record Row(global::Kid One, List<global::Tone> Tones, (global::Kid A, int B) Both, global::Kid[]? Rest = null);
        public static class Signed
        {
            public static global::Kid Pick(global::Kid a, global::Kid? b, Func<global::Kid, global::Tone> tone, Dictionary<string, global::Kid> kept)
            {
                global::Kid held = b ?? a;
                Func<global::Kid, global::Kid> same = (global::Kid kid) => kid;
                kept["a"] = same(held);
                return tone(held) == global::Tone.Cool ? kept["a"] : a;
            }
        }
        """;

    [SkippableTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void ATypeNamedPastAnAlias_IsAskedForWhereverATypeIs(bool typeAnnotations) =>
        ModuleGraph.AssertSameAsDotNet(Typed, typeAnnotations,
            ("what a class holds", "var h = new Holds { Kid = new Son() }; h.All.Add(Holds.Made()); return h.Kid.N + h.All.Count + (int)h.Tone;"),
            ("what a record is made of", "var r = new Row(new Kid(), new() { Tone.Cool }, (new Son(), 2)); return r.One.N + r.Tones.Count + r.Both.A.N + (r.Rest is null ? 1 : 0);"),
            ("what a method takes, and its locals", "return Signed.Pick(new Kid(), new Son { N = 5 }, kid => Tone.Cool, new()).N;"),
            ("an array, a list, a cast, an as and a default", "object o = new global::Son(); var a = new global::Kid[2]; var l = new List<global::Kid> { (global::Kid)o }; return a.Length + l[0].N + (o as global::Kid)!.N + (default(global::Kid) is null ? 1 : 0);"),
            ("the arms of a switch", "object o = new Son(); return o switch { global::Son => 1, _ => 0 } + (Tone.Cool switch { global::Tone.Warm => 10, global::Tone.Cool => 20, _ => 0 });"),
            ("the sections of a switch", "object o = new Son(); var n = 0; switch (o) { case global::Son s: n = s.N; break; } switch (Tone.Cool) { case global::Tone.Cool: n += 10; break; } return n;"),
            ("a property pattern", "object o = new Son(); return o is global::Kid { N: 3 } kid ? kid.N : 0;"),
            ("a catch", "try { throw new global::Fault(\"no\"); } catch (global::Fault e) when (e.Message == \"no\") { return e.Message; }"),
            ("a struct's operator", "global::Money m = global::Money.Zero + new global::Money(3); m += new global::Money(1); return $\"{m}\";"),
            ("a type argument", "return global::Kit.Same<global::Kid>(new Kid()).N + global::Kit.Same(global::Kit.K) + new object[] { new Son() }.OfType<global::Kid>().Count() + Enum.GetValues<global::Tone>().Length;"),
            ("a typeof", "return typeof(global::Kid) == new Kid().GetType();"));
}
