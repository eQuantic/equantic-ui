using eQuantic.UI.Conformance.Tests.Infrastructure;
using Xunit;

namespace eQuantic.UI.Conformance.Tests;

/// <summary>
/// One method over one target is one delegate, whichever way C# names it and however many times, and handlers combined in
/// one order are one too, so <c>==</c>, a set and <c>-=</c> find a handler made again. In the browser each was a function
/// of its own, and a handler an app took away went on being called (#2984, #3323, #3327, #3329, #2920).
/// </summary>
public class AHandlerIsOneDelegateConformanceTests
{
    private const string Source = """
        using System;
        using System.Collections.Generic;
        using System.Linq;
        using System.Text;
        using eQuantic.UI.Primitives;

        public static class Told
        {
            public static string Text = "";
            public static Action Says(string letter) => () => Text += letter;
            public static string Of(Action? run) { Text = ""; run?.Invoke(); return Text.Length == 0 ? "nothing" : Text; }
        }

        public interface IRings { event Action? Rang; void Ring(); }

        public class Bell : IRings
        {
            public event Action? Rang;
            public void Ring() => Rang?.Invoke();
            public bool RingsAs(Bell other) => Rang == other.Rang;
            public bool IsSilent => Rang == null;
        }

        public class Kept : IRings
        {
            private Action? _held;
            public event Action? Rang { add => _held += value; remove => _held -= value; }
            public void Ring() => _held?.Invoke();
        }

        public class Solo
        {
            public static event Action<int>? Rang;
            public static int Heard;
            public static void Hear(int n) => Heard += n;
            public static void Listen() => Rang += Hear;
            public static void Stop() => Rang -= Solo.Hear;
            public static void Ring(int n) => Rang?.Invoke(n);
            public static Action<int> Bare() => Hear;
            public static Action<int> Named() => Solo.Hear;
            public static void Forget() { Rang = null; Heard = 0; }
        }

        public class Duo : Solo { public static Action<int> Inherited() => Hear; public static Action<int> InheritedByName() => Duo.Hear; }

        public static class Plain
        {
            public static int Next(int n) => n + 1;
            public static Func<int, int> Bare() => Next;
            public static Func<int, int> Named() => Plain.Next;
        }

        public static class Pool<T>
        {
            public static int Count;
            public static int Take() => ++Count;
            public static Func<int> Bare() => Take;
            public static Func<int> Named() => Pool<T>.Take;
        }

        public interface ITells
        {
            static int Tell(int n) => n + 2;
            static Func<int, int> Bare() => Tell;
            static Func<int, int> Named() => ITells.Tell;
        }

        public class Base
        {
            public int Seen;
            public virtual void OnRang() => Seen++;
            public void OnOther() => Seen += 10;
        }

        public class Derived : Base
        {
            public override void OnRang() => Seen += 100;
            public Action OfBase() => base.OnRang;
            public Action OfThis() => this.OnRang;
            public Action Bare() => OnRang;
            public Action OtherOfBase() => base.OnOther;
            public Action OtherBare() => OnOther;
        }

        public static class Reach
        {
            public static int Twice(this Base target) => target.Seen * 2;
            public static int Wide(this string text) => text.Length;
        }

        public static class Counted
        {
            private static int _asked;
            public static int Asked(this Base target) => ++_asked + target.Seen;
        }

        public struct Cell { public int Value; public int Read() => Value; public int Raise() => ++Value; }
        public readonly record struct Mark(int Value) { public int Read() => Value; }
        public record Person(string Name) { public string Says() => Name; }
        public delegate int Same(int x);

        public class Node
        {
            public Action<float>? OnScrolled { get; set; }
            public Func<int, int>? Step { get; init; }
        }

        public class Page
        {
            public float Seen;
            public bool Absent;
            public void Handle(float at) => Seen += at;
            public Action<float>? Given() => Absent ? null : Handle;
            public Node Drawn() => new Node { OnScrolled = Handle };
            public Node DrawnByThis() => new Node { OnScrolled = this.Handle };
            public Node DrawnAsGiven() => new Node { OnScrolled = Given() };
            public Node DrawnOf(Page other) => new Node { OnScrolled = other.Handle };
            public Node DrawnStatic() => new Node { Step = Plain.Next };
            public ScrollView View() => new ScrollView(new Text("a")) { OnScrolled = Handle };
            public ScrollView ViewAsGiven() => new ScrollView(new Text("a")) { OnScrolled = Given() };
        }

        public static class Generic
        {
            public static bool Clears<T>(List<T> list) { Action a = list.Clear, b = list.Clear; return a == b; }
            public static bool Empties<T>() { Func<IEnumerable<T>> a = Enumerable.Empty<T>, b = Enumerable.Empty<T>; return a == b; }
            public static Func<IEnumerable<T>> Empty<T>() => Enumerable.Empty<T>;
        }
        """;

