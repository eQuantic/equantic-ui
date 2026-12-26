using eQuantic.UI.Conformance.Tests.Infrastructure;
using Xunit;

namespace eQuantic.UI.Conformance.Tests;

/// <summary>
/// What a component's fields and properties start as (#2772). C# gives a primary constructor's parameters their values
/// before any initializer runs, and runs the initializers in the order they are written, a derived type's before its
/// base's constructor. The twin wrote each field's initializer on the class, which JavaScript runs before the line of the
/// constructor that stores a parameter: <c>private string _name = name;</c> started undefined, and
/// <c>= person.Name</c> threw, on a page the server had drawn right.
/// </summary>
public class ComponentInitializerConformanceTests
{
    private const string Header = """
        using System;
        using System.Collections.Generic;
        using System.Linq;
        using eQuantic.UI.Primitives;

        public sealed record Person(string Name);

        public static class Steps
        {
            public static string Log = "";
            public static int At(string name) { Log += name; return Log.Length; }
        }

        """;

    private const string Parameters = Header + """
        public sealed class Greeting(Person person, string word = "hello") : StatefulComponent
        {
            private string _name = person.Name;
            private string _word = word;
            private readonly List<string> _letters = person.Name.Select(letter => letter.ToString()).ToList();
            public string Says => _word + " " + _name + " " + _letters.Count;
            public string Again() => person.Name;
            public override VisualNode Build(ComponentContext context) => new Text(Says);
        }

        public sealed class Plain(string name) : StatelessComponent
        {
            private readonly string _name = name;
            public int Length { get; } = name.Length;
            public string Shown => "[" + _name + "] " + Length;
            public override VisualNode Build(ComponentContext context) => new Text(Shown);
        }

        public sealed class Titled(string title) : StatelessComponent
        {
            public string Title { get; init; } = title;
            private readonly int _length = title.Length;
            public string Shown => Title + _length;
            public override VisualNode Build(ComponentContext context) => new Text(Title);
        }

        public sealed class Counted(int count) : StatefulComponent
        {
            private int _first = count++;
            public int Second { get; } = count++;
            private int _third = count;
            public string Shown => _first + "|" + Second + "|" + _third + "|" + count;
            public override VisualNode Build(ComponentContext context) => new Text(Shown);
        }

        public sealed class Doubled(int value) : StatefulComponent
        {
            public int Value { get => field; set => field = value * 2; } = value + 1;
            public override VisualNode Build(ComponentContext context) => new Text("" + Value);
        }

        public sealed class Trimmed(string? href, int count) : StatelessComponent
        {
            public string? Href { get; init; } = href?.Trim();
            public long Count { get; init; } = count;
            public string Shown => "[" + Href + "] " + Count * 4_000_000_000L;
            public override VisualNode Build(ComponentContext context) => new Text(Shown);
        }

        public sealed class Save(Action<string> onSave, Func<int, int> next) : StatefulComponent
        {
            private readonly Action _commit = () => onSave("saved");
            private readonly Action _maybe = () => { if (onSave != null) onSave("maybe"); };
            private readonly int _value = next(3);
            private readonly List<int> _all = new[] { 1, 2 }.Select(item => next(item)).ToList();
            public string Run() { _commit(); _maybe(); return _value + "|" + string.Join(",", _all); }
            public override VisualNode Build(ComponentContext context) => new Text("");
        }

        public sealed class Named(string caption, string item) : StatelessComponent
        {
            private readonly string _both = caption + item;
            public string Caption() => "[" + _both + "]";
            public int this[int i] => i * 2;
            public override VisualNode Build(ComponentContext context) => new Text(Caption());
        }

        public sealed partial class Halved(string name) : StatefulComponent
        {
            public partial int Length { get; set; } = name.Length;
            private readonly string _name = name + "!";
            public partial int Length { get => field; set => field = value; }
            public string Shown => _name + Length;
            public override VisualNode Build(ComponentContext context) => new Text(Shown);
        }

        public interface ITagged { string Tag { get; } }

        public sealed class Tagged(string tag) : StatelessComponent, ITagged
        {
            string ITagged.Tag { get; } = tag;
            public override VisualNode Build(ComponentContext context) => new Text("");
        }

        public sealed class PlainTagged(string tag) : ITagged { string ITagged.Tag { get; } = tag + "p"; }
        """;

    private static readonly (string Name, string Statements)[] ParameterCases =
    [
        ("a member of a parameter", "return new Greeting(new Person(\"Ana\")).Says;"),
        ("a parameter a method reads too", "var g = new Greeting(new Person(\"Ana\"), \"hi\"); return g.Says + g.Again();"),
        ("a parameter itself", "return new Plain(\"Ana\").Shown;"),
        ("a property of the parameter's own name", "return new Titled(\"Ana\").Shown + new Titled(\"Ana\") { Title = \"Bia\" }.Shown;"),
        ("a parameter each initializer steps", "return new Counted(4).Shown;"),
        ("a property of the parameter's name, through a conversion", "return new Trimmed(\" /p \", 3).Shown + new Trimmed(null, 0) { Href = \"/q\" }.Shown;"),
        ("a delegate an initializer calls", "var log = \"\"; var s = new Save(said => log += said, n => n * 2); var r = s.Run(); return r + log;"),
        ("a parameter a method and an indexer have the name of", "var n = new Named(\"a\", \"b\"); return n.Caption() + n[4];"),
        ("a guarded store", "var d = new Doubled(3); var before = d.Value; d.Value = 5; return before + \"|\" + d.Value;"),
        ("a partial property started on its defining half", "var h = new Halved(\"Ana\"); var before = h.Shown; h.Length = 9; return before + h.Shown;"),
        ("an interface's property, implemented explicitly", "return ((ITagged)new Tagged(\"a\")).Tag + ((ITagged)new PlainTagged(\"b\")).Tag;"),
    ];

