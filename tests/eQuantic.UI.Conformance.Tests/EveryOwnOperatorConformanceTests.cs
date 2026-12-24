using eQuantic.UI.Conformance.Tests.Infrastructure;
using Xunit;

namespace eQuantic.UI.Conformance.Tests;

/// <summary>
/// The operators of a type's own that no twin carried (#2898): a shift, <c>&amp;</c>, <c>|</c> and <c>^</c>, which JavaScript's
/// own operator answered with a number, and <c>operator true</c> and <c>operator false</c>, which a condition and
/// <c>&amp;&amp;</c> and <c>||</c> over the type ask, where JavaScript found every object true.
/// </summary>
public class EveryOwnOperatorConformanceTests
{
    private const string Source = """
        using System;
        using System.Collections.Generic;
        using System.Linq;
        using eQuantic.UI.Primitives;
        public readonly struct Plain
        {
            public readonly int X;
            public Plain(int x) { X = x; }
            public static int operator <<(Plain a, int n) => a.X + n;
            public static int operator >>(Plain a, int n) => a.X - n;
            public static int operator >>>(Plain a, int n) => a.X * n;
            public static int operator &(Plain a, Plain b) => a.X + b.X;
            public static int operator |(Plain a, Plain b) => a.X * b.X;
            public static int operator ^(Plain a, Plain b) => a.X - b.X;
        }
        public record struct Mark(int X)
        {
            public static Mark operator <<(Mark a, int n) => new(a.X + n);
            public static Mark operator >>(Mark a, int n) => new(a.X - n);
            public static Mark operator >>>(Mark a, int n) => new(a.X * n);
            public static Mark operator &(Mark a, Mark b) => new(a.X + b.X);
            public static Mark operator |(Mark a, Mark b) => new(a.X * b.X);
            public static Mark operator ^(Mark a, Mark b) => new(a.X - b.X);
            public static Mark operator +(Mark a, Mark b) => new(a.X + b.X);
        }
        public struct Turned
        {
            public int X;
            public static int operator <<(Turned a, int n) => a.X + n;
            public static int operator |(Turned a, Turned b) => a.X + b.X;
            public static int operator +(Turned a, int n) => a.X + n;
            public static implicit operator Turned(int x) => new() { X = x };
        }
        public readonly record struct Right(int V)
        {
            public static int operator |(long a, Right b) => (int)(a * 10) + b.V;
            public static int operator +(long a, Right b) => (int)(a * 10) + b.V;
        }
        public struct Maybe
        {
            public int V;
            public static bool operator true(Maybe? a) => a is { V: > 0 };
            public static bool operator false(Maybe? a) => a is { V: < 0 };
            public static Maybe operator &(Maybe a, Maybe b) => new() { V = a.V + b.V };
            public static Maybe operator |(Maybe a, Maybe b) => new() { V = a.V * b.V };
        }
        public class Tested { public int V; public static bool operator true(Tested a) => a.V > 2; public static bool operator false(Tested a) => a.V < 0; }
        public class Joined : Tested
        {
            public static Joined operator &(Joined a, Joined b) => new() { V = a.V + b.V };
            public static Joined operator |(Joined a, Joined b) => new() { V = a.V * b.V };
        }
        public interface ITested { int V { get; } public static bool operator true(ITested a) => a.V > 2; public static bool operator false(ITested a) => a.V < 0; }
        public interface IJoined : ITested
        {
            public static IJoined operator &(IJoined a, IJoined b) => new Seam { V = a.V + b.V };
            public static IJoined operator |(IJoined a, IJoined b) => new Seam { V = a.V * b.V };
        }
        public class Seam : IJoined { public int V { get; init; } }
        public class Chain
        {
            public List<string> Names = new();
            public static Chain operator <<(Chain chain, string name) { chain.Names.Add(name); return chain; }
            public static string operator |(Chain chain, string mark) => string.Join(mark, chain.Names);
        }
        public class Answer
        {
            public string Text;
            public Answer(string text) { Text = text; }
            public static bool operator true(Answer a) => a.Text[0] == 'y';
            public static bool operator false(Answer a) => a.Text[0] == 'n';
            public static Answer operator &(Answer a, Answer b) => new Answer(a.Text + "&" + b.Text);
            public static Answer operator |(Answer a, Answer b) => new Answer(a.Text + "|" + b.Text);
        }
        public class Badge : StatelessComponent
        {
            public int Count { get; init; }
            public static int operator +(Badge a, int n) => a.Count + n;
            public static Badge operator |(Badge a, Badge b) => new() { Count = a.Count + b.Count };
            public static bool operator true(Badge a) => a.Count > 0;
            public static bool operator false(Badge a) => a.Count == 0;
            public static explicit operator string(Badge a) => "n" + a.Count;
            public int More() => this + 2;
            public override VisualNode Build(ComponentContext context) => new Text((string)this, TypeRole.BodyM);
        }
        public class Dot : Badge { }
        public class Certain : Answer { public Certain(string text) : base(text) { } }
        public class Holder { public Mark M = new(3); public Mark? Q = new Mark(4); public Holder Next; public Func<int, int> Step = n => n + 1; public int Reads; public Holder Read { get { Reads++; return Next; } } private readonly Mark[] _marks = { new(1), new(2) }; public Mark this[int at] { get => _marks[at]; set => _marks[at] = value; } }
        """;

