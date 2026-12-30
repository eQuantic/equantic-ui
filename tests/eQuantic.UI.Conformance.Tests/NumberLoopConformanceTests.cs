using System.Linq;
using eQuantic.UI.Conformance.Tests.Infrastructure;
using Xunit;

namespace eQuantic.UI.Conformance.Tests;

/// <summary>
/// A loop over numbers crosses in the shapes an engine runs fast (#3249): an element of a field's array is written with no
/// function made for it, a field is declared with the constant it starts at, a run of 32-bit operators settles once. Each
/// case here is one where a shape written faster could answer something else.
/// </summary>
public class NumberLoopConformanceTests
{
    private const string Filter = """
        using System;
        using System.Linq;

        public class Filter
        {
            private double[] _last = new double[2];
            private double[] _spare = new double[] { 100, 200 };
            private bool[] _on = new bool[2];
            private int _gets;
            private int _at;
            private double[] Counted { get { _gets++; return _last; } }

            public double[] Swap() { var held = _last; _last = _spare; _spare = held; return _last; }
            public int Next() => _gets++;

            public string Loop() { for (var c = 0; c < 2; c++) { _last[c] += c + 0.5; _last[c] *= 2; } return _last[0] + "|" + _last[1]; }
            public string Swapped() { _last[0] += Swap()[1]; return _last[0] + "|" + _spare[0]; }
            public string ThroughAGetter() { Counted[1] += 3; return _last[1] + "|" + _gets; }
            public string ThroughACall() { Swap()[Next()] += 3; return _last[0] + "|" + _gets; }
            public string Stepped() { _last[1]++; --_last[1]; ++_last[1]; return _last[1].ToString(); }
            public string InABranch(bool first) { if (first) _last[0] += 1; else _last[1] += 1; return _last[0] + "|" + _last[1]; }
            public string InALambda() { Action add = () => _last[1] += 4; add(); add(); return _last[1].ToString(); }
            public string InsideAnother() { _last[1] += (_spare[0] += 1); return _last[1] + "|" + _spare[0]; }
            public string Answered() { var v = _last[1] += 4; return v + "|" + _last[1]; }

            public string Line() { for (var i = 0; i < 6; i++) { _last[_at] = i * 0.5 + _last[1 - _at]; _on[_at] = _last[_at] > 1; _at = _at + 1 & 1; } return _last[0] + "|" + _last[1] + "|" + _on[0] + _on[1]; }
            public string PlainSwapped() { _last[0] = Swap()[1]; return _last[0] + "|" + _spare[0]; }
            public string PlainThroughACall() { Swap()[Next()] = Next(); return _last[0] + "|" + _last[1] + "|" + _gets; }
            public string PlainMoved() { var a = _last; var i = 0; a[i] = (i = 1) + (a = _spare)[0]; return _last[0] + "|" + _spare[0] + "|" + i; }
            public string PlainChained() { _last[0] = _last[1] = 7; return _last[0] + "|" + _last[1]; }
            public string PlainOfASum() { _last[_at] = _spare.Select(v => v / 2).Sum() + _spare.Where((v, n) => n == _at).First(); return _last[0].ToString(); }
            public string PlainInALambda() { Action<int> put = n => { _last[n] = n + 4; }; put(0); put(1); return _last[0] + "|" + _last[1]; }

            public string Past(int at)
            {
                var ran = 0;
                double V() { ran++; return 1; }
                try { _last[at] += V(); return "wrote"; }
                catch (IndexOutOfRangeException) { return "refused|" + ran + "|" + _last.Length; }
            }

            public string PastPlain(int at)
            {
                var ran = 0;
                double V() { ran++; return 1; }
                try { _last[at] = V(); return "wrote"; }
                catch (IndexOutOfRangeException) { return "refused|" + ran + "|" + _last.Length; }
            }

            public string PastTheValuesOwn()
            {
                try { _last[2] = _spare[^3]; return "wrote"; }
                catch (IndexOutOfRangeException) { return "refused"; }
            }

            public string TheValueRefusesFirst()
            {
                int Zero() => 0;
                try { _last[2] = 1 / Zero(); return "wrote"; }
                catch (DivideByZeroException) { return "divided"; }
                catch (IndexOutOfRangeException) { return "refused"; }
            }

            public string Gone(bool compound)
            {
                var ran = 0;
                double V() { ran++; return 1; }
                _last = null!;
                try { if (compound) _last[0] += V(); else _last[0] = V(); return "wrote"; }
                catch (NullReferenceException e) { return e.Message + "|" + ran; }
            }
        }
        """;