    private const string Order = Header + """
        public sealed class Ordered : StatefulComponent
        {
            public int First { get; } = Steps.At("a");
            private int _second = Steps.At("b");
            public int Third { get; set; } = Steps.At("c");
            private int _fourth = Steps.At("d");
            public int Fifth { get => field; set => field = value; } = Steps.At("e");
            private int _sixth = Steps.At("f");
            public string Shown => First + "|" + _second + "|" + Third + "|" + _fourth + "|" + Fifth + "|" + _sixth;
            public override VisualNode Build(ComponentContext context) => new Text(Shown);
        }

        public sealed class Written : StatefulComponent
        {
            private readonly List<int> _items = new() { 1, 2 };
            private int _total;
            public Written(int more) { _items.Add(more); _total = _items.Sum(); }
            public string Shown => _items.Count + "|" + _total;
            public override VisualNode Build(ComponentContext context) => new Text(Shown);
        }

        public class Overridable : StatefulComponent
        {
            public virtual int First { get; } = Steps.At("a");
            public int Second { get; } = Steps.At("b");
            public virtual int Third { get; set; } = Steps.At("c");
            public int Fourth { get => field; set => field = value; } = Steps.At("d");
            private int _fifth = Steps.At("e");
            public string Shown => First + "|" + Second + "|" + Third + "|" + Fourth + "|" + _fifth;
            public override VisualNode Build(ComponentContext context) => new Text(Shown);
        }
        """;

    private static readonly (string Name, string Statements)[] OrderCases =
    [
        ("fields and properties in the order written", "Steps.Log = \"\"; var o = new Ordered(); return o.Shown + Steps.Log;"),
        ("an object initializer after them", "Steps.Log = \"\"; var o = new Ordered { Third = 9 }; return o.Shown + Steps.Log;"),
        ("properties a derived type can override among them", "Steps.Log = \"\"; var o = new Overridable(); return o.Shown + Steps.Log;"),
        ("before a constructor's body", "return new Written(3).Shown;"),
        ("each instance its own", "var a = new Written(3); var b = new Written(4); return a.Shown + b.Shown;"),
    ];

    private const string Bases = Header + """
        public abstract class Framed : StatelessComponent
        {
            private readonly int _frame = Steps.At("f");
            protected Framed(int width) { Steps.At("w" + width); }
            public int Frame => _frame;
        }

        public sealed class Card(int width) : Framed(width + Steps.At("x"))
        {
            private readonly int _card = Steps.At("c" + width);
            public int Order { get; init; } = Steps.At("o");
            public string Shown => _card + "|" + Order + "|" + Frame;
            public override VisualNode Build(ComponentContext context) => new Text(Shown);
        }

        public sealed class Cased(int Width) : Framed(Width)
        {
            private int _wide = Width++;
            public string Shown => _wide + "|" + Width;
            public override VisualNode Build(ComponentContext context) => new Text(Shown);
        }

        public sealed class Explicit : Framed
        {
            private readonly int _own = Steps.At("e");
            public Explicit() : base(Steps.At("y")) { Steps.At("z"); }
            public override VisualNode Build(ComponentContext context) => new Text("" + _own);
        }

        public sealed class Measured(Func<int, int> twice) : Framed(twice(2))
        {
            private readonly int _own = twice(5);
            public string Shown => _own + "|" + twice(1);
            public override VisualNode Build(ComponentContext context) => new Text(Shown);
        }

        public abstract class Hooked : StatelessComponent
        {
            protected Hooked() { Ready(); }
            protected abstract void Ready();
        }

        public sealed class Hook : Hooked
        {
            private int _counted = Steps.At("n");
            private string? _said = Steps.At("s") > 0 ? "start" : null;
            public string Title { get; set; } = "t" + Steps.At("t");
            protected override void Ready() { _counted = 40; _said = null; Title = "ready"; }
            public string Shown => _counted + "|" + (_said ?? "null") + "|" + Title;
            public override VisualNode Build(ComponentContext context) => new Text(Shown);
        }
        """;

