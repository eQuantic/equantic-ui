using eQuantic.UI.Conformance.Tests.Infrastructure;
using Xunit;

namespace eQuantic.UI.Conformance.Tests;

/// <summary>
/// A type test of a class of .NET's asks the value whether it is one (#3163). It asked whether the value was there, so a string
/// was a <c>StringBuilder</c>, <c>as</c> handed it back as one, and the first such arm of a <c>switch</c> took every value.
/// </summary>
public class ATypeTestAsksTheValueConformanceTests
{
    private const string Prelude = "public record Order(string Name);";

    /// <summary>One value of each kind the browser holds, and what a test answers for every one of them.</summary>
    private const string Every = """
        object?[] all =
        [
            "x", 1, 2.5, true, null, new int[] { 1 }, new List<int> { 1 }, new Order("o"),
            new Dictionary<string, int> { ["a"] = 1 }, new SortedDictionary<string, int> { ["a"] = 1 }, new SortedList<string, int> { ["a"] = 1 },
            new HashSet<int> { 1 }, new SortedSet<int> { 1 }, new SortedSet<int> { 1, 2, 3 }.GetViewBetween(1, 2),
            new Queue<int>(), new Stack<int>(), new LinkedList<int>(), new LinkedListNode<int>(1),
            new System.Text.StringBuilder("x"),
            new System.Threading.CancellationTokenSource(), System.Threading.CancellationToken.None,
        ];
        Func<Func<object?, bool>, string> each = ask => string.Join("", all.Select(value => ask(value) ? "1" : "0"));

        """;

    [SkippableTheory]
    [InlineData("Dictionary<string, int>")]
    [InlineData("SortedDictionary<string, int>")]
    [InlineData("SortedList<string, int>")]
    [InlineData("HashSet<int>")]
    [InlineData("SortedSet<int>")]
    [InlineData("Queue<int>")]
    [InlineData("Stack<int>")]
    [InlineData("LinkedList<int>")]
    [InlineData("LinkedListNode<int>")]
    [InlineData("System.Text.StringBuilder")]
    [InlineData("System.Threading.CancellationTokenSource")]
    [InlineData("System.Threading.CancellationToken")]
    public void OnlyAValueOfTheType_IsOne(string type) =>
        Same($"{Every}return each(o => o is {type}) + \"|\" + each(o => o is not {type}) + \"|\" + all.OfType<{type}>().Count();");

    [SkippableTheory]
    [InlineData("object o = 1; return (o as System.Text.StringBuilder) == null;")]
    [InlineData("object o = new System.Text.StringBuilder(\"ab\"); return (o as System.Text.StringBuilder)?.Length ?? -1;")]
    [InlineData("object o = 1; return o switch { System.Text.StringBuilder => \"sb\", int => \"int\", _ => \"other\" };")]
    [InlineData("object o = new Queue<int>(); switch (o) { case Stack<int>: return \"stack\"; case Queue<int> queue: return \"queue\" + queue.Count; default: return \"other\"; }")]
    [InlineData("object o = \"x\"; return o is Dictionary<string, int> { Count: > 0 } ? \"map\" : \"no\";")]
    [InlineData("var cts = new System.Threading.CancellationTokenSource(); object o = cts.Token.Register(() => { }); return (o is System.Threading.CancellationTokenRegistration) + \"|\" + (o is System.Threading.CancellationToken);")]
    public void AsAndASwitch_AskTheSame(string program) => Same(program);

    /// <summary>A value already held as the type is one unless it is null, whatever the browser holds it as.</summary>
    [SkippableTheory]
    [InlineData("Dictionary<string, int>? map = null; return (map is Dictionary<string, int>) + \"|\" + (new HashSet<int>() is HashSet<int>);")]
    [InlineData("Guid? id = null; return (id is Guid) + \"|\" + (((Guid?)Guid.Empty) is Guid);")]
    [InlineData("Action? go = null; Action run = () => { }; return (go is Action) + \"|\" + (run is Action) + \"|\" + (run is Delegate);")]
    [InlineData("(int, string)? pair = null; return (pair is ValueTuple<int, string>) + \"|\" + (((int, string)?)(1, \"a\") is ValueTuple<int, string>);")]
    [InlineData("object?[] all = [null, 1, \"x\"]; return string.Join(\",\", all.Select(o => o is object));")]
    public void AValueHeldAsTheType_IsAskedForNullAlone(string program) => Same(program);

