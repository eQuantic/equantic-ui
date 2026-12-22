using eQuantic.UI.Conformance.Tests.Infrastructure;
using Xunit;

namespace eQuantic.UI.Conformance.Tests;

/// <summary>
/// A value that starts as its type's default, on both sides (#380): the elements of a sized array,
/// a <c>default</c> literal and a <c>default(T)</c>. Both were decided by the type's SPELLING, so an
/// element or a value whose twin is not a plain number started wrong: a long as 0 where every long
/// is a BigInt, a decimal as 0 with none of its methods, a char and a struct as null, an enum as
/// null or undefined, and a type written as anything but its keyword fell through to null. The
/// default is now the one the semantic model gives the type, the same a field of it starts with.
/// </summary>
public class DefaultValueConformanceTests
{
    private const string Prelude = """
        public struct Point { public int X; public int Y; }
        public record struct Pair(int A, int B);
        public enum Level { Low = 1, High = 2 }
        public struct Gauge { public int Level { get; set; } = 5; public int Count; public Gauge() { } }
        public struct Tally { public int N; public Tally() { N = 3; } }
        public struct Line { public Point From; public Point To; }
        public struct Two<T> { public T First; public T Second; }
        """;

    [SkippableTheory]
    // ---- a sized array starts as its element type's default ----
    [InlineData("var a = new decimal[2]; return (a[0] + 1m).ToString();")]                  // "1"
    [InlineData("var a = new long[2]; return (a[0] + 1L).ToString();")]                     // "1"
    [InlineData("var a = new ulong[1]; return (a[0] + 1UL).ToString();")]                   // "1"
    [InlineData("var a = new System.Int64[2]; return (a[1] + 1L).ToString();")]             // "1"
    [InlineData("var a = new char[1]; return (int)a[0];")]                                  // 0
    [InlineData("var a = new DayOfWeek[1]; return a[0].ToString();")]                       // "Sunday"
    [InlineData("var a = new DateTime[1]; return a[0].Year;")]                              // 1
    [InlineData("var a = new Int32[2]; return a[0] + 1;")]                                  // 1
    [InlineData("var a = new int[2]; return a[0] + a[1];")]                                 // 0
    [InlineData("var a = new float[1]; return (double)(a[0] + 0.5f);")]                     // 0.5
    [InlineData("var a = new bool[1]; return a[0] ? \"t\" : \"f\";")]                       // "f"
    [InlineData("var a = new string[1]; return a[0] == null;")]                             // true
    [InlineData("var a = new int?[1]; return a[0].HasValue;")]                              // false
    [InlineData("var a = new double?[2]; return a[1] == null;")]                            // true
    [InlineData("var a = new int[2][]; return a[0] == null;")]                              // true
    [InlineData("int n = 0; var a = new int[++n + 1]; return n + \"|\" + a.Length;")]       // "1|2"
    // The time and identity structs the runtime twins start as their MinValue, Zero or Empty.
    [InlineData("var a = new TimeSpan[1]; return a[0].TotalSeconds;")]                       // 0
    [InlineData("var a = new DateOnly[1]; return a[0].Year;")]                               // 1
    [InlineData("var a = new TimeOnly[1]; return a[0].Hour;")]                               // 0
    [InlineData("var a = new DateTimeOffset[1]; return a[0].Year;")]                         // 1
    [InlineData("var a = new Guid[1]; return a[0] == Guid.Empty;")]                          // true
    public void ASizedArray_StartsAsItsElementTypesDefault(string statements)
    {
        Skip.IfNot(JsExecutor.IsAvailable, "No JS engine available.");
        ConformanceRunner.AssertStatementsSameAsDotNet(statements);
    }

