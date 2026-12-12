using eQuantic.UI.Conformance.Tests.Infrastructure;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Conformance.Tests;

/// <summary>
/// Conformance for advanced switch-expression patterns: nested <c>var</c> bindings (property and
/// positional subpatterns), list patterns (empty / fixed-length / leading + trailing around a slice),
/// and relational + <c>and</c> binding. Each evaluates to a primitive, compared against real .NET.
/// </summary>
public class PatternConformanceTests
{
    [SkippableTheory]
    // Relational + `and` binding.
    [InlineData("5 switch { > 0 and var n => n, _ => -1 }", "")]                          // -> 5
    [InlineData("-3 switch { < 0 and var n => -n, _ => 0 }", "")]                          // -> 3
    // List patterns over int[].
    [InlineData("(new int[]{}) switch { [] => -1, _ => 0 }", "")]                          // -> -1
    [InlineData("(new int[]{7,8,9}) switch { [] => -1, [var a, ..] => a, }", "")]          // head bind -> 7
    [InlineData("(new int[]{7,8,9}) switch { [.., var z] => z, _ => -1 }", "")]            // tail bind -> 9
    [InlineData("(new int[]{4,5}) switch { [var a, var b] => a + b, _ => -1 }", "")]       // fixed length -> 9
    [InlineData("(new int[]{1,2,3,4}) switch { [var a, .., var z] => a + z, _ => -1 }", "")] // -> 5
    [InlineData("(new int[]{1,2}) switch { [var a, var b, var c] => 1, _ => 0 }", "")]     // wrong length -> 0
    // Tuple positional binding (tuples are arrays in JS, so index access is correct).
    [InlineData("(3, 4) switch { (var a, var b) => a * b, }", "")]                         // -> 12
    public void Patterns_MatchDotNet(string expression, string prelude)
    {
        Skip.IfNot(JsExecutor.IsAvailable, "No JS engine available.");
        ConformanceRunner.AssertSameAsDotNet(expression, prelude);
    }

    private const string RecordPrelude = "record Pt(int X, int Y);";

    /// <summary>Property pattern with a nested <c>var</c> binding over a record (object) — access is by
    /// member name, so it conforms.</summary>
    [SkippableTheory]
    [InlineData("(new Pt(0, 7)) switch { { X: 0, Y: var y } => y, _ => -1 }")]             // -> 7
    [InlineData("(new Pt(2, 9)) switch { { X: 0, Y: var y } => y, { X: var x } => x, _ => -1 }")] // -> 2
    // Positional pattern over a RECORD must read by Deconstruct member (`.x`/`.y`), not by index — a
    // record is a plain object at runtime, so `$s[0]` would be undefined.
    [InlineData("(new Pt(0, 7)) switch { (0, var y) => y, _ => -1 }")]                     // -> 7
    [InlineData("(new Pt(3, 4)) switch { (var a, var b) => a + b, _ => -1 }")]             // -> 7
    public void PropertyPatterns_MatchDotNet(string expression)
    {
        Skip.IfNot(JsExecutor.IsAvailable, "No JS engine available.");
        ConformanceRunner.AssertSameAsDotNet(expression, RecordPrelude);
    }

    private const string NestedPrelude = "record Pt(int X, int Y); record Bag(List<int> Items, Pt? Corner);";

    /// <summary>
    /// An EXTENDED property pattern, <c>{ Items.Count: &gt; 1 }</c>, is <c>{ Items: { Count: &gt; 1 } }</c>:
    /// each member on the path is named as it would be alone, and a null on the way answers false, as
    /// C#'s does. The whole path was lower-cased as one name, so the code diff's
    /// <c>{ Changes.Count: &gt; 0 }</c> read <c>changes.Count</c>, undefined, and its step to the next
    /// change did nothing; and a null member on the path threw.
    /// </summary>
    [SkippableTheory]
    [InlineData("(new Bag(new List<int> { 1, 2 }, null)) switch { { Items.Count: > 1 } => 1, _ => 0 }")]                // -> 1
    [InlineData("(new Bag(new List<int> { 1 }, null)) switch { { Corner.X: 0 } => 1, _ => 0 }")]                       // -> 0: a null on the path
    [InlineData("(new Bag(new List<int>(), new Pt(0, 5))) switch { { Corner.X: 0, Corner.Y: var y } => y, _ => -1 }")] // -> 5
    [InlineData("new Bag(new List<int> { 3 }, null) is { Items.Count: 1, Corner: null }")]                            // -> true
    public void ExtendedPropertyPatterns_MatchDotNet(string expression)
    {
        Skip.IfNot(JsExecutor.IsAvailable, "No JS engine available.");
        ConformanceRunner.AssertSameAsDotNet(expression, NestedPrelude);
    }

