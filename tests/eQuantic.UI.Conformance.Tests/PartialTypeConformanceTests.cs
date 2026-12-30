using eQuantic.UI.Conformance.Tests.Infrastructure;
using Xunit;

namespace eQuantic.UI.Conformance.Tests;

/// <summary>
/// A <c>partial</c> type is one type, in as many declarations as it is written (#3287): each case runs with its halves in
/// one file and with each half in a file of its own, and answers as .NET does. eqc wrote a module for each declaration, so
/// what the second one held was in no module a page loads.
/// </summary>
public class PartialTypeConformanceTests
{
    /// <summary>What stands between two halves of a case.</summary>
    private const string Half = "//---";

    /// <summary>Each case: what it holds, its halves, and the statements that ask it.</summary>
    public static TheoryData<string, string, string> Types => new()
    {
        { "a class's methods", "public partial class T { public int A() => 1; }//---public partial class T { public int B() => A() + 2; }",
            "return new T().A() + new T().B();" },
        { "a class's fields, started half by half",
            "public static class Log { public static string Said = \"\"; public static int Say(string s) { Said += s; return Said.Length; } }"
            + " public partial class T { public int A = Log.Say(\"a\"); public int B = Log.Say(\"b\"); }"
            + "//---public partial class T { public int C = Log.Say(\"c\"); public T() { Log.Say(\"!\"); } }//---public partial class T { public int D = Log.Say(\"d\"); }",
            "Log.Said = \"\"; var t = new T(); return Log.Said + t.A + t.B + t.C + t.D;" },
        { "a class's constructor and the state it sets", "public partial class T { private readonly int _n; public int Twice => _n * 2; }"
            + "//---public partial class T { public T(int n) { _n = n; } public int N { get => _n; } }", "var t = new T(4); return t.Twice + t.N;" },
        { "a base the second half names", "public class Root { public virtual string Name() => \"root\"; public int Seven = 7; }"
            + " public partial class T { public string Told() => Name() + Seven; }//---public partial class T : Root { public override string Name() => \"t\" + base.Name(); }",
            "Root r = new T(); return new T().Told() + r.Name();" },
        { "a base handed arguments by a primary constructor in the second half", "public class Root(int n) { public int Held => n; }"
            + " public partial class T { public int More() => Held + 1; }//---public partial class T(int n) : Root(n * 2) { public int Given => n; }",
            "var t = new T(3); return t.More() * 10 + t.Given;" },
        { "a primary constructor's parameter read in the other half", "public partial class T { public int Twice() => n * 2; public int Start = 1; }"
            + "//---public partial class T(int n) { public int Given() => n; }", "return new T(5).Twice() + new T(6).Given();" },
        { "an interface the second half takes", "public interface INamed { string Name { get; } string Greeting() => \"hi \" + Name; }"
            + " public partial class T { public string Name => \"t\"; }//---public partial class T : INamed { }", "INamed n = new T(); return n.Greeting();" },
        { "a static class's functions", "public static partial class T { public static int One() => 1; }//---public static partial class T { public static int Two() => One() + 1; }",
            "return T.One() + T.Two();" },
        { "a static class only one half says is static", "static partial class T { public static int One() => 1; }//---partial class T { public static int Two() => One() + 1; }",
            "return T.One() + T.Two();" },
        { "a static class's fields and static constructor", "public static partial class T { public static int X = 2; public static int Y; }"
            + "//---public static partial class T { static T() { X += 5; Y = X * Z; } public static int Z = 3; }", "return T.X * 100 + T.Y * 10 + T.Z;" },
        { "a static class's constants", "public static partial class T { public const int A = 2; }//---public static partial class T { public const int B = A * 3; public static int Sum() => A + B; }",
            "return T.Sum() + T.B;" },
        { "a record", "public partial record T(int A) { public int Twice => A * 2; }//---public partial record T { public string B { get; init; } = \"b\"; public string Both() => A + B; }",
            "var t = new T(2) { B = \"x\" }; var u = t with { A = 3 }; return t.Both() + u.Both() + (t == new T(2)) + (t == new T(2) { B = \"x\" }) + t.Twice;" },
        { "a record as text", "public partial record T { public int A { get; init; } = 1; }//---public partial record T { public int B { get; init; } = 2; }",
            "return new T().ToString() + new T { B = 5 };" },
        { "a record whose second half has its parameters", "public partial record T { public int C { get; init; } = 3; }//---public partial record T(int A, int B) { public int Sum => A + B + C; }",
            "var t = new T(1, 2); var (a, b) = t; return t.Sum * 100 + a * 10 + b;" },
        { "a struct", "public partial struct T { public int X; public void Step() => X++; }//---public partial struct T { public int Y; public readonly int Sum() => X + Y; }",
            "var t = new T { X = 1, Y = 2 }; var u = t; u.Step(); return t.Sum() * 10 + u.Sum();" },
        { "operators and a conversion", "public readonly partial record struct T(int N) { public static T operator +(T a, T b) => new(a.N + b.N); }"
            + "//---public readonly partial record struct T { public static T operator -(T a) => new(-a.N); public static implicit operator int(T t) => t.N; }",
            "int n = -(new T(2) + new T(3)); return n;" },
        { "an indexer and an event", "public partial class T { private readonly int[] _items = [1, 2, 3]; public int this[int i] => _items[i]; }"
            + "//---public partial class T { public event System.Action<int>? Read; public void Tell(int i) => Read?.Invoke(this[i]); }",
            "var t = new T(); var seen = 0; t.Read += n => seen += n; t.Tell(1); t.Tell(2); return seen;" },
        { "a partial method and a partial property", "public partial class T { public partial int Twice(int n); public partial int Level { get; set; } }"
            + "//---public partial class T { public partial int Twice(int n) => n * 2; private int _level = 1; public partial int Level { get => _level; set => _level = value * 2; } }",
            "var t = new T(); t.Level = 4; return t.Twice(3) * 100 + t.Level;" },
        { "an extension class", "public static partial class T { public static int Plus(this int a, int b) => a + b; }//---public static partial class T { public static int Times(this int a, int b) => a.Plus(0) * b; }",
            "return 3.Plus(4) + 3.Times(4);" },
        { "an interface's statics", "public partial interface T { static int One() => 1; static int X; }//---public partial interface T { static T() { X = 5; } static int Two() => One() + 1; }",
            "return T.One() + T.Two() * 10 + T.X * 100;" },
        { "a nested type of the second half", "public partial class T { public int Read() => new Part { N = 4 }.Twice(); }//---public partial class T { public class Part { public int N; public int Twice() => N * 2; } }",
            "return new T().Read() + new T.Part { N = 1 }.N;" },
        { "a nested type divided itself", "public partial class T { public partial class Part { public int A() => 1; } }//---public partial class T { public partial class Part { public int B() => A() + 1; } }",
            "return new T.Part().A() + new T.Part().B();" },
        { "a generic class", "public partial class T<V> { public V? Held; public T<V> Hold(V v) { Held = v; return this; } }//---public partial class T<V> { public string Told() => \"<\" + Held + \">\"; }",
            "return new T<int>().Hold(3).Told() + new T<string>().Hold(\"x\").Told();" },
        { "an abstract class only one half says is abstract", "public abstract partial class Root { public int Twice() => N() * 2; }//---public partial class Root { public abstract int N(); }"
            + " public class T : Root { public override int N() => 4; }", "return new T().Twice();" },
        { "a half with nothing in it", "public partial class T { }//---public partial class T { public int N = 4; }", "return new T().N;" },
    };

    [Theory]
    [MemberData(nameof(Types))]
    public void AnswersAsInDotNet_WithItsHalvesInOneFile(string what, string halves, string asked) =>
        ModuleGraph.AssertSameAsDotNet(halves.Replace(Half, "\n"), typeAnnotations: true, (what, asked));

    [Theory]
    [MemberData(nameof(Types))]
    public void AnswersAsInDotNet_WithEachHalfInAFileOfItsOwn(string what, string halves, string asked) =>
        ModuleGraph.AssertSameAsDotNet(halves.Replace(Half, ModuleGraph.NextFile), typeAnnotations: true, (what, asked));

    /// <summary>The playground writes plain JavaScript, whose writers are the same.</summary>
    [Theory]
    [MemberData(nameof(Types))]
    public void AnswersAsInDotNet_InPlainJavaScript(string what, string halves, string asked) =>
        ModuleGraph.AssertSameAsDotNet(halves.Replace(Half, ModuleGraph.NextFile), typeAnnotations: false, (what, asked));
}
