using eQuantic.UI.Conformance.Tests.Infrastructure;
using Xunit;

namespace eQuantic.UI.Conformance.Tests;

/// <summary>
/// A <c>params</c> parameter of a method is the array it is in C#: a call that lists its elements packs them, and an
/// array handed whole is passed as it is. It was a rest parameter, so a whole array was spread past an engine's
/// argument cap and the callee got a copy (#1159). A constructor's is too (#1192), and so is one of the SDK's own types
/// (#2852).
/// </summary>
public class ParamsArrayConformanceTests
{
    private const string Source = """
        using System;
        using System.Collections.Generic;
        using System.Linq;
        public class Bag
        {
            public int Count(params int[] xs) => xs.Length;
            public static int Sum(int seed, params int[] xs) { foreach (var x in xs) seed += x; return seed; }
            public int[] Zero(params int[] xs) { xs[0] = 0; return xs; }
            public string Names(params string[] names) => string.Join(",", names);
            public int Objects(params object[] items) => items.Length;
            public virtual int Virtual(params int[] xs) => xs.Length;
            public bool IsNull(params int[] xs) => xs == null;
            public int Default(int a = 1, params int[] xs) => a + xs.Length;
        }
        public class Derived : Bag { public override int Virtual(params int[] xs) => xs.Length * 10; public int Base(params int[] xs) => base.Virtual(1, 2, 3) + xs.Length; }
        public interface ICounts { int Many(params int[] xs); }
        public class Counts : ICounts { public int Many(params int[] xs) => xs.Length; }
        public static class Ext { public static int Tail(this string head, params int[] xs) => head.Length + xs.Length; }
        public delegate int Counter(params int[] xs);
        public static class Calls { public static int Twice(params int[] xs) => xs.Length * 2; public static int Generic<T>(params T[] xs) => xs.Length; }
        """;

    [SkippableTheory]
    // The rows of #1159.
    [InlineData("var big = new int[1000000]; return new Bag().Count(big);")]
    [InlineData("var a = new[] { 1 }; var r = new Bag().Zero(a); return a[0] + \"|\" + object.ReferenceEquals(a, r);")]
    // Each form of a call: nothing, elements, a whole array, a named argument.
    [InlineData("var b = new Bag(); return b.Count() + \"|\" + b.Count(1) + \"|\" + b.Count(1, 2) + \"|\" + b.Count(new[] { 1, 2, 3 });")]
    [InlineData("return Bag.Sum(1) + \"|\" + Bag.Sum(1, 2) + \"|\" + Bag.Sum(1, 2, 3) + \"|\" + Bag.Sum(1, new[] { 2, 3, 4 }) + \"|\" + Bag.Sum(xs: new[] { 2 }, seed: 1);")]
    [InlineData("var b = new Bag(); return b.Names() + \"|\" + b.Names(\"a\", \"b\") + \"|\" + b.Names(new[] { \"c\" });")]
    [InlineData("var b = new Bag(); return b.IsNull(null).ToString();")]
    [InlineData("int[] none = null; var b = new Bag(); return b.IsNull(none) + \"|\" + b.IsNull(xs: none) + \"|\" + b.IsNull();")]
    // An array of ints is ONE element of a params object[].
    [InlineData("var b = new Bag(); int[] one = { 1, 2 }; object[] two = { 1, 2 }; return b.Objects(one) + \"|\" + b.Objects(two) + \"|\" + b.Objects(1, \"a\");")]
    // Through a base, an interface, an extension, a delegate and a method group.
    [InlineData("Bag b = new Derived(); return b.Virtual(1, 2) + \"|\" + b.Virtual(new[] { 1 });")]
    [InlineData("ICounts c = new Counts(); return c.Many() + \"|\" + c.Many(1, 2) + \"|\" + c.Many(new[] { 1, 2, 3 });")]
    [InlineData("return \"ab\".Tail() + \"|\" + \"ab\".Tail(1, 2) + \"|\" + Ext.Tail(\"ab\", new[] { 1 });")]
    [InlineData("Counter c = Calls.Twice; return c() + \"|\" + c(1, 2) + \"|\" + c(new[] { 1 });")]
    [InlineData("Counter c = xs => xs.Length; return c() + \"|\" + c(1, 2);")]
    [InlineData("Func<int[], int> f = Calls.Twice; return f(new[] { 1, 2 }).ToString();")]
    // A local function.
    [InlineData("int Local(params int[] xs) => xs.Length; return Local() + \"|\" + Local(1, 2) + \"|\" + Local(new[] { 1 });")]
    // An element that awaits, and the order of evaluation.
    [InlineData("var log = \"\"; int E(int n) { log += n; return n; } var b = new Bag(); var c = b.Count(E(1), E(2)); return log + \"|\" + c;")]
    // An optional parameter left out before it, a guarded receiver, a base call, a generic method and a lambda.
    [InlineData("var b = new Bag(); return b.Default() + \"|\" + b.Default(2) + \"|\" + b.Default(2, 3, 4) + \"|\" + b.Default(xs: new[] { 1 });")]
    [InlineData("Bag b = new Bag(); return (b?.Count(1, 2)).ToString() + \"|\" + (b?.Count(new[] { 1 })) + \"|\" + (b?.Count());")]
    [InlineData("return new Derived().Base(1, 2).ToString();")]
    [InlineData("return Calls.Generic(\"a\", \"b\") + \"|\" + Calls.Generic<int>() + \"|\" + Calls.Generic(new[] { 1, 2, 3 });")]
    [InlineData("var f = (params int[] xs) => xs.Length; return f() + \"|\" + f(1, 2) + \"|\" + f(new[] { 1 });")]
    public void AParamsParameter_IsTheArrayItIs(string statements) =>
        ModuleGraph.AssertSameAsDotNet(Source, false, ("case", statements));

