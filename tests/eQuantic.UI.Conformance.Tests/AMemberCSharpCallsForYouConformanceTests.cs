using eQuantic.UI.Conformance.Tests.Infrastructure;
using Xunit;

namespace eQuantic.UI.Conformance.Tests;

/// <summary>
/// A member C# calls where the code names none, the <c>Add</c> of an initializer and of a collection expression, a collection's
/// builder, an awaited type's <c>GetAwaiter</c>, is called in the browser too, the way C# calls it (#3098, #3286, #3294).
/// </summary>
public class AMemberCSharpCallsForYouConformanceTests
{
    private const string Collections = """
        using System;
        using System.Collections;
        using System.Collections.Generic;
        using System.Linq;
        using System.Runtime.CompilerServices;
        using System.Threading.Tasks;
        public abstract class Said : IEnumerable<int> {
            public List<string> All = new();
            public IEnumerator<int> GetEnumerator() { yield return All.Count; }
            IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
            public override string ToString() => string.Join(",", All);
        }
        public class Seen : Said { public void Add(int x, [CallerMemberName] string by = "none") => All.Add(x + by); }
        public class Lined : Said { public void Add(int x, [CallerLineNumber] int line = 0) => All.Add(line == 0 ? "none" : All.Count == 0 ? line + "" : "+" + (line - int.Parse(All[0]))); }
        public class Worded : Said { public void Add(int x, [CallerArgumentExpression(nameof(x))] string text = "none") => All.Add(text + "=" + x); }
        public class Every : Said { public void Add(string x, params int[] rest) => All.Add(x + rest.Length + ":" + rest.Sum()); }
        public class Within : Said { public void Add(in int x, long by = 3) => All.Add((x * by).ToString()); }
        public class Holder { public Seen Held { get; } = new(); }
        public class Bag : IEnumerable<int> {
            private readonly List<int> _held = new();
            public Bag() { }
            public Bag(string name) { Name = name; }
            public string Name { get; } = "bag";
            public void Add(int x) => _held.Add(x * 10);
            public int Sum() => _held.Sum();
            public IEnumerator<int> GetEnumerator() { foreach (var x in _held) yield return x; }
            IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
        }
        public class Sack : IEnumerable<int> {
            public readonly List<int> Held = new();
            public int Sum() => Held.Sum();
            public IEnumerator<int> GetEnumerator() { foreach (var x in Held) yield return x; }
            IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
        }
        public class Kept { public Sack Its { get; } = new(); }
        public static class Adding {
            public static void Add(this Sack sack, int x, int by = 100) => sack.Held.Add(x * by);
        }
        public static class AddingWords {
            public static void Add(this Sack sack, string x) => sack.Held.Add(x.Length);
        }
        public class Named(string name, int from = 7) : IEnumerable<int> {
            private int _sum = from;
            public Named() : this("none") { }
            public void Add(int x) => _sum += x;
            public string Say() => name + _sum;
            public IEnumerator<int> GetEnumerator() { yield return _sum; }
            IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
        }
        [CollectionBuilder(typeof(Pouches), nameof(Pouches.Create))]
        public class Pouch : IEnumerable<int> {
            public int[] Held = [];
            public int Sum() => Held.Sum();
            public IEnumerator<int> GetEnumerator() { foreach (var x in Held) yield return x; }
            IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
        }
        public static class Pouches { public static Pouch Create(ReadOnlySpan<int> all) => new Pouch { Held = all.ToArray() }; }
        public class Taker { public int Of(Pouch p) => p.Sum(); }
        [CollectionBuilder(typeof(Rows), nameof(Rows.Of))]
        public class Row<T> : IEnumerable<T> {
            public List<T> Held = new();
            public string Say() => Held.Count + ":" + string.Join("|", Held);
            public IEnumerator<T> GetEnumerator() { foreach (var x in Held) yield return x; }
            IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
        }
        public static class Rows { public static Row<T> Of<T>(ReadOnlySpan<T> all) { var row = new Row<T>(); foreach (var one in all) row.Held.Add(one); return row; } }
        public class Fielded { public Bag Its = [3, 4]; }
        public struct Heap : IEnumerable<int> {
            private int _sum;
            public void Add(int x) => _sum += x;
            public readonly int Sum() => _sum;
            public IEnumerator<int> GetEnumerator() { yield return _sum; }
            IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
        }
        public class Mixed : IEnumerable {
            public string Said = "";
            public void Add(object x) => Said += "o" + x;
            public IEnumerator GetEnumerator() { yield return Said; }
        }
        public static class MixedWords { public static void Add(this Mixed mixed, string x) => mixed.Said += "s" + x; }
        public class Wide : IEnumerable<double> {
            public string Said = "";
            public void Add(double x) => Said += (x / 2) + ";";
            public IEnumerator<double> GetEnumerator() { yield return 1; }
            IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
        }
        public static class ListAdds { public static void Add(this List<int> xs, string s) => xs.Add(s.Length); }
        public class Halves : IEnumerable<long> {
            public string Said = "";
            public void Add(long x) => Said += (x / 2) + ";";
            public IEnumerator<long> GetEnumerator() { yield return 1; }
            IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
        }
        """;

