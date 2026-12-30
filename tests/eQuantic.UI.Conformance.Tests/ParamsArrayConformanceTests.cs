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
    [InlineData("var held = new[] { \"b\", \"c\" }; string[] all = [\"a\", .. held]; return string.Concat(all) + \"|\" + string.Concat([\"a\", .. held]) + \"|\" + string.Format(\"{0}{2}\", [\"a\", .. held]);")]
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
    [InlineData("try { TypeScaling.Stops(null!); return \"built\"; } catch (System.ArgumentException e) { return e.ParamName + \"|\" + e.Message; }")]
    [InlineData("TypeStop[]? none = null; try { TypeStyle.OfSize(1, FontWeight.Medium, 0f, TypeScaling.Platform).WithStops(none!); return \"built\"; } catch (System.ArgumentException e) { return e.ParamName + \"|\" + e.Message; }")]
    [InlineData("var stops = new[] { new TypeStop(1, 17, 22), new TypeStop(2, 30, 36) }; return TypeScaling.Stops(stops).Table!.Count + \"|\" + TypeStyle.OfSize(1, FontWeight.Medium, 0f, TypeScaling.Platform).WithStops(stops).Size;")]
    [InlineData("ColorToken dark = new(Color.FromRgb(1, 2, 3)), light = new(Color.FromRgb(4, 5, 6)); GradientStop from = dark, to = light; var stops = new[] { from, to }; return Brush.Linear(GradientDirection.ToRight, stops).Stops.Count + \"|\" + Brush.Linear(GradientDirection.ToRight, from, to, from).Stops.Count + \"|\" + Brush.Radial(stops).Stops.Count + \"|\" + Brush.Radial(from).Stops.Count + \"|\" + Brush.Radial(new Point(0.25f, 0.5f), RadialExtent.FarthestCorner, from, to, to).Stops.Count;")]
    [InlineData("ColorToken dark = new(Color.FromRgb(1, 2, 3)), light = new(Color.FromRgb(4, 5, 6)); var layers = new Brush[] { dark, Brush.Linear(GradientDirection.ToRight, dark, light) }; return Brush.Layered(layers).Layers.Count + \"|\" + Brush.Layered(dark, light, dark).Layers.Count + \"|\" + ThemeBrush.Of(layers[1], dark, light).Colors.Count + \"|\" + ThemeBrush.Of(layers[1], new ThemeColor[] { dark, light }).Colors.Count;")]
    [InlineData("try { Brush.Linear(GradientDirection.ToRight, null!); return \"built\"; } catch (System.ArgumentNullException e) { return e.ParamName + \"|\" + e.Message; }")]
    [InlineData("try { Brush.Radial(null!); return \"built\"; } catch (System.ArgumentNullException e) { return e.ParamName + \"|\" + e.Message; }")]
    [InlineData("try { Brush.Layered(null!); return \"built\"; } catch (System.ArgumentNullException e) { return e.ParamName + \"|\" + e.Message; }")]
    [InlineData("try { ThemeBrush.Of(Brush.Solid(new ColorToken(Color.FromRgb(1, 2, 3))), null!); return \"built\"; } catch (System.ArgumentNullException e) { return e.ParamName + \"|\" + e.Message; }")]
    public void AParamsParameterOfTheSdks_IsTheArrayItIs(string statements)
    {
        Skip.IfNot(JsExecutor.IsAvailable, "No JS engine available.");
        ConformanceRunner.AssertVocabularyStatementsSameAsDotNet(statements);
    }

    /// <summary>A list class of the app's own, as a type of the SDK's is handed one whole.</summary>
    private const string OwnLists = """
        using System.Collections;
        using System.Collections.Generic;
        using eQuantic.UI.Primitives;

        public class Held<T>(List<T> items) : IReadOnlyList<T>
        {
            public int Count => items.Count;
            public T this[int index] => items[index];
            public IEnumerator<T> GetEnumerator() { foreach (var item in items) yield return item; }
            IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
        }

        public sealed record Marks(string Label);
        public sealed record Notes(string Label);
        """;

    /// <summary>
    /// Four of the SDK's types take a list, not an array, and a class of the app's own is one: it is walked in the browser,
    /// where it has no length and no index. While the parameter was a rest one the call spread it, and the twin was handed an
    /// array whatever it was given (#2852).
    /// </summary>
    [SkippableTheory]
    [InlineData("var stops = new Held<TypeStop>([new(1, 17, 22), new(2, 30, 36)]); var scaling = TypeScaling.Stops(stops); return scaling.Table!.Count + \"|\" + scaling.Table[1].Size;")]
    [InlineData("var stops = new Held<TypeStop>([new(1, 17, 22), new(2, 30, 36)]); var style = TypeStyle.OfSize(1, FontWeight.Medium, 0f, TypeScaling.Platform).WithStops(stops); return style.Size + \"|\" + style.LineHeight;")]
    [InlineData("try { TypeScaling.Stops(new Held<TypeStop>([])); return \"built\"; } catch (System.ArgumentException e) { return e.ParamName + \"|\" + e.Message; }")]
    [InlineData("try { TypeScaling.Stops(new Held<TypeStop>([new(1, 17, 22), new(1, 18, 23)])); return \"built\"; } catch (System.ArgumentException e) { return e.ParamName + \"|\" + e.Message; }")]
    [InlineData("var files = new Held<FontFile>([new(\"App\", \"a.ttf\", 400, 700)]); var family = new FontFamily(\"Brand\", files); return family.Files.Count + \"|\" + family.Files[0].Resource + \"|\" + object.ReferenceEquals(files, family.Files);")]
    [InlineData("FontFile face = new(\"App\", \"a.ttf\", 400, 700); var one = new FontFamily(\"Brand\", new Held<FontFile>([face])); var same = new FontFamily(\"Brand\", face); var other = new FontFamily(\"Brand\", new Held<FontFile>([])); return (one == same) + \"|\" + (same == one) + \"|\" + one.Equals(other) + \"|\" + (one.GetHashCode() == same.GetHashCode()) + \"|\" + new HashSet<FontFamily> { one, same, other }.Count;")]
    [InlineData("FontFile face = new(\"App\", \"a.ttf\", 400, 700); var plain = TypeStyle.OfSize(17, FontWeight.Medium, 0f, TypeScaling.Platform); return plain with { Family = new FontFamily(\"Brand\", new Held<FontFile>([face])) } == plain with { Family = new FontFamily(\"Brand\", face) };")]
    [InlineData("var theme = PhotonTheme.Instance.With(values: new Held<object>([new Marks(\"a\"), new Notes(\"b\")])); return theme.Values.All.Count + \"|\" + theme.Value<Marks>().Label + \"|\" + theme.Value<Notes>().Label;")]
    public void AListClassOfTheApps_IsTheListAParamsOfTheSdksIsHanded(string statements) =>
        ModuleGraph.AssertSameAsDotNet(OwnLists, false, ("case", statements));

    private const string Bases = """
        using System;
        using System.Collections.Generic;
        using System.Linq;
        public class Bagged(params int[] xs) { public int N => xs.Length; public bool None => xs == null; }
        public class Under : Bagged { public Under() { } }
        public class Over : Bagged { public int Width { get; init; } }
        public class Asked : Bagged { public Asked() : base() { } }
        public class Titled { public string Said; public Titled(string title = "t", params int[] xs) { Said = title + xs.Length; } }
        public class TitledUnder : Titled { }
        public class Either { public string Said; public Either(int n = 7) { Said = "n" + n; } public Either(string a, params int[] xs) { Said = a + xs.Length; } }
        public class EitherUnder : Either { }
        public class Many<T>(params T[] xs) { public int N => xs.Length; }
        public class ManyUnder : Many<string> { }
        public record Kept(params string[] Names);
        public record KeptUnder : Kept;
        public record KeptOver() : Kept() { public int Width { get; init; } }
        public abstract class Shape
        {
            private readonly string[] _tags;
            private Shape(params string[] tags) { _tags = tags; }
            public int N => _tags.Length;
            public sealed class Round : Shape { }
            public sealed class Square : Shape { public Square() : base("a", "b") { } }
        }
        """;

    /// <summary>A class or a record over a base whose constructor takes a <c>params</c> parameter, which C# hands an empty
    /// array where the derived one says nothing: the twin's was handed nothing.</summary>
    [SkippableTheory]
    [InlineData("return new Under().N + \"|\" + new Over().N + \"|\" + new Over { Width = 3 }.N + \"|\" + new Asked().N;")]
    [InlineData("return new TitledUnder().Said + \"|\" + new EitherUnder().Said + \"|\" + new ManyUnder().N;")]
    [InlineData("return new KeptUnder().Names.Length + \"|\" + new KeptOver { Width = 2 }.Names.Length + \"|\" + new Kept().Names.Length;")]
    // A private constructor, which a type nested in the base may call.
    [InlineData("return new Shape.Round().N + \"|\" + new Shape.Square().N;")]
    public void ABasesParams_IsAnEmptyArray(string statements) =>
        ModuleGraph.AssertSameAsDotNet(Bases, false, ("case", statements));

    private const string Components = """
        using System;
        using System.Collections.Generic;
        using System.Linq;
        using eQuantic.UI.Primitives;
        public interface IClock { int Hour { get; } }
        public class Tags(params string[] names) : StatelessComponent
        {
            public int N => names.Length;
            public bool None => names == null;
            public bool Holds(string[] others) => ReferenceEquals(names, others);
            public override VisualNode Build(ComponentContext context) => new Text(string.Join(",", names), TypeRole.BodyM);
        }
        public class Row(string title, int size = 2, params int[] cells) : StatelessComponent
        {
            public string Said => title + size + ":" + cells.Length;
            public override VisualNode Build(ComponentContext context) => new Text(Said, TypeRole.BodyM);
        }
        public class Built : StatelessComponent
        {
            private readonly string[] _names;
            public Built(params string[] names) { _names = names; }
            public int N => _names.Length;
            public override VisualNode Build(ComponentContext context) => new Text("a", TypeRole.BodyM);
        }
        public class Under : Tags { public Under() { } }
        public class Over : Tags { public int Width { get; init; } }
        public class Asked : Tags { public Asked() : base() { } }
        public class Handed : Tags { public Handed(string[] names) : base(names) { } }
        public class Listed : Tags { public Listed(string one) : base(one, "b") { } }
        public class Timed(IClock clock = null, string title = "t", params int[] cells) : StatelessComponent
        {
            public string Said => title + cells.Length + (clock == null);
            public override VisualNode Build(ComponentContext context) => new Text(Said, TypeRole.BodyM);
        }
        public class TimedUnder : Timed { }
        public class TimedHanded : Timed { public TimedHanded(IClock clock, int[] cells) : base(clock, "h", cells) { } }
        public class Card(string text = "x") : StatelessComponent
        {
            public string Title => text;
            public override VisualNode Build(ComponentContext context) => new Text(Title, TypeRole.BodyM);
        }
        public class Wide : Card { public int Width { get; set; } }
        """;

    /// <summary>A component's constructor takes its own as the array it is too: with no element it was undefined, and the
    /// first read of it threw.</summary>
    [SkippableTheory]
    [InlineData("return new Tags().N + \"|\" + new Tags(\"a\", \"b\").N + \"|\" + new Tags([\"a\", \"b\", \"c\"]).N + \"|\" + new Tags(names: [\"a\"]).N;")]
    [InlineData("string[] none = null; var held = new[] { \"a\" }; return new Tags(none).None + \"|\" + new Tags((string[])null).None + \"|\" + new Tags(held).Holds(held);")]
    [InlineData("return new Row(\"a\").Said + \"|\" + new Row(\"a\", 3).Said + \"|\" + new Row(\"a\", 3, 1, 2).Said + \"|\" + new Row(size: 4, title: \"b\").Said + \"|\" + new Row(\"c\", cells: [1]).Said;")]
    [InlineData("return new Built().N + \"|\" + new Built(\"a\").N + \"|\" + new Built([\"a\", \"b\"]).N;")]
    // Over a base that takes them: with a constructor that calls none, with none at all, and with a base clause.
    [InlineData("return new Under().N + \"|\" + new Over().N + \"|\" + new Over { Width = 3 }.N + \"|\" + new Asked().N + \"|\" + new Listed(\"a\").N;")]
    [InlineData("var held = new[] { \"a\" }; string[] none = null; return new Handed(held).Holds(held) + \"|\" + new Handed(none).None;")]
    // A service its twin takes from the container stands in no place.
    [InlineData("return new Timed().Said + \"|\" + new Timed(null, \"a\", 1, 2).Said + \"|\" + new TimedUnder().Said + \"|\" + new TimedHanded(null, [1, 2, 3]).Said;")]
    [InlineData("var wide = new Wide { Width = 3 }; return wide.Title + wide.Width;")]
    public void AComponentsParams_IsTheArrayItIs(string statements) =>
        ModuleGraph.AssertSameAsDotNet(Components, false, ("case", statements));

    /// <summary>The builder of a page's class names, whose every method takes its classes so, and answered another list
    /// than C#'s for a prefix over a string of several.</summary>
    [SkippableTheory]
    [InlineData("return ClassBuilder.Create(\"flex\", \"gap-4\").Add(\"p-6\", null, \"flex\").When(true, \"a\", \"b\").When(false, \"c\").Build();")]
    [InlineData("var held = new[] { \"flex\", \"gap-4\" }; return ClassBuilder.Create(held).Hover(held).Build() + \"|\" + ClassBuilder.Create().Build();")]
    [InlineData("return ClassBuilder.Create().WithPrefix(\"dark:\", \"from-a  via-b\", \" \", null).WithPrefix(null!, \"flex\").Build();")]
    [InlineData("string[]? none = null; try { return ClassBuilderExtensions.JoinClasses(none!); } catch (System.ArgumentNullException e) { return e.ParamName + \"|\" + e.Message; }")]
    [InlineData("return ClassBuilder.Create().Hover(\"a\").Focus(\"a\").Active(\"a\").FocusWithin(\"a\").Placeholder(\"a\").Visited(\"a\").Disabled(\"a\").Odd(\"a\").Even(\"a\").First(\"a\").Last(\"a\").Before(\"a\").After(\"a\").GroupHover(\"a\").Dark(\"a\").Sm(\"a\").Md(\"a\").Lg(\"a\").Xl(\"a\").Xl2(\"a\").Build();")]
    [InlineData("string[]? none = null; try { return ClassBuilder.Create().When(false, none!).Build() + ClassBuilder.Create().Add(none!).Build(); } catch (System.NullReferenceException) { return \"null\"; }")]
    [InlineData("var held = new string?[] { \"a\", null, \"b\" }; return ClassBuilderExtensions.JoinClasses(held) + \"|\" + ClassBuilderExtensions.JoinClasses(\"a\", \" \", \"b\") + \"|\" + ClassBuilderExtensions.JoinClasses() + \"|\" + ClassBuilder.Create(\"a\").When(true).When(condition: true, classes: \"b\").Build();")]
    [InlineData("return (ClassBuilderExtensions.WhenClass(false, \"a\") == null) + \"|\" + ClassBuilderExtensions.WhenClass(true, \"a\") + \"|\" + ClassBuilderExtensions.WhenClass(false, \"a\", \"b\");")]
    public void TheClassBuilder_TakesItsClassesAsInDotNet(string statements) =>
        ModuleGraph.AssertSameAsDotNet("using eQuantic.UI.Web.Styling;", false, ("case", statements));
}