    private static readonly (string Name, string Statements)[] BaseCases =
    [
        ("before the base's constructor", "Steps.Log = \"\"; var c = new Card(7); return c.Shown + Steps.Log;"),
        ("before the base's constructor, and an object initializer", "Steps.Log = \"\"; var c = new Card(7) { Order = 40 }; return c.Shown + Steps.Log;"),
        ("a parameter written with a capital", "Steps.Log = \"\"; return new Cased(3).Shown + Steps.Log;"),
        ("a constructor that calls its base's", "Steps.Log = \"\"; new Explicit(); return Steps.Log;"),
        ("a delegate called before the base's constructor", "Steps.Log = \"\"; return new Measured(n => n * 2).Shown + Steps.Log;"),
        ("what a member the base's constructor calls writes", "Steps.Log = \"\"; return new Hook().Shown + Steps.Log;"),
    ];

    private const string Overrides = Header + """
        public abstract class Kinded : StatelessComponent
        {
            public virtual string Kind { get; } = "base";
            public virtual int Rank { get; } = 1;
            public string Read() => Kind + Rank;
            public override VisualNode Build(ComponentContext context) => new Text(Kind);
        }

        public sealed class Special : Kinded
        {
            public override string Kind { get; } = "special";
            public override int Rank { get; }
            public string Below => base.Kind + base.Rank;
        }

        public class Kept : Kinded { }

        public abstract class Page : StatelessComponent
        {
            public virtual string Title => "App";
            public virtual string Blocked { get { return "App"; } }
            public string Read() => Title + Blocked;
            public override VisualNode Build(ComponentContext context) => new Text(Title);
        }

        public class Home : Page
        {
            public override string Title { get; } = "Home";
            public override string Blocked { get; } = "Home";
        }

        public sealed class Deeper : Home { public override string Title { get; } = "Deeper"; public string Below => base.Title; }

        public abstract class Doubling : StatelessComponent
        {
            private int _value;
            public virtual int Value { get => _value; set => _value = value * 2; }
            public override VisualNode Build(ComponentContext context) => new Text("" + Value);
        }

        public sealed class Five : Doubling { public override int Value { get; set; } = 5; }

        public abstract class Shell : StatelessComponent
        {
            protected Shell(string title) { Title = title; Fixed = title; (Other, Fixed) = (title + "!", title + "?"); }
            public virtual string Title { get; set; } = "none";
            public virtual string? Other { get; set; }
            public virtual string Fixed { get; } = "fixed";
            public string Read() => Title + "|" + (Other ?? "null") + "|" + Fixed;
            public override VisualNode Build(ComponentContext context) => new Text(Title);
        }

        public sealed class Person1(string title) : Shell(title)
        {
            public override string Title { get; set; } = "Untitled";
            public override string? Other { get; set; }
            public override string Fixed { get; } = "own";
            public string Below => base.Title + base.Fixed;
        }

        public sealed class Computed(string title) : Shell(title)
        {
            public override string Title => "computed";
            public override string? Other { get; set; } = title + Steps.At("o");
        }

        public sealed class AsTheBase(string title) : Shell(title) { }

        public abstract class Asked : StatelessComponent
        {
            protected Asked(string? said) { if (said != null) Title = said; }
            public abstract string Title { get; set; }
            public override VisualNode Build(ComponentContext context) => new Text(Title);
        }

        public sealed class Answered(string? title) : Asked(title) { public override string Title { get; set; } = "a" + Steps.At("a"); }

        public class Named(string name) : StatelessComponent
        {
            public virtual string Name { get; init; } = name;
            public override VisualNode Build(ComponentContext context) => new Text(Name);
        }

        public class PlainShell
        {
            public PlainShell(string title) { Title = title; this.Fixed = title; }
            public virtual string Title { get; set; } = "none";
            public virtual string Fixed { get; } = "fixed";
        }

        public class PlainUntitled(string title) : PlainShell(title)
        {
            public override string Title { get; set; } = "Untitled";
            public override string Fixed { get; } = "own";
            public string Below => base.Title + "|" + base.Fixed;
        }

        public record RecordShell
        {
            public RecordShell(string title) { Title = title; Fixed = title; }
            public virtual string Title { get; set; } = "none";
            public virtual string Fixed { get; } = "fixed";
        }

        public record RecordUntitled(string Said) : RecordShell(Said)
        {
            public override string Title { get; set; } = "Untitled";
            public override string Fixed { get; } = "own";
            public string Below => base.Title + "|" + base.Fixed;
        }
        """;

    private static readonly (string Name, string Statements)[] OverrideCases =
    [
        ("an auto-property over an auto-property", "var s = new Special(); return s.Kind + s.Rank + s.Read() + s.Below + new Kept().Read();"),
        ("an auto-property over a computed one", "var h = new Home(); var d = new Deeper(); return h.Title + h.Blocked + h.Read() + d.Title + d.Read() + d.Below;"),
        ("an auto-property over one whose setter has a body", "var f = new Five(); var before = f.Value; f.Value = 7; return before + \"|\" + f.Value;"),
        ("a configuration over an override", "return new Five { Value = 9 }.Value;"),
        ("what the base's constructor writes to an override", "var p = new Person1(\"Ana\"); return p.Read() + p.Below;"),
        ("what the base's constructor writes to a computed override", "Steps.Log = \"\"; var c = new Computed(\"Ana\"); return c.Read() + Steps.Log;"),
        ("what the base's constructor writes with no override", "return new AsTheBase(\"Ana\").Read();"),
        ("an abstract property the base's constructor writes", "Steps.Log = \"\"; return new Answered(\"Ana\").Title + new Answered(null).Title + Steps.Log;"),
        ("a virtual property of the parameter's name", "return new Named(\"Ana\").Name + new Named(\"Ana\") { Name = \"Bia\" }.Name;"),
        ("a plain class's", "var p = new PlainUntitled(\"Ana\"); return p.Title + p.Fixed + p.Below;"),
        ("a record's, its copy and its equality",
            "var r = new RecordUntitled(\"Ana\"); var c = r with { Title = \"Bia\" }; return r.Title + r.Fixed + r.Below + c.Title + c.Below + (r == c) + (r == new RecordUntitled(\"Ana\"));"),
    ];

