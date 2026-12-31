using eQuantic.UI.Conformance.Tests.Infrastructure;
using Xunit;

namespace eQuantic.UI.Conformance.Tests;

/// <summary>
/// A value whose type never says what its text is writes the type's full name, as Object.ToString and
/// ValueType.ToString do (#570): a plain struct's twin wrote a record's text, and a plain class's
/// JavaScript's <c>[object Object]</c>. A record keeps the text it synthesizes, and a type that declares
/// ToString, or derives it from a base that does, keeps its own. Run through the module graph an app's
/// build writes, where a type has the namespace it is declared in.
/// </summary>
public class DefaultTextConformanceTests
{
    private const string Source = """
        namespace My.App
        {
            public struct Pt { public int X; }
            public class Plain { public int X = 1; }
            public class Outer { public struct In { public int Y; } }
            public class Named { public override string ToString() => "named"; }
            public class FromNamed : Named { }
            public class Base { }
            public class Derived : Base { }
            public record Rec(int A);
            public class Quoted { public override string ToString() => "[" + base.ToString() + "]"; public string Name() => base.ToString(); }
            public class OverQuoted : Quoted { }
            public abstract class Shape<T> { public override string ToString() => "[" + base.ToString() + "]"; }
            public class Round : Shape<int> { }
            public class OverNamed : Named { public override string ToString() => "over " + base.ToString(); }
            public class OverPlain : Base { public override string ToString() => $"<{base.ToString()}>"; }
            public class Lazily { private readonly System.Func<string> _text; public Lazily() { _text = () => base.ToString(); } public string Text() => _text(); }
            public struct Framed { public int X; public override string ToString() => "{" + base.ToString() + "}"; }
            public record Written(int A) { public override string ToString() => A + base.ToString(); }
            public record OverRec(int B) : Rec(B) { public override string ToString() => "of " + base.ToString(); }
            public record OverOver(int C) : OverRec(C) { public override string ToString() => "over " + base.ToString(); }
            public record Sealed(double V) { public sealed override string ToString() => "sealed " + V; }
            public record OverSealed(float W) : Rec(1) { public sealed override string ToString() => base.ToString() + "!"; }
            public record Last(string? N) : OverSealed(0.1f);
            public record struct Spot(int A) { public override string ToString() => A + base.ToString(); }
            public class Handed { public System.Func<string> Text() => base.ToString; public System.Func<object?, bool> Is() => base.Equals; public System.Func<int> Hash() => base.GetHashCode; }
            public class OverHanded : Named { public System.Func<string> Text() => base.ToString; public override string ToString() => "over"; }
            public class Hiding { public new string ToString() => "hidden"; public new bool Equals(object? other) => other is null; public new int GetHashCode() => 7; }
            public class OverHiding : Hiding { public System.Func<string> Text() => base.ToString; public System.Func<object?, bool> Is() => base.Equals; public System.Func<int> Hash() => base.GetHashCode; }
            public class Keeper { public override string ToString() => "kept"; public class In : Base { public string Name() => base.ToString() ?? ""; } }
            public class Marked { public override string ToString() => "*" + base.ToString(); }
            public class Boxed<T> : Marked { public override string ToString() => "boxed"; }
            public struct Pair
            {
                public int X;
                public double Y;
                public override bool Equals(object? other) => base.Equals(other);
                public override int GetHashCode() => X;
                public System.Func<object?, bool> Is() => base.Equals;
            }
            public struct Plainly { public int X; public bool Is(object? other) => base.Equals(other); }
            public struct Typed : System.IEquatable<Typed>
            {
                public int X;
                public bool Equals(Typed other) => true;
                public override bool Equals(object? other) => other is Typed t && Equals(t);
                public override int GetHashCode() => 0;
                public bool Is(object? other) => base.Equals(other);
            }
            public class Moved : System.EventArgs { public int By = 2; public override string ToString() => "[" + base.ToString() + "]" + base.Equals(this) + base.Equals(new Moved()); }
            public class Same { public override string ToString() => base.Equals(this) + "|" + base.Equals(new Same()) + "|" + (base.GetHashCode() == base.GetHashCode()); }
        }
        public struct Bare { }
        """;

