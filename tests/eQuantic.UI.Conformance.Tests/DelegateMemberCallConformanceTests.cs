using eQuantic.UI.Conformance.Tests.Infrastructure;
using Xunit;

namespace eQuantic.UI.Conformance.Tests;

/// <summary>
/// A delegate a member holds is called as the value a read of that member gives (#2847). A tuple's item is an element of an
/// array on the other side, and <c>t.F(4)</c> read a member of that name off the array.
/// </summary>
public class DelegateMemberCallConformanceTests
{
    private const string Source = """
        using System;
        using System.Collections.Generic;
        using System.Linq;
        public class Box
        {
            public (Func<int, int> F, int N) Held = (n => n + 1, 2);
            public (Func<int, int> F, int N) Auto { get; set; } = (n => n + 2, 2);
            public static (Func<int, int> F, int N) Shared = (n => n + 3, 2);
            public (Func<int, int> F, int N) Make() => (n => n + 4, 2);
            public Func<int, int> Invoke = n => n + 5;
            public Func<int, int> Check = n => n + 6;
            public event Func<int, int> Asked;
            public int Go(int n) => Held.F(n) + this.Auto.F(n) + Shared.F(n) + Make().F(n);
            public int Ask(int n) { Asked += x => x * 7; return this.Asked(n); }
        }
        public class Kid : Box { public new Func<int, int> Check = n => n + 60; public int Mine(int n) => Check(n); }
        """;

    [SkippableTheory]
    [InlineData("var t = (F: (Func<int, int>)(n => n * 2), 1); return t.F(4) + \",\" + t.Item1(5) + \",\" + t.F.Invoke(6);")]
    [InlineData("var t = ((Func<int, int>)(n => n * 2), 1); return t.Item1(4);")]
    [InlineData("var b = new Box(); return b.Go(4) + \",\" + b.Held.F(1) + \",\" + b.Auto.F(1) + \",\" + Box.Shared.F(1) + \",\" + b.Make().F(1);")]
    [InlineData("var t = (In: (F: (Func<int, int>)(n => n * 2), 1), 1); return t.In.F(4) + t.Item1.Item1(5);")]
    [InlineData("(Func<int, int> F, int N)? t = (n => n * 2, 1); (Func<int, int> F, int N)? none = null; return t?.F(4) + \",\" + t.Value.F(5) + \",\" + (none?.F(4) is null);")]
    [InlineData("var l = new List<(Func<int, int> F, int N)> { (n => n * 2, 1) }; return l[0].F(4) + l.Select(x => x.F(1)).Sum();")]
    [InlineData("var log = \"\"; var t = (Say: (Action<string>)(s => log += s), 1); t.Say(\"x\"); t.Say(\"y\"); return log;")]
    [InlineData("var t = (Invoke: (Func<int, int>)(n => n * 2), 1); return t.Invoke(4) + new Box().Invoke(4);")] // a member of the name of the call itself
    [InlineData("var a = new { F = (Func<int, int>)(n => n * 2) }; return a.F(4) + new Box().Ask(2);")]
    [InlineData("var k = new Kid(); return k.Check(1) + \",\" + ((Box)k).Check(1) + \",\" + k.Mine(1);")] // the hidden one keeps its own
    public void ADelegateAMemberHolds_IsCalled(string statements)
    {
        ModuleGraph.AssertSameAsDotNet(Source, false, ("case", statements));
        ModuleGraph.AssertSameAsDotNet(Source, true, ("case", statements));
    }
}
