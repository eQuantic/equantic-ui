using eQuantic.UI.Conformance.Tests.Infrastructure;
using Xunit;

namespace eQuantic.UI.Conformance.Tests;

/// <summary>
/// Conformance for deconstruction: <c>var (a, b) = …</c> over value tuples (array destructuring,
/// holes for discards) and positional records (mapped to the type's Deconstruct element order).
/// </summary>
public class DeconstructionConformanceTests
{
    [SkippableTheory]
    // Tuple deconstruction (arrays).
    [InlineData("var (a, b) = (1, 2); return a + b;")]                       // 3
    [InlineData("var (a, b, c) = (1, 2, 3); return a * 100 + b * 10 + c;")]  // 123
    [InlineData("var (_, y) = (5, 7); return y;")]                           // 7 (discard keeps position)
    [InlineData("var (x, _) = (5, 7); return x;")]                           // 5
    [InlineData("(int a, int b) t = (4, 9); var (x, y) = t; return x * y;")] // 36
    public void TupleDeconstruction_MatchesDotNet(string statements)
    {
        Skip.IfNot(JsExecutor.IsAvailable, "No JS engine available.");
        ConformanceRunner.AssertStatementsSameAsDotNet(statements);
    }

    [SkippableTheory]
    // Positional record deconstruction (objects -> mapped by Deconstruct order).
    [InlineData("var (x, y) = new Point(3, 4); return x + y;")]                  // 7
    [InlineData("var (a, b) = new Point(3, 4); return a * 10 + b;")]             // 34 (names are positional)
    [InlineData("Point p = new Point(8, 9); var (a, b) = p; return a - b;")]     // -1
    [InlineData("var (_, b) = new Point(1, 9); return b;")]                      // 9 (discard)
    [InlineData("var (a, _) = new Point(1, 9); return a;")]                      // 1
    public void RecordDeconstruction_MatchesDotNet(string statements)
    {
        Skip.IfNot(JsExecutor.IsAvailable, "No JS engine available.");
        ConformanceRunner.AssertStatementsSameAsDotNet(statements, "public record Point(int X, int Y);");
    }

    /// <summary>A record deconstructed into variables that already exist: it was array destructuring,
    /// which a record is not, and threw (#486).</summary>
    [SkippableTheory]
    [InlineData("int a, b; (a, b) = new Point(1, 2); return a * 10 + b;")]            // 12
    [InlineData("int a = 0; (a, _) = new Point(5, 6); return a;")]                   // 5
    [InlineData("var xs = new int[2]; (xs[0], xs[1]) = new Point(3, 4); return xs[0] + xs[1];")] // 7
    public void ARecordDeconstructedByAssignment_FillsItsTargets(string statements)
    {
        Skip.IfNot(JsExecutor.IsAvailable, "No JS engine available.");
        ConformanceRunner.AssertStatementsSameAsDotNet(statements, "public record Point(int X, int Y);");
    }

    /// <summary>
    /// A part written through what its target is, and converted to its target's type, as C# writes it
    /// (#542). Destructuring wrote each part straight into its target, so a dictionary's entry, whose
    /// write is a call, was a SyntaxError that cost the module, and an int part stayed a number where
    /// its long target holds a BigInt, which the next long arithmetic refused.
    /// </summary>
    [SkippableTheory]
    [InlineData("var map = new Dictionary<string, int>(); (map[\"a\"], map[\"b\"]) = new Point(1, 2); return map[\"a\"] * 10 + map[\"b\"];")] // 12
    [InlineData("var map = new Dictionary<string, int>(); (map[\"a\"], map[\"b\"]) = (3, 4); return map[\"a\"] * 10 + map[\"b\"];")]          // 34
    [InlineData("var map = new Dictionary<string, int> { [\"a\"] = 9 }; (map[\"a\"], _) = (5, 6); return map[\"a\"] + map.Count;")]          // 6: the indexer replaces
    // A dictionary's receiver and key run before the value, each once and in C#'s order, and an int part
    // is converted in place to the long its entry holds: "manb12:12". A tuple LITERAL converts its
    // elements itself, so the part reaches the entry converted through a record and a tuple variable.
    [InlineData("var log = \"\"; var map = new Dictionary<string, long>(); Func<string, Dictionary<string, long>> m = s => { log += s; return map; }; Func<string, string> k = s => { log += s; return s; }; Func<int, int> v = x => { log += x; return x; }; (m(\"m\")[k(\"a\")], m(\"n\")[k(\"b\")]) = (v(1), v(2)); return log + \":\" + (map[\"a\"] * 10 + map[\"b\"]).ToString();")]
    [InlineData("var log = \"\"; var map = new Dictionary<string, long>(); Func<string, Dictionary<string, long>> m = s => { log += s; return map; }; Func<string, string> k = s => { log += s; return s; }; Func<int, int> v = x => { log += x; return x; }; (m(\"m\")[k(\"a\")], m(\"n\")[k(\"b\")]) = new Point(v(1), v(2)); return log + \":\" + (map[\"a\"] * 10 + map[\"b\"]).ToString();")]
    [InlineData("var log = \"\"; var map = new Dictionary<string, long>(); Func<string, Dictionary<string, long>> m = s => { log += s; return map; }; Func<string, string> k = s => { log += s; return s; }; var pair = (1, 2); (m(\"m\")[k(\"a\")], m(\"n\")[k(\"b\")]) = pair; return log + \":\" + (map[\"a\"] * 10 + map[\"b\"]).ToString();")]
    [InlineData("var h = new Holder(); (h.A, h.B) = new Point(7, 8); return h.A * 10 + h.B;")]                                               // 78: a property's setter
    [InlineData("long total; int n; (total, n) = new Point(1, 2); return (total + 1L).ToString();")]                                                    // "2": an int part into a long (text, as a long result is compared)
    [InlineData("var pair = (3, 4); long t; int m; (t, m) = pair; return (t * 10L + m).ToString();")]                                                   // 34
    [InlineData("var pair = (3, 4); (long t, int m) = pair; return (t + 1L).ToString();")]                                                              // 4: declared, converted
    [InlineData("var total = 0L; foreach ((long a, int b) in new[] { (1, 2), (3, 4) }) total += a * 10 + b; return total.ToString();")] // "46": a loop's parts, converted
    [InlineData("var pair = (3, 4); long t; int m; var all = ((t, m) = pair); return (all.Item1 + 1L).ToString();")]                                   // 4: the value is the targets'
    [InlineData("var made = 0; var pair = (new Feet(3, () => made++), 4); Meters a; int b; var all = ((a, b) = pair); return made + \":\" + a.Value + \":\" + all.Item1.Value + \":\" + object.ReferenceEquals(a, all.Item1);")] // "1:3:3:True": a conversion the app wrote runs once
    public void APart_IsWrittenAndConvertedAsItsTargetTakesIt(string statements)
    {
        Skip.IfNot(JsExecutor.IsAvailable, "No JS engine available.");
        ConformanceRunner.AssertStatementsSameAsDotNet(statements,
            "public record Point(int X, int Y);\npublic record Holder { public int A { get; set; } public int B { get; set; } }\n"
            + "public record Meters(int Value);\n"
            + "public record Feet(int Value, Action OnConvert) { public static implicit operator Meters(Feet f) { f.OnConvert(); return new Meters(f.Value); } }");
    }