    /// <summary>Each case, with annotations and without.</summary>
    public static TheoryData<string, bool> Cases()
    {
        var cases = new TheoryData<string, bool>();
        foreach (var statements in Statements) { cases.Add(statements, false); cases.Add(statements, true); }
        return cases;
    }

    private static readonly string[] Statements =
    [
        // The issue's rows, of a struct, and of a class whose operator writes it.
        "var a = new Plain(3); return (a << 2) + \",\" + (a >> 1) + \",\" + (a >>> 2);",
        "var a = new Plain(3); var b = new Plain(2); return (a & b) + \",\" + (a | b) + \",\" + (a ^ b);",
        "var c = new Chain() << \"a\" << \"b\"; return c | \"!\";",
        // Each one's compound, on a local, a field and an indexer's entry.
        "var a = new Mark(3); a <<= 2; a |= new Mark(1); a &= new Mark(7); a ^= new Mark(2); a >>= 1; a >>>= 2; return a.X;",
        "var h = new Holder(); h.M <<= 2; h.M &= new Mark(1); h[1] <<= 5; h[0] |= new Mark(4); return h.M.X + \",\" + h[0].X + \",\" + h[1].X;",
        // Lifted, over a value and over none.
        "Mark? a = new Mark(3); Mark? n = null; return (a & a)?.X + \",\" + ((a & n) is null) + \",\" + (a << 1)?.X + \",\" + ((n << 1) is null);",
        "Mark? a = new Mark(3); Mark? n = null; n &= a; a <<= 1; return (n is null) + \",\" + a?.X;",
        // Behind `?.`, as anywhere: a member, a nullable one, a member of a member, an array's element, and none.
        "var h = new Holder { Next = new Holder() }; Holder none = null; h?.M <<= 2; h?.M |= new Mark(2); h?.M += new Mark(1); h?.Q |= new Mark(2); h?.Next?.M |= new Mark(5); h?.Next.M <<= 1; none?.M <<= 2; return h.M.X + \",\" + h.Q?.X + \",\" + h.Next.M.X;",
        "var marks = new[] { new Mark(1), new Mark(2) }; var i = 0; marks?[i++] <<= 2; marks?[i] |= new Mark(3); return marks[0].X + \",\" + marks[1].X + \",\" + i;",
        "var h = new Holder { Next = new Holder() }; h?.Read.M <<= 2; h?.Next?.Step += n => n * 5; return h.Next.M.X + \",\" + h.Reads + \",\" + h.Next.Step(4);",
        // An operator that takes or answers another type than the target's, on its way in and back.
        "Turned c = 3; c <<= 2; c |= c; c += 2; return c.X;",
        "var i = 3; i |= new Right(4); i += new Right(1); return i;",
        "Turned? c = new Turned { X = 3 }; Turned? n = null; c <<= 2; n <<= 2; return c?.X + \",\" + (n is null);",
        // `&&` and `||` over a nullable value, whose tests take the null and whose `&` and `|` do not.
        "Maybe? a = new Maybe { V = 1 }; Maybe? b = new Maybe { V = 5 }; Maybe? n = null; return ((a && n) is null) + \",\" + ((n || a) is null) + \",\" + (a && b)?.V + \",\" + (n || b)?.V + \",\" + (n ? 1 : 2) + (a ? 1 : 2);",
        // The tests a base declares.
        "var a = new Joined { V = 1 }; var b = new Joined { V = 5 }; return (a && b).V + \",\" + (a || b).V + \",\" + (b || a).V;",
        "IJoined a = new Seam { V = 1 }; IJoined b = new Seam { V = 5 }; return (a && b).V + \",\" + (a || b).V + \",\" + (b || a).V + \",\" + (a ? 1 : 2);",
        // The truth of a value, in each place C# asks it.
        "var y = new Answer(\"yes\"); var n = new Answer(\"no\"); var m = new Answer(\"maybe\"); return (y ? 1 : 2) + \",\" + (n ? 1 : 2) + \",\" + (m ? 1 : 2);",
        "var n = new Answer(\"no\"); if (n) return \"true\"; else if ((new Answer(\"yes\"))) return \"else\"; return \"none\";",
        "var count = 0; var a = new Answer(\"yes\"); while (a) { count++; if (count > 2) a = new Answer(\"no\"); } do { count++; } while (a); for (; a;) count++; return count;",
        "object o = new Answer(\"no\"); return o switch { Answer a when a => 1, Answer => 2, _ => 3 };",
        // Through a derived class, whose base declares it.
        "Answer n = new Certain(\"no\"); var c = new Certain(\"no\"); return (n ? 1 : 2) + \",\" + (c ? 1 : 2);",
        // A component's own, whose twin had none.
        "var a = new Badge { Count = 2 }; var none = new Badge(); return (a + 1) + \",\" + a.More() + \",\" + (string)(a | a) + \",\" + (none ? 1 : 2) + \",\" + (none || a).Count + \",\" + (new Dot { Count = 4 } + 1);",
        // `&&` and `||`: which side answers, and what is evaluated.
        "var y = new Answer(\"yes\"); var n = new Answer(\"no\"); return (y && n).Text + \",\" + (n && y).Text + \",\" + (y || n).Text + \",\" + (n || y).Text;",
        "var log = \"\"; Answer Of(string s) { log += s + \";\"; return new Answer(s); } var a = Of(\"no\") && Of(\"1\"); var b = Of(\"yes\") || Of(\"2\"); var c = Of(\"yes\") && Of(\"3\"); var d = Of(\"no\") || Of(\"4\"); return log + a.Text + b.Text + c.Text + d.Text;",
        "var y = new Answer(\"yes\"); var n = new Answer(\"no\"); if (n && y) return \"and\"; if (n || n) return \"or\"; return y && y || n ? \"chain\" : \"none\";",
        "var y = new Answer(\"yes\"); var before = y; var r = y || (y = new Answer(\"no\")); return r.Text + \",\" + ReferenceEquals(r, before) + \",\" + y.Text;",
    ];

    [SkippableTheory, MemberData(nameof(Cases))]
    public void AnOperatorOfTheTypesOwn_IsCalled(string statements, bool annotate) =>
        ModuleGraph.AssertSameAsDotNet(Source, annotate, ("case", statements));
}