    private const string Lambdas = Header + """
        public sealed class Reads(int count) : StatefulComponent
        {
            private readonly Func<int> _read = () => count;
            public string Bumped() { var before = _read(); count++; return before + "|" + _read(); }
            public override VisualNode Build(ComponentContext context) => new Text("" + count);
        }

        public abstract class Based : StatefulComponent
        {
            protected Based(int start) { Start = start; }
            public int Start { get; }
        }

        public sealed class ReadsOverABase(int count) : Based(count)
        {
            private readonly Func<int> _read = () => count;
            public string Bumped() { var before = _read(); count++; return before + "|" + _read() + "|" + Start; }
            public override VisualNode Build(ComponentContext context) => new Text("" + count);
        }

        public struct Dot { public int X; public void Move() { X += 5; } }

        public sealed class Written(int a, int b, Dot at, Dot to) : Based(1)
        {
            private readonly Func<int> _a = () => a;
            private readonly Func<int> _at = () => at.X;
            private readonly Func<int> _to = () => to.X;
            public string Swap() { (a, b) = (b, a); at.X += 5; to.Move(); return _a() + "|" + _at() + "|" + _to() + "|" + a + b + at.X + to.X; }
            public override VisualNode Build(ComponentContext context) => new Text("");
        }

        public class PlainBase { }

        public sealed class PlainReads(int count) : PlainBase
        {
            private readonly Func<int> _read = () => count;
            public string Bumped() { var before = _read(); count++; return before + "|" + _read(); }
        }

        public sealed class PlainCounted(int count)
        {
            private int _first = count++;
            public string Shown => _first + "|" + count;
        }
        """;

    private static readonly (string Name, string Statements)[] LambdaCases =
    [
        ("a lambda reads what a method wrote", "return new Reads(4).Bumped();"),
        ("a lambda over a base of its own", "return new ReadsOverABase(4).Bumped();"),
        ("a lambda reads what every kind of write left", "return new Written(1, 2, new Dot { X = 1 }, new Dot { X = 1 }).Swap();"),
        ("a plain class's lambda", "return new PlainReads(4).Bumped();"),
        ("a plain class's stepped parameter", "return new PlainCounted(4).Shown;"),
    ];