    [SkippableTheory]
    // A struct element is a zero instance of its own: `fill` shares ONE object across every slot,
    // and a write through one element showed through all of them.
    [InlineData("var a = new Point[2]; return a[0].X + a[1].Y;")]                           // 0
    [InlineData("var a = new Point[2]; a[0].X = 5; return a[1].X;")]                        // 0
    [InlineData("var a = new Point[3]; a[1].Y = 7; return a[0].Y + \"|\" + a[1].Y + \"|\" + a[2].Y;")] // "0|7|0"
    [InlineData("var a = new Pair[2]; return a[0].A + a[1].B;")]                            // 0
    // An enum with no member at zero still defaults to zero, which is none of its members. (Reading
    // that zero back as a number is the enum's own gap: a value no member names has no twin, #404.)
    [InlineData("var a = new Level[1]; return a[0] == default(Level);")]                    // true
    [InlineData("var a = new Level[1]; return a[0] == Level.Low;")]                         // false
    [InlineData("Point p = default; return p.X + p.Y;")]                                    // 0
    // A struct whose construction gives a member more than its zero: `new` runs the initializer
    // or the constructor's body, and `default`, an array slot and OrDefault run neither.
    [InlineData("return new Gauge().Level;")]                                               // 5
    [InlineData("return default(Gauge).Level;")]                                            // 0
    [InlineData("Gauge g = default; return g.Level + g.Count;")]                            // 0
    [InlineData("var a = new Gauge[2]; return a[0].Level + a[1].Level;")]                   // 0
    [InlineData("var a = new Gauge[2]; a[0].Level = 4; return a[1].Level;")]                // 0
    [InlineData("return new List<Gauge>().FirstOrDefault().Level;")]                        // 0
    [InlineData("return default(Tally).N;")]                                                // 0
    public void AStructOrAnEnum_StartsAsItsZero(string statements)
    {
        Skip.IfNot(JsExecutor.IsAvailable, "No JS engine available.");
        ConformanceRunner.AssertStatementsSameAsDotNet(statements, Prelude);
    }

    /// <summary>
    /// A variable of a struct or of a tuple declared with no value, which C# lets be filled a member at a time: it was
    /// written null, and the first of those writes copies the value it finds, so it threw (#2652). The same for an out
    /// parameter inside its method, which held nothing.
    /// </summary>
    [SkippableTheory]
    [InlineData("Point p; p.X = 3; p.Y = 4; return p.X * 10 + p.Y;")]                       // 34
    [InlineData("(int A, int B) t; t.A = 1; t.B = 2; return t.A * 10 + t.B;")]              // 12
    [InlineData("(int A, string B) t; t.A = 1; t.B = \"x\"; return t.A + t.B;")]            // "1x"
    [InlineData("Line l; l.To.X = 1; l.To.Y = 2; return l.To.X * 10 + l.To.Y;")]            // 12: a struct inside a struct
    [InlineData("(Point At, int N) t; t.At.X = 1; t.N = 2; return t.At.X * 10 + t.N;")]     // 12: a struct inside a tuple
    [InlineData("Two<int> g; g.First = 5; return g.First;")]                                // 5: a generic struct
    [InlineData("Two<string> g; g.Second = \"b\"; return g.Second;")]                       // "b"
    [InlineData("Point a, b; a.X = 1; b.X = 2; return a.X * 10 + b.X;")]                    // 12: two in one statement
    [InlineData("var said = \"\"; foreach (var first in new[] { true, false }) { Point p; if (first) p.X = 1; else p = new Point { X = 2 }; said += p.X; } return said;")] // "12": on each branch
    [InlineData("var kept = new List<Point>(); for (var i = 0; i < 2; i++) { Point p; p.X = i; p.Y = 0; kept.Add(p); } return kept[0].X * 10 + kept[1].X;")] // 1: one of its own each time round
    [InlineData("for (Point p; ; ) { p.X = 4; return p.X; }")]                              // 4: in a loop's head
    [InlineData("switch (1) { case 1: Point p; p.X = 5; return p.X; default: return 0; }")] // 5
    [InlineData("Point p; p = new Point { X = 4 }; return p.X;")]                           // 4: assigned whole
    [InlineData("Point p; int.TryParse(\"7\", out p.X); return p.X;")]                      // 7: by an out
    [InlineData("Point p; (p.X, p.Y) = (3, 4); return p.X * 10 + p.Y;")]                    // 34: by a deconstruction
    [InlineData("void Make(out Point p) { p.X = 3; p.Y = 4; } Make(out var made); return made.X * 10 + made.Y;")] // 34: an out parameter
    [InlineData("void Make(out (int A, int B) t) { t.A = 1; t.B = 2; } Make(out var made); return made.A * 10 + made.B;")] // 12
    [InlineData("var kept = new Point { X = 1 }; void Make(out Point p) { p = kept; p.X = 5; } Make(out var made); return kept.X * 10 + made.X;")] // 15: and keeps its own copy of what it was assigned
    public void AValueDeclaredWithNoValue_IsFilledAMemberAtATime(string statements)
    {
        Skip.IfNot(JsExecutor.IsAvailable, "No JS engine available.");
        ConformanceRunner.AssertStatementsSameAsDotNet(statements, Prelude);
    }

