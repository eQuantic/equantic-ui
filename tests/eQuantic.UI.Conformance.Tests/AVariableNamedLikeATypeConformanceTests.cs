using eQuantic.UI.Conformance.Tests.Infrastructure;
using Xunit;

namespace eQuantic.UI.Conformance.Tests;

/// <summary>
/// A variable and a type of one name are two, wherever the variable is declared, both sides executed. C# tells them apart by
/// where the name stands, and the twin wrote both by it, so the variable was found where the class was meant: a static answered
/// <c>undefined</c>, and a test of the type threw (#2919).
/// </summary>
public class AVariableNamedLikeATypeConformanceTests
{
    private const string Capitals = """
        using System;
        using System.Collections.Generic;
        using System.Linq;
        public class Bag { public static int Held = 6; public static int Of(int n) => n; }
        public class Sack : Bag
        {
            public int Local() { int Bag = 1; return Held + Of(2) + Bag; }
            public int Parameter(int Bag) => Held + Of(2) + Bag;
        }
        public class One { public class Bag { public static int Held = 60; } }
        public class Shape { public int N = 4; public static int Made = 7; }
        public class Circle : Shape { }
        public class Desk
        {
            public Shape Shape = new();
            public int Of(Shape Shape) => Shape.N + Shape.Made + this.Shape.N;
        }
        public class Lease : IDisposable { public int N = 1; public void Dispose() => N = 3; }
        public class Way
        {
            public static void Out(out int Way) { Way = 3; }
            public static void Ref(ref int Way) { Way += 2; }
        }
        public class Item(int Item) { public static int Made = 7; public int Got => Item + Made; }
        public record Pair(int First, int Other) { public int Sum(int Pair) => Pair + First; }
        public class Spot { public int X = 1, Y = 2; public void Deconstruct(out int X, out int Y) { X = this.X * 10; Y = this.Y * 10; } }
        public delegate int Fold(int Fold, int Next);
        public record struct Money(int N)
        {
            public static Money operator +(Money Left, Money Right) => new(Left.N + Right.N);
            public static implicit operator Money(int Money) => new(Money);
        }
        public static class Loudly { extension(string Text) { public string Loud(int Times) => Text + Times; } }
        public class Box<T> { public T? At; public U Pick<U>(U T1) => T1; }
        public static class Asks
        {
            public static int Go(int Shape, Func<int, int> Pick) { int Add(int Shape) => Shape + 1; return Add(Shape) + Pick(3) + global::Shape.Made; }
        }
        """;

    [SkippableTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void AVariableThatStartsWithACapital_LeavesTheTypeOfItsNameReachable(bool typeAnnotations) =>
        ModuleGraph.AssertSameAsDotNet(Capitals, typeAnnotations,
            ("a local, beside a nested type of its name", "int Bag = 5; return One.Bag.Held + Bag;"),
            ("a local, beside a static the class inherits", "return new Sack().Local();"),
            ("a parameter, beside a static the class inherits", "return new Sack().Parameter(1);"),
            ("a pattern's", "object o = new Circle(); return o is Shape Shape ? Shape.N + Circle.Made : 0;"),
            ("a switch's", "object o = new Circle(); var n = o switch { Circle Circle when Circle.N > 3 => Circle.N, _ => 0 }; switch (o) { case Shape Shape: n += Shape.N; break; } return n + global::Shape.Made;"),
            ("a parameter of its own type, and a field", "return new Desk().Of(new Shape { N = 1 });"),
            ("one a lambda takes, and one a local function does", "return Asks.Go(2, Shape => Shape * 2);"),
            ("one a lambda captures", "int Item = 2; Func<int> f = () => Item + global::Item.Made; Item = 5; int G() => Item; return f() + G();"),
            ("a loop's", "var s = 0; foreach (var Item in new[] { 1, 2 }) s += Item; for (int Item = 0; Item < 3; Item++) s += Item; foreach (var (Item, Rest) in new[] { (1, 2) }) s += Item + Rest; return s + global::Item.Made;"),
            ("a catch's, and a using's", "var s = 0; try { throw new InvalidOperationException(\"no\"); } catch (Exception Shape) { s += Shape.Message.Length; } using (var Lease = new Lease()) s += Lease.N; return s + global::Shape.Made;"),
            ("one a call declares, and one it writes", "global::Way.Out(out var Way); global::Way.Ref(ref Way); return Way;"),
            ("a query's", "return string.Join(\",\", from Item in new[] { 3, 1, 2 } where Item > 1 orderby Item select Item + global::Item.Made);"),
            ("a primary constructor's", "return new Item(2).Got + new Pair(3, 4).Sum(1);"),
            ("what a Deconstruct answers", "var (A, B) = new Spot(); (int X, int Y) = new Spot(); return new Spot() is (10, var Z) ? A + B + X + Y + Z : 0;"),
            ("a delegate's", "Fold f = (Item, B) => Item - B; return f(9, 4) + new Fold((X, Y) => X + Y)(1, 2);"),
            ("an operator's, and an extension's", "Money m = 3; return (m + 4).N + \"a\".Loud(2);"),
            ("beside a type parameter", "var Box = new Box<int> { At = 3 }; return Box.At + Box.Pick<string>(\"x\");"));

    private const string Lowercase = """
        using System;
        public class item { public int N = 3; public static int Made = 8; }
        public class thing : item { public int Go() { var item = 1; return Made + item; } }
        public record pair(int A, int B);
        public struct cell { public int V; public void Up() => V++; }
        public enum tone { warm, cool }
        public interface ishape { static int Sides => 4; int N { get; } }
        public class square : ishape { public int N => 2; }
        public class box<t> { public t? At; }
        public class outer { public class inner { public static int Made = 5; } }
        public static class kit { public const int K = 2; public static int Twice(int n) => n * 2; public static int More(this int n) => n + 1; }
        public static class held { public static int N = 3; public static void Up() => N++; }
        public abstract class made { public abstract int N { get; } }
        public class kept : made { public override int N => 6; }
        public class fault(string message) : Exception(message);
        """;

    [SkippableTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void ATypeThatStartsInLowerCase_IsToldApartFromAVariableOfItsName(bool typeAnnotations) =>
        ModuleGraph.AssertSameAsDotNet(Lowercase, typeAnnotations,
            ("a class made into a local of its name", "var item = new item(); return item.N + global::item.Made;"),
            ("a base's static", "return new thing().Go();"),
            ("a record tested", "object o = new pair(1, 2); return o is pair pair ? pair.A + pair.B : 0;"),
            ("a struct", "var cell = new cell { V = 5 }; var was = cell; cell.Up(); return cell.V * 10 + was.V;"),
            ("an enum", "var tone = global::tone.cool; return $\"{tone} {(int)tone}\";"),
            ("an interface, and its static", "ishape ishape = new square(); return ishape.N + global::ishape.Sides;"),
            ("a generic class", "var box = new box<int> { At = 3 }; return box.At;"),
            ("a type nested in one", "var outer = 1; return outer + global::outer.inner.Made;"),
            ("a static class", "var kit = 1; return global::kit.Twice(3) + global::kit.K + kit.More();"),
            ("a static class that holds state", "var held = 1; global::held.Up(); var n = global::held.N; global::held.N = 3; return n + held;"),
            ("an abstract class", "made made = new kept(); return made.N;"),
            ("an exception", "try { throw new fault(\"no\"); } catch (fault fault) { return fault.Message; }"));
}