    private const string Read = Header + """
        public abstract class Shell : StatelessComponent
        {
            protected Shell() { Slug = Title.ToLowerInvariant(); Area = Width * 2; }
            public virtual string Title { get; } = "None";
            public virtual int Width { get; init; } = 3;
            public string Slug { get; }
            public int Area { get; }
            public override VisualNode Build(ComponentContext context) => new Text(Slug + Title + Area + Width);
        }

        public class Home : Shell
        {
            public override string Title { get; } = "Home";
            public override int Width { get; init; } = Steps.At("wwww");
            public string Shown => Slug + Title + base.Title + Area + "|" + Width + base.Width;
        }

        public sealed class Inner : Home { public override string Title { get; } = "Inner" + Steps.At("i"); }

        public sealed class Bare : Shell { public string Shown => Slug + Title + Area; }

        public abstract class Hooks : StatefulComponent
        {
            private readonly string _own = "own";
            public string Said { get; } = "";
            protected Hooks(int start) { Said = Describe() + _own + start; }
            private string Describe() => "<" + Told() + ">";
            protected virtual string Told() => "base";
            public override VisualNode Build(ComponentContext context) => new Text(Said);
        }

        public sealed class Teller(string name, int start) : Hooks(start)
        {
            private readonly List<string> _words = new() { name, "b" };
            private int _count = start;
            private string? _none;
            private readonly Func<string> _late = () => name + "!";
            protected override string Told() { _count++; name += "?"; return string.Join(",", _words) + _count + (_none ?? "null") + name + _late(); }
            public string Shown => Said + _count + name;
        }

        public abstract class Fielded : StatelessComponent
        {
            protected Fielded() { Told = Text; }
            public abstract string Text { get; init; }
            public string Told { get; }
            public override VisualNode Build(ComponentContext context) => new Text(Text);
        }

        public sealed class Trimmed : Fielded
        {
            public override string Text { get => field + "."; init => field = value.Trim(); } = " as written ";
        }

        public class Rules
        {
            public Rules() { Names.Add("required"); Size = Names.Count + Width; }
            public virtual List<string> Names { get; } = new();
            protected virtual int Width => 1;
            public int Size { get; }
        }

        public class EmailRules(int extra) : Rules
        {
            public override List<string> Names { get; } = new() { "email" };
            protected override int Width => extra;
            public string Shown => string.Join(",", Names) + Size + base.Names.Count;
        }

        public record Shape(string Name)
        {
            public Shape(string name, bool tagged) : this(name) { if (tagged) Tag = Kind.ToUpperInvariant() + Sides; }
            public virtual string Kind { get; init; } = "shape";
            public virtual int Sides { get; } = 0;
            public string Tag { get; init; } = "none";
        }

        public record Drawn
        {
            public Drawn() { Tag = Kind.ToUpperInvariant() + Sides; }
            public virtual string Kind { get; init; } = "drawn";
            public virtual int Sides { get; }
            public string Tag { get; }
        }

        public record Square(string Name) : Drawn
        {
            public override string Kind { get; init; } = "square" + Name;
            public override int Sides { get; } = 4;
        }

        public class Spoken
        {
            public Spoken() { Said = ToString() + $"{GetHashCode()}" + Equals("x"); }
            public string Said { get; }
            public override string ToString() => "spoken";
        }

        public class Named(string name) : Spoken
        {
            private readonly string _name = name + "!";
            public override string ToString() => _name;
            public override int GetHashCode() => _name.Length;
            public override bool Equals(object? other) => _name == "me!";
        }

        public class Hashed { public Hashed() { Hash = GetHashCode(); Same = Equals("x"); } public int Hash { get; } public bool Same { get; } }

        public class Coded(int code) : Hashed
        {
            private readonly int _code = code * 2;
            public override int GetHashCode() => _code;
            public override bool Equals(object? other) => _code == 4;
        }

        public abstract class Nest : StatelessComponent
        {
            protected Nest(string inside) { Seen = Mark + "(" + inside + ")"; }
            public virtual string Mark { get; } = "nest";
            public string Seen { get; }
            public override VisualNode Build(ComponentContext context) => new Text(Seen);
        }

        public sealed class Twig(string mark, Nest? inside = null) : Nest(inside == null ? "" : inside.Seen)
        {
            public override string Mark { get; } = mark == "" ? throw new ArgumentException("no mark") : mark;
        }

        public sealed class Failing(string mark) : Nest(Fail(mark))
        {
            private static string Fail(string mark) => mark == "" ? throw new ArgumentException("no mark") : mark;
            public static string Tried(string mark) { try { return new Failing(mark).Seen; } catch (ArgumentException) { return "caught"; } }
            public override string Mark { get; } = "f" + mark;
        }

        public sealed class Trying(string mark) : Nest(Failing.Tried(mark) + Failing.Tried("in"))
        {
            public override string Mark { get; } = "t" + Failing.Tried("");
        }

        public abstract class Configured : StatelessComponent
        {
            protected Configured() { this.Configure(); }
            public virtual string Title { get; } = "None";
            public string Slug { get; set; } = "";
            public override VisualNode Build(ComponentContext context) => new Text(Slug);
        }

        public static class ConfiguredExtensions { public static void Configure(this Configured shell) => shell.Slug = shell.Title.ToLowerInvariant(); }

        public sealed class Landing : Configured { public override string Title { get; } = "Home"; }
        """;

    private static readonly (string Name, string Statements)[] ReadCases =
    [
        ("a component's overridden properties", "Steps.Log = \"\"; return new Home().Shown + new Bare().Shown + Steps.Log;"),
        ("two levels below", "Steps.Log = \"\"; var i = new Inner(); return i.Shown + i.Title + Steps.Log;"),
        ("a configuration after it", "return new Home { Width = 9 }.Shown;"),
        ("what a method it overrides reads", "var t = new Teller(\"a\", 4); return t.Shown;"),
        ("a store the property guards", "var t = new Trimmed(); return t.Told + t.Text;"),
        ("a plain class's", "var e = new EmailRules(12); return e.Shown + new Rules().Size;"),
        ("a record's", "var s = new Square(\"x\"); return s.Tag + s.Kind + s.Sides + new Drawn().Tag + (s == new Square(\"x\")) + (s with { Kind = \"k\" }).Tag;"),
        ("what object declares", "var c = new Coded(2); return new Named(\"me\").Said + new Named(\"ana\").Said + c.Hash + c.Same;"),
        ("what an extension called on it reads", "return new Landing().Slug;"),
        ("one built for another's base call", "return new Twig(\"a\", new Twig(\"b\", new Twig(\"c\"))).Seen;"),
        ("one that throws on the way", "return new Trying(\"\").Seen + new Trying(\"x\").Seen + Failing.Tried(\"\") + new Twig(\"z\").Seen;"),
    ];