    /// <summary>An element of a field's array, written where a statement stands, in place of a value and under a function: with
    /// the array swapped while the value runs, reached through a getter and through a call, and at a position it has not.</summary>
    [SkippableTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void AnElementOfAFieldsArray_IsWrittenAsCSharpWritesIt(bool typeAnnotations)
    {
        Skip.IfNot(JsExecutor.IsAvailable, "No JS engine available.");
        string[] calls =
        [
            "Loop()", "Swapped()", "ThroughAGetter()", "ThroughACall()", "Stepped()", "InABranch(true)", "InABranch(false)",
            "InALambda()", "InsideAnother()", "Answered()", "Line()", "PlainSwapped()", "PlainThroughACall()", "PlainMoved()",
            "PlainChained()", "PlainOfASum()", "PlainInALambda()", "Past(1)", "Past(2)", "Past(-1)", "PastPlain(1)", "PastPlain(2)",
            "PastPlain(-1)", "PastTheValuesOwn()", "TheValueRefusesFirst()", "Gone(true)", "Gone(false)",
        ];
        ModuleGraph.AssertSameAsDotNet(Filter, typeAnnotations, [.. calls.Select(call => (call, $"return new Filter().{call};"))]);
    }

    /// <summary>A position held as a long, and as the widths an array takes beside an int.</summary>
    [SkippableTheory]
    [InlineData("var a = new double[2]; long i = 1; a[i] += 2; a[i] = a[i] + 1; return a[1].ToString();")]
    [InlineData("var a = new double[2]; uint i = 1; a[i] += 2; a[i] = a[i] + 1; return a[1].ToString();")]
    [InlineData("var a = new double[2]; byte i = 1; a[i] += 2; a[i] = a[i] + 1; return a[1].ToString();")]
    [InlineData("var a = new double[2]; long i = 4294967296; try { a[i] = 2; return \"wrote\"; } catch (IndexOutOfRangeException) { return \"refused\"; }")]
    [InlineData("var a = new double[2]; uint i = 4294967295; try { a[i] += 2; return \"wrote\"; } catch (IndexOutOfRangeException) { return \"refused\"; }")]
    public void APositionOfAnyWidth_IsChecked(string statements)
    {
        Skip.IfNot(JsExecutor.IsAvailable, "No JS engine available.");
        ConformanceRunner.AssertStatementsSameAsDotNet(statements);
    }

    private const string Started = """
        using System;

        public class Tally
        {
            private int count;
            private bool open = true;
            private double? limit;
            private uint seed = 2463534242;
            public int Count => count;
            public bool Open => open;
            public double? Limit => limit;
            public string Inc() { count++; return count + "|" + Open + "|" + (Limit == null) + "|" + seed; }
        }

        public class Shape
        {
            public int Corners = 3;
            public Shape() { Corners = Counted(); }
            protected virtual int Counted() => 1;
        }

        public class Square : Shape
        {
            private int counted = 4;
            private int calls;
            protected override int Counted() { calls++; return counted + calls; }
            public string Says() => Corners + "|" + calls + "|" + counted;
        }

        public class Plain { public int Corners = 3; }

        public class Round : Plain
        {
            private int corners;
            private int start = 5;
            public Round() { corners = Corners + start; }
            public string Says() => Corners + "|" + corners + "|" + start;
        }
        """;

    /// <summary>A field declared with its value is still the instance's own, whatever a member of its name does along the
    /// chain, and still holds what a base's constructor wrote to it.</summary>
    [SkippableTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void AFieldDeclaredWithItsValue_StartsAsCSharpStartsIt(bool typeAnnotations)
    {
        Skip.IfNot(JsExecutor.IsAvailable, "No JS engine available.");
        ModuleGraph.AssertSameAsDotNet(Started, typeAnnotations,
            ("Tally", "var t = new Tally(); t.Inc(); return t.Inc() + \"|\" + new Tally().Count;"),
            ("Square", "return new Square().Says();"),
            ("Round", "return new Round().Says();"));
    }

    private const string Noise = """
        using System;
        using System.Collections.Generic;

        public class Noise
        {
            private uint _seed = 2463534242;
            private uint _kept = 4000000000;
            private int _sets;
            private uint _held = 2463534242;
            private uint Held { get => _held; set { _sets += value > int.MaxValue ? 100 : 1; _held = value; } }

            public string Fields() { for (var i = 0; i < 50; i++) { _seed ^= _seed << 13; _seed ^= _seed >> 17; _seed ^= _seed << 5; } return _seed.ToString(); }
            public string Spelled() { for (var i = 0; i < 50; i++) { _seed = _seed ^ (_seed << 13); _seed = _seed ^ (_seed >> 17); _seed = (_seed ^ _seed << 5) & ~3u; } return _seed.ToString(); }
            public string Locals(uint p) { uint s = _seed; for (var i = 0; i < 50; i++) { s ^= s << 13; s ^= s >> 17; s ^= s << 5; p ^= p << 7; p ^= p >> 9; } return s + "|" + p; }
            public string ThenDivided() { _seed ^= _seed << 1; _seed = _seed / 2; _seed ^= _seed << 2; _seed = _seed + 1; return _seed.ToString(); }
            public string ThenKept() { _seed ^= _seed << 1; _kept = _seed; _seed ^= _seed >> 17; _kept ^= _seed; return _seed + "|" + _kept; }
            public string ThenRead() { _seed ^= _seed << 1; var read = _seed > 2147483648 ? "high" : "low"; _seed ^= _seed >> 17; return read + _seed; }
            public string ThenItself() { _seed ^= _seed << 1; _seed = _seed; return _seed.ToString(); }
            public string ThenBroken(int by)
            {
                int Zero() => 0;
                try { _seed ^= _seed << by; _seed ^= _seed >> 1 / Zero(); }
                catch (DivideByZeroException) { }
                return _seed.ToString();
            }
            public string ThroughASetter() { Held ^= Held << 1; Held ^= Held >> 17; Held ^= Held << 5; return _held + "|" + _sets; }
            public string OfAnother() { var other = new Box(); other.Seed ^= other.Seed << 13; other.Seed ^= other.Seed >> 17; return other.Seed.ToString(); }
            public string OfAnotherEachTime()
            {
                var made = new List<Box>();
                Box Next() { made.Add(new Box()); return made[^1]; }
                var s = _seed;
                Next().Seed = s ^ 1u; Next().Seed = s & 3u;
                return made[0].Seed + "|" + made[1].Seed;
            }
        }

        public class Box { public uint Seed = 2463534242; }
        """;

    /// <summary>Statements that step one unsigned number one after another settle it in the last: what reads it between two of
    /// them as anything but its bits, a sum, a comparison, a copy, a setter or a refusal, reads the settled number.</summary>
    [SkippableTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void StatementsThatStepOneUnsignedNumber_SettleItWhereItIsRead(bool typeAnnotations)
    {
        Skip.IfNot(JsExecutor.IsAvailable, "No JS engine available.");
        string[] calls =
        [
            "Fields()", "Spelled()", "Locals(4000000000)", "ThenDivided()", "ThenKept()", "ThenRead()", "ThenItself()",
            "ThenBroken(1)", "ThroughASetter()", "OfAnother()", "OfAnotherEachTime()",
        ];
        ModuleGraph.AssertSameAsDotNet(Noise, typeAnnotations, [.. calls.Select(call => (call, $"return new Noise().{call};"))]);
    }

    /// <summary>Runs of 32-bit operators, over values whose top bit is set and past it: an operand left unsettled where the
    /// operator around it is no 32-bit one (a sum, a comparison, a division, a text) would show here.</summary>
    [SkippableTheory]
    [InlineData("uint s = 2463534242; for (var i = 0; i < 40; i++) { s ^= s << 13; s ^= s >> 17; s ^= s << 5; } return s.ToString();")]
    [InlineData("uint s = 4294967295; return ((s << 1) ^ (s >> 1)).ToString();")]
    [InlineData("uint s = 4294967295; return ((s << 1 | 1) & s).ToString() + (~s | s);")]
    [InlineData("uint s = 2147483648; return ((s | 1) >> 1).ToString();")]
    [InlineData("uint s = 2147483648; return ((s | 1) + (s ^ 2)).ToString();")]
    [InlineData("uint s = 2147483648; return ((s | 1) / 2.0).ToString();")]
    [InlineData("uint s = 2147483648; return (s | 1) > 5 ? \"more\" : \"less\";")]
    [InlineData("uint s = 4000000000; uint t = 4000000000; return ((s + t) ^ (s * t)).ToString();")]
    [InlineData("uint s = 4000000000; uint t = 4000000000; return ((s + t) >> 3 << 4).ToString();")]
    [InlineData("int s = 2000000000; int t = 2000000000; return ((s + t) ^ (s * t)).ToString();")]
    [InlineData("int s = 2000000000; int t = 2000000000; return ((s + t) >> 3).ToString();")]
    [InlineData("int s = 2000000000; int t = 2000000000; return ((s + t) >>> 3).ToString();")]
    [InlineData("int s = 2000000000; int t = 2000000000; return ((s + t) << 3).ToString();")]
    [InlineData("int s = 1; int t = 33; return (s << t + 2000000000 + 2000000000).ToString();")]
    [InlineData("int s = 2000000000; try { return (checked(s + s) ^ 1).ToString(); } catch (OverflowException) { return \"refused\"; }")]
    [InlineData("uint s = 2147483648; return checked((s ^ 1) + 5).ToString();")]
    [InlineData("byte b = 200; return ((byte)(b << 1) ^ b).ToString();")]
    [InlineData("uint s = 4294967295; long l = 1; return ((s ^ 1) ^ l).ToString();")]
    [InlineData("uint s = 4294967295; ulong l = 1; return ((s << 4) | l).ToString();")]
    public void ARunOfThirtyTwoBitOperators_SettlesToTheSameNumber(string statements)
    {
        Skip.IfNot(JsExecutor.IsAvailable, "No JS engine available.");
        ConformanceRunner.AssertStatementsSameAsDotNet(statements);
    }
}