    /// <summary>
    /// A type with nothing bound (C# 9's type pattern) tests the type, as a declaration pattern does:
    /// it had no case, so `o is int or long`, `int => …` and `case int:` were all `false` (#482). A
    /// long is a BigInt here, and was asked whether it was a number.
    /// </summary>
    [SkippableTheory]
    [InlineData("object o = 5L; return o is int or long;")]                                                  // true
    [InlineData("object o = 5; return o switch { int => \"int\", string => \"text\", _ => \"other\" };")]     // "int"
    [InlineData("object o = \"x\"; return o switch { int => \"int\", string => \"text\", _ => \"other\" };")] // "text"
    [InlineData("object o = 5; switch (o) { case long: return \"long\"; case int: return \"int\"; default: return \"other\"; }")] // "int"
    [InlineData("object o = 2.5; return o is int;")]                                                         // false
    [InlineData("object o = 2.5; return o is double;")]                                                      // true
    [InlineData("object o = 1.5m; return o is int or decimal;")]                                             // true
    [InlineData("object o = 1.5m; return o is double;")]                                                     // false
    [InlineData("object o = 7L; return o is System.Int64;")]                                                 // true
    public void ABareTypePattern_TestsTheType(string statements)
    {
        Skip.IfNot(JsExecutor.IsAvailable, "No JS engine available.");
        ConformanceRunner.AssertStatementsSameAsDotNet(statements);
    }

    // Records, because the harness emits only a prelude's records as classes of the browser's side.
    private const string ShapesPrelude =
        "abstract record Shape; sealed record Circle : Shape; sealed record Square : Shape; sealed record Nothing : Shape;\n"
        + "record Tag(string Name);";

    /// <summary>
    /// A bare type name as a case label of a switch STATEMENT (<c>case Circle:</c>) parses as a constant label and
    /// BINDS as a type pattern, as it does in a switch expression and after <c>is</c>: it lowered to
    /// <c>$s === Circle</c>, the class compared with the value, never true, with no diagnostic (#2222). It tests the
    /// type, beside a constant label and a default, alone or with its sibling in one section, and with a guard.
    /// </summary>
    [SkippableTheory]
    [InlineData("object o = new Circle(); switch (o) { case 5: return \"five\"; case Circle: return \"circle\"; default: return \"other\"; }")]
    [InlineData("object o = new Square(); switch (o) { case 5: return \"five\"; case Circle: return \"circle\"; default: return \"other\"; }")]
    [InlineData("object o = 5; switch (o) { case 5: return \"five\"; case Circle: return \"circle\"; default: return \"other\"; }")]
    [InlineData("object o = 6; switch (o) { case 5: return \"five\"; case Circle: return \"circle\"; default: return \"other\"; }")]
    [InlineData("Shape o = new Square(); switch (o) { case Circle: return 1; case Square: return 2; default: return 3; }")]
    [InlineData("Shape o = new Nothing(); switch (o) { case Circle: return 1; case Square: return 2; default: return 3; }")]
    [InlineData("Shape o = new Square(); switch (o) { case Circle: case Square: return \"round or square\"; default: return \"other\"; }")]
    [InlineData("Shape o = new Nothing(); switch (o) { case Circle: case Square: return \"round or square\"; default: return \"other\"; }")]
    [InlineData("Shape o = new Square(); switch (o) { case Circle when o is not null: return 1; case Square when o is not null: return 2; default: return 3; }")]
    [InlineData("Shape o = new Square(); switch (o) { case Square: break; default: return \"other\"; } return \"square\";")]
    [InlineData("object o = new Tag(\"a\"); switch (o) { case \"a\": return \"text\"; case Tag: return \"tag\"; default: return \"other\"; }")]
    [InlineData("object o = \"a\"; switch (o) { case \"a\": return \"text\"; case Tag: return \"tag\"; default: return \"other\"; }")]
    [InlineData("Shape o = null; switch (o) { case Circle: return 1; case null: return 2; default: return 3; }")]
    public void ABareTypeAsASwitchStatementsCase_TestsTheType(string statements)
    {
        Skip.IfNot(JsExecutor.IsAvailable, "No JS engine available.");
        ConformanceRunner.AssertStatementsSameAsDotNet(statements, ShapesPrelude);
    }