    /// <summary>A lookup is the array of its groups in the browser, so only a value held as a lookup is known to be one: what
    /// <c>ToLookup</c> made is .NET's class, and a class of the app's that answers as a lookup is not.</summary>
    [SkippableTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void ALookup_IsAskedOfAValueHeldAsOne(bool typeAnnotations)
    {
        Skip.IfNot(JsExecutor.IsAvailable, "No JS engine available.");
        ModuleGraph.AssertSameAsDotNet(
            """
            using System.Collections;
            using System.Collections.Generic;
            using System.Linq;
            public sealed class OneGroup : ILookup<string, int>
            {
                public int Count => 1;
                public bool Contains(string key) => key == "a";
                public IEnumerable<int> this[string key] => new[] { 1 };
                public IEnumerator<IGrouping<string, int>> GetEnumerator() { yield break; }
                IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
            }
            public static class Held
            {
                public static ILookup<string, int> Made() => new[] { 1, 2 }.ToLookup(n => "k" + n);
                public static ILookup<string, int> Own() => new OneGroup();
                public static ILookup<string, int> None() => null;
            }
            """,
            typeAnnotations,
            ("is", "return (Held.Made() is Lookup<string, int>) + \"|\" + (Held.Own() is Lookup<string, int>) + \"|\" + (Held.None() is Lookup<string, int>);"),
            ("as", "return ((Held.Made() as Lookup<string, int>)?.Count ?? -1) + \"|\" + ((Held.Own() as Lookup<string, int>)?.Count ?? -1);"));
    }

    /// <summary>A component of the app's is a node, as a <c>Text</c> is, and nothing else is. In the runtime the two are classes that
    /// share no base.</summary>
    [SkippableTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void ANode_IsOneOfTheVocabularysOrAComponent(bool typeAnnotations)
    {
        Skip.IfNot(JsExecutor.IsAvailable, "No JS engine available.");
        ModuleGraph.AssertSameAsDotNet(
            """
            using System;
            using System.Collections.Generic;
            using System.Linq;
            using eQuantic.UI.Primitives;
            public sealed class Card : StatelessComponent { public override VisualNode Build(ComponentContext context) => new Text("a"); }
            public static class Held
            {
                public static object[] All() => [new Card(), new Text("a"), new SafeArea(new Text("b")), "x", 1, null, new List<int> { 1 }];
                public static string Each(Func<object, bool> ask) => string.Join("", All().Select(value => ask(value) ? "1" : "0"));
                public static VisualNode Node(bool any) => any ? new Card() : null;
            }
            """,
            typeAnnotations,
            ("is", "return Held.Each(o => o is VisualNode);"),
            ("is not", "return Held.Each(o => o is not VisualNode);"),
            ("as", "return Held.Each(o => (o as VisualNode) == null);"),
            ("OfType", "return Held.All().OfType<VisualNode>().Count();"),
            ("a component", "return Held.Each(o => o is UiComponent);"),
            ("the arms of a switch", "return string.Join(\",\", Held.All().Select(o => o switch { VisualNode => \"node\", string => \"text\", _ => \"other\" }));"),
            ("one held as a node", "return (Held.Node(true) is VisualNode) + \"|\" + (Held.Node(false) is VisualNode);"));
    }

    /// <summary>A type nothing in the browser says a value is one of is refused with the line of the C#: a Guid is a string there,
    /// every delegate a function, a tuple an array, and it has no Uri.</summary>
    [SkippableTheory]
    [InlineData("object o = \"x\"; return o is Uri;")]
    [InlineData("object o = \"x\"; return o is Guid;")]
    [InlineData("object o = \"x\"; return (o as Action) == null;")]
    [InlineData("object o = \"x\"; return o switch { Delegate => 1, _ => 2 };")]
    [InlineData("object o = \"x\"; return o is Array;")]
    [InlineData("object o = \"x\"; return o is Enum;")]
    [InlineData("object o = \"x\"; return o is ValueTuple<int, string>;")]
    [InlineData("object o = \"x\"; return o is KeyValuePair<string, int>;")]
    [InlineData("object o = \"x\"; return o is System.Threading.Tasks.Task;")]
    [InlineData("object o = \"x\"; return o is EventArgs;")]
    [InlineData("object o = \"x\"; return o is Lookup<string, int>;")]
    [InlineData("ILookup<string, int> made = new[] { 1 }.ToLookup(n => \"k\"); return made is Lookup<int, string>;")]
    [InlineData("object o = \"x\"; return new[] { o }.OfType<Uri>().Count();")]
    public void ATypeNoValueSaysItIs_IsRefused(string program)
    {
        Skip.IfNot(JsExecutor.IsAvailable, "No JS engine available.");
        ConformanceRunner.AssertStatementsRefusedByTheBuild(program, "EQ2004", Prelude);
    }

    private static void Same(string program)
    {
        Skip.IfNot(JsExecutor.IsAvailable, "No JS engine available.");
        ConformanceRunner.AssertStatementsSameAsDotNet(program, Prelude);
    }
}