    /// <summary>A constructor's <c>params</c> parameter, which stayed a rest parameter: an array handed whole was
    /// spread into the call, past an engine's argument cap, and the constructor got a copy where .NET hands it the
    /// caller's array (#1192). Its overloads, a chain through <c>: this</c>, a base's through <c>: base</c>, a
    /// record's primary constructor and a named argument, each executed on both sides.</summary>
    private const string Constructors = """
        public class Pack { public int[] Items; public Pack(params int[] items) { Items = items; } public int Count => Items.Length; }
        public class Named { public string First; public string[] Rest; public Named(string first, params string[] rest) { First = first; Rest = rest; } }
        public class Many { public int Kind = -1; public int[] Xs = new int[0]; public Many() { Kind = 0; } public Many(int kind, params int[] xs) { Kind = kind; Xs = xs; } }
        public class Chained { public int[] Xs; public Chained(params int[] xs) { Xs = xs; } public Chained(string s, int n) : this(1, 2, n) { } }
        public class BaseP { public int[] Xs; public BaseP(params int[] xs) { Xs = xs; } }
        public class DerivedP : BaseP { public DerivedP() : base(4, 5) { } public DerivedP(int[] all) : base(all) { } }
        public record RecP(params int[] Xs);
        """;

    [SkippableTheory]
    [InlineData("var big = new int[1000000]; return new Pack(big).Count.ToString();")]                                            // 1000000
    [InlineData("var a = new[] { 1, 2 }; var p = new Pack(a); a[0] = 9; return p.Items[0] + \"|\" + object.ReferenceEquals(a, p.Items);")] // 9|True
    [InlineData("return new Pack().Count + \"|\" + new Pack(1).Count + \"|\" + new Pack(1, 2, 3).Count;")]                        // 0|1|3
    [InlineData("var n = new Named(\"a\", \"b\", \"c\"); var e = new Named(\"z\"); return n.First + \"|\" + string.Join(\",\", n.Rest) + \"|\" + e.Rest.Length;")] // a|b,c|0
    [InlineData("var n = new Named(first: \"x\", rest: new[] { \"y\" }); return n.First + \"|\" + string.Join(\",\", n.Rest);")] // x|y
    [InlineData("var n = new Named(first: \"x\"); var m = new Named(\"y\", rest: \"z\"); return n.Rest.Length + \"|\" + string.Join(\",\", m.Rest);")] // 0|z
    [InlineData("var m = new Many(); var m2 = new Many(7); var m3 = new Many(7, 1, 2); return m.Kind + \"|\" + m2.Kind + \"|\" + m2.Xs.Length + \"|\" + m3.Xs.Length;")] // 0|7|0|2
    [InlineData("var c = new Chained(\"s\", 7); return c.Xs.Length + \"|\" + c.Xs[2] + \"|\" + new Chained(5, 6).Xs.Length;")]                // 3|7|2
    [InlineData("var all = new[] { 1, 2, 3 }; var d = new DerivedP(all); return new DerivedP().Xs.Length + \"|\" + d.Xs.Length + \"|\" + object.ReferenceEquals(all, d.Xs);")] // 2|3|True
    [InlineData("var a = new[] { 5 }; var r = new RecP(1, 2); var s = new RecP(a); return r.Xs.Length + \"|\" + object.ReferenceEquals(a, s.Xs);")] // 2|True
    public void AConstructorsParamsParameter_IsTheArrayItIs(string statements) =>
        ModuleGraph.AssertSameAsDotNet(Constructors, false, ("case", statements));