    private const string Shapes = """
        public record Point(int X, int Y);
        public record Line(Point From, Point To);
        public readonly struct Temperature
        {
            public double Celsius { get; }
            public Temperature(double celsius) { Celsius = celsius; }
            public void Deconstruct(out double celsius, out double fahrenheit)
            {
                celsius = Celsius;
                fahrenheit = Celsius * 9 / 5 + 32;
            }
        }
        """;

    /// <summary>
    /// Every shape a deconstruction takes goes through one lowering (#486): the declaration, the
    /// assignment, a declaration written as a tuple, a mixed one, and the loop, over a record, a
    /// struct whose own <c>Deconstruct</c> computes a part under a name no member has, a nested
    /// record, and a tuple and a dictionary's pairs as the controls.
    /// </summary>
    [SkippableTheory]
    [InlineData("(var a, var b) = new Point(1, 2); return a * 10 + b;")]                                   // 12
    [InlineData("int b; (var a, b) = new Point(3, 4); return a * 10 + b;")]                                // 34
    [InlineData("var s = 0; foreach (var (a, b) in new[] { new Point(1, 2), new Point(3, 4) }) s += a * 10 + b; return s;")] // 46
    [InlineData("var (c, f) = new Temperature(100); return c + f;")]                                       // 312
    [InlineData("double c, f; (c, f) = new Temperature(0); return c + f;")]                                 // 32
    [InlineData("var s = 0.0; foreach (var (c, f) in new[] { new Temperature(0), new Temperature(100) }) s += f; return s;")] // 244
    [InlineData("var ((x1, y1), (x2, y2)) = new Line(new Point(1, 2), new Point(3, 4)); return x1 + y1 * 10 + x2 * 100 + y2 * 1000;")] // 4321
    [InlineData("int a, b, n; ((a, b), n) = (new Point(5, 6), 7); return a * 100 + b * 10 + n;")]          // 567
    [InlineData("var (from, (_, y)) = new Line(new Point(1, 2), new Point(3, 4)); return from.X * 10 + y;")] // 14
    [InlineData("var (a, b) = (1, 2); return a * 10 + b;")]                                                // 12
    [InlineData("var d = new Dictionary<string, int> { [\"a\"] = 1 }; var s = \"\"; foreach (var (k, v) in d) s += k + v; return s;")] // "a1"
    public void EveryDeconstruction_ReadsARecordOrAStructByItsDeconstruct(string statements)
    {
        Skip.IfNot(JsExecutor.IsAvailable, "No JS engine available.");
        ConformanceRunner.AssertStatementsSameAsDotNet(statements, Shapes);
    }

    /// <summary>
    /// A nested level whose <c>Deconstruct</c> the app wrote is called too, in a declaration, an
    /// assignment and a loop: a pattern cannot call one, and it read the members its outs name,
    /// which a computed part is not. And an assignment's value is the tuple of its parts, as C#
    /// gives it, where the destructuring answered its right-hand side.
    /// </summary>
    [SkippableTheory]
    [InlineData("var ((c, f), n) = (new Temperature(100), 1); return c + f + n;")]                                     // 313
    [InlineData("double c, f; int n; ((c, f), n) = (new Temperature(0), 2); return c + f + n;")]                       // 34
    [InlineData("var s = 0.0; foreach (var ((c, f), n) in new[] { (new Temperature(0), 1), (new Temperature(100), 2) }) s += f * n; return s;")] // 456
    [InlineData("int a, b; var result = ((a, b) = new Point(1, 2)); return result.Item1 * 10 + result.Item2;")]        // 12
    [InlineData("int b; var r = ((_, b) = new Point(5, 6)); return r.Item1 + r.Item2;")]                               // 11
    public void ANestedDeconstructOfTheApps_IsCalled_AndAnAssignmentAnswersItsTuple(string statements)
    {
        Skip.IfNot(JsExecutor.IsAvailable, "No JS engine available.");
        ConformanceRunner.AssertStatementsSameAsDotNet(statements, Shapes);
    }

