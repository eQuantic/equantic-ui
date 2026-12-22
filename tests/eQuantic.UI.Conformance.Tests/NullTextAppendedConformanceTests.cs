using eQuantic.UI.Conformance.Tests.Infrastructure;
using Xunit;

namespace eQuantic.UI.Conformance.Tests;

/// <summary>
/// A text added to a target that holds none starts from the empty text (#2665): <c>s += "a"</c> over a null one is
/// <c>a</c>, where the browser wrote <c>nulla</c>, and <c>n += 1</c> the text <c>1</c>, where it held the number. Whatever the
/// target is, and whatever is added, the target holds a text afterwards.
/// </summary>
public class NullTextAppendedConformanceTests
{
    private const string Types = """
        using System; using System.Collections.Generic;
        #nullable disable
        public class Old { public string Field; public string Add() { string s = null; s += 1; Field += "a"; return s + Field; } }
        #nullable enable
        public class Bag
        {
            public string? Field; public string? Prop { get; set; } public static string? Shared; public Bag? Next; public int Asked;
            public string?[] Items = new string?[2]; public string[] Texts = new string[2];
            public Dictionary<string, string?> Named = new() { ["k"] = null }; public List<string?> Listed = new() { null };
            private string? _held; public string? this[int at] { get => _held; set => _held = value; }
            public Bag Get() { Asked++; return this; }
            public string Own() { Field += "a"; Prop += 1; Texts[0] += 'c'; return Field + Prop + Texts[0]; }
            public string Read() => Texts[0] + "a" + $"{Texts[1]}";
            public string Annotated() { string? s = null; s += 1; s += 2; return s; }
        }
        """;

    private static void Same(bool annotate, params (string Name, string Statements)[] cases) =>
        ModuleGraph.AssertSameAsDotNet(Types, annotate, cases);

    [SkippableTheory, InlineData(true), InlineData(false)]
    public void EachTarget_StartsFromTheEmptyText(bool annotate) => Same(annotate,
        ("a local", "string s = null; s += \"a\"; return s;"),
        ("a local annotated", "return new Bag().Annotated();"),
        ("in code that annotates nothing", "return new Old().Add();"),
        ("a field", "var b = new Bag(); b.Field += \"a\"; return b.Field;"),
        ("a property", "var b = new Bag(); b.Prop += \"a\"; return b.Prop;"),
        ("a static", "Bag.Shared = null; Bag.Shared += \"a\"; return Bag.Shared;"),
        ("its own members", "return new Bag().Own();"),
        ("an array's element", "var b = new Bag(); b.Items[0] += \"a\"; return b.Items[0];"),
        ("an array's element of texts", "var b = new Bag(); b.Texts[0] += \"a\"; return b.Texts[0];"),
        ("an element from the end", "var b = new Bag(); b.Items[^1] += \"a\"; return b.Items[1];"),
        ("a list's element", "var b = new Bag(); b.Listed[0] += \"a\"; return b.Listed[0];"),
        ("a dictionary's entry", "var b = new Bag(); b.Named[\"k\"] += \"a\"; return b.Named[\"k\"];"),
        ("an indexer's", "var b = new Bag(); b[3] += \"a\"; return b[3];"),
        ("a ref", "void Up(ref string? t) { t += \"a\"; } string s = null; Up(ref s); return s;"),
        ("a variable a lambda holds", "string s = null; Action add = () => s += \"a\"; add(); add(); return s;"),
        ("behind a guard", "var b = new Bag(); b?.Field += \"a\"; return b.Field;"),
        ("behind two guards", "var b = new Bag { Next = new Bag() }; b?.Next?.Field += \"a\"; return b.Next.Field;"),
        ("a path behind a guard", "var b = new Bag { Next = new Bag() }; b?.Next.Field += \"a\"; return b.Next.Field;"),
        ("an element behind a guard", "var i = 0; var a = new string[2]; a?[i++] += \"a\"; return a[0] + i;"),
        ("an object", "object o = null; o += \"a\"; string t = null; o += t; return (string)o;"));

    [SkippableTheory, InlineData(true), InlineData(false)]
    public void WhateverIsAdded_LeavesAText(bool annotate) => Same(annotate,
        ("a number", "string s = null; s += 1; s += 2; return s;"),
        ("a char", "string s = null; s += 'c'; return s;"),
        ("a bool", "string s = null; s += true; return s;"),
        ("a null", "string s = null; string t = null; s += t; return s == \"\";"),
        ("a sum", "string s = null; s += 1 + 2; return s;"),
        ("the value it answers", "string s = null; var t = (s += \"a\") + \"b\"; return t + s;"),
        ("a target of a call, once", "var b = new Bag(); b.Get().Field += \"a\"; b.Get().Items[b.Asked - 2] += \"b\"; return b.Field + b.Items[0] + b.Asked;"),
        ("a value that writes the target", "string s = null; string Next() { s = \"x\"; return \"a\"; } s += Next(); return s;"));

    [SkippableFact]
    public void AValueThatAwaits_IsAddedToWhatTheTargetHeldBefore()
    {
        Skip.IfNot(JsExecutor.IsAvailable, "No JS engine available.");
        ConformanceRunner.AssertStatementsSameAsDotNet(
            "string s = null; async Task<string> Next() { await Task.Yield(); s = \"x\"; return \"a\"; } s += await Next(); return s;");
    }

    /// <summary>The elements a new array starts with are null, whatever their type is annotated, read as text too.</summary>
    [SkippableTheory, InlineData(true), InlineData(false)]
    public void AnElementNothingWasWrittenTo_ReadsAsNoText(bool annotate) => Same(annotate,
        ("a concatenation and a hole", "return new Bag().Read();"));

    [SkippableTheory, InlineData(true), InlineData(false)]
    public void ATextIsAddedToAsItWas(bool annotate) => Same(annotate,
        ("a local", "var s = \"x\"; s += 1; s += \"y\"; return s;"),
        ("a number beside it", "var n = 1; n += 2; return n;"),
        ("a delegate beside it", "var log = \"\"; Action add = null; add += () => log += \"a\"; add += () => log += \"b\"; add(); return log;"));
}