    [SkippableTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void AnInitializersAdd_IsHandedWhatTheCallerIs(bool typeAnnotations) =>
        ModuleGraph.AssertSameAsDotNet(Collections, typeAnnotations,
            ("the caller's name", "return new Seen { 1, 2 }.ToString();"),
            ("an element that gives it", "return new Seen { { 1, \"me\" }, 2 }.ToString();"),
            ("the text of what it is given", "return new Worded { 1 + 1, { 3, \"mine\" } }.ToString();"),
            ("the caller's line", "var l = new Lined {\n1,\n\n2 }; return l.All[1];"),
            ("what params packs", "return new Every { \"a\", { \"b\", 1, 2 }, { \"c\", new[] { 4 } } }.ToString();"),
            ("a parameter by reference and one converted", "return new Within { 2, { 3, 4 } }.ToString();"),
            ("a member's own collection", "return new Holder { Held = { { 5, \"it\" } } }.Held.ToString();"));

    [SkippableTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void AnExtensionsAdd_FillsAnInitializer(bool typeAnnotations) =>
        ModuleGraph.AssertSameAsDotNet(Collections, typeAnnotations,
            ("one value", "return new Sack { 1, 2 }.Sum().ToString();"),
            ("several", "return new Sack { { 1, 3 }, 2 }.Sum().ToString();"),
            ("a target typed one", "Sack s = new() { 1, 5 }; return s.Sum().ToString();"),
            ("an element that awaits", "async Task<string> Go() => new Sack { 1, await Task.FromResult(2) }.Sum() + \"\"; return Go();"),
            ("a member's own collection", "var h = new Kept { Its = { 1, 2 } }; return h.Its.Sum().ToString();"));

    [SkippableTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void ACollectionExpression_MakesTheTypeItIsWrittenFor(bool typeAnnotations) =>
        ModuleGraph.AssertSameAsDotNet(Collections, typeAnnotations,
            ("its own Add", "Bag b = [1, 2]; return b.Sum() + b.Name;"),
            ("a spread", "int[] a = [3, 4]; Bag b = [.. a, 1, .. a.Where(x => x > 3)]; return b.Sum().ToString();"),
            ("an empty one", "Bag b = []; return b.Sum() + b.Name;"),
            ("an extension's Add", "Sack s = [1, 2]; int[] a = [7]; Sack t = [.. a, 1]; Sack none = []; return s.Sum() + \"|\" + t.Sum() + \"|\" + none.Sum();"),
            ("a builder", "Pouch p = [10, 20]; int[] a = [1]; Pouch q = [.. a, 2]; Pouch none = []; return p.Sum() + \"|\" + q.Sum() + \"|\" + none.Sum();"),
            ("a generic builder", "Row<string> r = [\"a\", \"b\"]; string[] a = [\"c\"]; Row<string> q = [.. a, .. a]; Row<int> none = []; return r.Say() + q.Say() + none.Say();"),
            ("a builder that keeps the values it is handed", "int[] a = [1]; Pouch p = [.. a]; a[0] = 9; return p.Sum().ToString();"),
            ("one built with arguments", "Named n = [with(\"me\"), 1, 2]; Named m = [with(from: 1, name: \"it\"), 1]; Named none = []; return n.Say() + m.Say() + none.Say();"),
            ("an element that awaits", "async Task<string> Go() { Bag b = [1, await Task.FromResult(2)]; return b.Sum() + \"\"; } return Go();"),
            ("the caller's name", "Seen s = [1, 2]; return s.ToString();"),
            ("the text of what each is given", "int[] a = [3, 4]; Worded w = [1 + 1, .. a, ..a.Where(x => x > 3)]; return w.ToString();"),
            ("the caller's line", "Lined l = [\n1,\n\n2]; return l.All[1];"),
            ("an element the Add converts", "int[] a = [3]; Wide w = [1, .. a, 2.5]; return w.Said;"),
            ("an extension over a list of .NET's", "return string.Join(',', new List<int> { \"abc\", 4 });"),
            ("an element of a spread the Add converts", "int[] a = [3, 9]; Halves h = [.. a, 5]; return h.Said;"),
            ("one inside another", "Pouch p = [.. (Bag)([1, 2]), 3]; return p.Sum().ToString();"),
            ("of anonymous values", "var a = new[] { new { N = 1 } }; Mixed m = [.. a]; return m.Said.Length > 0 ? \"in\" : \"out\";"),
            ("one a field is given", "return new Fielded().Its.Sum().ToString();"),
            ("a struct", "Heap h = [1, 2, 3]; return h.Sum().ToString();"),
            ("what an Add that takes anything is handed", "string[] a = [\"x\"]; object[] o = [1]; Mixed m = [1, \"b\", 2.5, .. a, .. o]; return m.Said;"),
            ("handed to a parameter", "static int Of(Bag b) => b.Sum(); return Of([4, 5]).ToString();"),
            ("in a query", "var n = from x in new[] { 1, 2 } where x > 0 select ((Bag)([x, x + 1])).Sum(); return string.Join(\"|\", n);"),
            ("in a conditional access", "string? say = \"ab\"; return say?.Insert(0, ((Bag)([1, say.Length])).Sum() + \"\") ?? \"none\";"),
            ("a builder in a conditional access", "string? say = \"ab\"; return say?.Insert(0, ((Pouch)([1, say.Length])).Sum() + \"\") ?? \"none\";"),
            ("a builder an argument of a conditional call is", "var t = new Taker(); Taker? none = null; int[] a = [3]; return t?.Of([1, 2]) + \"|\" + t?.Of([.. a, 4]) + \"|\" + (none?.Of([5]) ?? -1);"),
            ("a builder in a query", "var n = from x in new[] { 1, 2 } where ((Pouch)([x, 1])).Sum() > 2 select ((Pouch)([x, x + 1])).Sum(); return string.Join(\"|\", n);"),
            ("the order things run in", "var said = \"\"; int S(int n) { said += n; return n; } Bag b = [S(1), .. new[] { S(2) }, S(3)]; return said + b.Sum();"));

    private const string Awaited = """
        using System;
        using System.Collections.Generic;
        using System.Runtime.CompilerServices;
        using System.Threading.Tasks;
        public class Turn : INotifyCompletion {
            private Action? _then;
            public bool IsCompleted { get; set; }
            public string Said = "";
            public void OnCompleted(Action then) { Said += "on"; _then = then; }
            public bool Fails;
            public int GetResult() { Said += "get"; return Fails ? throw new InvalidOperationException("late") : 5; }
            public void End() { IsCompleted = true; _then?.Invoke(); }
        }
        public class Wait { public Turn Its = new() { IsCompleted = true }; public Turn GetAwaiter() => Its; }
        public class Later { public Turn Its = new(); public Turn GetAwaiter() { Its.Said += "a"; return Its; } }
        public class OfATask { public TaskAwaiter<int> GetAwaiter() => Task.FromResult(5).GetAwaiter(); }
        public class OfNothing { public int N; public TaskAwaiter GetAwaiter() { N++; return Task.CompletedTask.GetAwaiter(); } }
        public class Plain { public Turn Its = new() { IsCompleted = true }; }
        public readonly struct Small(int n) { public int N { get; } = n; }
        public static class Waiting {
            public static Turn GetAwaiter(this Plain plain) => plain.Its;
        }
        public static class WaitingSmall {
            public static TaskAwaiter<int> GetAwaiter(this Small small) => Task.FromResult(small.N * 2).GetAwaiter();
        }
        public static class WaitingBlock { extension(Said said) { public TaskAwaiter<string> GetAwaiter() => Task.FromResult(said.Text + "!").GetAwaiter(); } }
        public class Said { public string Text = "said"; }
        public class Once<T>(Func<Task<T>> make) { private Task<T>? _made; public TaskAwaiter<T> GetAwaiter() => (_made ??= make()).GetAwaiter(); }
        public interface ITurn : INotifyCompletion { bool IsCompleted { get; } string GetResult(); }
        public interface IWaited { ITurn GetAwaiter(); }
        public class ByFace : IWaited, ITurn {
            public bool IsCompleted => false;
            public string GetResult() => "face";
            void INotifyCompletion.OnCompleted(Action then) => then();
            public ITurn GetAwaiter() => this;
        }
        public struct Critical : ICriticalNotifyCompletion {
            public string Said;
            public bool IsCompleted => false;
            public void OnCompleted(Action then) { Said += "plain"; then(); }
            public void UnsafeOnCompleted(Action then) { Last = "unsafe"; then(); }
            public static string Last = "";
            public string GetResult() => Last;
            public Critical GetAwaiter() => this;
        }
        public struct Counted { public int N; public TaskAwaiter<int> GetAwaiter() { N++; return Task.FromResult(N).GetAwaiter(); } }
        public class Holds { public Counted Its { get; } = new(); public Counted Open; }
        public class Failing { public Broken GetAwaiter() => new(); }
        public class Broken : INotifyCompletion {
            public bool IsCompleted => true;
            public void OnCompleted(Action then) { }
            public int GetResult() => throw new InvalidOperationException("no");
        }
        """;

    [SkippableTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void AnAwait_GoesThroughTheTypesGetAwaiter(bool typeAnnotations) =>
        ModuleGraph.AssertSameAsDotNet(Awaited, typeAnnotations,
            ("one that is complete", "async Task<string> Go() { var w = new Wait(); var n = await w + 1; return n + w.Its.Said; } return Go();"),
            ("one that completes later", "async Task<string> Go() { var l = new Later(); var run = Ask(l); l.Its.End(); return await run + l.Its.Said; } async Task<int> Ask(Later l) => await l + 1; return Go();"),
            ("an extension's", "async Task<string> Go() { var p = new Plain(); return await p + p.Its.Said + await new Small(4); } return Go();"),
            ("a task's awaiter", "async Task<string> Go() { var n = new OfNothing(); await n; return await new OfATask() + 1 + \"|\" + n.N; } return Go();"),
            ("an extension block's", "async Task<string> Go() => await new Said(); return Go();"),
            ("one made once", "async Task<string> Go() { var n = 0; var once = new Once<int>(() => Task.FromResult(++n)); return await once + await once + \"|\" + n; } return Go();"),
            ("through an interface", "async Task<string> Go() { IWaited w = new ByFace(); return await w + await new ByFace(); } return Go();"),
            ("the method C# hands the rest through", "async Task<string> Go() => await new Critical(); return Go();"),
            ("a value that counts", "async Task<string> Go() { var h = new Holds(); var c = new Counted(); await c; return await c + \"|\" + await h.Its + await h.Its + \"|\" + await h.Open + await h.Open; } return Go();"),
            ("a task of .NET's still", "async Task<string> Go() { await Task.Yield(); await Task.CompletedTask.ConfigureAwait(false); return await Task.FromResult(3).ConfigureAwait(true) + \"\"; } return Go();"),
            ("one that throws later", "async Task<string> Go() { var l = new Later(); var run = Ask(l); l.Its.Fails = true; l.Its.End(); try { return await run + \"\"; } catch (InvalidOperationException e) { return e.Message; } } async Task<int> Ask(Later l) => await l + 1; return Go();"),
            ("one that throws", "async Task<string> Go() { try { return await new Failing() + \"\"; } catch (InvalidOperationException e) { return e.Message; } } return Go();"));

    private const string Sequences = """
        using System;
        using System.Collections;
        using System.Collections.Generic;
        using System.Linq;
        public interface ISeq : IEnumerable<int> { IEnumerator IEnumerable.GetEnumerator() => GetEnumerator(); }
        public class Seq : ISeq { public IEnumerator<int> GetEnumerator() { yield return 1; yield return 2; } }
        public class Explicit : ISeq { IEnumerator<int> IEnumerable<int>.GetEnumerator() { yield return 4; } }
        public record Counted(int N) : ISeq { public IEnumerator<int> GetEnumerator() { for (var i = 0; i < N; i++) yield return i; } }
        public interface IWhole : IEnumerable<int> {
            int Up { get; }
            IEnumerator<int> IEnumerable<int>.GetEnumerator() { for (var i = 0; i < Up; i++) yield return i; }
            IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
        }
        public class Whole : IWhole { public int Up => 4; }
        public class Below : Whole { }
        public record Made(int Up) : IWhole;
        public interface ICursor : IEnumerator<int> { object IEnumerator.Current => Current; }
        public class Cursor : ICursor {
            private int _at;
            public int Current => _at;
            public bool MoveNext() => ++_at < 3;
            public void Reset() => _at = 0;
            public void Dispose() { }
        }
        public class Walked : ISeq { public IEnumerator<int> GetEnumerator() => new Cursor(); }
        public interface IGiven : IEnumerable<int> {
            IEnumerator<int> Walk() { yield return 1; }
            IEnumerator IEnumerable.GetEnumerator() => Walk();
        }
        public class Given : IGiven { public IEnumerator<int> Walk() { yield return 2; yield return 3; } public IEnumerator<int> GetEnumerator() => Walk(); }
        public class Taken : IGiven { public IEnumerator<int> GetEnumerator() => ((IGiven)this).Walk(); }
        public interface ISeqOf<T> : IEnumerable<T> { IEnumerator IEnumerable.GetEnumerator() => GetEnumerator(); }
        public class Ints : ISeqOf<int> { public IEnumerator<int> GetEnumerator() { yield return 6; yield return 7; } }
        public class Any<U>(U one) : ISeqOf<U> { public IEnumerator<U> GetEnumerator() { yield return one; yield return one; } }
        public class Hidden : ISeqOf<int> { IEnumerator<int> IEnumerable<int>.GetEnumerator() { yield return 8; } }
        public interface IGivenOf<T> : IEnumerable<T> {
            IEnumerator<T> Walk() { yield break; }
            IEnumerator IEnumerable.GetEnumerator() => Walk();
        }
        public class GivenOf<U>(U one) : IGivenOf<U> { public IEnumerator<U> Walk() { yield return one; } public IEnumerator<U> GetEnumerator() => Walk(); }
        public class Asked : IGiven { public IEnumerator<int> Walk() { yield return 5; } public IEnumerator<int> GetEnumerator() => ((IGiven)this).Walk(); }
        """;

    [SkippableTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void AnInterfacesExplicitGetEnumerator_StandsBesideTheGenericOne(bool typeAnnotations) =>
        ModuleGraph.AssertSameAsDotNet(Sequences, typeAnnotations,
            ("a class that takes it", "var n = 0; foreach (var x in new Seq()) n += x; return n + \"|\" + new Seq().Sum();"),
            ("through the interface", "ISeq s = new Seq(); var n = 0; foreach (var x in s) n += x; return n + \"|\" + s.Count();"),
            ("a class whose generic one is explicit too", "ISeq s = new Explicit(); var n = 0; foreach (var x in s) n += x; return n + \"|\" + s.Sum();"),
            ("a record", "return new Counted(4).Sum().ToString();"),
            ("an interface that answers both", "IWhole w = new Whole(); var n = 0; foreach (var x in w) n += x; return n + \"|\" + w.Max();"),
            ("a type below it and a record", "return new Below().Sum() + \"|\" + new Made(3).Sum() + \"|\" + string.Join(\",\", new Made(2));"),
            ("one the interface gives a body to", "IGiven g = new Given(); var n = 0; foreach (var x in g) n += x; return n + \"|\" + new Given().Sum() + \"|\" + new Taken().Sum() + \"|\" + new Asked().Sum();"),
            ("a generic interface", "ISeqOf<int> s = new Ints(); var n = 0; foreach (var x in s) n += x; return n + \"|\" + new Ints().Sum() + \"|\" + new Any<string>(\"a\").Count() + string.Join(\",\", new Any<int>(3)) + \"|\" + new Hidden().Sum();"),
            ("a generic one's member with a body", "return new GivenOf<int>(4).Sum() + string.Join(\",\", new GivenOf<string>(\"b\"));"),
            ("a cursor's Current", "var n = 0; foreach (var x in new Walked()) n += x; return n + \"|\" + new Walked().Sum();"));

    private const string Sealed = """
        using System;
        using System.Collections.Generic;
        using System.Linq;
        public interface IT {
            int Up { get; }
            sealed string Help() => "help" + Up;
            sealed int Seven => 7 + Up;
            sealed int Level { get => _levels.TryGetValue(Key, out var l) ? l : 0; set => _levels[Key] = value; }
            string Key => "k";
            static readonly Dictionary<string, int> _levels = new();
            sealed string Reach() => Help() + Seven + Own() + Open();
            private string Own() => "own" + Seven;
            string Open() => "open" + Help();
            sealed int this[int i] => i * 10 + Up;
        }
        public class T : IT { public int Up => 1; }
        public class Has : IT { public int Up => 2; public string Help() => "mine"; public int Seven => 70; public int this[int i] => i; public string Both() => Help() + ((IT)this).Help(); }
        public class Below : T { public string Help() => "below"; }
        public record Rec(int Up) : IT;
        public struct Val : IT { public int Up => 4; }
        public interface IU : IT { new sealed string Help() => "u" + Up; }
        public class U : IU { public int Up => 5; }
        public interface IG<TItem> { TItem It { get; } sealed string Say() => "g" + It; }
        public class One : IG<int> { public int It => 6; }
        public interface IRaises { sealed event Action Raised { add => Kept.Add(value); remove => Kept.Remove(value); } List<Action> Kept { get; } }
        public class Raises : IRaises { public List<Action> Kept { get; } = new(); }
        public interface ICounts { sealed int Count => 3; sealed int Length => 4; sealed int Both() => Count + Length; }
        public class Counts : ICounts { }
        public class Counting : ICounts { public int Count => 9; public int Length => 90; }
        public interface IAsked { sealed int Count() => 7; sealed int Length() => 8; }
        public class Asked : IAsked { public int Count() => 70; }
        public interface ITwice { sealed Func<int, int> Twice => x => x * 2; sealed int Do() => Twice(3) + this.Twice(1); }
        public class Twice : ITwice { }
        public class Holding { public IT Face { get; } = new T(); }
        public class North { public interface ISide { sealed string Say() => "north"; } }
        public class South { public interface ISide { sealed string Say() => "south"; } }
        public interface ISized { sealed string Size() => "one"; }
        public interface ISized<TOf> { sealed string Size() => "of one"; }
        public class Each : North.ISide, South.ISide, ISized, ISized<int> { }
        file interface IOfAFile { sealed string Say() => "filed"; sealed int Two => 2; }
        file class OfAFile : IOfAFile { public string Say() => "mine"; }
        public static class Reads { public static string Filed() { var own = new OfAFile(); IOfAFile face = own; return own.Say() + face.Say() + face.Two; } }
        namespace East { public interface ITold { sealed string Say() => "east"; sealed int Far => 1; } }
        namespace West.Coast { public interface ITold { sealed string Say() => "west"; sealed int Far => 2; } }
        public class Told : East.ITold, West.Coast.ITold { }
        """;

    [SkippableTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void ASealedMemberOfAnInterface_AnswersWhereverTheInterfaceIsReached(bool typeAnnotations) =>
        ModuleGraph.AssertSameAsDotNet(Sealed, typeAnnotations,
            ("a method", "IT t = new T(); return t.Help();"),
            ("a property", "IT t = new T(); return t.Seven.ToString();"),
            ("one that is written", "IT t = new T(); t.Level = 3; t.Level += 2; t.Level++; return t.Level.ToString();"),
            ("an indexer", "IT t = new T(); return t[3].ToString();"),
            ("what its body reaches", "IT t = new T(); return t.Reach() + \"|\" + t.Open();"),
            ("a type with its own member of the name", "var h = new Has(); IT t = h; return h.Help() + t.Help() + h.Seven + t.Seven + h[3] + t[3] + h.Both();"),
            ("a type below", "var b = new Below(); IT t = b; return b.Help() + t.Help() + t.Seven;"),
            ("a record and a struct", "IT r = new Rec(3); IT v = new Val(); return r.Help() + v.Help() + r.Seven + v.Seven;"),
            ("one an interface hides", "var u = new U(); IU a = u; IT b = u; return a.Help() + b.Help();"),
            ("a generic interface", "IG<int> g = new One(); return g.Say();"),
            ("asked of a null, in a pattern and as a group", "IT? n = null; IT t = new T(); Func<string> f = t.Help; return (n?.Help() ?? \"none\") + (t is { Seven: 8 } ? \"8\" : \"no\") + f() + (n?.Seven ?? -1) + (t?.Seven ?? -1);"),
            ("through a type parameter", "static string Of<X>(X x) where X : IT => x.Help() + x.Seven; return Of(new Has());"),
            ("an event", "var n = 0; var r = new Raises(); IRaises i = r; Action a = () => n++; i.Raised += a; i.Raised += a; i.Raised -= a; foreach (var k in r.Kept) k(); return n.ToString();"),
            ("a count and a length", "ICounts c = new Counts(); ICounts d = new Counting(); return c.Count + \"|\" + c.Length + \"|\" + d.Count + \"|\" + d.Length + \"|\" + new Counting().Count + new Counting().Length + \"|\" + d.Both();"),
            ("a count in a pattern and of what may be null", "ICounts c = new Counts(); ICounts? n = null; return (c is { Count: 3, Length: 4 } ? \"yes\" : \"no\") + (c?.Count ?? -1) + (n?.Length ?? -1);"),
            ("a method of either name", "IAsked a = new Asked(); Func<int> f = a.Count; return a.Count() + \"|\" + a.Length() + \"|\" + new Asked().Count() + \"|\" + f();"),
            ("one that holds a delegate", "ITwice t = new Twice(); return t.Do() + \"|\" + t.Twice(5);"),
            ("one an initializer writes through a member", "return new Holding { Face = { Level = 3 } }.Face.Level.ToString();"),
            ("two interfaces of one name", "var e = new Each(); return ((North.ISide)e).Say() + ((South.ISide)e).Say() + ((ISized)e).Size() + ((ISized<int>)e).Size();"),
            ("one of a file's own", "return Reads.Filed();"),
            ("two of one name in two namespaces", "var t = new Told(); East.ITold e = t; West.Coast.ITold w = t; return e.Say() + e.Far + w.Say() + w.Far;"));
}