    private const string Indexed = """
        public record Point(int X, int Y);
        public record Grid { private readonly int[] _c = new int[4]; public int this[int i] { get => _c[i]; set => _c[i] = value; } }
        public record Board { private readonly int[] _c = new int[9]; public int this[int r, int c] { get => _c[r * 3 + c]; set => _c[r * 3 + c] = value; } }
        public record Ring { private readonly int[] _v = { 1, 2, 3 }; public int Count => _v.Length; public int this[int i] { get => _v[i]; set => _v[i] = value; } }
        """;

    /// <summary>
    /// A target that is an entry of an indexer a twin carries is written through its <c>setItem</c>,
    /// its receiver and keys evaluated with the other targets', before the value, as C# evaluates them.
    /// Written as a destructuring target it was <c>grid.item(0) = $t0</c>, which does not parse, and the
    /// module was lost (.NET "2|1").
    /// </summary>
    [SkippableTheory]
    [InlineData("var g = new Grid(); g[0] = 1; g[1] = 2; (g[0], g[1]) = (g[1], g[0]); return g[0] + \"|\" + g[1];")]                                   // "2|1"
    [InlineData("var b = new Board(); b[0, 1] = 5; b[2, 2] = 7; (b[0, 1], b[2, 2]) = (b[2, 2], b[0, 1]); return b[0, 1] + \"|\" + b[2, 2];")]          // "7|5"
    [InlineData("var log = \"\"; var g = new Grid(); Func<string, Grid> at = s => { log += s; return g; }; Func<string, int, int> k = (s, v) => { log += s; return v; }; (at(\"g\")[k(\"a\", 0)], at(\"h\")[k(\"b\", 1)]) = (k(\"x\", 7), k(\"y\", 8)); return log + \"|\" + g[0] + g[1];")] // "gahbxy|78"
    [InlineData("var g = new Grid(); (g[0], g[1]) = new Point(3, 4); var r = ((g[2], g[3]) = new Point(5, 6)); return g[0] + \"|\" + g[1] + \"|\" + g[2] + g[3] + \"|\" + r.Item1;")] // "3|4|56|5"
    [InlineData("var r = new Ring(); (r[^1], r[0]) = (r[0], r[^1]); return r[0] + \"|\" + r[2];")]                                                     // "3|1"
    public void AnIndexersEntry_IsADeconstructionTarget(string statements)
    {
        Skip.IfNot(JsExecutor.IsAvailable, "No JS engine available.");
        ConformanceRunner.AssertStatementsSameAsDotNet(statements, Indexed);
    }

    /// <summary>
    /// A deconstruction evaluates its targets' receivers and indices first, then its value, then
    /// writes, as C# does: destructuring evaluated the value first and each target as it wrote it, so
    /// <c>(xs[i++], xs[i++]) = new Point(i, i)</c> stored [0, 0] where .NET stores [2, 2].
    /// </summary>
    [SkippableTheory]
    [InlineData("var xs = new int[2]; int i = 0; (xs[i++], xs[i++]) = new Point(i, i); return xs[0] + \",\" + xs[1];")]   // "2,2"
    [InlineData("var xs = new int[2]; int i = 0; (xs[i++], xs[i++]) = (i, i); return xs[0] + \",\" + xs[1];")]           // "2,2"
    [InlineData("var rows = new[] { new int[1], new int[1] }; int i = 0; (rows[i++][0], rows[i++][0]) = (i, i); return rows[0][0] + \",\" + rows[1][0];")] // "2,2"
    [InlineData("var xs = new List<int> { 0, 0 }; int i = 0; (xs[i++], xs[i]) = (i, i); return xs[0] + \",\" + xs[1];")] // "1,1"
    [InlineData("var xs = new int[2]; int i = 0; var r = ((xs[i++], xs[i++]) = new Point(i, 5)); return xs[0] + \",\" + xs[1] + \",\" + r.Item2;")] // "2,5,5"
    public void ADeconstructionsTargets_AreEvaluatedBeforeItsValue(string statements)
    {
        Skip.IfNot(JsExecutor.IsAvailable, "No JS engine available.");
        ConformanceRunner.AssertStatementsSameAsDotNet(statements, Shapes);
    }

    private const string Called = """
        public record Point(int X, int Y);
        public record Tall(int X, int Y, int Z) : Point(X, Y)
        {
            public int Sum() { base.Deconstruct(out var x, out var y); Deconstruct(out _, out _, out var z); return x * 100 + y * 10 + z; }
        }
        public record Both(int A, int B) { public void Deconstruct(out int sum) => sum = A + B; }
        public record Pair<T, U>(T First, U Second);
        public record Counted(int Total) { public int Total = Total + 1; }
        public record Loud(int A, List<string> Log) { public int A { get { Log.Add("a"); return 3; } } }
        public record Told(int A, int B, List<string> Log)
        {
            public int A { get { Log.Add("a"); return 1; } }
            public int B { get { Log.Add("b"); return 2; } }
        }
        public record struct Spot(int X);
        public record Holder(Spot At);
        public record Node { public int Value; }
        public struct Cell { public int Value; }
        public record Link(Link? Next, int Value);
        public record Swap(Node First, int Second);
        public record Put(Cell At, int Value);
        public struct Box { public Cell In; public int Size; }
        public record Packed(Box Whole, int Value);
        public record Paired((int A, int B) At, int Value);
        public record struct Turn(int X, int Y) { public int X = X; public int Y = Y; }
        """;