    /// <summary>
    /// A null handed to a <c>params</c> parameter of .NET's own, which each refuses by the parameter's name, and what each
    /// answers for an array handed whole. The page spread the null, and threw a TypeError instead (#2852).
    /// </summary>
    [SkippableTheory]
    [InlineData("string[] none = null; try { return string.Concat(none); } catch (ArgumentNullException e) { return e.ParamName + \"|\" + e.Message; }")]
    [InlineData("object[] none = null; try { return string.Concat(none); } catch (ArgumentNullException e) { return e.ParamName + \"|\" + e.Message; }")]
    [InlineData("IEnumerable<int> none = null; try { return string.Concat(none); } catch (ArgumentNullException e) { return e.ParamName + \"|\" + e.Message; }")]
    [InlineData("object[] none = null; try { return string.Format(\"a{0}\", none); } catch (ArgumentNullException e) { return e.ParamName + \"|\" + e.Message; }")]
    [InlineData("object[] none = null; string text = null; try { return string.Format(text, none); } catch (ArgumentNullException e) { return e.ParamName + \"|\" + e.Message; }")]
    [InlineData("object[] none = null; try { return string.Format(System.Globalization.CultureInfo.InvariantCulture, \"a{0}\", none); } catch (ArgumentNullException e) { return e.ParamName + \"|\" + e.Message; }")]
    [InlineData("object[] none = null; try { return new System.Text.StringBuilder().AppendFormat(\"a{0}\", none).ToString(); } catch (ArgumentNullException e) { return e.ParamName + \"|\" + e.Message; }")]
    [InlineData("string[] none = null; try { return string.Join(\",\", none); } catch (ArgumentNullException e) { return e.ParamName + \"|\" + e.Message; }")]
    [InlineData("object[] none = null; try { return string.Join(\",\", none); } catch (ArgumentNullException e) { return e.ParamName + \"|\" + e.Message; }")]
    [InlineData("char[] none = null; return \" a \".Trim(none) + \"|\" + \"a b\".Split(none).Length;")]
    [InlineData("object none = null; object five = 5; object yes = true; return \"[\" + string.Concat(none) + \"]\" + string.Concat(five) + string.Concat(yes) + string.Concat((object)1.5);")]
    [InlineData("var texts = new[] { \"a\", null, \"b\" }; var held = new object[] { 1, null, true }; return string.Concat(texts) + \"|\" + string.Concat(held) + \"|\" + string.Concat(new[] { true, false }) + \"|\" + string.Concat(new List<double> { 1.5, 2 }) + \"|\" + string.Concat(\"abc\") + \"|\" + string.Concat(texts.Where(t => t != null));")]
    [InlineData("var held = new object[] { \"a\", 1 }; var texts = new[] { \"b\", null }; return string.Format(\"{1}-{0}\", held) + \"|\" + string.Format(\"{1}-{0}\", texts) + \"|\" + string.Format(args: held, format: \"{0}{1}\") + \"|\" + string.Format(System.Globalization.CultureInfo.InvariantCulture, \"{0}\", held);")]
    public void ANullForAParamsOfDotNets_IsRefusedByItsName(string statements) =>
        ModuleGraph.AssertSameAsDotNet(Source, false, ("case", statements));