    private static readonly (string Name, string Statements)[] Cases =
    [
        ("a plain struct writes its full name", "return new My.App.Pt().ToString();"),
        ("a plain class writes its full name", "return new My.App.Plain().ToString() + \"|\" + new My.App.Plain();"),
        ("a nested struct writes its owner and itself", "return new My.App.Outer.In().ToString();"),
        ("a type that declares its text keeps it, and so does one over it", "return new My.App.Named() + \"|\" + new My.App.FromNamed();"),
        ("a class over a plain base writes its own name", "My.App.Base b = new My.App.Derived(); return b.ToString() + \"|\" + new My.App.Base();"),
        ("a record keeps its own text", "return new My.App.Rec(1).ToString();"),
        ("a class's base text is its name, and one over it answers its own", "return new My.App.Quoted() + \"|\" + new My.App.OverQuoted() + \"|\" + new My.App.OverQuoted().Name();"),
        ("an abstract generic base's text is the name of what derives from it", "return new My.App.Round().ToString();"),
        ("a base of the app's writes its own text", "return new My.App.OverNamed().ToString() + new My.App.OverPlain();"),
        ("inside a function of the class's", "return new My.App.Lazily().Text();"),
        ("a struct's base text is its name", "return new My.App.Framed { X = 1 }.ToString();"),
        ("a record's base text is its name, and one over another the other's", "return new My.App.Written(1) + \"|\" + new My.App.OverRec(2) + \"|\" + new My.App.Spot(3);"),
        ("a record's base text prints what the record is, one derived from the one that asks included",
            "return new My.App.OverOver(3) + \"|\" + new My.App.OverSealed(0.2f) + \"|\" + new My.App.Last(\"n\") + \"|\" + new My.App.Last(null) + \"|\" + new My.App.Sealed(1.5);"),
        ("the base's text handed on as a delegate", "return new My.App.Handed().Text()() + \"|\" + new My.App.OverHanded().Text()();"),
        ("the base's other members handed on as delegates",
            "var a = new My.App.Handed(); return a.Is()(a) + \"|\" + a.Is()(new My.App.Handed()) + \"|\" + a.Is()(null) + \"|\" + (a.Hash()() == a.GetHashCode());"),
        ("a base's members that hide Object's handed on as delegates",
            "var a = new My.App.OverHiding(); return a.Text()() + \"|\" + a.Is()(null) + \"|\" + a.Is()(a) + \"|\" + a.Hash()();"),
        ("a type nested in one that asks nothing, and a generic one with a text of its own over one that asks",
            "return new My.App.Keeper() + \"|\" + new My.App.Keeper.In().Name() + \"|\" + new My.App.Boxed<int>();"),
        ("a struct whose Equals asks its base compares its fields",
            "var a = new My.App.Pair { X = 1, Y = double.NaN }; return a.Equals(new My.App.Pair { X = 1, Y = double.NaN }) + \"|\" + a.Equals(new My.App.Pair { X = 2 }) + \"|\" + a.Equals(null) + \"|\" + a.Equals(\"a\") + \"|\" + a.Is()(a);"),
        ("a struct's base compares its fields whatever its own Equals says",
            "return new My.App.Typed { X = 1 }.Is(new My.App.Typed { X = 2 }) + \"|\" + new My.App.Typed { X = 1 }.Equals((object)new My.App.Typed { X = 2 }) + \"|\" + new My.App.Plainly { X = 3 }.Is(new My.App.Plainly { X = 3 });"),
        ("a class over an EventArgs, which gives it nothing", "return new My.App.Moved().ToString();"),
        ("the base's other members", "return new My.App.Same().ToString();"),
        ("a type in no namespace writes its name", "return new Bare().ToString() + \"|\" + $\"{new My.App.Pt()}\";"),
    ];

    [SkippableTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void AValueWhoseTypeSaysNothingOfItsText_WritesItsFullName(bool typeAnnotations) =>
        ModuleGraph.AssertSameAsDotNet(Source, typeAnnotations, Cases);
}