    private const string OnOneName = Header + """
        public abstract class Titled : StatelessComponent
        {
            protected Titled(string title) { Title = title; }
            public virtual string Title { get; }
            public string BaseTitle => Title;
            public override VisualNode Build(ComponentContext context) => new Text(Title);
        }

        public sealed class Over(string title) : Titled(title + "x")
        {
            public override string Title { get; } = title + "y";
            public string Below => BaseTitle + base.Title;
        }

        public sealed class Always() : Titled("t") { public override string Title { get; } = "over"; public string Below => BaseTitle + base.Title; }

        public abstract class Sized : StatelessComponent
        {
            protected Sized(string title, int width) { Title = title.Trim(); if (width > 3) Width = width; }
            public virtual string Title { get; } = "none";
            public virtual int Width { get; } = 7;
            public string Below => Title + Width;
            public override VisualNode Build(ComponentContext context) => new Text(Title);
        }

        public sealed class Small(int width) : Sized(" t", width)
        {
            public override string Title { get; } = "over";
            public override int Width { get; }
            public string Shown => Below + base.Title + base.Width;
        }

        public sealed class Paired : StatelessComponent
        {
            public Paired(string title, int rank) { (Title, Rank) = (title, rank); }
            public string Title { get; }
            public int Rank { get; }
            public override VisualNode Build(ComponentContext context) => new Text(Title);
        }

        public class Counts : StatelessComponent
        {
            public Counts(string title) { Length = title.Length; }
            public virtual string Title { get; } = "def";
            public string Caption { get; set; } = "cap";
            public int Length { get; }
            public override VisualNode Build(ComponentContext context) => new Text(Title);
        }

        public sealed class Unwritten : StatelessComponent
        {
            public Unwritten(string caption, int level) { if (level > 3) Caption = caption; }
            public string Caption { get; set; } = "cap";
            public int Level { get; } = 5;
            public override VisualNode Build(ComponentContext context) => new Text(Caption);
        }

        public class Heading : StatelessComponent
        {
            public Heading(string title) { Title = title.ToUpperInvariant(); }
            public string Title { get; set; }
            public override VisualNode Build(ComponentContext context) => new Text(Title);
        }

        public sealed class Raw(string title) : Heading(title)
        {
            public string Own() => title;
            public string Shown => Title + title;
        }

        public class Many(int count) : StatelessComponent
        {
            public long Count { get; init; } = count;
            public override VisualNode Build(ComponentContext context) => new Text("" + Count);
        }

        public sealed class More(int count) : Many(count + 1)
        {
            private readonly Func<int> _read = () => count;
            public string Shown => Count * 4_000_000_000L + "|" + count + _read();
            public void Step() => count++;
        }

        public class Kept(string title) : StatelessComponent
        {
            public string First() => title;
            public override VisualNode Build(ComponentContext context) => new Text(title);
        }

        public class KeptAgain(string title) : Kept(title + "b") { public string Second() => title; }

        public sealed class KeptThrice(string title) : KeptAgain(title + "c") { public string Third() => title; }

        public class PlainHeading(string title) { public string Title { get; set; } = title.ToUpperInvariant(); }

        public class PlainRaw(string title) : PlainHeading(title)
        {
            public string Own() { title += "."; return title; }
            public string Shown => Title + title;
        }

        public abstract class Grid : StatelessComponent
        {
            public abstract int Columns { get; }
            public abstract bool Wide { get; set; }
            public string Shown => Columns + "|" + Wide;
            public override VisualNode Build(ComponentContext context) => new Text(Shown);
        }

        public sealed class Three : Grid
        {
            public override int Columns { get; } = 3;
            public override bool Wide { get; set; } = true;
        }

        public sealed class Four(int columns) : Grid
        {
            public override int Columns => columns;
            public override bool Wide { get => columns > 3; set => columns = value ? 9 : 0; }
        }

        public class First : StatelessComponent
        {
            public virtual int N { get; set; } = 1;
            public override VisualNode Build(ComponentContext context) => new Text("" + N);
        }

        public abstract class Second : First { public abstract override int N { get; set; } }

        public sealed class Third : Second { public override int N { get; set; } = 3; }

        public class Numbered(int n) : StatelessComponent
        {
            public string Shown => "n" + n;
            public override VisualNode Build(ComponentContext context) => new Text(Shown);
        }

        public sealed class Fixed() : Numbered(3) { }

        public class Subtitled : StatelessComponent
        {
            public virtual string? Sub { get; set; } = "sub";
            public override VisualNode Build(ComponentContext context) => new Text(Sub ?? "");
        }

        public sealed class Guarded : Subtitled { public override string? Sub { get => field ?? "none"; set; } }

        public sealed class Alone : StatelessComponent
        {
            public string? Sub { get => field ?? "none"; set; }
            public override VisualNode Build(ComponentContext context) => new Text(Sub ?? "");
        }
        """;