    private const string ShapeClasses = """
        public abstract class Shape { }
        public sealed class Circle : Shape { }
        public sealed class Square : Shape { }
        public static class Shapes { public sealed class Round : Shape { } }
        public interface ILabelled { }
        public sealed class Named : ILabelled { }
        """;

    private static readonly (string Name, string Statements)[] ShapeCases =
    [
        ("a class beside a constant and a default",
            "object o = new Circle(); switch (o) { case 5: return \"five\"; case Circle: return \"circle\"; default: return \"other\"; }"),
        ("a class that is another",
            "object o = new Square(); switch (o) { case 5: return \"five\"; case Circle: return \"circle\"; default: return \"other\"; }"),
        ("the constant of the same label list",
            "object o = 5; switch (o) { case 5: return \"five\"; case Circle: return \"circle\"; default: return \"other\"; }"),
        ("a base type's value, each arm its own type",
            "Shape s = new Square(); switch (s) { case Circle: return 1; case Square: return 2; default: return 3; }"),
        ("a nested class by its qualified name",
            "object o = new Shapes.Round(); switch (o) { case Shapes.Round: return \"round\"; default: return \"other\"; }"),
        ("a qualified name that does not match",
            "object o = new Circle(); switch (o) { case Shapes.Round: return \"round\"; default: return \"other\"; }"),
        ("a qualified name in a switch expression",
            "object o = new Shapes.Round(); return o switch { Shapes.Round => \"round\", _ => \"other\" };"),
        ("a qualified name in a switch expression that does not match",
            "object o = new Square(); return o switch { Shapes.Round => \"round\", _ => \"other\" };"),
        ("an interface the value implements",
            "object o = new Named(); switch (o) { case ILabelled: return \"labelled\"; default: return \"other\"; }"),
        ("an interface the value does not implement",
            "object o = new Circle(); switch (o) { case ILabelled: return \"labelled\"; default: return \"other\"; }"),
        ("two types sharing a section",
            "Shape s = new Square(); switch (s) { case Circle: case Square: return \"round or square\"; default: return \"other\"; }"),
    ];