    /// <summary>
    /// A record's own <c>Deconstruct</c> called by name, with its outs written: the compiler writes that method, so the
    /// record's twin carries none and the call named one that is not there, or the record's own overload of the name,
    /// whose outs left the variables with no value (#2561). It assigns every out, each once, and reads every part, a
    /// discarded one too, in the parts' order whatever order names them, as the method does. The places the outs name are
    /// taken in the order they are written, after the record and before any part is read, so an element, a member or the
    /// record itself is the one the call named, whatever another out of it assigns.
    /// </summary>
    [SkippableTheory]
    [InlineData("var pair = new Point(1, 2); pair.Deconstruct(out var a, out var b); return a * 10 + b;")]                 // 12
    [InlineData("int c = 9; new Point(3, 4).Deconstruct(Y: out var y, X: out c); return c * 10 + y;")]                       // 34: named, out of order, into a local
    [InlineData("var made = 0; Func<Point> make = () => { made++; return new Point(5, 6); }; make().Deconstruct(out _, out var y); return made * 10 + y;")] // 16
    [InlineData("new Both(1, 2).Deconstruct(out var a, out var b); return a * 10 + b;")]                                      // 12: beside an overload the app wrote
    [InlineData("new Both(1, 2).Deconstruct(out var sum); return sum;")]                                                     // 3: the overload
    [InlineData("return new Tall(1, 2, 3).Sum();")]                                                                         // 123: bare, and on base
    [InlineData("Point? none = null; int a = 7, b = 8; none?.Deconstruct(out a, out b); return a * 10 + b;")]                // 78
    [InlineData("Point? some = new Point(1, 2); int a = 7, b = 8; some?.Deconstruct(out a, out b); return a * 10 + b;")]     // 12
    [InlineData("var p = new Point(3, 4); var xs = new int[2]; var i = 0; p.Deconstruct(out xs[i++], out xs[i++]); return xs[0] * 100 + xs[1] * 10 + i;")] // 342
    [InlineData("new Pair<long, string>(5L, \"a\").Deconstruct(out var n, out var s); return s + (n + 1L);")]               // "a6"
    [InlineData("new Counted(4).Deconstruct(out var n); return n;")]                                                         // 5: a field in the property's place
    [InlineData("var log = new List<string>(); new Loud(1, log).Deconstruct(out _, out _); return log.Count;")]              // 1
    [InlineData("var log = new List<string>(); new Told(1, 2, log).Deconstruct(Log: out _, B: out var b, A: out var a); return string.Join(\"\", log) + a + b;")] // "ab12"
    [InlineData("int c; new Point(1, 2).Deconstruct(Y: out c, X: out c); return c;")]                                       // 2: the last part is assigned last
    [InlineData("var p = new Point(3, 4); var xs = new int[2]; var i = 0; p.Deconstruct(Y: out xs[i++], X: out xs[i++]); return xs[0] * 100 + xs[1] * 10 + i;")] // 432
    [InlineData("var p = new Point(3, 4); var xs = new int[5]; var i = 0; p.Deconstruct(Y: out xs[i], X: out i); return xs[0] * 100 + xs[3] * 10 + i;")]        // 403: the index another out assigns
    [InlineData("var p = new Point(3, 4); var xs = new int[5]; var i = 0; p.Deconstruct(out i, out xs[i]); return xs[0] * 100 + xs[3] * 10 + i;")]              // 403: written in the record's order
    [InlineData("var made = new List<Node>(); Func<Node> next = () => { made.Add(new Node()); return made[made.Count - 1]; }; new Point(3, 4).Deconstruct(Y: out next().Value, X: out next().Value); return made[0].Value * 10 + made[1].Value;")] // 43: a member of a call's answer
    [InlineData("var p = new Point(3, 4); int[,] grid = { { 0, 0, 0 }, { 0, 0, 0 } }; var i = 0; p.Deconstruct(Y: out grid[i++, 0], X: out grid[i++, 1]); return grid[0, 0] * 100 + grid[1, 1] * 10 + i;")] // 432: two dimensions
    [InlineData("var xs = new int[2]; Func<Point> make = () => { xs = new[] { 7, 7, 7 }; return new Point(3, 4); }; make().Deconstruct(out xs[^1], out xs[^3]); return xs[0] * 100 + xs[1] * 10 + xs[2];")] // 473: counted from the end, after the record
    [InlineData("Link? at = new Link(new Link(null, 2), 1); at.Deconstruct(out at, out var value); return value * 10 + at!.Value;")]                               // 12: into the variable the record is read from
    [InlineData("var node = new Node(); var first = node; new Swap(new Node(), 5).Deconstruct(out node, out node.Value); return first.Value * 10 + node.Value;")] // 50: a member of the object the variable held
    [InlineData("var cell = new Cell(); new Put(new Cell { Value = 1 }, 5).Deconstruct(out cell, out cell.Value); return cell.Value;")]                          // 5: a field of a struct is its variable's
    [InlineData("var pairs = new (int A, int B)[2]; var i = 0; new Point(3, 4).Deconstruct(Y: out pairs[i++].B, X: out pairs[i++].A); return pairs[0].B * 100 + pairs[1].A * 10 + i;")] // 432: a tuple's, in an array
    [InlineData("var h = new Holder(new Spot(1)); h.Deconstruct(out var s); s.X = 9; return h.At.X * 10 + s.X;")]           // 19: a copy of the struct it holds
    [InlineData("var said = 0; Action<Point> take = p => { p.Deconstruct(out var a, out var b); said += a * 10 + b; }; take(new Point(1, 2)); take(new Point(3, 4)); return said;")] // 46
    public void ARecordsOwnDeconstruct_CalledByName_AssignsEveryOut(string statements)
    {
        Skip.IfNot(JsExecutor.IsAvailable, "No JS engine available.");
        ConformanceRunner.AssertStatementsSameAsDotNet(statements, Called);
    }

