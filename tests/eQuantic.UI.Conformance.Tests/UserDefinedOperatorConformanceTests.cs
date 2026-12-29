using eQuantic.UI.Conformance.Tests.Infrastructure;
using Xunit;

namespace eQuantic.UI.Conformance.Tests;

/// <summary>
/// A type's OWN operators — arithmetic, unary, implicit and explicit conversions — written as
/// C# lets you write them and read back through the bound tree: JavaScript cannot overload an
/// operator, so the twin carries each one as a static method and every site the bound tree
/// shows an operator or a user-defined conversion at calls it. Executed on both sides.
/// </summary>
public class UserDefinedOperatorConformanceTests
{
    private const string Money = """
        public record struct Money(int Amount)
        {
            public static Money operator +(Money a, Money b) => new(a.Amount + b.Amount);
            public static Money operator -(Money a, Money b) => new(a.Amount - b.Amount);
            public static Money operator -(Money m) => new(-m.Amount);
            public static implicit operator Money(int v) => new(v);
            public static explicit operator int(Money m) => m.Amount;
        }
        """;

    [Theory]
    [InlineData("Money a = new(1), b = new(2); return (a + b).Amount;")]          // 3 — binary
    [InlineData("Money a = new(5), b = new(2); return (a - b).Amount;")]          // 3 — same token, binary arity
    [InlineData("Money m = new(3); return (-m).Amount;")]                         // -3 — same token, unary arity
    [InlineData("Money m = 5; return m.Amount;")]                                 // 5 — implicit at a declaration
    [InlineData("int Total(Money m) => m.Amount; return Total(7);")]              // 7 — implicit at an argument
    [InlineData("Money m = new(4); return (int)m;")]                              // 4 — explicit
    [InlineData("Money m = new(1); m += new Money(2); return m.Amount;")]         // 3 — compound
    [InlineData("Money m = new(1); m += 2; return m.Amount;")]                    // 3 — compound with an implicit operand
    [InlineData("Money m = new(2); m -= 5; return m.Amount;")]                    // -3
    [InlineData("var xs = new[] { new Money(1), new Money(2) }; int s = 0; foreach (var x in xs) s += (int)x; return s;")] // 3
    [InlineData("var xs = new[] { 1, 2 }; int s = 0; foreach (Money m in xs) s += m.Amount; return s;")] // 3 — the element converts
    [InlineData("int? n = null; Money? m = n; return m is null;")]               // True — the lifted implicit lets null through
    [InlineData("int? n = 5; Money? m = n; return m?.Amount;")]                   // 5
    [InlineData("Money? m = null; return ((int?)m) is null;")]                    // True — the lifted explicit
    [InlineData("Money? m = new Money(4); return (int?)m;")]                      // 4
    public void UserDefinedOperators_MatchDotNet(string statements) =>
        ConformanceRunner.AssertStatementsSameAsDotNet(statements, Money);

