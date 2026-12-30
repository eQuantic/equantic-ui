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
        public class _held { public static int Made = 4; }
        public class _Kept { public static int Made = 9; }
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
            ("an exception", "try { throw new fault(\"no\"); } catch (fault fault) { return fault.Message; }"),
            ("beside a local function a variable renames", "var n = 0; { var item = 1; n += item; } n += Item(); { n += item.Made; } return n; int Item() => 100;"),
            ("beside one of a name written with an underscore", "return _held() + global::_held.Made; int _held() => 100;"),
            ("beside a parameter nothing reads", "Func<int, int> f = Kept => _Kept.Made; return f(1);"));

    private const string Parameters = """
        using System;
        using System.Collections.Generic;
        using System.Linq;
        using System.Threading.Tasks;
        using eQuantic.UI.Primitives;
        using eQuantic.UI.Components;
        public class Item { public static int Made = 7; }
        public class Size { public static int Made = 9; }
        public class Card : StatelessComponent
        {
            private readonly string _title;
            private readonly int _size;
            public Card(string Title, int Size = 2, params int[] Item) { _title = Title + Item.Length; _size = Size + global::Item.Made; }
            public string Says() => _title + "|" + _size;
            public override VisualNode Build(ComponentContext context) => new Text(Says(), TypeRole.BodyM);
        }
        public class Tag(string Title, int Size = 2) : StatelessComponent
        {
            public string Says() => Title + Size + global::Size.Made;
            public override VisualNode Build(ComponentContext context) => new Text(Says(), TypeRole.BodyM);
        }
        public class Plain
        {
            public string Text;
            public Plain(string Title, int Size = 2) { Text = Title + Size + global::Size.Made; }
            public Plain() : this("s", 4) { }
        }
        public interface ISum { int Go(int Item) => Item + global::Item.Made; }
        public class Sums : ISum { }
        public class Grid { private readonly int[] _cells = { 1, 2, 3 }; public int this[int Item] { get => _cells[Item] + global::Item.Made; set => _cells[Item] = value; } }
        public static class Asks
        {
            public static int Optional(int Item, int Size = 3) => Item * 10 + Size + global::Item.Made;
            public static int Listed(params int[] Item) => Item.Sum() + global::Item.Made;
            public static IEnumerable<int> Up(int Item) { yield return Item; yield return global::Item.Made; }
            public static int Extended(this int Item) => Item + global::Item.Made;
            public static bool Try(int n, out int Item, out int Size) { Item = n; Size = n + 1; return n > 0; }
        }
        """;

    [SkippableTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void AParameterThatStartsWithACapital_ReachesItsBody(bool typeAnnotations) =>
        ModuleGraph.AssertSameAsDotNet(Parameters, typeAnnotations,
            ("a component's constructor", "return new Card(\"a\").Says() + new Card(\"b\", Size: 5).Says() + new Card(\"c\", 1, 2, 3).Says();"),
            ("a component's primary constructor", "return new Tag(\"a\").Says() + new Tag(Size: 4, Title: \"b\").Says();"),
            ("a constructor another chains to", "return new Plain().Text + new Plain(Size: 3, Title: \"x\").Text;"),
            ("optional ones, and named ones", "return Asks.Optional(1) + Asks.Optional(Size: 1, Item: 2) * 1000;"),
            ("a params", "return Asks.Listed(1, 2) + Asks.Listed();"),
            ("an iterator's", "return string.Join(\",\", Asks.Up(3));"),
            ("an extension's receiver", "return 3.Extended();"),
            ("two outs", "return Asks.Try(2, out var Item, out int Size) ? Item * 10 + Size : 0;"),
            ("a default member's", "return ((ISum)new Sums()).Go(2);"),
            ("an indexer's", "var g = new Grid(); g[1] = 5; g[0] += 1; return g[1] * 100 + g[0];"),
            ("a lambda's, with a default", "var f = (int Item, int Size = 4) => Item + Size; return f(1) + f(1, 2);"),
            ("one a loop's closures hold", "var all = new List<Func<int>>(); for (var Item = 0; Item < 2; Item++) { var Size = Item; all.Add(() => Size * 10 + global::Size.Made); } return all[0]() + all[1]();"),
            ("locals written by each operator", "var Item = 1; Item += 2; Item++; Item <<= 1; int? Size = null; Size ??= 4; (Item, Size) = (Size.Value, Item); return Item * 100 + Size.Value;"),
            ("locals a tuple and an object are named after", "var Item = 1; var Size = 2; var t = (Item, Size); var o = new { Item, Size }; return t.Item + t.Size * 10 + o.Item * 100 + o.Size * 1000;"),
            ("a static local function's", "static int Go(int Item) => Item <= 0 ? global::Item.Made : Go(Item - 1); return Go(3);"),
            ("constants", "const int Item = 4; const string Size = \"s\"; return Item + Size + global::Item.Made;"),
            ("one the sections of a switch share", "var Item = 3; switch (Item) { case 1: var Size = 1; return Size; case 3: Size = 8; return Size + Item; } return 0;"),
            ("one with an accent, and one behind an underscore", "var _Item = 3; var I = 2; var É = 4; return _Item + I + É;"));
}