    /// <summary>The same in a module, where a local and an out parameter are declared by their types in TypeScript.</summary>
    [SkippableTheory]
    [InlineData(false)]
    [InlineData(true)]
    public void AValueDeclaredWithNoValue_InAModule_IsFilledAMemberAtATime(bool typeAnnotations)
    {
        Skip.IfNot(JsExecutor.IsAvailable, "No JS engine available.");
        ModuleGraph.AssertSameAsDotNet(Prelude + """

            public static class Maker
            {
                public static void Point(int x, out Point made) { made.X = x; made.Y = 1; }
                public static void Both(out (int A, string B) made) { made.A = 1; made.B = "b"; }
                public static int Sum() { Line line; line.From.X = 1; (int A, string B) t; t.A = 2; t.B = "c"; return line.From.X * 10 + t.A + t.B.Length; }
            }
            """, typeAnnotations,
            [
                ("an out parameter", "Maker.Point(3, out var p); return p.X * 10 + p.Y;"),
                ("a tuple's", "Maker.Both(out var t); return t.A + t.B;"),
                ("two locals", "return Maker.Sum();"),
            ]);
    }

    [SkippableTheory]
    // ---- a default literal and a default(T) are the type's default ----
    [InlineData("int x = default; return x + 1;")]                                          // 1
    [InlineData("long x = default; return (x + 1L).ToString();")]                           // "1"
    [InlineData("decimal m = default; return (m + 1.5m).ToString();")]                      // "1.5"
    [InlineData("char c = default; return (int)c;")]                                        // 0
    [InlineData("bool b = default; return b ? 1 : 0;")]                                     // 0
    [InlineData("string s = default; return s == null;")]                                   // true
    [InlineData("int? x = default; return x.HasValue;")]                                    // false
    [InlineData("DateTime d = default; return d.Year;")]                                    // 1
    [InlineData("DayOfWeek d = default; return d.ToString();")]                             // "Sunday"
    [InlineData("return (default(long) + 1L).ToString();")]                                 // "1"
    [InlineData("return (default(decimal) + 1.5m).ToString();")]                            // "1.5"
    [InlineData("return (int)default(char);")]                                              // 0
    [InlineData("return default(int?) == null;")]                                           // true
    [InlineData("return default(DayOfWeek).ToString();")]                                   // "Sunday"
    [InlineData("return default(System.Int64).ToString();")]                                // "0"
    [InlineData("int F(int x = default) => x; return F();")]                                // 0
    [InlineData("long F(long x = default) => x + 1L; return F().ToString();")]              // "1"
    [InlineData("int Pick(bool first) => first ? 1 : default; return Pick(false);")]        // 0
    [InlineData("TimeSpan t = default; return t.TotalSeconds;")]                             // 0
    // A tuple is an array on this side, and its zero is an array of its elements' zeros.
    [InlineData("var t = default((int, string)); return t.Item1 + \"|\" + (t.Item2 == null);")] // "0|True"
    [InlineData("var a = new (int, long)[1]; return (a[0].Item2 + 1L).ToString();")]        // "1"
    // Each slot holds its own tuple: a write through one does not show through another.
    [InlineData("var a = new (int, long)[2]; a[0].Item1 = 5; return a[1].Item1;")]          // 0
    [InlineData("Guid g = default; return g == Guid.Empty;")]                                // true
    // Every site that asks a type for its default answers the same: LINQ's OrDefault too.
    [InlineData("return new List<DateTime>().FirstOrDefault().Year;")]                       // 1
    [InlineData("return (new List<long>().LastOrDefault() + 1L).ToString();")]              // "1"
    // DateTimeOffset.MinValue is default(DateTimeOffset), and its twin had no MinValue to call.
    [InlineData("return DateTimeOffset.MinValue.Year + \"|\" + DateTimeOffset.MaxValue.Year;")] // "1|9999"
    public void ADefault_IsTheTypesDefault(string statements)
    {
        Skip.IfNot(JsExecutor.IsAvailable, "No JS engine available.");
        ConformanceRunner.AssertStatementsSameAsDotNet(statements);
    }
}
