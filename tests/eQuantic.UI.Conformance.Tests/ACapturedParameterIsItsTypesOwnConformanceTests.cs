using eQuantic.UI.Conformance.Tests.Infrastructure;
using Xunit;

namespace eQuantic.UI.Conformance.Tests;

/// <summary>
/// A primary constructor's parameter that a member reads is held in a field of its own, which no other member shares (#2866). The
/// browser held it under the parameter's name, where a type derived from the one that captures it could declare a member of that name:
/// the member was written over the parameter, or hid it. A base in a project the app references is
/// <see cref="ReferencedProjectConformanceTests"/>'s row.
/// </summary>
public class ACapturedParameterIsItsTypesOwnConformanceTests
{
    private const string Source = """
        using System;
        using System.Collections.Generic;
        using System.Linq;
        using eQuantic.UI.Primitives;
        public class A(int n) { public int Get() => n; public int Up() => ++n; }
        public class Kept() : A(1) { public int N { get; set; } = 7; }
        public class Read() : A(1) { public int N => 5; }
        public class Field() : A(1) { public int n = 9; public int Own() => n; }
        public class Called() : A(1) { public int N() => 6; }
        public class Again(int n) : A(n + 1) { public int Own() => n; public int OwnUp() => n += 10; }
        public class Third(int n) : Again(n * 2) { public int Last() => n; }
        public class Beside(string title) { public string Title { get; set; } = title + "!"; public string Raw() => title; public void Say(string text) => title = text; }
        public class Over<T>(T held) { public T Get() => held; }
        public class OverText() : Over<string>("a") { public int Held = 3; }
        public struct Point(int x) { public int X = x * 2; public int Raw() => x; public void Move() => x++; }
        public class Caught(string text) {
            public Func<string> Later() => () => text;
            public string Local() { string Twice() => text + text; return Twice(); }
            public IEnumerable<string> Each() { yield return text; text += "+"; yield return text; }
            public string this[int at] => text + at;
            public int Length { get => text.Length; set => text = new string('x', value); }
        }
        public class CaughtUnder() : Caught("t") { public string Text { get; set; } = "own"; }
        public class Outer(int n) {
            public class Inner(int n) { public int Get() => n; }
            public int Sum() => n + new Inner(n * 10).Get();
        }
        public abstract class E(int size) : StatelessComponent
        {
            public int Got() => size;
            public override VisualNode Build(ComponentContext context) => new Text(size.ToString(), TypeRole.BodyM);
        }
        public class F() : E(2) { public int Size { get; set; } = 9; }
        public class G() : E(3) { public int Size => 8; }
        public class H(int size) : E(size + 1) { public int Own() => size; }
        public class Ticking(int count) : StatefulComponent
        {
            public int Go() { count++; return count; }
            public override VisualNode Build(ComponentContext context) => new Text(count.ToString(), TypeRole.BodyM);
        }
        public class TickingUnder() : Ticking(4) { public int Count { get; set; } = 1; }
        """;

    private static readonly (string Name, string Statements)[] Cases =
    [
        ("a property below that is written", "var c = new Kept(); var s = c.Get() + \"|\" + c.N; c.N = 3; return s + \"|\" + c.Get() + \"|\" + c.Up() + \"|\" + c.N;"),
        ("a property below that is computed", "var c = new Read(); return c.Get() + \"|\" + c.N + \"|\" + c.Up() + \"|\" + c.N;"),
        ("a field below", "var c = new Field(); c.n++; return c.Get() + \"|\" + c.Own();"),
        ("a method below", "var c = new Called(); return c.Get() + \"|\" + c.N();"),
        ("a parameter below", "var c = new Again(4); return c.Get() + \"|\" + c.Own() + \"|\" + c.OwnUp() + \"|\" + c.Up() + \"|\" + c.Own();"),
        ("three of one name", "var c = new Third(3); return c.Get() + \"|\" + c.Own() + \"|\" + c.Last() + \"|\" + c.Up() + \"|\" + c.OwnUp() + \"|\" + c.Last();"),
        ("a property of the type's own", "var c = new Beside(\"t\"); var s = c.Title + c.Raw(); c.Say(\"u\"); return s + c.Title + c.Raw();"),
        ("a base over a type argument", "var c = new OverText(); return c.Get() + c.Held;"),
        ("a struct's, copied", "var p = new Point(2); var q = p; q.Move(); return p.X + \"|\" + p.Raw() + \"|\" + q.X + \"|\" + q.Raw();"),
        ("each place a member reads one from", "var c = new CaughtUnder(); var later = c.Later(); var s = later() + c.Local() + string.Join(\",\", c.Each()) + c[1] + c.Length; c.Length = 2; return s + later() + c.Text;"),
        ("a nested type's of the same name", "return new Outer(2).Sum().ToString();"),
        ("a component's, under a property that is written", "var c = new F(); return c.Got() + \"|\" + c.Size;"),
        ("a component's, under a property that is computed", "var c = new G(); return c.Got() + \"|\" + c.Size;"),
        ("a component's, under a parameter", "var c = new H(5); return c.Got() + \"|\" + c.Own();"),
        ("a stateful component's, under a property", "var c = new TickingUnder(); return c.Go() + \"|\" + c.Go() + \"|\" + c.Count;"),
    ];

    [SkippableTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void ACapturedParameter_IsHeldApartFromEveryMember(bool typeAnnotations) => ModuleGraph.AssertSameAsDotNet(Source, typeAnnotations, Cases);
}