    /// <summary>
    /// The classes of an app, run as a build writes them (<see cref="ModuleGraph"/>), where the statement harness above
    /// holds only records: a class's label imports the class (a free <c>Circle</c> is a <c>ReferenceError</c> in the
    /// browser), a nested one is named as its twin is, and an interface asks what the value's class declares it implements.
    /// A qualified name parses as a member access, which was no type name for the test of a constant pattern (#2222).
    /// </summary>
    [SkippableTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void ABareTypeAsACase_TestsTheType_OfTheClassesOfAnApp(bool typeAnnotations) =>
        ModuleGraph.AssertSameAsDotNet(ShapeClasses, typeAnnotations, ShapeCases);

    /// <summary>
    /// A collection's <c>Count</c> in a property pattern reads as the collection's class answers it: a
    /// Set's <c>size</c>, the runtime queue's <c>count</c>, and an open face's helper. It read
    /// <c>length</c> on each, undefined, so the pattern was false in the browser alone (#516).
    /// </summary>
    [SkippableTheory]
    [InlineData("var s = new HashSet<int> { 1, 2 }; return s is { Count: > 1 };")]                                  // -> true
    [InlineData("var q = new Queue<int>(new[] { 7 }); return q is { Count: 1 };")]                                  // -> true
    [InlineData("var t = new Stack<int>(new[] { 1, 2, 3 }); return t is { Count: 3 } ? t.Peek() : -1;")]            // -> 3
    [InlineData("ICollection<int> c = new HashSet<int> { 4 }; return c is { Count: 1 };")]                          // -> true
    [InlineData("var d = new SortedSet<int> { 2, 1 }; return d is { Count: 2, Min: 1 };")]                          // -> true
    public void ACollectionsCountInAPattern_ReadsAsItsClassAnswersIt(string statements)
    {
        Skip.IfNot(JsExecutor.IsAvailable, "No JS engine available.");
        ConformanceRunner.AssertStatementsSameAsDotNet(statements);
    }

    private const string MemberPrelude =
        "public record Stats(int Count);\n"
        + "public record Holder(HashSet<int> Roles, Dictionary<string, int> Map, Stats Inner, Queue<int> Line);\n"
        + "public record Pt(int X, int Y);\npublic record Box(Pt P);\npublic record struct Sp(int X, int Y);";

    private const string AHolder =
        "var h = new Holder(new HashSet<int> { 1 }, new Dictionary<string, int> { [\"a\"] = 1 }, new Stats(2), new Queue<int>(new[] { 5 })); ";

    /// <summary>
    /// A property pattern reads its member as a member access of it reads it, because it is one: the
    /// read goes through the member-access strategies, with the type the bound pattern gives the value it
    /// reads from at every depth. The pattern kept a table of its own, and a nested pattern knew no
    /// receiver type, so its <c>Count</c> read an array's <c>length</c> on a set, a dictionary, a queue and
    /// an app's record; a tuple's element was read as a field, where a tuple is an array; and a
    /// dictionary's <c>Keys</c> as a member the Map has not (#1147).
    /// </summary>
    [SkippableTheory]
    // Already right, and kept right: read directly, and through an extended path.
    [InlineData("var set = new HashSet<int> { 1 }; return set is { Count: 1 };")]                                   // -> true
    [InlineData("var map = new Dictionary<string, int> { [\"a\"] = 1 }; return map is { Count: 1 };")]              // -> true
    [InlineData("return new Stats(3) is { Count: 3 };")]                                                            // -> true
    [InlineData("return \"abc\" is { Length: 3 } && new List<int> { 1, 2 } is { Count: 2 } && new[] { 1 } is { Length: 1 };")] // -> true
    [InlineData("var d = new DateTime(2026, 10, 29); return d is { Year: 2026, Month: 10, Day: 29 };")]             // -> true
    [InlineData(AHolder + "return h switch { { Inner.Count: 2, Line.Count: var c } => c, _ => -1 };")]             // -> 5
    // Nested in another pattern, where the type was lost.
    [InlineData(AHolder + "return h is { Roles: { Count: 1 } };")]                                                   // -> true
    [InlineData(AHolder + "return h is { Map: { Count: 1 } };")]                                                     // -> true
    [InlineData(AHolder + "return h is { Line: { Count: 1 } };")]                                                    // -> true
    [InlineData(AHolder + "return h is { Inner: { Count: 2 } };")]                                                   // -> true
    [InlineData(AHolder + "return h is { Roles: { Count: var n } } ? n : -1;")]                                      // -> 1
    [InlineData("var t = (new HashSet<int> { 1, 2 }, 3); return t is ({ Count: 2 }, 3);")]                          // -> true
    [InlineData("var all = new[] { new HashSet<int> { 1 } }; return all is [{ Count: 1 }];")]                       // -> true
    [InlineData("var all = new[] { new Stats(1) }; return all is [{ Count: 1 }];")]                                 // -> true
    [InlineData("return new Box(new Pt(1, 2)) is { P: (1, 2) };")]                                                  // -> true
    // A member a strategy translates.
    [InlineData("var p = (1, 2); return p is { Item1: 1, Item2: 2 };")]                                             // -> true
    [InlineData("(int A, int B) p = (1, 2); return p is { A: 1, B: 2 };")]                                          // -> true
    [InlineData("var map = new Dictionary<string, int> { [\"a\"] = 1 }; return map is { Keys.Count: 1, Values.Count: 1 };")] // -> true
    public void AMemberInAPattern_ReadsAsItsMemberAccessReadsIt(string statements)
    {
        Skip.IfNot(JsExecutor.IsAvailable, "No JS engine available.");
        ConformanceRunner.AssertStatementsSameAsDotNet(statements, MemberPrelude);
    }

    /// <summary>
    /// A .NET member no value in the browser carries is refused in a pattern as its member access is
    /// (EQ2004, #847): the pattern named it with no diagnostic, and the test was quietly false (#920).
    /// </summary>
    [Fact]
    public void AMemberNoBrowserValueCarries_IsRefusedInAPatternAsInAMemberAccess() =>
        ConformanceRunner.AssertStatementsRefusedByTheBuild("var l = new List<int>(8); return l is { Capacity: 8 };", "EQ2004");

    /// <summary>
    /// <c>x is Limits.Max</c> parses as the type test and binds as a constant pattern: it was
    /// answered <c>x != null</c>, true for every number (#451). An enum's member is the member.
    /// </summary>
    [SkippableTheory]
    [InlineData("int x = 3; return x is Limits.Max;")]                    // false
    [InlineData("int x = 10; return x is Limits.Max;")]                   // true
    [InlineData("string s = \"on\"; return s is Limits.Label;")]          // true
    [InlineData("var l = Level.High; return l is Level.High;")]           // true
    [InlineData("var l = Level.Low; return l is Level.High;")]            // false
    [InlineData("var l = Level.High; return l is (Level)1;")]             // true
    [InlineData("var l = Level.High; return l is (Level.Low + 1);")]      // true
    [InlineData("int n = 0; Level Pick() { n++; return Level.High; } return (Pick() is (Level.Low + 1) or Level.Low) ? n : -1;")] // 1
    public void IsANamedConstant_ComparesToItsValue(string statements)
    {
        Skip.IfNot(JsExecutor.IsAvailable, "No JS engine available.");
        ConformanceRunner.AssertStatementsSameAsDotNet(statements,
            "public static class Limits { public const int Max = 10; public const string Label = \"on\"; }\npublic enum Level { Low, High }");
    }

    /// <summary>
    /// A constant in a pattern is tested as a constant pattern tests it, by its value, in either
    /// spelling: a long is a BigInt, a decimal an object compared by value, a NaN matches a NaN, and
    /// a null any absence. A char is one code unit, so a longer string is no char.
    /// </summary>
    [SkippableTheory]
    [InlineData("long x = 5; return x is Limits.Five;")]                                   // true
    [InlineData("object o = 5L; return o is Limits.Five;")]                                // true
    [InlineData("object o = 1.5m; return o is Limits.Rate;")]                              // true
    [InlineData("object o = 1.50m; return o is 1.5m;")]                                    // true
    [InlineData("object o = 2.5m; return o is Limits.Rate;")]                              // false
    [InlineData("double d = double.NaN; return d is Limits.NotANumber;")]                  // true
    [InlineData("double d = double.NaN; return d is double.NaN;")]                         // true
    [InlineData("string s = null; return s is Limits.Nothing;")]                           // true
    [InlineData("object o = \"hello\"; return o switch { char => 1, string => 2, _ => 3 };")] // 2
    [InlineData("object o = 'h'; return o switch { char => 1, string => 2, _ => 3 };")]      // 1
    [InlineData("long x = 5; return x is Limits.Small;")]                                  // true
    [InlineData("decimal d = 5m; return d is Limits.Small;")]                              // true
    [InlineData("int calls = 0; object Read() { calls++; return \"xy\"; } var isChar = Read() is char; return calls * 10 + (isChar ? 1 : 0);")] // 10
    [InlineData("int calls = 0; object Read() { calls++; return 7; } return (Read() is int n ? n : 0) * 10 + calls;")]                         // 71
    public void AConstantInAPattern_IsTestedByItsValue(string statements)
    {
        Skip.IfNot(JsExecutor.IsAvailable, "No JS engine available.");
        ConformanceRunner.AssertStatementsSameAsDotNet(statements,
            "public static class Limits { public const long Five = 5; public const decimal Rate = 1.5m; "
            + "public const double NotANumber = double.NaN; public const string Nothing = null; public const int Small = 5; }");
    }

    private const string CountedPrelude = "record Pt(int X, int Y);";

    /// <summary>
    /// A pattern reads its input ONCE, whatever its shape, as C# does: an input that counts its reads
    /// answers how many there were. A call is bound once, a switch holds its value once, and an input
    /// the pattern never names is still evaluated: <c>f() is var _</c> was <c>true</c>, and never
    /// called <c>f</c>.
    /// </summary>
    [SkippableTheory]
    [InlineData("int n = 0; System.Func<int> f = () => { n++; return 1; }; var hit = f() is 2 or 1; return n * 10 + (hit ? 1 : 0);")]                // 11
    [InlineData("int n = 0; System.Func<int> f = () => { n++; return 5; }; var hit = f() is > 0 and < 10; return n * 10 + (hit ? 1 : 0);")]         // 11
    [InlineData("int n = 0; System.Func<int> f = () => { n++; return 4; }; var hit = f() is not (2 or 3); return n * 10 + (hit ? 1 : 0);")]         // 11
    [InlineData("int n = 0; System.Func<int> f = () => { n++; return 4; }; var hit = f() is not > 0 and not 7; return n * 10 + (hit ? 1 : 0);")]    // 10
    [InlineData("int n = 0; System.Func<int> f = () => { n++; return 42; }; var hit = f() is (> 0 and < 10) or 42; return n * 10 + (hit ? 1 : 0);")] // 11
    [InlineData("int n = 0; Pt Make() { n++; return new Pt(1, 2); } var hit = Make() is { X: 1, Y: 2 }; return n * 10 + (hit ? 1 : 0);")]           // 11
    [InlineData("int n = 0; Pt Make() { n++; return new Pt(1, 2); } var hit = Make() is (1, 2) or (2, 1); return n * 10 + (hit ? 1 : 0);")]         // 11
    [InlineData("int n = 0; Pt Make() { n++; return new Pt(3, 2); } var hit = Make() is { X: > 0 and < 5 } and not { Y: 9 }; return n * 10 + (hit ? 1 : 0);")] // 11
    [InlineData("int n = 0; object Read() { n++; return 5L; } var hit = Read() is int or long; return n * 10 + (hit ? 1 : 0);")]                     // 11
    [InlineData("int n = 0; object Read() { n++; return 5; } if (Read() is not int k) return -1; return n * 10 + k;")]                              // 15
    [InlineData("int n = 0; Pt Make() { n++; return new Pt(1, 2); } return Make() is { X: var x, Y: 2 } ? n * 10 + x : -1;")]                       // 11
    [InlineData("int n = 0; System.Func<int> f = () => { n++; return 3; }; var hit = f() switch { 1 or 2 => 1, > 2 and < 5 => 2, _ => 0 }; return n * 10 + hit;")] // 12
    [InlineData("int n = 0; System.Func<int> f = () => { n++; return 3; }; switch (f()) { case 1 or 2: return n * 10 + 1; case > 2 and < 5: return n * 10 + 2; default: return n * 10; }")] // 12
    [InlineData("int n = 0; int[] xs = { 1, 2 }; int[] Take() { n++; return xs; } var hit = Take() is [1, _] or [_, 1]; return n * 10 + (hit ? 1 : 0);")] // 11
    [InlineData("int n = 0; System.Func<int> f = () => { n++; return 1; }; var hit = f() is var _; return n * 10 + (hit ? 1 : 0);")]                 // 11
    [InlineData("int n = 0; System.Func<int> f = () => { n++; return 1; }; var hit = f() is var _ or 2; return n * 10 + (hit ? 1 : 0);")]            // 11
    [InlineData("int n = 0; System.Func<int> f = () => { n++; return 1; }; var hit = f() is not var _ or 1; return n * 10 + (hit ? 1 : 0);")]       // 11
    [InlineData("int n = 0; System.Func<int> f = () => { n++; return 1; }; var hit = f() is var _ and 2; return n * 10 + (hit ? 1 : 0);")]           // 10
    [InlineData("int n = 0; System.Func<string> f = () => { n++; return \"{0}\"; }; var hit = f() is \"{0}\" or \"$v0\"; return n * 10 + (hit ? 1 : 0);")] // 11: a constant that spells a hole
    public void APatternReadsItsInputOnce(string statements)
    {
        Skip.IfNot(JsExecutor.IsAvailable, "No JS engine available.");
        ConformanceRunner.AssertStatementsSameAsDotNet(statements, CountedPrelude);
    }

    private const string Counted = """
        public record Pt(int X, int Y);
        public class Counter
        {
            public int Reads;
            public int Value { get { Reads++; return 1; } }
            public Pt Corner { get { Reads++; return new Pt(1, 2); } }
            public object Boxed { get { Reads++; return 5L; } }
            public object Text { get { Reads++; return "xy"; } }
            public string Missing { get { Reads++; return null; } }
            public bool Small() => Value is 2 or 1;
            public bool Holds() => this is { Value: 2 or 1 };
        }
        public interface IValued { int Value { get; } }
        public class Valued : IValued { public int Reads; public int Value { get { Reads++; return 1; } } }
        public abstract class Shape { public abstract int Sides { get; } }
        public class Triangle : Shape { public int Reads; public override int Sides { get { Reads++; return 3; } } }
        public class Plain { public virtual int Value { get; set; } = 1; }
        public class Counting : Plain
        {
            public int Reads;
            public override int Value { get { Reads++; return base.Value; } set { base.Value = value; } }
        }
        """;

    private static readonly (string Name, string Statements)[] CountedCases =
    [
        ("or", "var c = new Counter(); var hit = c.Value is 2 or 1; return c.Reads * 10 + (hit ? 1 : 0);"),                        // 11
        ("and", "var c = new Counter(); var hit = c.Value is > 0 and < 10; return c.Reads * 10 + (hit ? 1 : 0);"),                 // 11
        ("not", "var c = new Counter(); var hit = c.Value is not (2 or 3); return c.Reads * 10 + (hit ? 1 : 0);"),                 // 11
        ("a property pattern", "var c = new Counter(); var hit = c.Corner is { X: 1, Y: 2 }; return c.Reads * 10 + (hit ? 1 : 0);"), // 11
        ("a positional pattern", "var c = new Counter(); var hit = c.Corner is (2, 1) or (1, 2); return c.Reads * 10 + (hit ? 1 : 0);"), // 11
        ("a type pattern", "var c = new Counter(); var hit = c.Boxed is int or long; return c.Reads * 10 + (hit ? 1 : 0);"),       // 11
        ("a binding", "var c = new Counter(); return c.Value is > 0 and var v ? c.Reads * 10 + v : -1;"),                          // 11
        ("a member of this", "var c = new Counter(); var hit = c.Small(); return c.Reads * 10 + (hit ? 1 : 0);"),                  // 11
        ("the type test", "var c = new Counter(); var hit = c.Text is char; return c.Reads * 10 + (hit ? 1 : 0);"),                // 10
        ("a pattern that names nothing", "var c = new Counter(); var hit = c.Value is var _; return c.Reads * 10 + (hit ? 1 : 0);"), // 11
    ];

    /// <summary>
    /// An input that is a MEMBER is read once too: a property's getter may count its calls, as this
    /// one does. A path of names was taken for a read nobody could observe, and read again at each
    /// mention, so <c>c.Value is 2 or 1</c> called the getter twice where .NET calls it once, and the
    /// type test <c>c.Text is char</c> read a string twice to ask its length.
    /// </summary>
    [SkippableTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void APatternReadsAMemberInputOnce(bool typeAnnotations) =>
        ModuleGraph.AssertSameAsDotNet(Counted, typeAnnotations, CountedCases);

    private static readonly (string Name, string Statements)[] MemberCountedCases =
    [
        ("an or inside a property pattern", "var c = new Counter(); var hit = c is { Value: 2 or 1 }; return c.Reads * 10 + (hit ? 1 : 0);"),                  // 11
        ("two property patterns of one value", "var c = new Counter(); var hit = c is { Value: 1 } and { Value: > 0 }; return c.Reads * 10 + (hit ? 1 : 0);"), // 11
        ("a binding", "var c = new Counter(); return c is { Value: > 0 and var v } ? c.Reads * 10 + v : -1;"),                                                 // 11
        ("a nested pattern's alternatives", "var c = new Counter(); var hit = c is { Corner: { X: 2 } or { Y: 2 } }; return c.Reads * 10 + (hit ? 1 : 0);"), // 11
        ("an extended property pattern", "var c = new Counter(); var hit = c is { Corner.X: 1, Corner.Y: 2 }; return c.Reads * 10 + (hit ? 1 : 0);"),        // 11
        ("a member that answers null", "var c = new Counter(); var hit = c is { Missing: \"a\" or \"b\" }; return c.Reads * 10 + (hit ? 1 : 0);"),           // 10
        ("the arms of a switch expression", "var c = new Counter(); var r = c switch { { Value: 2 } => 2, { Value: 1 } => 1, _ => 0 }; return c.Reads * 10 + r;"), // 11
        ("an arm that stops before it", "var c = new Counter(); var r = c switch { { Text: char, Value: 5 } => 5, { Value: 2 } => 2, { Value: 1 } => 1, _ => 0 }; return c.Reads * 10 + r;"), // 21
        ("a guard that fails", "var c = new Counter(); var r = c switch { { Value: var v } when v > 5 => v, { Value: var w } => w * 10, _ => 0 }; return c.Reads * 10 + r;"), // 20
        ("the sections of a switch statement", "var c = new Counter(); switch (c) { case { Value: 2 }: return c.Reads * 10 + 2; case { Value: 1 }: return c.Reads * 10 + 1; default: return c.Reads * 10; }"), // 11
        ("a section's guard that fails", "var c = new Counter(); switch (c) { case { Value: var v } when v > 5: return -1; case { Value: var w }: return c.Reads * 10 + w; default: return 0; }"), // 11
        ("a member of this", "var c = new Counter(); var hit = c.Holds(); return c.Reads * 10 + (hit ? 1 : 0);"),                                           // 11
        ("an element of a list pattern", "var cs = new[] { new Counter() }; var hit = cs is [{ Value: 2 or 1 }]; return cs[0].Reads * 10 + (hit ? 1 : 0);"), // 11
        ("a part of a positional pattern", "var c = new Counter(); var hit = (c, 1) is ({ Value: 2 or 1 }, 1); return c.Reads * 10 + (hit ? 1 : 0);"),      // 11
        ("an interface's property", "IValued c = new Valued(); var hit = c is { Value: 2 or 1 }; return ((Valued)c).Reads * 10 + (hit ? 1 : 0);"),          // 11
        ("an abstract property", "Shape s = new Triangle(); var hit = s is { Sides: 4 or 3 }; return ((Triangle)s).Reads * 10 + (hit ? 1 : 0);"),           // 11
        ("a virtual auto-property an override counts", "Plain p = new Counting(); var hit = p is { Value: 2 or 1 }; return ((Counting)p).Reads * 10 + (hit ? 1 : 0);"), // 11
        ("an is in a loop", "var c = new Counter(); var hits = 0; for (var i = 0; i < 3; i++) if (c is { Value: 2 or 1 }) hits++; return c.Reads * 10 + hits;"), // 33
        ("a switch expression in a loop", "var c = new Counter(); var sum = 0; for (var i = 0; i < 3; i++) sum += c switch { { Value: 2 } => 2, { Value: 1 } => 1, _ => 0 }; return c.Reads * 10 + sum;"), // 33
        ("a switch statement in a loop", "var c = new Counter(); var sum = 0; for (var i = 0; i < 3; i++) { switch (c) { case { Value: 2 }: sum += 2; break; case { Value: 1 }: sum += 1; break; } } return c.Reads * 10 + sum;"), // 33
    ];

    /// <summary>
    /// A MEMBER a pattern reads is read once per pattern-matching operation, as .NET's decision graph
    /// reads it, however many alternatives, conjuncts, bindings, arms or sections read it: a getter that
    /// counts its reads answers how many there were, a null it answers included, and each evaluation of
    /// the operation reads it again. The member's path was written again at every mention, so the getter
    /// ran once per mention (#1150).
    /// </summary>
    [SkippableTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void APatternReadsEachMemberOnce(bool typeAnnotations) =>
        ModuleGraph.AssertSameAsDotNet(Counted, typeAnnotations, MemberCountedCases);

    /// <summary>
    /// A member whose read nobody can observe is written where the pattern reads it, as it was: a field,
    /// and an auto-property the twin keeps under its own name, which no override can reach.
    /// </summary>
    [Theory]
    [InlineData("var p = new Pt(1, 2); return p is { X: 1 or 2 };", "p.x === 1")]
    [InlineData("var b = new Box(); return b is { N: 1 or 2 };", "b.n === 1")]
    [InlineData("var b = new Box(); return b is { Size: > 0 and < 3 };", "b.size > 0")]
    public void AMemberNobodyCanSeeRead_IsWrittenInPlace(string statements, string read) =>
        Transpiler.TranspileStatements(statements, "record Pt(int X, int Y); class Box { public int N; public int Size { get; set; } }")
            .Should().Contain(read).And.NotMatchRegex(@"\$p\d+_\d+");

    /// <summary>
    /// An input whose read nobody can observe, a name or a literal, is left out when the pattern names
    /// nothing of it, in the author's parentheses too: written left of a comma, <c>((n), true)</c>, it
    /// is code TypeScript refuses (TS2695), and the runtime's own components are type-checked.
    /// </summary>
    [Theory]
    [InlineData("int n = 1; return (n) is var _;")]
    [InlineData("return (42) is var _;")]
    [InlineData("return (\"x\") is var _;")]
    public void AnInputNobodyCanSeeRead_IsLeftOutWhenThePatternNamesNothing(string statements) =>
        Transpiler.TranspileStatements(statements).Should().Contain("return true;");

    /// <summary>A relation never matches a null, where JavaScript's <c>null &lt; 5</c> is true: an input that
    /// may be null is tested for a value first.</summary>
    [SkippableTheory]
    [InlineData("int? n = null; int? m = 3; return (n is < 5) + \"|\" + (m is < 5) + \"|\" + (n is >= 0);")]   // "False|True|False"
    [InlineData("double? d = null; return d is > -1.5;")]                                                     // false
    [InlineData("int? n = null; return n is > 0 and < 10;")]                                                  // false
    public void ARelationOverANullable_NeverMatchesNull(string statements)
    {
        Skip.IfNot(JsExecutor.IsAvailable, "No JS engine available.");
        ConformanceRunner.AssertStatementsSameAsDotNet(statements);
    }
}