    private static readonly (string Name, string Statements)[] OnOneNameCases =
    [
        ("a base's parameter of its virtual property's name", "return new Over(\"t\").Below + new Always().Below;"),
        ("one its body writes under a condition", "return new Small(9).Shown + new Small(2).Shown;"),
        ("ones its body writes as a tuple", "var p = new Paired(\"t\", 4); return p.Title + p.Rank;"),
        ("ones its body never writes", "var c = new Counts(\"tt\"); var u = new Unwritten(\"new\", 2); return c.Title + c.Length + c.Caption + u.Caption + u.Level + new Unwritten(\"new\", 4).Caption;"),
        ("a parameter over an inherited property", "var r = new Raw(\"Dd\"); return r.Shown + r.Own();"),
        ("a parameter over an inherited property of another type", "var m = new More(2); m.Step(); return m.Shown;"),
        ("a parameter each level captures", "var k = new KeptThrice(\"a\"); return k.First() + \"|\" + k.Second() + \"|\" + k.Third();"),
        ("a plain class's parameter over an inherited property", "var p = new PlainRaw(\"Dd\"); p.Title += \"!\"; return p.Own() + p.Shown;"),
        ("an abstract property's first value", "var f = new Four(4); return new Three().Shown + f.Shown;"),
        ("a property declared abstract again", "var t = new Third(); t.N++; return t.N + \"|\" + new First().N;"),
        ("a base clause with no parameters", "return new Fixed().Shown;"),
        ("a setter of the compiler's beside a getter with a body", "var g = new Guarded(); var a = new Alone(); var before = g.Sub + a.Sub; g.Sub = \"x\"; a.Sub = \"y\"; return before + g.Sub + a.Sub;"),
    ];

    private const string Stepped = Header + """
        public sealed class Counter : StatefulComponent
        {
            public Counter(int w) { W = w; W++; W += 2; }
            public int W { get => field + 1; } = 3;
            public override VisualNode Build(ComponentContext context) => new Text("" + W);
        }

        public sealed class Worded : StatefulComponent
        {
            public Worded(string? w) { W = w ?? ""; W ??= "def"; W += "!"; (this.W) += "?"; }
            public string? W { get => field == "" ? null : field; }
            public override VisualNode Build(ComponentContext context) => new Text(W ?? "null");
        }

        public record Score
        {
            public Score(int w) { W = w; W -= 1; --W; Last = W++; }
            public int W { get => field + 10; }
            public int Last { get; }
        }

        public class Ranked
        {
            public Ranked() { Rank += 1; Open |= true; }
            public virtual int Rank { get; } = 1;
            public virtual bool Open { get; }
        }

        public class Over : Ranked { public override int Rank { get; } = 10; public string Below => base.Rank + "|" + Rank + base.Open; }
        """;

    private static readonly (string Name, string Statements)[] SteppedCases =
    [
        ("a number", "return new Counter(10).W;"),
        ("a text", "return new Worded(null).W + new Worded(\"a\").W;"),
        ("a record's", "var s = new Score(20); return s.W + \"|\" + s.Last;"),
        ("one a derived type overrides", "return new Over().Below + new Ranked().Rank;"),
    ];

    /// <summary>A constructor that runs another of its type's first, each the widest, which the twin has.</summary>
    private const string Chained = Header + """
        public sealed class Card : StatelessComponent
        {
            public string Title { get; set; } = "none" + Steps.At("d");
            private readonly List<int> _items = new();
            public int N { get; }
            public string Given { get; } = "";
            public Card(string title) { Title = title; _items.Add(title.Length); }
            public Card(string title, int n) : this(title.Trim()) { N = n; Given = title; Title += "."; }
            public string Shown => Title + N + "[" + Given + "]" + string.Join(",", _items);
            public override VisualNode Build(ComponentContext context) => new Text(Shown);
        }

        public sealed class Primary(string title) : StatelessComponent
        {
            private readonly string _heading = title + Steps.At("h");
            public Primary(string text, int size) : this(text + size) { Size = size; }
            public int Size { get; }
            public string Again() => title;
            public string Shown => _heading + "|" + Size + "|" + Again();
            public override VisualNode Build(ComponentContext context) => new Text(Shown);
        }

        public sealed class Swapped : StatelessComponent
        {
            public string Shown { get; } = "";
            public Swapped(int a, int b) { Shown = a + "-" + b; }
            public Swapped(int a, int b, string end) : this(b, a) { Shown += end + a + b; }
            public override VisualNode Build(ComponentContext context) => new Text(Shown);
        }

        public sealed class Thrice : StatelessComponent
        {
            public string Said { get; set; } = "0";
            public Thrice(string a) { var mark = "1"; Said += a + mark; }
            public Thrice(string a, int b) : this(a + b) { var mark = "2"; Said += a + b + mark; }
            public Thrice(string a, int b, bool c) : this(a + "x", b + 1) { var mark = "3"; Said += a + b + (c ? "t" : "f") + mark; }
            public override VisualNode Build(ComponentContext context) => new Text(Said);
        }

        public sealed class Early : StatelessComponent
        {
            public int Size { get; set; }
            public string Word { get; } = "";
            public Early(int n) { if (n > 3) { Size = 9; return; } Size = n; }
            public Early(int n, string word) : this(n + 1) { Word = word + Size; }
            public override VisualNode Build(ComponentContext context) => new Text(Word);
        }

        public sealed class Defaulted : StatelessComponent
        {
            public string Shown { get; } = "";
            public Defaulted(string first, int count = 4, params string[] rest) { Shown = first + count + rest.Length; }
            public Defaulted(int a, int b, int c, int d) : this(a + "" + b) { Shown += c + d; }
            public override VisualNode Build(ComponentContext context) => new Text(Shown);
        }

        public sealed class Rested : StatelessComponent
        {
            public string Shown { get; } = "";
            public Rested(string first, int count = 4, params string[] rest) { Shown = first + count + string.Join("/", rest); }
            public Rested(int a, int b, int c, int d) : this(count: a, first: "f" + b, rest: [c + "c", d + "d"]) { }
            public override VisualNode Build(ComponentContext context) => new Text(Shown);
        }

        public sealed class Parsed : StatelessComponent
        {
            public int Doubled { get; }
            public int Last { get; }
            public Parsed(int value) { Doubled = value * 2; }
            public Parsed(string text, bool _) : this(int.TryParse(text, out var value) ? value : -1) { Last = value; }
            public override VisualNode Build(ComponentContext context) => new Text("" + Last);
        }

        public abstract class Kinded : StatelessComponent
        {
            protected Kinded(string from) { Slug = Kind + from; }
            public virtual string Kind { get; } = "kinded";
            public string Slug { get; }
            public override VisualNode Build(ComponentContext context) => new Text(Slug);
        }

        public sealed class Based : Kinded
        {
            private readonly int _step = Steps.At("s");
            public override string Kind { get; } = "based";
            public string Title { get; set; } = "d";
            public int N { get; }
            public Based(string title) : base("<" + title + ">") { Title = title; }
            public Based(string title, int n) : this(title + n) { N = n; }
            public string Shown => Title + N + Slug + _step;
        }

        public class Overriding : StatelessComponent
        {
            public virtual string Title { get; set; } = "d" + Steps.At("t");
            public int N { get; }
            public Overriding(string title) { Title = title; }
            public Overriding(string title, int n) : this(title) { N = n; }
            public string Shown => Title + N;
            public override VisualNode Build(ComponentContext context) => new Text(Title);
        }
        """;

