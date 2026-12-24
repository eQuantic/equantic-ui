using eQuantic.UI.Conformance.Tests.Infrastructure;
using Xunit;

namespace eQuantic.UI.Conformance.Tests;

/// <summary>
/// <c>&amp;</c>, <c>|</c> and <c>^</c> over a <c>bool?</c> are C#'s three-valued logic (#2907): a value that is not there is one it
/// does not know, so <c>null &amp; false</c> is false and <c>null | true</c> is true. JavaScript's own operators answered 0 and 1.
/// </summary>
public class NullableBoolLogicConformanceTests
{
    private const string Source = """
        using System;
        using System.Collections.Generic;
        public class Form
        {
            public bool? Ok;
            public bool On;
            public Form Next;
            private readonly Dictionary<string, bool?> _flags = new() { ["a"] = null, ["b"] = true };
            public bool? this[string name] { get => _flags[name]; set => _flags[name] = value; }
            public Dictionary<string, bool?> Flags => _flags;
        }
        public static class All { public static readonly bool?[] Values = { true, false, null }; public static string Say(bool? value) => value is null ? "null" : value.ToString(); }
        """;

    [SkippableTheory]
    [InlineData("var text = \"\"; foreach (var a in All.Values) foreach (var b in All.Values) text += All.Say(a & b) + \" \"; return text;")]
    [InlineData("var text = \"\"; foreach (var a in All.Values) foreach (var b in All.Values) text += All.Say(a | b) + \" \"; return text;")]
    [InlineData("var text = \"\"; foreach (var a in All.Values) foreach (var b in All.Values) text += All.Say(a ^ b) + \" \"; return text;")]
    [InlineData("var text = \"\"; foreach (var a in All.Values) foreach (var b in All.Values) { var c = a; c &= b; var d = a; d |= b; var e = a; e ^= b; text += All.Say(c) + All.Say(d) + All.Say(e) + \" \"; } return text;")]
    [InlineData("bool? n = null; var yes = true; return All.Say(n & yes) + All.Say(yes | n) + All.Say(n & false) + All.Say(n ^ yes) + ((n | yes) == true) + (true & yes);")] // one side a bool
    [InlineData("var f = new Form(); f.Ok &= false; f[\"a\"] |= true; f.Flags[\"b\"] ^= true; return All.Say(f.Ok) + All.Say(f[\"a\"]) + All.Say(f[\"b\"]);")]
    [InlineData("var log = \"\"; bool? Of(bool? v, string s) { log += s; return v; } var r = Of(false, \"a\") & Of(null, \"b\"); var q = Of(true, \"c\") | Of(null, \"d\"); return log + All.Say(r) + All.Say(q);")] // both sides run
    [InlineData("var f = new Form { Next = new Form() }; Form none = null; f?.Ok |= true; f?.On |= true; f?.Next?.Ok &= false; f?.Next.On ^= true; none?.Ok |= true; return All.Say(f.Ok) + All.Say(f.On) + All.Say(f.Next.Ok) + All.Say(f.Next.On);")] // behind `?.`
    [InlineData("bool?[] all = { null, true }; all?[0] |= true; all?[1] ^= true; return All.Say(all[0]) + All.Say(all[1]);")]
    [InlineData("var text = \"\"; foreach (var a in All.Values) text += All.Say(!a) + \" \"; return text;")] // `!` of none is none
    public void ALiftedLogicalOperator_AnswersAsDotNet(string statements)
    {
        ModuleGraph.AssertSameAsDotNet(Source, false, ("case", statements));
        ModuleGraph.AssertSameAsDotNet(Source, true, ("case", statements));
    }
}
