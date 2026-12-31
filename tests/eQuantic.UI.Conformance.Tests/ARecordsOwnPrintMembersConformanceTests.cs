using eQuantic.UI.Conformance.Tests.Infrastructure;
using Xunit;

namespace eQuantic.UI.Conformance.Tests;

/// <summary>
/// A record that declares its own <c>PrintMembers</c>, which is how C# lets one keep a member out of its text, writes its text
/// through it in the browser too, and so does one derived from it (#3176). The twin wrote every public member whatever the
/// record declared, so the text showed what the app meant to hide.
/// </summary>
public class ARecordsOwnPrintMembersConformanceTests
{
    private const string Source = """
        using System;
        using System.Collections.Generic;
        using System.Text;
        public record Secret(string Key) { protected virtual bool PrintMembers(StringBuilder b) { b.Append("***"); return true; } }
        public record Kept(string Key, int N) : Secret(Key);
        public record Further(string Key, int N, float F) : Kept(Key, N);
        public record Nothing(string Key) : Secret(Key);
        public record Both(string Key, int N) : Secret(Key) { protected override bool PrintMembers(StringBuilder b) { if (base.PrintMembers(b)) b.Append(", "); b.Append("N is ").Append(N); return true; } }
        public record None(string Key) { protected virtual bool PrintMembers(StringBuilder b) => false; }
        public record OverNone(string Key, int N) : None(Key);
        public record struct Cut(int A, int B) { private readonly bool PrintMembers(StringBuilder b) { b.Append("A = ").Append(A); return true; } }
        public sealed record Shut(int A) { private bool PrintMembers(StringBuilder b) { b.Append(A); return true; } }
        public record Low(int A, float F);
        public record Mid(int A, int B) : Low(A, 0.1f) { protected override bool PrintMembers(StringBuilder b) { b.Append('['); var any = base.PrintMembers(b); b.Append(']'); return any; } }
        public record High(int A, int B, int C) : Mid(A, B);
        public record Bare;
        public record OverBare(int A) : Bare { protected override bool PrintMembers(StringBuilder b) { b.Append(base.PrintMembers(b)); return false; } }
        public record Lent(int A, int B) : Low(A, 0.1f) { protected override bool PrintMembers(StringBuilder b) { Func<StringBuilder, bool> print = base.PrintMembers; b.Append('<'); var any = print(b); b.Append('>'); return any; } }
        public record LentBare(int A) : Bare { protected override bool PrintMembers(StringBuilder b) { Func<StringBuilder, bool> print = base.PrintMembers; b.Append(print(b)); return false; } }
        public record LentOwn(string Key, int N) : Secret(Key) { protected override bool PrintMembers(StringBuilder b) { Func<StringBuilder, bool> print = base.PrintMembers; return print(b); } }
        public record Said(int A) { public string Say() { var b = new StringBuilder(); var any = PrintMembers(b); return b.ToString() + any; } }
        public record SaidBelow(int A, float F) : Said(A);
        public record SaidNothing { public string Say() { var b = new StringBuilder(); return PrintMembers(b) + b.ToString(); } }
        public record Texted(string Key) { protected virtual bool PrintMembers(StringBuilder b) { b.Append("no"); return true; } public override string ToString() => "own"; }
        public record BelowTexted(string Key, int N) : Texted(Key);
        public record Shaped(int A) { public string PrintMembers(int depth) => "d" + depth; public string Say() => PrintMembers(2); }
        public record ShapedBelow(string Key) : Secret(Key) { public string PrintMembers(int depth) => "d" + depth; public string Say() => PrintMembers(3); }
        public record ShapedByType(int A) { public bool PrintMembers<T>(StringBuilder b) { b.Append("typed"); return true; } public string Say() { var b = new StringBuilder(); PrintMembers<int>(b); return b.ToString(); } }
        public record ShapedByRef(int A) { public bool PrintMembers(ref StringBuilder b) { b.Append("lent"); return true; } public string Say() { var b = new StringBuilder(); PrintMembers(ref b); return b.ToString(); } }
        public record Alone(string Key) { protected virtual bool PrintMembers(StringBuilder b) { b.Append("alone"); return true; } public virtual bool Equals(Alone? other) => other is not null; public override int GetHashCode() => 1; }
        public record Quoted(string Key, int N) : Secret(Key) { public override string ToString() => "of " + base.ToString(); }
        public record Hides(int A, float F, int B) : Low(A, F) { protected override bool PrintMembers(StringBuilder b) { b.Append("hidden"); return true; } public override string ToString() => "of " + base.ToString(); }
        public record Closed(int A, float F, int B) : Low(A, F) { public sealed override string ToString() => "of " + base.ToString(); }
        public record Under(int A, float F, int B) : Closed(A, F, B) { protected override bool PrintMembers(StringBuilder b) { b.Append("under"); return true; } }
        public record UnderIt(int A, float F, int B, int C) : Under(A, F, B);
        public record ShapedBeside(int A) { protected virtual bool PrintMembers(StringBuilder b) { b.Append(PrintMembers(4)); return true; } public string PrintMembers(int depth) => "d" + depth; }
        """;