    /// <summary>
    /// A part written into a member of a struct or of a tuple changes the variable the out names and no other name that
    /// holds the value, as an assignment to it does: the browser shares such a value until it is written (#560), and the
    /// call wrote the shared one (#2561). The record it reads is one of those names, where an earlier out of the call
    /// handed over a value the record holds.
    /// </summary>
    [SkippableTheory]
    [InlineData("var old = new Turn(1, 2); var next = old; new Point(3, 4).Deconstruct(out next.X, out next.Y); return old.X * 1000 + old.Y * 100 + next.X * 10 + next.Y;")] // 1234
    [InlineData("var old = (A: 1, B: 2); var next = old; new Point(3, 4).Deconstruct(Y: out next.A, X: out next.B); return old.A * 1000 + old.B * 100 + next.A * 10 + next.B;")] // 1243: a tuple's
    [InlineData("var old = new Box { In = new Cell { Value = 1 } }; var next = old; new Point(3, 4).Deconstruct(out next.In.Value, out next.Size); return old.In.Value * 1000 + old.Size * 100 + next.In.Value * 10 + next.Size;")] // 1034: a value inside a value
    [InlineData("var cells = new Cell[1]; var old = cells[0]; new Point(3, 4).Deconstruct(out cells[0].Value, out _); return old.Value * 10 + cells[0].Value;")] // 3: an array's element
    [InlineData("var put = new Put(new Cell { Value = 1 }, 5); Cell cell; put.Deconstruct(out cell, out cell.Value); return put.At.Value * 10 + cell.Value;")] // 15: the record's own value, handed over first
    [InlineData("var put = new Put(new Cell { Value = 1 }, 5); put.Deconstruct(out Cell cell, out cell.Value); return put.At.Value * 10 + cell.Value;")] // 15: into a variable the call declares
    [InlineData("var kept = new Cell { Value = 1 }; Point Make(out Cell c) { c = kept; return new Point(3, 4); } Make(out Cell cell).Deconstruct(out cell.Value, out _); return kept.Value * 10 + cell.Value;")] // 13: one its receiver declares
    [InlineData("var put = new Put(new Cell { Value = 1 }, 5); var cells = new Cell[1]; put.Deconstruct(out cells[0], out cells[0].Value); return put.At.Value * 10 + cells[0].Value;")] // 15
    [InlineData("var put = new Paired((1, 2), 5); var at = (A: 0, B: 0); put.Deconstruct(out at, out at.B); return put.At.B * 100 + at.A * 10 + at.B;")] // 215: a tuple's
    [InlineData("var put = new Packed(new Box { In = new Cell { Value = 1 } }, 5); var box = new Box(); put.Deconstruct(out box, out box.In.Value); return put.Whole.In.Value * 10 + box.In.Value;")] // 15: a value inside the one handed over
    [InlineData("var turn = new Turn(1, 2); var old = turn; turn.Deconstruct(Y: out turn.X, X: out turn.Y); return old.X * 1000 + old.Y * 100 + turn.X * 10 + turn.Y;")] // 1211: into the record struct it reads
    [InlineData("Point? pair = new Point(3, 4); var old = new Turn(1, 2); var next = old; pair?.Deconstruct(out next.X, out next.Y); return old.X * 1000 + old.Y * 100 + next.X * 10 + next.Y;")] // 1234
    [InlineData("var put = new Put(new Cell { Value = 1 }, 5); var cells = new Cell[1]; put.Deconstruct(out cells[^1], out cells[^1].Value); return put.At.Value * 10 + cells[0].Value;")] // 15: counted from the end
    [InlineData("var cells = new[] { new Cell { Value = 1 } }; var old = cells[0]; new Point(3, 4).Deconstruct(out cells[^1].Value, out _); return old.Value * 10 + cells[0].Value;")] // 13
    [InlineData("var cells = new[] { new Cell { Value = 1 }, new Cell { Value = 2 } }; var old = cells[1]; var i = 0; new Point(3, 4).Deconstruct(out cells[++i].Value, out _); return old.Value * 100 + cells[1].Value * 10 + i;")] // 231: an index that steps
    public void APartWrittenIntoAMemberOfAValue_ChangesNoOtherNameThatHoldsIt(string statements)
    {
        Skip.IfNot(JsExecutor.IsAvailable, "No JS engine available.");
        ConformanceRunner.AssertStatementsSameAsDotNet(statements, Called);
    }