    /// <summary>
    /// A compound assignment over a type with no such operator that converts to a number and back (#3257): C# converts what the
    /// target holds, computes as the number does, and converts the answer.
    /// </summary>
    [Theory]
    [InlineData("Cents c = 7; c += 5; c -= 1; c *= 2; return c.Amount;")]                          // 22
    [InlineData("Cents c = 23; c /= 5; c <<= 3; c |= 1; return c.Amount;")]                        // 33 — an int's division
    [InlineData("Cents c = int.MaxValue; c += 1; return c.Amount;")]                               // wraps as an int does
    [InlineData("var held = new Purse(); held.At().Kept += 3; return held.Kept.Amount + \"|\" + held.Asked;")] // 3|1 — the target read once
    [InlineData("Small s = 20000; s <<= 2; return s.N;")]                                          // 80000 — a short shifts as an int
    [InlineData("Small s = -1; s >>>= 1; return s.N;")]                                            // 2147483647
    [InlineData("Small s = 30000; s += 30000; return s.N;")]                                       // 60000
    [InlineData("Letter l = 'a'; l <<= 1; return (int)l.Held;")]                                   // 194
    [InlineData("Cents c = 7; c = c + 1; return c.Amount;")]                                       // 8 — what a refused step says to write
    [InlineData("Cents? c = 7, none = null; c = c << 2; none = none + 5; return c?.Amount + \"|\" + (none == null);")] // 28|True — and a nullable compound
    [InlineData("Label l = \"a\"; l = l + \"x\"; return l.Text;")]                                   // ax — and one through a text
    public void ACompoundThroughANumber_ConvertsBothWays(string statements) =>
        ConformanceRunner.AssertStatementsSameAsDotNet(statements, """
            public readonly record struct Cents(int Amount)
            {
                public static implicit operator int(Cents c) => c.Amount;
                public static implicit operator Cents(int v) => new(v);
            }
            public readonly record struct Small(int N)
            {
                public static implicit operator short(Small s) => (short)s.N;
                public static implicit operator Small(int n) => new(n);
            }
            public readonly record struct Letter(char Held)
            {
                public static implicit operator char(Letter l) => l.Held;
                public static implicit operator Letter(int n) => new((char)n);
            }
            public readonly record struct Label(string Text)
            {
                public static implicit operator string(Label l) => l.Text;
                public static implicit operator Label(string t) => new(t);
            }
            public sealed record Purse { public Cents Kept { get; set; } public int Asked { get; set; } public Purse At() { Asked++; return this; } }
            """);

    /// <summary>A tuple's items by the operator that is written, one whose <c>!=</c> is not the other's opposite among them (#3257).</summary>
    [Theory]
    [InlineData("return ((none, 1) == (none, 1)) + \"|\" + ((none, 1) != (none, 1)) + \"|\" + ((one, 1) != (one, 1)) + \"|\" + ((one, 1) != (two, 1));")] // False|False|False|True
    [InlineData("return ((none, 1) != (none, 2)) + \"|\" + ((1, (none, 2)) != (1, (none, 2)));")]                                  // True|False
    [InlineData("Maybe? a = null, b = one, c = none; return ((a, 1) != (a, 1)) + \"|\" + ((a, 1) != (b, 1)) + \"|\" + ((c, 1) != (c, 1)) + \"|\" + ((a, 1) == (null, 1));")]
    [InlineData("(Maybe, int?) a = (none, null); return (a == (none, null)) + \"|\" + (a != (none, null));")]                      // False|False
    public void ATuplesItems_AreComparedByTheOperatorWritten(string statements) =>
        ConformanceRunner.AssertStatementsSameAsDotNet("Maybe none = new(null), one = new(1), two = new(2); " + statements, """
            public readonly struct Maybe(int? count)
            {
                public int? Held => count;
                public static bool operator ==(Maybe a, Maybe b) => a.Held is { } x && b.Held is { } y && x == y;
                public static bool operator !=(Maybe a, Maybe b) => a.Held is { } x && b.Held is { } y && x != y;
                public override bool Equals(object? other) => other is Maybe same && this == same;
                public override int GetHashCode() => count ?? 0;
            }
            """);

