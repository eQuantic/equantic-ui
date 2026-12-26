using eQuantic.UI.Conformance.Tests.Infrastructure;
using Xunit;

namespace eQuantic.UI.Conformance.Tests;

/// <summary>
/// An argument a call leaves out is the one C# hands for it, whichever method runs, both sides executed (#3059).
/// C# fills it where the call is written, with the default of the member the call is BOUND to, and the twin's method
/// filled its own: an <c>IStep</c> answered by a <c>Go(int by = 2)</c> ran with 2 where .NET hands
/// <c>IStep</c>'s 1, a method that declares no default ran with nothing, and the build said nothing. An override, a
/// delegate, a partial method and a caller-info parameter are the same call. One row for each shape, since a run
/// stops at none of them.
/// </summary>
public class OmittedArgumentConformanceTests
{
    private const string Interface = "public interface IStep { string Go(int by = 1); } ";
    private const string Chain = "public class B { public virtual string Go(int by = 1) => \"b\" + by; } ";

    public static TheoryData<string, string, string> Shapes => new()
    {
        { "an explicit one hands on to a method of another default", Interface + "public class H : IStep { public string Go(int by = 2) => \"r\" + by; string IStep.Go(int by) => Go(by); }", "IStep x = new H(); return x.Go() + \"|\" + new H().Go();" },
        { "an explicit one hands on to a method of no default", Interface + "public class N : IStep { public string Go(int by) => \"n\" + by; string IStep.Go(int by) => Go(by); }", "IStep x = new N(); return x.Go() + \"|\" + x.Go(3);" },
        { "an explicit one hands on to a method of the same default", Interface + "public class S : IStep { public string Go(int by = 1) => \"s\" + by; string IStep.Go(int by) => Go(by); }", "IStep x = new S(); return x.Go() + \"|\" + new S().Go();" },
        { "an explicit one with a body of its own", Interface + "public class E : IStep { string IStep.Go(int by) => \"e\" + by; }", "IStep x = new E(); return x.Go();" },
        { "an implicit one of another default", Interface + "public class I : IStep { public string Go(int by = 2) => \"i\" + by; }", "IStep x = new I(); return x.Go() + \"|\" + new I().Go();" },
        { "an implicit one of no default", Interface + "public class J : IStep { public string Go(int by) => \"j\" + by; }", "IStep x = new J(); return x.Go() + \"|\" + x.Go(3);" },
        { "a call through a constrained type parameter", Interface + "public class I : IStep { public string Go(int by = 2) => \"i\" + by; } public static class T { public static string Run<X>(X x) where X : IStep => x.Go(); }", "return T.Run(new I());" },
        { "a null-conditional call", Interface + "public class I : IStep { public string Go(int by = 2) => \"i\" + by; }", "IStep? x = new I(); return x?.Go();" },
        { "an interface's own body, and the class's over it", "public interface IStep { string Go(int by = 1) => \"x\" + by; } public class I : IStep { public string Go(int by = 2) => \"i\" + by; } public class K : IStep { }", "IStep x = new I(); IStep y = new K(); return x.Go() + \"|\" + y.Go();" },
        { "an override of another default", Chain + "public class D : B { public override string Go(int by = 2) => \"d\" + by; }", "B x = new D(); return x.Go() + \"|\" + new D().Go() + \"|\" + new B().Go();" },
        { "an override of no default", Chain + "public class D : B { public override string Go(int by) => \"d\" + by; }", "B x = new D(); return x.Go();" },
        { "an override of an override", Chain + "public class M : B { public override string Go(int by = 2) => \"m\" + by; } public class D : M { public override string Go(int by = 3) => \"d\" + by; }", "M m = new D(); B b = m; return m.Go() + \"|\" + b.Go() + \"|\" + new D().Go();" },
        { "an abstract method's default", "public abstract class B { public abstract string Go(int by = 1); } public class D : B { public override string Go(int by = 2) => \"d\" + by; }", "B x = new D(); return x.Go() + \"|\" + new D().Go();" },
        { "a call on this", "public class B { public virtual string Go(int by = 1) => \"b\" + by; public string Twice() => Go() + this.Go(); } public class D : B { public override string Go(int by = 2) => \"d\" + by; }", "return new D().Twice();" },
        { "a call on base", Chain + "public class D : B { public override string Go(int by = 2) => base.Go() + \"d\" + by; }", "return new D().Go();" },
        { "a delegate's default over a method's", "public delegate string Step(int by = 1); public class C { public string Go(int by = 5) => \"r\" + by; }", "Step s = new C().Go; return s() + \"|\" + s.Invoke() + \"|\" + new C().Go();" },
        { "a delegate a member holds, over a lambda", "public delegate string Step(int by = 1); public class H { public Step Do = by => \"m\" + by; public string Go() => Do(); }", "return new H().Go() + \"|\" + new H().Do();" },
        { "a partial method whose implementing half says no default", "public partial class P { public partial string Go(int by = 1); public partial string Go(int by) => \"p\" + by; }", "return new P().Go();" },
        { "a generic partial method, and one of a generic class", "public partial class P { public partial string Go<T>(T v, int by = 1); public partial string Go<T>(T v, int by) => v + \"p\" + by; } public partial class Q<T> { public partial string Go(int by = 2); public partial string Go(int by) => \"q\" + by; }", "return new P().Go(\"s\") + \"|\" + new Q<int>().Go();" },
        { "a lambda's own default", "public class Holder { }", "var f = (int by = 3) => \"f\" + by; return f() + \"|\" + f(5);" },
        { "a caller-info parameter", "public static class Log { public static string Name([System.Runtime.CompilerServices.CallerMemberName] string name = \"none\") => name; } public class C { public string Ask() => Log.Name(); }", "return new C().Ask();" },
        { "a string and an enum, one of them named", "public enum Side { Left, Right } public interface IStep { string Go(string s = \"i\", Side side = Side.Right); } public class I : IStep { public string Go(string s = \"c\", Side side = Side.Left) => s + side; }", "IStep x = new I(); return x.Go() + \"|\" + x.Go(\"z\") + \"|\" + x.Go(side: Side.Left) + \"|\" + new I().Go();" },
        { "a null beside a value", "public interface IStep { string Go(string? s = null); } public class I : IStep { public string Go(string? s = \"c\") => s ?? \"none\"; }", "IStep x = new I(); return x.Go() + \"|\" + new I().Go();" },
        { "a named argument and what is left out on both its sides", "public interface IStep { string Go(int a = 1, int b = 2, int c = 3); } public class I : IStep { public string Go(int a = 7, int b = 8, int c = 9) => a + \":\" + b + \":\" + c; }", "IStep x = new I(); return x.Go(b: 5) + \"|\" + x.Go() + \"|\" + x.Go(4) + \"|\" + new I().Go(b: 5);" },
        { "a number of each width", "public interface IStep { string Go(decimal d = 1.50m, long l = 3, float f = 0.1f, char c = 'x', double e = 2.5); } public class I : IStep { public string Go(decimal d, long l, float f, char c, double e) => d + \"|\" + l + \"|\" + f + \"|\" + c + \"|\" + e; }", "IStep x = new I(); return x.Go() + \"#\" + x.Go(2m);" },
        { "a struct's zero and the caller's name, before a named argument", "public struct Spot { public int X; } public interface IStep { int Go(Spot s = default, int by = 1); } public class I : IStep { public int Go(Spot s, int by) => s.X + by; } public static class Log { public static string Name([System.Runtime.CompilerServices.CallerMemberName] string name = \"none\", int n = 0) => name + n; } public class C { public string Ask() => Log.Name(n: 4); }", "IStep x = new I(); return x.Go(by: 5) + \"|\" + new C().Ask();" },
        { "a nullable's value, its null, and an indexer's key", "public enum Side { Left, Right } public interface IStep { string Go(int? a = 3, int? b = null, decimal? d = 1.5m, Side? side = Side.Right); string this[int i, int? by = 4] { get; } } public class I : IStep { public string Go(int? a, int? b, decimal? d, Side? side) => a + \"|\" + (b is null) + \"|\" + d + \"|\" + side; public string this[int i, int? by] => i + \":\" + by; }", "IStep x = new I(); return x.Go() + \"|\" + x[1];" },
        { "a struct's zero", "public struct Spot { public int X; } public interface IStep { int Go(Spot s = default); } public class I : IStep { public int Go(Spot s) => s.X + 1; }", "IStep x = new I(); return x.Go();" },
        { "a cancellation token", "public interface IStep { bool Go(System.Threading.CancellationToken t = default); } public class I : IStep { public bool Go(System.Threading.CancellationToken t) => t.IsCancellationRequested; }", "IStep x = new I(); return x.Go();" },
        { "a generic parameter's default", "public interface IStep { string Go<T>(T v, T? other = default); } public class I : IStep { public string Go<T>(T v, T? other) => v + \":\" + (other is null ? \"null\" : other.ToString()); }", "IStep x = new I(); return x.Go(\"s\") + \"|\" + x.Go(4);" },
        { "the zero of an open type parameter, which the method that runs closed", "public interface IBox<T> { string Put(T v = default!); string Two(T v = default!, int by = 1); } public class Ints : IBox<int> { public string Put(int v = 0) => \"i\" + (v + 1); public string Two(int v = 0, int by = 5) => v + \":\" + by; } public class Longs : IBox<long> { public string Put(long v = 0) => \"l\" + (v + 1); public string Two(long v = 0, int by = 5) => (v + 1) + \":\" + by; } public abstract class Base<T> { public abstract string Of(T v = default!); } public class Closed : Base<bool> { public override string Of(bool v = false) => \"b\" + v; } public static class W { public static string Put<T>(IBox<T> b) => b.Put() + b.Two() + b.Two(by: 7); public static string Of<T>(Base<T> b) => b.Of(); }", "return W.Put(new Ints()) + \"|\" + W.Put(new Longs()) + \"|\" + W.Of(new Closed());" },
        { "the zero of a struct and of a tuple over an open type parameter", "public struct Pair<T> { public T First; } public interface IBox<T> { string Of(Pair<T> p = default); string Two((T, int) t = default); string Many(System.Collections.Generic.List<T>? l = null); } public class Longs : IBox<long> { public string Of(Pair<long> p = default) => \"\" + (p.First + 1); public string Two((long, int) t = default) => \"\" + (t.Item1 + 1 + t.Item2); public string Many(System.Collections.Generic.List<long>? l) => l is null ? \"none\" : \"some\"; } public static class W { public static string All<T>(IBox<T> b) => b.Of() + \"|\" + b.Two() + \"|\" + b.Many(); }", "return W.All(new Longs());" },
        { "a caller-info parameter that is a nullable or an object", "public interface ILog { string At([System.Runtime.CompilerServices.CallerMemberName] object? name = null, [System.Runtime.CompilerServices.CallerLineNumber] int? line = null, [System.Runtime.CompilerServices.CallerLineNumber] long? wide = null); } public class Log : ILog { public string At(object? name, int? line, long? wide) => name + \"|\" + (line > 0) + \"|\" + (wide + 1 > 1); public static string Of([System.Runtime.CompilerServices.CallerMemberName] object? name = null) => \"s\" + name; } public class C { public string Ask() { ILog log = new Log(); return log.At() + \"|\" + Log.Of(); } }", "return new C().Ask();" },
        { "a params array handed on to a plain one", "public interface ICounts { int Many(params int[] xs); } public interface IPlain { int Many(int[] xs); } public class Both : ICounts, IPlain { int ICounts.Many(params int[] xs) => ((IPlain)this).Many(xs); int IPlain.Many(int[] xs) => xs.Length; }", "ICounts c = new Both(); return c.Many(1, 2) + \"|\" + c.Many() + \"|\" + ((IPlain)c).Many([1, 2, 3]);" },
        { "a default before a params array", "public interface IStep { int Go(int from = 1, params int[] xs); } public class S : IStep { public int Go(int from, int[] xs) => from + xs.Length; int IStep.Go(int from, params int[] xs) => Go(from, xs); }", "IStep s = new S(); return s.Go() + \"|\" + s.Go(5, 1, 2);" },
    };

    [SkippableTheory]
    [MemberData(nameof(Shapes))]
    public void AnArgumentLeftOut_IsTheOneCSharpHands(string shape, string source, string statements) =>
        ModuleGraph.AssertSameAsDotNet(source, typeAnnotations: true, (shape, statements));

    /// <summary>The playground's mode, plain JavaScript, over the first of them: the arguments are written by the same
    /// path.</summary>
    [SkippableFact]
    public void AnArgumentLeftOut_IsTheOneCSharpHands_InPlainJavaScript() =>
        ModuleGraph.AssertSameAsDotNet(Interface + "public class I : IStep { public string Go(int by = 2) => \"i\" + by; }",
            typeAnnotations: false, ("an implicit one of another default", "IStep x = new I(); return x.Go() + \"|\" + new I().Go();"));
}
