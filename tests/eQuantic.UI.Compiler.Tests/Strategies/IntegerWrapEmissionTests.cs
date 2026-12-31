using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Compiler.Tests.Strategies;

/// <summary>
/// The shapes an int's and a long's arithmetic takes now that it wraps in the default context, as C#
/// wraps it (#1807). The conformance suite proves the values on both sides; these pin what the module
/// reads like, so a change that adds a call to every sum, or drops the wrap from one operator, shows here.
/// </summary>
public class IntegerWrapEmissionTests
{
    [Theory]
    [InlineData("int a = 1; int b = 2; var r = a + b;", "let r = a + b | 0;")]
    [InlineData("int a = 1; int b = 2; var r = a - b;", "let r = a - b | 0;")]
    // A product past 2^53 has lost its low bits as a double: Math.imul keeps them.
    [InlineData("int a = 1; int b = 2; var r = a * b;", "let r = Math.imul(a, b);")]
    // JavaScript's `<<` already answers in signed 32 bits, as C# does.
    [InlineData("int a = 1; var r = a << 3;", "let r = a << 3;")]
    [InlineData("int a = 1; var r = -a;", "let r = -a | 0;")]
    [InlineData("long a = 1; long b = 2; var r = a + b;", "let r = BigInt.asIntN(64, a + b);")]
    // A constant C#'s compiler folded is in range, or it would not have compiled (CS0220).
    [InlineData("var r = -5;", "let r = -5;")]
    [InlineData("const int k = 1 << 30; var r = k - 1 + k;", "let r = k - 1 + k;")]
    // A uint's shift is the one constant JavaScript's operator answers otherwise: its `<<` is signed.
    [InlineData("var r = 1u << 31;", "let r = 1 << 31 >>> 0;")]
    // Inside `unchecked` the compiler folded it wrapped, and so does the browser.
    [InlineData("var r = unchecked(int.MaxValue + 1);", "let r = 2147483647 + 1 | 0;")]
    public void AnIntsArithmetic_WrapsWhereCSharpWraps(string code, string expected)
    {
        TestHelper.ConvertCodeBlock(code).Should().Contain(expected);
    }

    /// <summary>A 32-bit operator reads the low 32 bits of what it is given, so a run of them settles once, at its end
    /// (#3249), and an operand of any other operator is settled as before.</summary>
    [Theory]
    [InlineData("uint s = 1; var r = (s << 13) ^ (s >> 17);", "let r = (s << 13 ^ s >>> 17) >>> 0;")]
    [InlineData("uint s = 1; s ^= s << 13;", "s = (s ^ s << 13) >>> 0;")]
    [InlineData("int a = 1; int b = 2; var r = (a + b) << 2;", "let r = a + b << 2;")]
    [InlineData("uint s = 1; var r = (s << 13) / 2.0;", "let r = (s << 13 >>> 0) / 2.0;")]
    [InlineData("int a = 1; int b = 2; var r = a + b > b;", "let r = (a + b | 0) > b;")]
    public void ARunOfThirtyTwoBitOperators_SettlesOnce(string code, string expected)
    {
        TestHelper.ConvertCodeBlock(code).Should().Contain(expected);
    }

    /// <summary>Statements that step one unsigned number settle it in the last of them, while each reads its bits alone (#3249):
    /// a sum, a copy, another variable and a call read the settled number.</summary>
    [Theory]
    [InlineData("s ^= s << 13; s ^= s >> 17; s ^= s << 5;", "s = s ^ s << 13; s = s ^ s >>> 17; s = (s ^ s << 5) >>> 0;")]
    [InlineData("_seed ^= _seed << 13; _seed ^= s;", "this._seed = this._seed ^ this._seed << 13; this._seed = (this._seed ^ s) >>> 0;")]
    [InlineData("s ^= s << 13; s += 3;", "s = (s ^ s << 13) >>> 0; s = s + 3 >>> 0;")]
    [InlineData("s ^= s << 13; _seed ^= s;", "s = (s ^ s << 13) >>> 0; this._seed = (this._seed ^ s) >>> 0;")]
    [InlineData("s ^= s << 13; Heard(); s ^= s >> 17;", "s = (s ^ s << 13) >>> 0; this.heard(); s = (s ^ s >>> 17) >>> 0;")]
    [InlineData("s ^= s << 13; s ^= s >> Heard();", "s = (s ^ s << 13) >>> 0; s = (s ^ s >>> this.heard()) >>> 0;")]
    [InlineData("Seed ^= Seed << 13; Seed ^= Seed >> 17;", "this.seed = (this.seed ^ this.seed << 13) >>> 0; this.seed = (this.seed ^ this.seed >>> 17) >>> 0;")]
    [InlineData("Next()._seed = s ^ 1u; Next()._seed = s & 3u;", "this.next()._seed = (s ^ 1) >>> 0; this.next()._seed = (s & 3) >>> 0;")]
    public void StatementsThatStepOneNumber_SettleItInTheLast(string statements, string expected)
    {
        var ts = TestHelper.ConvertClass($$"""
            private uint _seed = 2463534242;
            public uint Seed { get => _seed; set => _seed = value; }
            private int Heard() => 1;
            private Sample Next() => this;
            public uint Step(uint s) { {{statements}} return s; }
            """);
        System.Text.RegularExpressions.Regex.Replace(ts, @"\s+", " ").Should().Contain(expected);
    }

    [Fact]
    public void ALoopCounter_StepsAndWraps()
    {
        TestHelper.ConvertCodeBlock("var sum = 0; for (var i = 0; i < 10; i++) sum += i;")
            .Should().Contain("for (let i = 0; i < 10; i = i + 1 | 0)")
            .And.Contain("sum = sum + i | 0;");
    }

    /// <summary>A lambda whose delegate returns nothing discards its body's value, so a postfix step
    /// there is the assignment, with no function around it to answer the value before the step.</summary>
    [Fact]
    public void AStepAVoidLambdaHolds_IsTheAssignment()
    {
        var js = TestHelper.ConvertCodeBlock("int c = 0; System.Action step = () => c++;");
        js.Should().Contain("() => c = c + 1 | 0");
        js.Should().NotContain("$old");
    }

    [Fact]
    public void AStepALambdaAnswers_AnswersTheValueBefore()
    {
        TestHelper.ConvertCodeBlock("int c = 0; System.Func<int> step = () => c++;")
            .Should().Contain("$old");
    }
}