    /// <summary>
    /// A deconstruction's target inside a struct or a tuple is a piece of the VARIABLE that holds the value, as it stands
    /// when the target is written (#2653). The value was taken before the assignment, so after an earlier target replaced
    /// it <c>(cell, cell.Value) = (put.At, 5)</c> wrote the one <c>cell</c> no longer held, and a tuple's wrote the one it
    /// was given, which another name holds. The copy a write takes was taken before the values were read, so
    /// <c>(a.X, b) = (5, a)</c> gave <c>b</c> the copy that is written next.
    /// </summary>
    [SkippableTheory]
    [InlineData("var put = new Put(new Cell { Value = 1 }, 5); var cell = new Cell(); (cell, cell.Value) = (put.At, 5); return put.At.Value * 10 + cell.Value;")] // 15
    [InlineData("var put = new Put(new Cell { Value = 1 }, 5); var cell = new Cell(); (cell, cell.Value) = put; return put.At.Value * 10 + cell.Value;")] // 15: from a record
    [InlineData("var hand = new Hand(new Cell { Value = 1 }, 5); var cell = new Cell(); (cell, cell.Value) = hand; return hand.At.Value * 10 + cell.Value;")] // 15: through the app's own Deconstruct
    [InlineData("var other = (A: 1, B: 2); var t = (A: 0, B: 0); (t, t.A) = (other, 5); return other.A * 100 + t.A * 10 + t.B;")] // 152: a tuple's
    [InlineData("var put = new Put(new Cell { Value = 1 }, 5); var cells = new Cell[1]; (cells[0], cells[0].Value) = (put.At, 5); return put.At.Value * 10 + cells[0].Value;")] // 15: an array's element
    [InlineData("var put = new Put(new Cell { Value = 1 }, 5); var cells = new Cell[1]; (cells[^1], cells[^1].Value) = (put.At, 5); return put.At.Value * 10 + cells[0].Value;")] // 15: counted from the end
    [InlineData("var put = new Put(new Cell { Value = 1 }, 5); var cell = new Cell(); int n; ((cell, cell.Value), n) = ((put.At, 5), 7); return put.At.Value * 100 + cell.Value * 10 + n;")] // 157: a nested tuple of targets
    [InlineData("var put = new Put(new Cell { Value = 1 }, 5); var hold = new Shelf(); (hold.At, hold.At.Value) = (put.At, 5); return put.At.Value * 10 + hold.At.Value;")] // 15: a class's field
    [InlineData("var whole = new Box { In = new Cell { Value = 1 }, Size = 3 }; var box = new Box(); (box, box.In.Value) = (whole, 5); return whole.In.Value * 100 + box.In.Value * 10 + box.Size;")] // 153: a value inside the one replaced
    [InlineData("var whole = new Box { In = new Cell { Value = 1 } }; var box = new Box(); (box.In.Value, box, box.In.Value) = (7, whole, 5); return whole.In.Value * 10 + box.In.Value;")] // 15: written before it too
    [InlineData("var kept = new Cell { Value = 1 }; var box = new Box(); (box.In.Value, box.In, box.In.Value) = (7, kept, 5); return kept.Value * 10 + box.In.Value;")] // 15
    [InlineData("var other = new Gauge { Level = 1 }; var g = new Gauge(); (g, g.Level) = (other, 5); return other.Level * 10 + g.Level;")] // 15: a struct's property
    [InlineData("var a = new Turn(1, 2); var b = new Turn(3, 4); (a.X, b) = (5, a); return b.X * 10 + a.X;")] // 15: the value read before the write
    [InlineData("var a = new Turn(1, 2); var b = new Turn(3, 4); (a, b.X) = (b, 5); return a.X * 10 + b.X;")] // 35
    [InlineData("var old = new Cell { Value = 1 }; var cell = old; int n; (cell.Value, n) = (5, 7); return old.Value * 100 + cell.Value * 10 + n;")] // 157: another name that held it
    [InlineData("var t = (A: 1, B: 2); (t.A, t.B) = (t.B, t.A); return t.A * 10 + t.B;")] // 21
    [InlineData("var cell = new Cell(); int n; ((cell.Value), n) = (5, 1); return cell.Value * 10 + n;")] // 51: in parentheses
    [InlineData("var cells = new Cell[2]; var i = 0; (i, cells[i].Value) = (1, 5); return cells[0].Value * 100 + cells[1].Value * 10 + i;")] // 501: its index read before the assignment
    [InlineData("var said = \"\"; int Say(string word, int answer) { said += word; return answer; } var cells = new Cell[2]; (cells[Say(\"a\", 1)].Value, cells[Say(\"b\", 0)].Value) = (Say(\"c\", 5), Say(\"d\", 6)); return said + cells[1].Value + cells[0].Value;")] // "abcd56"
    [InlineData("var put = new Put(new Cell { Value = 1 }, 5); var cell = new Cell(); var both = ((cell, cell.Value) = (put.At, 5)); return both.Item1.Value * 100 + both.Item2 * 10 + cell.Value;")] // 155: the value of the assignment
    [InlineData("var put = new Put(new Cell { Value = 1 }, 5); var cells = new Cell[2]; var i = 0; int At(int by) { i += by; return i; } (cells[At(1)], cells[At(0)].Value) = (put.At, 5); return put.At.Value * 100 + cells[1].Value * 10 + i;")] // 151: an index a call answers
    [InlineData("var put = new Put(new Cell { Value = 1 }, 5); var shelf = new Shelf(); Shelf Reach() => shelf; (Reach().At, Reach().At.Value) = (put.At, 5); return put.At.Value * 10 + shelf.At.Value;")] // 15: a field of what a call answers
    [InlineData("var cells = new[] { new Cell { Value = 1 } }; var old = cells[0]; int n; (cells[^1].Value, n) = (5, 7); return old.Value * 100 + cells[0].Value * 10 + n;")] // 157: another name that held the element
    [InlineData("var put = new Put(new Cell { Value = 1 }, 5); void Set(ref Cell c) { (c, c.Value) = (put.At, 5); } var cell = new Cell(); Set(ref cell); return put.At.Value * 10 + cell.Value;")] // 15: a ref parameter, handed back
    [InlineData("var put = new Put(new Cell { Value = 1 }, 5); void Set(out Cell c) { (c, c.Value) = (put.At, 5); } Set(out var cell); return put.At.Value * 10 + cell.Value;")] // 15: an out one
    [InlineData("var low = new Low(); return low.Fill();")] // 3485: a base's field, by its members and whole
    [InlineData("var g = new Cell[1, 2]; var p = new Cell { Value = 1 }; (g[0, 0], g[0, 0].Value) = (p, 5); return g[0, 0].Value * 100 + g[0, 1].Value * 10 + p.Value;")] // 501: an element of a rectangular array
    public void ATargetInsideAValue_IsWrittenWhereItsVariableStands(string statements)
    {
        Skip.IfNot(JsExecutor.IsAvailable, "No JS engine available.");
        ConformanceRunner.AssertStatementsSameAsDotNet(statements, Called + """

            public record Shelf { public Cell At; }
            public struct Gauge { public int Level { get; set; } }
            public record Hand
            {
                public Cell At;
                private int _value;
                public Hand(Cell at, int value) { At = at; _value = value; }
                public void Deconstruct(out Cell at, out int v) { at = At; v = _value; }
            }
            public record Rack { protected Turn At; protected Cell Held; }
            public record Low : Rack
            {
                public int Fill()
                {
                    var kept = new Cell { Value = 8 };
                    (base.At.X, base.At.Y) = (3, 4);
                    (base.Held, base.Held.Value) = (kept, 5);
                    return base.At.X * 1000 + At.Y * 100 + kept.Value * 10 + base.Held.Value;
                }
            }
            """);
    }