    /// <summary>A tuple's items whose operator answers no bool: C# asks what it answered for its truth, by a conversion to a bool where
    /// there is one, or by its <c>operator false</c> after a <c>==</c> and its <c>operator true</c> after a <c>!=</c>.</summary>
    [Theory]
    [InlineData("Sensed a = new(1), b = new(1), c = new(2), d = new(0); return ((a, 1) == (b, 1)) + \"|\" + ((a, 1) == (c, 1)) + \"|\" + ((a, 1) != (b, 1)) + \"|\" + ((a, 1) != (c, 1)) + \"|\" + ((a, 1) == (d, 1)) + \"|\" + ((a, 1) != (d, 1));")]
    [InlineData("Worded a = new(1), b = new(1), c = new(2); return ((a, 1) == (b, 1)) + \"|\" + ((a, 1) == (c, 1)) + \"|\" + ((a, 1) != (b, 1)) + \"|\" + ((a, 1) != (c, 1)) + \"|\" + ((a, 1) == (b, 2));")]
    public void ATuplesItems_ThatAnswerNoBool_AreAskedForTheirTruth(string statements) =>
        ConformanceRunner.AssertStatementsSameAsDotNet(statements, """
            public readonly record struct Tri(int State)
            {
                public static bool operator true(Tri t) => t.State > 0;
                public static bool operator false(Tri t) => t.State < 0;
            }
            public readonly struct Sensed(int count)
            {
                public int Held => count;
                public static Tri operator ==(Sensed a, Sensed b) => new(a.Held == 0 || b.Held == 0 ? 0 : a.Held == b.Held ? 1 : -1);
                public static Tri operator !=(Sensed a, Sensed b) => new(a.Held == 0 || b.Held == 0 ? 0 : a.Held != b.Held ? 1 : -1);
                public override bool Equals(object? other) => other is Sensed same && Held == same.Held;
                public override int GetHashCode() => count;
            }
            public readonly record struct Word(string Text)
            {
                public static implicit operator bool(Word w) => w.Text == "yes";
            }
            public readonly struct Worded(int count)
            {
                public int Held => count;
                public static Word operator ==(Worded a, Worded b) => new(a.Held == b.Held ? "yes" : "no");
                public static Word operator !=(Worded a, Worded b) => new(a.Held != b.Held ? "yes" : "no");
                public override bool Equals(object? other) => other is Worded same && Held == same.Held;
                public override int GetHashCode() => count;
            }
            """);

    /// <summary>
    /// A conversion at what a LAMBDA answers, which the syntax shows nowhere: an app's function answers a value where
    /// an operand is asked for (#2212), and that lambda is the delegate of a record.
    /// </summary>
    [Theory]
    [InlineData("Func<int, Money> make = v => v; return make(3).Amount;")]                          // 3 — the body converts
    [InlineData("Func<Money> make = () => { return 4; }; return make().Amount;")]                  // 4 — a return statement
    [InlineData("Func<bool, Money> pick = b => b ? 1 : 2; return pick(true).Amount * 10 + pick(false).Amount;")] // 12 — a choice converts
    [InlineData("return new Maker(v => v + 1).Make(8).Amount;")]                                   // 9 — the delegate of a record
    [InlineData("Money Make(int v) => v; return Make(6).Amount;")]                                 // 6 — a local function's answer
    public void AConversionAtWhatALambdaAnswers_IsApplied(string statements) =>
        ConformanceRunner.AssertStatementsSameAsDotNet(statements, Money + "\npublic sealed record Maker(Func<int, Money> Make);");

    private const string Factors = """
        public record struct Factor(double V) { public static implicit operator double(Factor f) => f.V; }
        public record struct Weight(double V) { public static implicit operator double(Weight? w) => w?.V ?? -1; }
        public record Ratio(double V) { public static implicit operator double(Ratio r) => r.V; }
        """;

    /// <summary>
    /// A conversion from one struct to another is LIFTED over their nullables: a null stays null and only a
    /// present value is converted, at every site the bound tree shows it. An operator that takes the nullable
    /// ITSELF is not lifted and receives the null, and a class's operator has no lifted form (Copilot's second
    /// review of #964).
    /// </summary>
    [Theory]
    [InlineData("Factor? f = null; double? d = f; return d is null;")]            // True
    [InlineData("Factor? f = new Factor(2); double? d = f; return d;")]           // 2
    [InlineData("Factor? f = null; var d = (double?)f; return d is null;")]       // True — spelled as a cast
    [InlineData("Factor? f = new Factor(2); var d = (double?)f; return d;")]      // 2
    [InlineData("var fs = new Factor?[] { new Factor(2), null }; var s = \"\"; foreach (double? d in fs) s += (d is null ? \"null\" : d.ToString()) + \",\"; return s;")] // 2,null, — the element converts
    [InlineData("Weight? w = null; double d = w; return d;")]                     // -1 — the operator receives the null
    [InlineData("Weight? w = new Weight(4); double d = w; return d;")]            // 4
    [InlineData("Ratio r = new Ratio(2); double d = r; return d;")]               // 2 — a class's operator, unchanged
    public void ALiftedConversion_LetsNullThrough(string statements) =>
        ConformanceRunner.AssertStatementsSameAsDotNet(statements, Factors);
}