    [SkippableTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void ItsTextIsWhatItPrints(bool typeAnnotations) =>
        ModuleGraph.AssertSameAsDotNet(Source, typeAnnotations,
            ("itself", "return new Secret(\"k\").ToString();"),
            ("in a text and a sum", "return $\"{new Secret(\"k\")}\" + new Secret(\"k\");"),
            ("held as an object", "object o = new Secret(\"k\"); return o + \"|\" + new List<object> { new Kept(\"k\", 1) }[0];"),
            ("one that answers false", "return new None(\"k\").ToString() + new OverNone(\"k\", 2);"),
            ("a record struct", "return new Cut(1, 2).ToString() + $\"{new Cut(3, 4)}\";"),
            ("a sealed record", "return new Shut(1).ToString();"),
            ("a record that writes nothing else of the runtime's", "return new Alone(\"k\").ToString();"),
            ("a record with a ToString of its own", "return new Texted(\"k\").ToString() + new BelowTexted(\"k\", 2);"));

    [SkippableTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void OneDerivedFromItPrintsItsBasesFirst(bool typeAnnotations) =>
        ModuleGraph.AssertSameAsDotNet(Source, typeAnnotations,
            ("one that declares none", "return new Kept(\"k\", 2).ToString() + new Further(\"k\", 2, 0.1f);"),
            ("one with nothing of its own", "return new Nothing(\"k\").ToString();"),
            ("one that calls the base's", "return new Both(\"k\", 2).ToString();"),
            ("one over a base that declares none", "return new Mid(1, 2).ToString() + new High(1, 2, 3) + new Low(4, 0.2f);"),
            ("one that takes the base's as a delegate", "return new Lent(1, 2).ToString() + new LentBare(3) + new LentOwn(\"k\", 4);"),
            ("one over a base with no members", "return new OverBare(1).ToString() + new Bare();"));

    [SkippableTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void ABasesTextIsWhatTheObjectPrints(bool typeAnnotations) =>
        ModuleGraph.AssertSameAsDotNet(Source, typeAnnotations,
            ("over a base that declares one", "return new Quoted(\"k\", 2).ToString();"),
            ("in a record that declares one", "return new Hides(1, 0.1f, 2).ToString();"),
            ("where nothing declares one", "return new Closed(1, 0.1f, 2).ToString();"),
            ("in one below the record that asks", "return new Under(1, 0.1f, 2).ToString() + new UnderIt(1, 0.1f, 2, 3);"));

    [SkippableTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void TheOneCSharpWritesIsCalledToo(bool typeAnnotations) =>
        ModuleGraph.AssertSameAsDotNet(Source, typeAnnotations,
            ("by the record", "return new Said(1).Say() + new Said(1);"),
            ("by a base, over a derived record", "return new SaidBelow(1, 0.1f).Say() + new SaidBelow(2, 1.5f);"),
            ("by a record with no members", "return new SaidNothing().Say() + new SaidNothing();"));

    [SkippableTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void AnotherMethodOfItsNameIsAnother(bool typeAnnotations) =>
        ModuleGraph.AssertSameAsDotNet(Source, typeAnnotations,
            ("in a record that declares none", "return new Shaped(1).Say() + new Shaped(1);"),
            ("one of a type parameter", "return new ShapedByType(1).Say() + new ShapedByType(2);"),
            ("one that takes a variable", "return new ShapedByRef(1).Say() + new ShapedByRef(2);"),
            ("in one derived from one that does", "return new ShapedBelow(\"k\").Say() + new ShapedBelow(\"k\");"),
            ("beside its own", "return new ShapedBeside(1).PrintMembers(5) + new ShapedBeside(1);"));
}