    /// <summary>
    /// A constructor's ref parameter is handed back by nothing, since its caller receives the object it made, so what a
    /// deconstruction in it writes goes into the caller's own value (#2653). Given a copy, as a method's is, the parameter
    /// took the write alone and the caller read what its variable held before.
    /// </summary>
    [SkippableTheory]
    [InlineData("var cell = new Cell(); new Filler(ref cell); return cell.Value;")] // 5: a member of it
    [InlineData("var put = new Put(new Cell { Value = 1 }, 5); var cell = new Cell(); new Taker(ref cell, put); return put.At.Value * 10 + cell.Value;")] // 15: whole, then a member of what it took
    [InlineData("var put = new Put(new Cell { Value = 1 }, 5); var cell = new Cell(); new Opener(ref cell, put); return put.At.Value * 10 + cell.Value;")] // 15: by a record's own Deconstruct
    [InlineData("var whole = new Box { In = new Cell { Value = 1 }, Size = 3 }; var box = new Box(); new Nester(ref box, whole); return whole.In.Value * 100 + box.In.Value * 10 + box.Size;")] // 153: a value inside it, written on both sides of the whole
    [InlineData("var kept = new Cell { Value = 1 }; var box = new Box(); new Inner(ref box, kept); return kept.Value * 10 + box.In.Value;")] // 15
    [InlineData("var turn = new Turn(1, 2); new Whole(ref turn, new Turn(3, 4)); return turn.X * 10 + turn.Y;")] // 34: whole alone, beside a plain local
    [InlineData("var pair = (A: 1, B: 2); var other = (A: 3, B: 4); new Together(ref pair, other); return other.A * 100 + pair.A * 10 + pair.B;")] // 354: a tuple
    [InlineData("var cell = new Cell(); new Wrapped(ref cell); return cell.Value;")] // 5: in parentheses
    [InlineData("var put = new Put(new Cell { Value = 1 }, 5); var cell = new Cell(); new WrappedOut(ref cell, put); return put.At.Value * 10 + cell.Value;")] // 15
    [InlineData("var a = new Cell { Value = 1 }; var b = new Cell { Value = 2 }; new Traded(ref a, ref b); return a.Value * 10 + b.Value;")] // 21: two of them, each given the other's
    [InlineData("var cell = new Cell { Value = 1 }; return new ReadLast(ref cell).Kept.Value * 10 + cell.Value;")] // 15: what the value reads is what it held before
    [InlineData("var cell = new Cell { Value = 1 }; return new ReadFirst(ref cell).Kept.Value * 10 + cell.Value;")] // 15
    [InlineData("var cell = new Cell { Value = 1 }; return new Held(ref cell).Kept.Value * 10 + cell.Value;")] // 15: held by a variable ahead of the write
    [InlineData("var cell = new Cell(); new HandedOn(ref cell); return cell.Value;")] // 5: handed on to a method, which hands it back
    [InlineData("var put = new Put(new Cell { Value = 1 }, 5); var cell = new Cell(); new TakenOn(ref cell, put); return put.At.Value * 10 + cell.Value;")] // 15
    public void AConstructorsRefParameter_IsWrittenIntoTheCallersValue(string statements)
    {
        Skip.IfNot(JsExecutor.IsAvailable, "No JS engine available.");
        ConformanceRunner.AssertStatementsSameAsDotNet(statements, Called + """

            public record Filler { public Filler(ref Cell c) { int n; (c.Value, n) = (5, 1); } }
            public record Taker { public Taker(ref Cell c, Put put) { (c, c.Value) = (put.At, 5); } }
            public record Opener { public Opener(ref Cell c, Put put) { put.Deconstruct(out c, out c.Value); } }
            public record Nester { public Nester(ref Box b, Box whole) { (b.In.Value, b, b.In.Value) = (7, whole, 5); } }
            public record Inner { public Inner(ref Box b, Cell kept) { (b.In, b.In.Value) = (kept, 5); } }
            public record Whole { public Whole(ref Turn t, Turn next) { int n; (t, n) = (next, 1); } }
            public record Together { public Together(ref (int A, int B) p, (int A, int B) next) { (p, p.A) = (next, 5); } }
            public record Wrapped { public Wrapped(ref Cell c) { int n; ((c).Value, n) = (5, 1); } }
            public record WrappedOut { public WrappedOut(ref Cell c, Put put) { put.Deconstruct(out (c), out (c).Value); } }
            public record Traded { public Traded(ref Cell a, ref Cell b) { (a, b) = (b, a); } }
            public record ReadLast { public Cell Kept; public ReadLast(ref Cell c) { (c.Value, Kept) = (5, c); } }
            public record ReadFirst { public Cell Kept; public ReadFirst(ref Cell c) { (Kept, c.Value) = (c, 5); } }
            public record Held { public Cell Kept; public Held(ref Cell c) { int n; var held = c; (c.Value, n) = (5, 1); Kept = held; } }
            public record HandedOn { public HandedOn(ref Cell c) { Set(ref c); } static void Set(ref Cell x) { int n; (x.Value, n) = (5, 1); } }
            public record TakenOn { public TakenOn(ref Cell c, Put put) { Take(ref c, put); } static void Take(ref Cell x, Put put) { (x, x.Value) = (put.At, 5); } }
            """);
    }

