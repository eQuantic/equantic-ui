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
}
