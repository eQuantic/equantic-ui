using eQuantic.UI.Conformance.Tests.Infrastructure;
using Xunit;

namespace eQuantic.UI.Conformance.Tests;

/// <summary>
/// A pattern that runs a member which writes the value it asks, a getter or a <c>Deconstruct</c>, leaves every value it
/// reaches as it was, since .NET keeps each one in a temporary of the operation's, and writes the local or the parameter
/// that a test names, which the C# compiler tests where it is (#2963).
/// </summary>
public class StructPatternConformanceTests
{
    private const string Source = """
        using System;
        using System.Collections.Generic;
        public struct Cell : ICounted
        {
            public int Value;
            public readonly bool Look() => this is { Next: 2 };
            public bool LookApart() => this is (3, 4);
            public readonly int LookChoose() => this switch { (3, 4) => 1, _ => 2 };
            public int LookSwitch() { switch (this) { case (3, 4): return Value; default: return 9; } }
            public int Next { get { Value++; return Value; } }
            public int Again { get { Value++; return Value; } }
            public Cell Grown() { Value += 10; return new Cell { Value = Value }; }
            public void Deconstruct(out int value, out int next) { Value += 2; value = Value; next = Value + 1; }
        }
        public struct Kept { public int Value { get; set; } public int Next { get { Value++; return Value; } } }
        public struct Pair { public Cell Left; public Cell Right; public void Deconstruct(out Cell left, out Cell right) { left = Left; right = Right; } }
        public class Holder { public Cell Own; public Cell Kept { get; set; } public Kept Prop; public Cell? Maybe; }
        public class Made { public Cell One = new Cell { Value = 1 }; public int Reads; public Cell Get { get { Reads++; return One; } } }
        public class Node { public Node? Up; public Cell Own; }
        public record Row(Cell At, int N);
        public struct Watch { public Cell Cell; public readonly string Seen() { var f = this is { Cell: { Next: 2, Value: 2 } }; return $"{Cell.Value} {f}"; } }
        public interface ICounted { int Next { get; } }
        public static class Asks { extension(Cell cell) { public string Asked() { var found = cell is (3, 4); return $"{cell.Value} {found}"; } } }
        public class Purse(Cell cell)
        {
            public string Test() { var found = cell is (3, 4); return $"{cell.Value} {found}"; }
            public string Choose() { var found = cell switch { (3, 4) => 1, _ => 0 }; return $"{cell.Value} {found}"; }
        }
        public struct Pocket(Cell cell) { public string Test() { var found = cell is (3, 4); return $"{cell.Value} {found}"; } }
        public class Filled(Cell cell) { public int Seen = cell is (3, 4) ? cell.Value : 0; public int Now() => cell.Value; }
        public class Spent(Cell cell) { public int Seen = cell is (3, 4) ? cell.Value : 0; public int Chosen = cell switch { (5, 6) => cell.Value, _ => 0 }; }
        public struct SpentValue(Cell cell) { public int Seen = cell is (3, 4) ? cell.Value : 0; }
        public class Told(int seen) { public int Seen = seen; }
        public class Handed(Cell cell) : Told(cell is (3, 4) ? cell.Value : 0);
        public record Slip(Cell Cell) { public int Seen = Cell is (3, 4) ? Cell.Value : 0; }
        """;
    [SkippableTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void APattern_WritesOnlyTheVariableItTests(bool typeAnnotations) =>
        ModuleGraph.AssertSameAsDotNet(Source, typeAnnotations,
            ("two getters of a local", "var c = new Cell { Value = 1 }; var f = c is { Next: 2, Again: 3 }; return $\"{c.Value} {f}\";"),
            ("two getters of a local, each asked for the first", "var c = new Cell { Value = 1 }; var f = c is { Next: 2, Again: 2 }; return $\"{c.Value} {f}\";"),
            ("a getter of a local, then its field", "var c = new Cell { Value = 1 }; var f = c is { Next: 2, Value: 2 }; return $\"{c.Value} {f}\";"),
            ("a getter of a local, then its field as it was", "var c = new Cell { Value = 1 }; var f = c is { Next: 2, Value: 1 }; return $\"{c.Value} {f}\";"),
            ("a local bound after a getter", "var c = new Cell { Value = 1 }; return c is { Next: 2 } d ? $\"{c.Value} {d.Value}\" : \"no\";"),
            ("a Deconstruct of a local", "var c = new Cell { Value = 1 }; var f = c is (3, 4); return $\"{c.Value} {f}\";"),
            ("a local bound after its Deconstruct", "var c = new Cell { Value = 1 }; return c is (3, 4) d ? $\"{c.Value} {d.Value}\" : \"no\";"),
            ("a Deconstruct of a local, then a getter", "var c = new Cell { Value = 1 }; var f = c is (3, 4) { Next: 4 }; return $\"{c.Value} {f}\";"),
            ("a Deconstruct of a field", "var h = new Holder { Own = new Cell { Value = 1 } }; var f = h.Own is (3, 4); return $\"{h.Own.Value} {f}\";"),
            ("a Deconstruct of an element", "var a = new[] { new Cell { Value = 1 } }; var f = a[0] is (3, 4); return $\"{a[0].Value} {f}\";"),
            ("a Deconstruct of a field a pattern reaches", "var h = new Holder { Own = new Cell { Value = 1 } }; var f = h is { Own: (3, 4) }; return $\"{h.Own.Value} {f}\";"),
            ("a getter a switch reads of a local", "var c = new Cell { Value = 1 }; var n = c switch { { Next: 5 } => 1, { Next: 2 } => 2, _ => 3 }; return $\"{c.Value} {n}\";"),
            ("a Deconstruct a switch calls of a local", "var c = new Cell { Value = 1 }; var n = c switch { (9, _) => 1, (3, 4) => 2, _ => 3 }; return $\"{c.Value} {n}\";"),
            ("a Deconstruct a switch statement calls", "var c = new Cell { Value = 1 }; var n = 0; switch (c) { case (9, _): n = 1; break; case (3, 4): n = 2; break; } return $\"{c.Value} {n}\";"),
            ("an arm that reads the local", "var c = new Cell { Value = 1 }; return c switch { { Next: 2 } => c.Value, _ => 0 };"),
            ("a guard that reads the local", "var c = new Cell { Value = 1 }; var n = c switch { { Next: 2 } when c.Value == 1 => 1, { Next: 2 } => 2, _ => 3 }; return $\"{c.Value} {n}\";"),
            ("two getters of a field a pattern reaches", "var h = new Holder { Own = new Cell { Value = 1 } }; var f = h is { Own: { Next: 2, Again: 3 } }; return $\"{h.Own.Value} {f}\";"),
            ("two getters by a path", "var h = new Holder { Own = new Cell { Value = 1 } }; var f = h is { Own.Next: 2, Own.Again: 3 }; return $\"{h.Own.Value} {f}\";"),
            ("two getters by a path, each asked for the first", "var h = new Holder { Own = new Cell { Value = 1 } }; var f = h is { Own.Next: 2, Own.Again: 2 }; return $\"{h.Own.Value} {f}\";"),
            ("a getter in each alternative", "var h = new Holder { Own = new Cell { Value = 1 } }; var f = h is { Own: { Next: 5 } or { Again: 3 } }; return $\"{h.Own.Value} {f}\";"),
            ("a value bound inside a pattern", "var h = new Holder { Own = new Cell { Value = 1 } }; return h is { Own: { Next: 2 } d } ? $\"{h.Own.Value} {d.Value}\" : \"no\";"),
            ("a value bound inside a pattern, written later", "var h = new Holder { Own = new Cell { Value = 1 } }; if (h is { Own: { Next: 2 } d }) { d.Value = 9; return $\"{h.Own.Value} {d.Value}\"; } return \"no\";"),
            ("two getters of what a property holds", "var h = new Holder { Kept = new Cell { Value = 1 } }; var f = h is { Kept: { Next: 2, Again: 3 } }; return $\"{h.Kept.Value} {f}\";"),
            ("two getters of what a getter answers", "var m = new Made(); var f = m is { Get: { Next: 2, Again: 3 } }; return $\"{m.One.Value} {m.Reads} {f}\";"),
            ("two getters of a part of a record", "var r = new Row(new Cell { Value = 1 }, 3); var f = r is ({ Next: 2, Again: 3 }, 3); return $\"{r.At.Value} {f}\";"),
            ("two getters of a part of a tuple", "var c = new Cell { Value = 1 }; var t = (c, 2); var f = t is ({ Next: 2, Again: 3 }, 2); return $\"{c.Value} {t.c.Value} {f}\";"),
            ("a getter and a Deconstruct of elements", "var a = new[] { new Cell { Value = 1 }, new Cell { Value = 4 } }; var f = a is [{ Next: 2, Again: 3 }, (6, 7)]; return $\"{a[0].Value} {a[1].Value} {f}\";"),
            ("two getters of what a nullable holds", "var h = new Holder { Maybe = new Cell { Value = 1 } }; var f = h is { Maybe: { Next: 2, Again: 3 } }; return $\"{h.Maybe!.Value.Value} {f}\";"),
            ("two getters of a nullable local", "Cell? c = new Cell { Value = 1 }; var f = c is { Next: 2, Again: 3 }; return $\"{c!.Value.Value} {f}\";"),
            ("a Deconstruct of a nullable local", "Cell? c = new Cell { Value = 1 }; var f = c is (3, 4); return $\"{c!.Value.Value} {f}\";"),
            ("a getter of a part a Deconstruct answers", "var p = new Pair { Left = new Cell { Value = 1 } }; var f = p is ({ Next: 2 }, _); return $\"{p.Left.Value} {f}\";"),
            ("a Deconstruct of a value a value holds", "var p = new Pair { Left = new Cell { Value = 1 } }; var q = p; var f = q is { Left: (3, 4) }; return $\"{p.Left.Value} {q.Left.Value} {f}\";"),
            ("two getters of a boxed value", "object o = new Cell { Value = 1 }; var f = o is Cell { Next: 2, Again: 3 }; return $\"{((Cell)o).Value} {f}\";"),
            ("a Deconstruct of a boxed value", "object o = new Cell { Value = 1 }; var f = o is Cell(3, 4); return $\"{((Cell)o).Value} {f}\";"),
            ("a getter that writes a property", "var h = new Holder { Prop = new Kept { Value = 1 } }; var f = h is { Prop: { Next: 2, Value: 2 } }; return $\"{h.Prop.Value} {f}\";"),
            ("a getter at the end of a path", "var n = new Node { Up = new Node { Own = new Cell { Value = 1 } } }; var f = n is { Up.Own.Next: 2 }; return $\"{n.Up!.Own.Value} {f}\";"),
            ("a value bound by a negated pattern", "var h = new Holder { Own = new Cell { Value = 1 } }; if (h is not { Own: { Next: 2 } d }) return \"no\"; return $\"{h.Own.Value} {d.Value}\";"),
            ("getters of a field two arms reach", "var h = new Holder { Own = new Cell { Value = 1 } }; var n = h switch { { Own: { Next: 5 } } => 1, { Own: { Next: 2, Again: 3 } } => 2, _ => 3 }; return $\"{h.Own.Value} {n}\";"),
            ("getters of a field two sections reach", "var h = new Holder { Own = new Cell { Value = 1 } }; var n = 0; switch (h) { case { Own: { Next: 5 } }: n = 1; break; case { Own: { Next: 2, Again: 3 } }: n = 2; break; } return $\"{h.Own.Value} {n}\";"),
            ("a Deconstruct of a parameter", "int F(Cell c) { var f = c is (3, 4); return c.Value; } var o = new Cell { Value = 1 }; return F(o) * 10 + o.Value;"),
            ("a Deconstruct of a ref parameter", "int F(ref Cell c) { var f = c is (3, 4); return c.Value; } var o = new Cell { Value = 1 }; return F(ref o) * 10 + o.Value;"),
            ("a local bound before a getter", "var c = new Cell { Value = 1 }; return c is var d and { Next: 2 } ? $\"{c.Value} {d.Value}\" : \"no\";"),
            ("a Deconstruct of a local a lambda writes", "var c = new Cell { Value = 1 }; Action a = () => c.Value++; var f = c is (3, 4); return $\"{c.Value} {f}\";"),
            ("an arm that reads the local its Deconstruct wrote", "var c = new Cell { Value = 1 }; return c switch { (3, 4) => c.Value, _ => 0 };"),
            ("a guard that reads the local its Deconstruct wrote", "var c = new Cell { Value = 1 }; var n = c switch { (3, 4) when c.Value == 3 => 1, _ => 2 }; return $\"{c.Value} {n}\";"),
            ("an arm that writes the local", "var c = new Cell { Value = 1 }; var n = c switch { (3, 4) => c.Value = 9, _ => 2 }; return $\"{c.Value} {n}\";"),
            ("another name of the local", "var c = new Cell { Value = 1 }; var o = c; var f = c is (3, 4); return $\"{c.Value} {o.Value} {f}\";"),
            ("a Deconstruct of a foreach variable", "var n = 0; foreach (var c in new[] { new Cell { Value = 1 }, new Cell { Value = 1 } }) { if (c is (3, 4)) n = n * 10 + c.Value; } return n;"),
            ("a foreach variable, and the array it came from", "var all = new[] { new Cell { Value = 1 } }; foreach (var c in all) { if (c is (3, 4)) { } } return all[0].Value;"),
            ("a pattern in a write of the local", "var c = new Cell { Value = 1 }; c.Value += c is (3, 4) ? 10 : 20; return c.Value;"),
            ("a local bound, then written", "var c = new Cell { Value = 1 }; if (c is { Next: 2 } d) { d.Value = 9; return $\"{c.Value} {d.Value}\"; } return \"no\";"),
            ("two patterns of what a nullable holds", "var h = new Holder { Maybe = new Cell { Value = 1 } }; var f = h is { Maybe: { Next: 2 } and { Value: 2 } }; return $\"{h.Maybe!.Value.Value} {f}\";"),
            ("a nullable that holds none", "var h = new Holder(); var f = h is { Maybe: { Next: 2 } }; return f;"),
            ("an object of another type", "object o = \"text\"; return o is Cell { Next: 2 };"),
            ("three patterns of a boxed value", "object o = new Cell { Value = 1 }; var f = o is Cell and { Next: 2 } and { Value: 2 }; return $\"{((Cell)o).Value} {f}\";"),
            ("arms that read one copy", "var h = new Holder { Own = new Cell { Value = 1 } }; var n = h switch { { Own: { Next: 5 } } => 1, { Own: { Value: 2 } } => 2, { Own: { Value: 1 } } => 3, _ => 4 }; return $\"{h.Own.Value} {n}\";"),
            ("a value made in the test", "var m = new Made { One = new Cell { Value = 4 } } is { Get: { Next: 5, Value: 5 } }; return m;"),
            ("elements at both ends", "var a = new[] { new Cell { Value = 1 }, new Cell(), new Cell { Value = 4 } }; var f = a is [{ Next: 2 }, .., { Next: 5, Value: 5 }]; return $\"{a[0].Value} {a[2].Value} {f}\";"),
            ("a pattern in a readonly member", "return new Watch { Cell = new Cell { Value = 1 } }.Seen();"),
            ("a guard that writes the local", "var c = new Cell { Value = 1 }; var n = c switch { (3, 4) when (c.Value = 5) == 5 => 1, _ => 2 }; return $\"{c.Value} {n}\";"),
            ("a parameter the instance holds", "var c = new Cell { Value = 1 }; return new Purse(c).Test() + \" \" + c.Value;"),
            ("a parameter the instance holds, chosen by", "var c = new Cell { Value = 1 }; return new Purse(c).Choose() + \" \" + c.Value;"),
            ("a parameter a struct holds", "var c = new Cell { Value = 1 }; return new Pocket(c).Test() + \" \" + c.Value;"),
            ("a parameter the instance holds, in an initializer", "var c = new Cell { Value = 1 }; var f = new Filled(c); return f.Seen + \" \" + f.Now() + \" \" + c.Value;"),
            ("a parameter only the initializers read", "var c = new Cell { Value = 1 }; var s = new Spent(c); return s.Seen + \" \" + s.Chosen + \" \" + c.Value;"),
            ("a struct's parameter only an initializer reads", "var c = new Cell { Value = 1 }; return new SpentValue(c).Seen + \" \" + c.Value;"),
            ("a parameter a base's argument tests", "var c = new Cell { Value = 1 }; return new Handed(c).Seen + \" \" + c.Value;"),
            ("a record's parameter, and the property it starts", "var c = new Cell { Value = 1 }; var s = new Slip(c); return s.Seen + \" \" + s.Cell.Value + \" \" + c.Value;"),
            ("the receiver of an extension block", "var c = new Cell { Value = 1 }; return c.Asked() + \" \" + c.Value;"),
            ("a value tested by its own member", "var c = new Cell { Value = 1 }; var f = c.Look(); return $\"{c.Value} {f} {c.Look()}\";"),
            ("a value tested by its own member, by its Deconstruct", "var c = new Cell { Value = 1 }; var f = c.LookApart(); return $\"{c.Value} {f}\";"),
            ("a value its own member chooses by", "var c = new Cell { Value = 1 }; var n = c.LookChoose(); return $\"{c.Value} {n}\";"),
            ("a value its own member switches on", "var c = new Cell { Value = 1 }; var n = c.LookSwitch(); return $\"{c.Value} {n}\";"),
            ("the second arm's Deconstruct", "var c = new Cell { Value = 1 }; var other = c; var n = c switch { { Value: 9 } => 1, (3, 4) => 2, _ => 3 }; return $\"{other.Value} {c.Value} {n}\";"),
            ("the second section's Deconstruct", "var c = new Cell { Value = 1 }; var other = c; var n = 0; switch (c) { case { Value: 9 }: n = 1; break; case (3, 4): n = 2; break; } return $\"{other.Value} {c.Value} {n}\";"),
            ("a guard that is always true", "var c = new Cell { Value = 1 }; var n = c switch { (3, 4) when true => 1, _ => 2 }; return $\"{c.Value} {n}\";"),
            ("a part of a tuple, bound after a getter", "var t = (new Cell { Value = 1 }, 1); return t is ({ Next: 2 } d, 1) ? $\"{t.Item1.Value} {d.Value}\" : \"no\";"),
            ("a local matched as its interface", "var c = new Cell { Value = 1 }; var f = c is ICounted { Next: 2 }; return $\"{c.Value} {f}\";"),
            ("a field matched as its interface", "var h = new Holder { Own = new Cell { Value = 1 } }; var f = h is { Own: ICounted { Next: 2 } }; return $\"{h.Own.Value} {f}\";"),
            ("a local bound as its interface", "var c = new Cell { Value = 1 }; var n = c is ICounted i ? i.Next + i.Next : 0; return $\"{c.Value} {n}\";"),
            ("a local bound as an object", "var c = new Cell { Value = 1 }; var n = c is object o ? ((ICounted)o).Next : 0; return $\"{c.Value} {n}\";"),
            ("a nullable matched as its interface", "Cell? c = new Cell { Value = 1 }; var f = c is ICounted { Next: 2 }; return $\"{c.Value.Value} {f}\";"),
            ("two arms over one box", "var c = new Cell { Value = 1 }; var n = c switch { ICounted { Next: 5 } => 1, ICounted { Next: 2 } => 2, _ => 3 }; return $\"{c.Value} {n}\";"),
            ("a local's own getter, then its box's", "var c = new Cell { Value = 1 }; var f = c is { Next: 2 } and ICounted { Next: 3 }; return $\"{c.Value} {f}\";"),
            ("a box's getter, then what it holds", "var c = new Cell { Value = 1 }; var f = c is ICounted { Next: 2 } and Cell { Value: 1 }; return $\"{c.Value} {f}\";"),
            ("the first element bound after its getter", "var a = new[] { new Cell { Value = 1 }, new Cell() }; return a is [{ Next: 2 } one, ..] ? $\"{a[0].Value} {one.Value}\" : \"no\";"),
            ("the last element bound after its getter", "var a = new[] { new Cell(), new Cell { Value = 1 } }; return a is [.., { Next: 2 } one] ? $\"{a[1].Value} {one.Value}\" : \"no\";"),
            ("what a method answers that writes a field", "var h = new Holder { Own = new Cell { Value = 1 } }; var other = h.Own; var f = h.Own.Grown() is (13, 14); return $\"{other.Value} {h.Own.Value} {f}\";"),
            ("what a method answers that writes a local", "var c = new Cell { Value = 1 }; var other = c; var f = c.Grown() is { Next: 12 }; return $\"{other.Value} {c.Value} {f}\";"),
            ("what a method answers that writes an element, by a step", "var a = new[] { new Cell { Value = 1 } }; var other = a[0]; var i = 0; var f = a[i++].Grown() is (13, 14); return $\"{other.Value} {a[0].Value} {i} {f}\";"),
            ("what a method answers that writes the variable of a loop", "var a = new[] { new Cell { Value = 1 } }; var n = 0; foreach (var c in a) if (c.Grown() is (13, 14)) n = c.Value; return $\"{a[0].Value} {n}\";"),
            ("what a method answers that writes a local, switched on", "var c = new Cell { Value = 1 }; var other = c; var n = 0; switch (c.Grown()) { case (13, 14): n = 1; break; } return $\"{other.Value} {c.Value} {n}\";"),
            ("a whole value given to a value's member", "var p = new Pair { Left = new Cell { Value = 1 } }; var other = p; var f = (p.Left = new Cell { Value = 5 }) is (7, 8); return $\"{other.Left.Value} {p.Left.Value} {f}\";"),
            ("a whole value given to an element's member, by a step", "var a = new[] { new Pair { Left = new Cell { Value = 1 } } }; var other = a[0]; var i = 0; var f = (a[i++].Left = new Cell { Value = 5 }) is (7, 8); return $\"{other.Left.Value} {a[0].Left.Value} {i} {f}\";"));
}