    /// <summary>The same of the receiver of an extension over <c>ref</c>, which is no argument of the call and so comes back
    /// with none of them.</summary>
    [SkippableTheory]
    [InlineData("cell.Take(put); return put.At.Value * 10 + cell.Value;")] // 15
    [InlineData("cell.Open(put); return put.At.Value * 10 + cell.Value;")] // 15: by a record's own Deconstruct
    [InlineData("cell.Fill(); return cell.Value;")]                        // 6: a member of it
    [InlineData("cell.Kept(put); return put.At.Value * 10 + cell.Value;")] // 15: an extension block's
    [InlineData("cell.On(put); return put.At.Value * 10 + cell.Value;")]   // 15: handed on to a method, which hands it back
    public void TheReceiverOfAnExtensionOverRef_IsWrittenIntoTheCallersValue(string statements)
    {
        Skip.IfNot(JsExecutor.IsAvailable, "No JS engine available.");
        ModuleGraph.AssertSameAsDotNet("""
            public struct Cell { public int Value; }
            public record Put(Cell At, int Value);
            public static class Cells
            {
                public static void Take(this ref Cell c, Put put) { (c, c.Value) = (put.At, 5); }
                public static void Open(this ref Cell c, Put put) { put.Deconstruct(out c, out c.Value); }
                public static void Fill(this ref Cell c) { int n; (c.Value, n) = (6, 1); }
                public static void On(this ref Cell c, Put put) => Into(ref c, put);
                private static void Into(ref Cell x, Put put) { (x, x.Value) = (put.At, 5); }
                extension(ref Cell c) { public void Kept(Put put) { (c, c.Value) = (put.At, 5); } }
            }
            """, typeAnnotations: false,
            ("it", "var put = new Put(new Cell { Value = 1 }, 5); var cell = new Cell(); " + statements));
    }

    /// <summary>
    /// A struct's own value is a target too, and an out: written <c>[this, n] = [other, 1]</c>, no module of the page loaded.
    /// It takes the state of what it is given, and a member written next changes nothing of that value.
    /// </summary>
    [SkippableTheory]
    [InlineData("var box = new Room(); box.Whole(other); return box.Said;")]    // 13
    [InlineData("var box = new Room(); box.Then(other); return box.Said;")]     // 53: a value inside it, written on both sides
    [InlineData("var box = new Room(); box.Handed(other); return box.Said;")]   // 13: by a method's out
    [InlineData("var box = new Room(); box.Opened(new Kept(other, 9)); return box.Said;")] // 19: by a record's own Deconstruct
    public void AStructsOwnValue_IsATarget(string statements)
    {
        Skip.IfNot(JsExecutor.IsAvailable, "No JS engine available.");
        ConformanceRunner.AssertStatementsSameAsDotNet(
            $"var other = new Room {{ In = new Cell {{ Value = 1 }}, Size = 3 }}; int Run() {{ {statements} }} return Run() * 100 + other.Said;", """
            public struct Cell { public int Value; }
            public record Kept(Room At, int Size);
            public struct Room
            {
                public Cell In; public int Size;
                public int Said => In.Value * 10 + Size;
                public void Whole(Room other) { int n; (this, n) = (other, 1); }
                public void Then(Room other) { (In.Value, (this), In.Value) = (7, other, 5); }
                public void Handed(Room other) => Give(other, out this);
                public void Opened(Kept kept) => kept.Deconstruct(out this, out Size);
                private static void Give(Room other, out Room taken) => taken = other;
            }
            """);
    }

    /// <summary>The same call over the SDK's own records, whose method the build reads from metadata: it was written
    /// <c>token.deconstruct()</c>, with its outs dropped and nothing said (#2561).</summary>
    [SkippableTheory]
    [InlineData("var token = new ColorToken(Color.FromRgb(1, 2, 3), Color.FromRgb(4, 5, 6)); token.Deconstruct(out var light, out var dark); return light.G * 10 + dark.B;")] // 26
    [InlineData("Color.FromRgba(1, 2, 3, 4).Deconstruct(out var r, out var g, out var b, out var a); return r * 1000 + g * 100 + b * 10 + a;")]                              // 1234: a value the browser holds as data
    public void ARecordOfTheVocabulary_CalledByName_AssignsEveryOut(string statements)
    {
        Skip.IfNot(JsExecutor.IsAvailable, "No JS engine available.");
        ConformanceRunner.AssertVocabularyStatementsSameAsDotNet(statements);
    }

    /// <summary>
    /// A method of the SDK's that hands values back through its outs, called from an app: its twin is emitted with the
    /// runtime and answers the object every such method answers, and the app's module read none of it. So
    /// <c>TryParse</c> was that object, which is always true, and what it found was never assigned (#2561).
    /// </summary>
    [SkippableTheory]
    [InlineData("var found = SheetReference.TryParse(\"B2\", 10, 10, out var range); return found + \" \" + range.Anchor.Row + \",\" + range.Anchor.Col;")]
    [InlineData("return SheetReference.TryParse(\"??\", 10, 10, out _) ? \"named\" : \"not\";")]
    [InlineData("var next = CodeDocument.Empty.Replace(default, \"ab\", out var caret); return next.LineCount + \":\" + caret.Line + \",\" + caret.Column;")]
    public void AMethodOfTheSdkWithOuts_CalledFromAnApp_HandsThemBack(string statements)
    {
        Skip.IfNot(JsExecutor.IsAvailable, "No JS engine available.");
        ConformanceRunner.AssertVocabularyStatementsSameAsDotNet(statements,
            prelude: "using eQuantic.UI.Primitives;\nusing eQuantic.UI.Code;\nusing eQuantic.UI.Sheet;");
    }
}