    /// <summary>
    /// A <c>params</c> parameter of the SDK's own types. It stayed a rest parameter in a twin written by hand, and
    /// JavaScript refuses to spread null, so a page that handed one null threw a TypeError before the method ran
    /// (#2852). Null as a literal and in a variable, elements listed, an array handed whole and none.
    /// </summary>
    [SkippableTheory]
    [InlineData("try { ThemeValues.Of(null!); return \"built\"; } catch (System.ArgumentNullException e) { return e.ParamName + \"|\" + e.Message; }")]
    [InlineData("object[]? none = null; try { ThemeValues.None.With(none!); return \"built\"; } catch (System.ArgumentNullException e) { return e.ParamName + \"|\" + e.Message; }")]
    [InlineData("return ThemeValues.Of().All.Count + \"|\" + ThemeValues.Of(new FontFamily(\"a\")).All.Count + \"|\" + ThemeValues.Of(new object[] { new FontFamily(\"a\"), new FileFilter(\"b\") }).With(new FileFilter(\"c\")).All.Count;")]
    [InlineData("var none = new FileFilter(\"None\", null!); return (none.Extensions == null) + \"|\" + none.Label;")]
    [InlineData("string[]? held = null; var none = new FileFilter(Extensions: held!, Label: \"None\"); return (none.Extensions == null) + \"|\" + none.Label;")]
    [InlineData("var kept = new[] { \"png\" }; var images = new FileFilter(\"Images\", kept); kept[0] = \"jpg\"; return images.Extensions[0] + \"|\" + object.ReferenceEquals(kept, images.Extensions);")]
    [InlineData("var none = new FontFamily(\"None\", (FontFile[])null!); return (none.Files == null).ToString();")]
    [InlineData("var file = new FontFile(\"App\", \"a.ttf\", 400, 700); var files = new System.Collections.Generic.List<FontFile> { file, file }; var family = new FontFamily(\"Brand\", files); return family.Files.Count + \"|\" + new FontFamily(\"Brand\", file).Files.Count + \"|\" + new FontFamily(\"Brand\", [file, file]).Files.Count + \"|\" + new FontFamily(\"Brand\").Files.Count + \"|\" + object.ReferenceEquals(files, family.Files);")]
    [InlineData("return SortWords.Fill(\"{0} of {1}\", \"two\", \"three\") + \"|\" + SortWords.Fill(\"{0} of {1}\", new[] { \"two\", \"three\" }) + \"|\" + SortWords.Fill(\"{0}\");")]
    [InlineData("try { return SortWords.Fill(\"{0}\", (string[])null!); } catch (System.NullReferenceException) { return \"null\"; }")]
    [InlineData("return new FontFamily(Name: \"Brand\").Files.Count + \"|\" + new FileFilter(Label: \"Any\").Extensions.Length + \"|\" + new FileFilter(\"Any\").Extensions.Length;")]
    [InlineData("FontFamily brand = new(\"Brand\", new FontFile(\"App\", \"a.ttf\", 400, 700)); FileFilter filter = new(Extensions: [\"png\", \"jpg\"], Label: \"Images\"); return brand.Files.Count + \"|\" + filter.Extensions.Length + \"|\" + (filter with { Label = \"b\" }).Extensions[1];")]
    public void AParamsParameterOfTheSdks_IsTheArrayItIs(string statements)
    {
        Skip.IfNot(JsExecutor.IsAvailable, "No JS engine available.");
        ConformanceRunner.AssertVocabularyStatementsSameAsDotNet(statements);
    }

    /// <summary>The builder of a page's class names, whose every method takes its classes so, and answered another list
    /// than C#'s for a prefix over a string of several.</summary>
    [SkippableTheory]
    [InlineData("return ClassBuilder.Create(\"flex\", \"gap-4\").Add(\"p-6\", null, \"flex\").When(true, \"a\", \"b\").When(false, \"c\").Build();")]
    [InlineData("var held = new[] { \"flex\", \"gap-4\" }; return ClassBuilder.Create(held).Hover(held).Build() + \"|\" + ClassBuilder.Create().Build();")]
    [InlineData("return ClassBuilder.Create().WithPrefix(\"dark:\", \"from-a  via-b\", \" \", null).Build();")]
    [InlineData("return ClassBuilder.Create().Hover(\"a\").Focus(\"a\").Active(\"a\").FocusWithin(\"a\").Placeholder(\"a\").Visited(\"a\").Disabled(\"a\").Odd(\"a\").Even(\"a\").First(\"a\").Last(\"a\").Before(\"a\").After(\"a\").GroupHover(\"a\").Dark(\"a\").Sm(\"a\").Md(\"a\").Lg(\"a\").Xl(\"a\").Xl2(\"a\").Build();")]
    [InlineData("string[]? none = null; try { return ClassBuilder.Create().When(false, none!).Build() + ClassBuilder.Create().Add(none!).Build(); } catch (System.NullReferenceException) { return \"null\"; }")]
    [InlineData("var held = new string?[] { \"a\", null, \"b\" }; return ClassBuilderExtensions.JoinClasses(held) + \"|\" + ClassBuilderExtensions.JoinClasses(\"a\", \" \", \"b\") + \"|\" + ClassBuilderExtensions.JoinClasses() + \"|\" + ClassBuilder.Create(\"a\").When(true).When(condition: true, classes: \"b\").Build();")]
    [InlineData("return (ClassBuilderExtensions.WhenClass(false, \"a\") == null) + \"|\" + ClassBuilderExtensions.WhenClass(true, \"a\") + \"|\" + ClassBuilderExtensions.WhenClass(false, \"a\", \"b\");")]
    public void TheClassBuilder_TakesItsClassesAsInDotNet(string statements) =>
        ModuleGraph.AssertSameAsDotNet("using eQuantic.UI.Web.Styling;", false, ("case", statements));
}