    private static readonly (string Name, string Statements)[] ChainedCases =
    [
        ("what the one it reaches writes", "Steps.Log = \"\"; return new Card(\" Hi \", 2).Shown + Steps.Log;"),
        ("an object initializer after both", "return new Card(\"Hi\", 2) { Title = \"over\" }.Shown;"),
        ("a primary constructor", "Steps.Log = \"\"; return new Primary(\"Hi\", 2).Shown + Steps.Log;"),
        ("arguments of its parameters' names, crossed", "return new Swapped(1, 2, \"!\").Shown;"),
        ("three of them, each with names of its own", "return new Thrice(\"a\", 1, true).Said;"),
        ("one that returns early", "return new Early(9, \"w\").Word + new Early(1, \"w\").Word;"),
        ("the defaults of the one it reaches", "return new Defaulted(1, 2, 3, 4).Shown;"),
        ("its arguments by name", "return new Rested(1, 2, 3, 4).Shown;"),
        ("a variable an argument declares", "var p = new Parsed(\"21\", true); var q = new Parsed(\"x\", true); return p.Doubled + \"|\" + p.Last + \"|\" + q.Doubled + \"|\" + q.Last;"),
        ("a base's constructor under it", "Steps.Log = \"\"; return new Based(\"t\", 3).Shown + Steps.Log;"),
        ("a property a derived type can override", "Steps.Log = \"\"; return new Overriding(\"x\", 2).Shown + Steps.Log;"),
    ];

    [SkippableTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void AConstructorThatRunsAnotherFirst_RunsItOnce(bool typeAnnotations) =>
        ModuleGraph.AssertSameAsDotNet(Chained, typeAnnotations, ChainedCases);

    [SkippableTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void AnInitializer_ReadsTheConstructorsParameters(bool typeAnnotations) =>
        ModuleGraph.AssertSameAsDotNet(Parameters, typeAnnotations, ParameterCases);

    [SkippableTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void Initializers_RunInTheOrderTheyAreWritten(bool typeAnnotations) =>
        ModuleGraph.AssertSameAsDotNet(Order, typeAnnotations, OrderCases);

    [SkippableTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void Initializers_RunBeforeABasesConstructor(bool typeAnnotations) =>
        ModuleGraph.AssertSameAsDotNet(Bases, typeAnnotations, BaseCases);

    [SkippableTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void AnOverriddenProperty_KeepsAStoreAtEachLevel(bool typeAnnotations) =>
        ModuleGraph.AssertSameAsDotNet(Overrides, typeAnnotations, OverrideCases);

    [SkippableTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void ALambdaAnInitializerMakes_ReadsTheParameterTheInstanceHolds(bool typeAnnotations) =>
        ModuleGraph.AssertSameAsDotNet(Lambdas, typeAnnotations, LambdaCases);

    [SkippableTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void ABasesConstructor_ReadsTheDerivedTypesFirstValues(bool typeAnnotations) =>
        ModuleGraph.AssertSameAsDotNet(Read, typeAnnotations, ReadCases);

    [SkippableTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void AParameterAndAPropertyOfOneName_KeepAValueEach(bool typeAnnotations) =>
        ModuleGraph.AssertSameAsDotNet(OnOneName, typeAnnotations, OnOneNameCases);

    [SkippableTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void AReadAndWriteOfAPropertyWithNoSetter_ReadsTheGetterAndWritesTheStore(bool typeAnnotations) =>
        ModuleGraph.AssertSameAsDotNet(Stepped, typeAnnotations, SteppedCases);
}