    private const string Letters = "Action a = Told.Says(\"a\"), b = Told.Says(\"b\"), c = Told.Says(\"c\"), d = Told.Says(\"d\"); ";

    [SkippableTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void ADelegateOfSeveralHandlers_IsTakenAwayAsTheRunItIs(bool annotate)
    {
        Skip.IfNot(JsExecutor.IsAvailable, "No bun binary available for JS execution.");
        ModuleGraph.AssertSameAsDotNet(Source, annotate,
            ("a run at the start", Letters + "Action? all = a + b + c; var run = a + b; all -= run; return Told.Of(all);"),
            ("a run in the middle", Letters + "Action? all = a + b + c + d; all -= b + c; return Told.Of(all);"),
            ("a run at the end", Letters + "Action? all = a + b + c; all -= b + c; return Told.Of(all);"),
            ("a run that appears twice", Letters + "Action? all = a + b + c + a + b; all -= a + b; return Told.Of(all);"),
            ("a run over itself", Letters + "Action? all = a + a + a; all -= a + a; return Told.Of(all);"),
            ("a run that is not there", Letters + "Action? all = a + b + c; var before = all; all -= a + c; return Told.Of(all) + (before == all);"),
            ("a run in another order", Letters + "Action? all = a + b; all -= b + a; return Told.Of(all);"),
            ("a run longer than the list", Letters + "Action? all = a; all -= a + b; return Told.Of(all);"),
            ("the whole list", Letters + "Action? all = a + b; all -= a + b; return Told.Of(all) + (all == null);"),
            ("by the operator", Letters + "var all = (a + b + c) - (b + c); return Told.Of(all) + (all == a);"),
            ("a list added whole, one of it taken", Letters + "Action? all = a; all += b + c; all -= b; return Told.Of(all);"),
            ("nothing taken", Letters + "Action? all = a + b; Action? none = null; all -= none; return Told.Of(all);"),
            ("from nothing", Letters + "Action? all = null; all -= a + b; return all == null;"),
            ("a function's last answer", "Func<int> one = () => 1, two = () => 2, three = () => 3; Func<int>? all = one + two + three; all -= two + three; return all!();"),
            ("an event", Letters + "var bell = new Bell(); bell.Rang += a; bell.Rang += b; bell.Rang += c; bell.Rang -= a + b; return Told.Of(bell.Ring);"),
            ("an event given the list whole", Letters + "var bell = new Bell(); var both = a + b; bell.Rang += both; bell.Rang += c; bell.Rang -= both; return Told.Of(bell.Ring);"),
            ("an event left silent", Letters + "var bell = new Bell(); bell.Rang += a + b; bell.Rang -= a + b; return bell.IsSilent;"),
            ("an event through its interface", Letters + "IRings bell = new Bell(); bell.Rang += a + b; bell.Rang += c; bell.Rang -= a + b; return Told.Of(bell.Ring);"),
            ("an event with accessors", Letters + "IRings bell = new Kept(); bell.Rang += a + b; bell.Rang += c; bell.Rang -= b + c; return Told.Of(bell.Ring);"));
    }

    [SkippableTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void TwoDelegatesCombinedOfTheSameHandlers_AreEqual(bool annotate)
    {
        Skip.IfNot(JsExecutor.IsAvailable, "No bun binary available for JS execution.");
        ModuleGraph.AssertSameAsDotNet(Source, annotate,
            ("two", Letters + "Action x = a + b, y = a + b; return $\"{x == y}|{x != y}|{x.Equals(y)}|{object.Equals(x, y)}\";"),
            ("another order", Letters + "Action x = a + b, z = b + a; return $\"{x == z}|{x != z}|{x.Equals(z)}\";"),
            ("a set", Letters + "Action x = a + b, y = a + b; return new HashSet<Action> { x, y }.Count;"),
            ("a dictionary's key", Letters + "var held = new Dictionary<Action, int> { [a + b] = 7 }; return held.TryGetValue(a + b, out var seven) ? seven : 0;"),
            ("a list's search", Letters + "var held = new List<Action> { a, a + b }; return $\"{held.IndexOf(a + b)}|{held.Contains(b + a)}\";"),
            ("three", Letters + "return a + b + c == a + b + c;"),
            ("three, joined otherwise", Letters + "return (a + b) + c == a + (b + c);"),
            ("one twice", Letters + "return $\"{a + a == a + a}|{a + a == a}|{a + a == a + a + a}\";"),
            ("what is left of a longer one", Letters + "return (a + b + c) - c == a + b;"),
            ("one of two is the other", Letters + "return (a + b) - b == a;"),
            ("of methods' groups", "var one = new Base(); Action x = one.OnRang; x += one.OnOther; Action y = one.OnRang; y += one.OnOther; return x == y;"),
            ("two events", Letters + "var one = new Bell(); var two = new Bell(); one.Rang += a; one.Rang += b; two.Rang += a + b; var alike = one.RingsAs(two); two.Rang += c; return $\"{alike}|{one.RingsAs(two)}\";"),
            ("both run", Letters + "Action x = a + b, y = a + b; return Told.Of(x) + Told.Of(y);"));
    }

    [SkippableTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void AMethod_IsOneDelegateWhicheverWayItIsNamed(bool annotate)
    {
        Skip.IfNot(JsExecutor.IsAvailable, "No bun binary available for JS execution.");
        ModuleGraph.AssertSameAsDotNet(Source, annotate,
            ("taken away by its class's name", "Solo.Forget(); Solo.Listen(); Solo.Stop(); Solo.Ring(5); return Solo.Heard;"),
            ("a static's bare name and its class's", "return $\"{Solo.Bare() == Solo.Named()}|{Solo.Bare() == Solo.Hear}|{object.ReferenceEquals(Solo.Bare().Target, null)}\";"),
            ("a static by a derived class's name", "return $\"{Duo.Inherited() == Solo.Hear}|{Duo.InheritedByName() == Solo.Named()}|{Solo.Bare() == Duo.Hear}\";"),
            ("a static class's", "return $\"{Plain.Bare() == Plain.Named()}|{Plain.Bare() == Plain.Next}\";"),
            ("a generic class's", "return $\"{Pool<int>.Bare() == Pool<int>.Named()}|{Pool<int>.Bare() == Pool<int>.Take}|{Pool<int>.Bare() == Pool<string>.Bare()}\";"),
            ("an interface's", "return $\"{ITells.Bare() == ITells.Named()}|{ITells.Bare() == ITells.Tell}\";"),
            ("this, bare and named", "var one = new Derived(); return $\"{one.Bare() == one.OfThis()}|{one.Bare() == one.OnRang}\";"),
            ("another instance's", "var one = new Derived(); var two = new Derived(); return one.Bare() == two.Bare();"),
            ("a base's", "var one = new Derived(); return $\"{one.OfBase() == one.OfBase()}|{one.OfBase() == one.OfThis()}|{one.OtherOfBase() == one.OtherBare()}\";"),
            ("a base's, taken away", "var one = new Derived(); var bell = new Bell(); bell.Rang += one.OfBase(); bell.Rang += one.Bare(); bell.Rang -= one.OfBase(); bell.Ring(); return one.Seen;"),
            ("an extension's", "var one = new Base(); var two = new Base(); Func<int> x = one.Twice, y = one.Twice, z = two.Twice; return $\"{x == y}|{x == z}\";"),
            ("an extension's by its class's name", "Func<Base, int> x = Reach.Twice, y = Reach.Twice; return x == y;"),
            ("an extension's of a class with statics", "var one = new Base(); Func<int> x = one.Asked, y = one.Asked; return x == y;"),
            ("an extension's of a text", "var text = \"abc\"; Func<int> x = text.Wide, y = text.Wide, z = \"abcd\".Wide; return $\"{x == y}|{x == z}|{x()}\";"),
            ("a struct's, each over a box of its own", "var cell = new Cell { Value = 3 }; Func<int> x = cell.Read, y = cell.Read; return $\"{x == y}|{x()}\";"),
            ("a readonly struct's", "var mark = new Mark(3); Func<int> x = mark.Read, y = mark.Read; return $\"{x == y}|{x()}\";"),
            ("a record's", "var one = new Person(\"Ada\"); Func<string> x = one.Says, y = one.Says, z = new Person(\"Ada\").Says; return $\"{x == y}|{x == z}\";"));
    }

    [SkippableTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void AMethodOfDotNets_IsOneDelegateOverOneTarget(bool annotate)
    {
        Skip.IfNot(JsExecutor.IsAvailable, "No bun binary available for JS execution.");
        ModuleGraph.AssertSameAsDotNet(Source, annotate,
            ("a list's", "var list = new List<int> { 1 }; Action x = list.Clear, y = list.Clear; return $\"{x == y}|{x.Equals(y)}\";"),
            ("a list's, taken away", "var list = new List<int> { 1 }; Action? held = null; held += list.Clear; held -= list.Clear; held?.Invoke(); return $\"{held == null}|{list.Count}\";"),
            ("another list's", "var one = new List<int>(); var two = new List<int>(); Action x = one.Clear, y = two.Clear; return x == y;"),
            ("two methods of one list", "var list = new List<int> { 2, 1 }; Action x = list.Clear, y = list.Sort; return x == y;"),
            ("one with an argument", "var list = new List<int>(); Action<int> x = list.Add, y = list.Add; x(1); y(2); return $\"{x == y}|{list.Count}\";"),
            ("through its interface", "var list = new List<int>(); ICollection<int> face = list; Action x = list.Clear, y = face.Clear; return x == y;"),
            ("a static one", "Func<string, int> x = int.Parse, y = int.Parse; return $\"{x == y}|{x(\"12\")}\";"),
            ("statics of two types", "Func<string, int> x = int.Parse; Func<string, long> y = long.Parse; return object.Equals(x, y);"),
            ("two overloads of one name", "Func<double, double> x = Math.Round; Func<double, int, double> y = Math.Round; return $\"{object.Equals(x, y)}|{x(2.6)}|{y(2.66, 1)}\";"),
            ("two overloads over one target", "var text = \"a-b\"; Func<string, bool> x = text.Contains; Func<char, bool> y = text.Contains; return $\"{object.Equals(x, y)}|{x(\"a\")}|{y('b')}\";"),
            ("a text's", "var text = \" a \"; Func<string> x = text.Trim, y = text.Trim; return $\"{x == y}|{x()}\";"),
            ("two texts'", "Func<string> x = \" a \".Trim, y = \" b \".Trim; return $\"{x == y}|{x()}|{y()}\";"),
            ("an extension's", "var numbers = new List<int> { 1, 2 }; Func<int> x = numbers.Sum, y = numbers.Sum; return $\"{x == y}|{x()}\";"),
            ("a generic one's", "Func<IEnumerable<int>> x = Enumerable.Empty<int>, y = Enumerable.Empty<int>; Func<IEnumerable<string>> z = Enumerable.Empty<string>; return $\"{x == y}|{object.Equals(x, z)}\";"),
            ("in generic code", "return $\"{Generic.Clears(new List<int>())}|{Generic.Empties<int>()}|{object.Equals(Generic.Empty<int>(), Generic.Empty<string>())}\";"),
            ("a value's, each over a box of its own", "var span = TimeSpan.FromHours(1); Func<string> x = span.ToString, y = span.ToString; return $\"{x == y}|{x()}\";"),
            ("a queue's", "var queue = new Queue<int>(); queue.Enqueue(4); Func<int> x = queue.Dequeue, y = queue.Dequeue; return $\"{x == y}|{x()}\";"),
            ("a builder's", "var builder = new StringBuilder(); Func<string, StringBuilder> x = builder.Append, y = builder.Append; x(\"a\"); y(\"b\"); return $\"{x == y}|{builder}\";"),
            ("a delegate's own Invoke", "Func<int> f = () => 3; Func<int> x = f.Invoke, y = f.Invoke; return $\"{x == y}|{x == f}|{x()}\";"),
            ("a record's text", "var one = new Person(\"Ada\"); Func<string> x = one.ToString, y = one.ToString; return $\"{x == y}|{x()}\";"),
            ("a record's hash", "var one = new Person(\"Ada\"); Func<int> x = one.GetHashCode, y = one.GetHashCode; return x == y;"),
            ("a record's equality", "var one = new Person(\"Ada\"); Func<object?, bool> x = one.Equals, y = one.Equals; return $\"{x == y}|{x(new Person(\"Ada\"))}\";"),
            ("an object's equality", "var one = new Base(); Func<object?, bool> x = one.Equals, y = one.Equals; return $\"{x == y}|{x(one)}\";"),
            ("a list's equality", "var one = new List<int>(); Func<object?, bool> x = one.Equals, y = one.Equals; return $\"{x == y}|{x(one)}\";"));
    }

    [SkippableTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void AHandlerOfAnObjectInitializer_IsTheHandlerItIsAnywhereElse(bool annotate)
    {
        Skip.IfNot(JsExecutor.IsAvailable, "No bun binary available for JS execution.");
        ModuleGraph.AssertSameAsDotNet(Source, annotate,
            ("a null answer", "var page = new Page { Absent = true }; return page.DrawnAsGiven().OnScrolled == null;"),
            ("two nodes given one handler", "var page = new Page(); return page.Drawn().OnScrolled == page.Drawn().OnScrolled;"),
            ("one of them, bare and by this", "var page = new Page(); return page.Drawn().OnScrolled == page.DrawnByThis().OnScrolled;"),
            ("taken away", "var page = new Page(); var node = page.Drawn(); node.OnScrolled -= page.Handle; return node.OnScrolled == null;"),
            ("the same made outside", "var page = new Page(); Action<float> made = page.Handle; return page.Drawn().OnScrolled == made;"),
            ("one a call answers", "var page = new Page(); return page.DrawnAsGiven().OnScrolled == page.Given();"),
            ("another instance's", "var page = new Page(); var other = new Page(); var node = page.DrawnOf(other); node.OnScrolled!(2); return $\"{page.Seen}|{other.Seen}|{node.OnScrolled == other.Drawn().OnScrolled}\";"),
            ("a static's", "return $\"{new Page().DrawnStatic().Step == Plain.Next}|{new Page().DrawnStatic().Step!(4)}\";"),
            ("it runs over its page", "var page = new Page(); page.Drawn().OnScrolled!(3); return page.Seen;"),
            ("a node of the vocabulary", "var page = new Page(); var view = page.View(); view.OnScrolled!(3); return $\"{view.OnScrolled == page.View().OnScrolled}|{page.Seen}\";"),
            ("a node of the vocabulary, taken away", "var page = new Page(); Action<float>? held = page.View().OnScrolled; held -= page.Handle; return held == null;"),
            ("a node of the vocabulary, a null answer", "return new Page { Absent = true }.ViewAsGiven().OnScrolled == null;"));
    }

    /// <summary>Not claimed by a row above: what these answer is read, and an issue filed for what differs.</summary>
    [SkippableFact]
    public void Probe()
    {
        ModuleGraph.AssertSameAsDotNet(Source + """

            public class Toggles
            {
                public int Count; public event Action? Rang;
                public void Toggle(bool on) { void Hear() => Count++; if (on) Rang += Hear; else Rang -= Hear; }
                public void ToggleStatic(bool on) { static void Hear() => Solo.Heard++; if (on) Rang += Hear; else Rang -= Hear; }
                public void ToggleLambda(bool on) { Action hear = static () => Solo.Heard++; if (on) Rang += hear; else Rang -= hear; }
                public bool TwiceLocal() { void Hear() => Count++; Action x = Hear, y = Hear; return x == y; }
                public void Ring() => Rang?.Invoke();
            }
            """, false,
            ("a local function's, made again", "var t = new Toggles(); t.Toggle(true); t.Toggle(false); t.Ring(); return t.Count;"),
            ("a static local function's", "var t = new Toggles(); Solo.Heard = 0; t.ToggleStatic(true); t.ToggleStatic(false); t.Ring(); return Solo.Heard;"),
            ("a lambda that holds nothing", "var t = new Toggles(); Solo.Heard = 0; t.ToggleLambda(true); t.ToggleLambda(false); t.Ring(); return Solo.Heard;"),
            ("a local function's twice", "return new Toggles().TwiceLocal();"),
            ("two kinds of delegate", "Func<int, int> x = Plain.Next; Same y = Plain.Next; return x.Equals(y);"));
    }
}
