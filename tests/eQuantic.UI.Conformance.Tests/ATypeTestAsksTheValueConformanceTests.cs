using eQuantic.UI.Conformance.Tests.Infrastructure;
using Xunit;

namespace eQuantic.UI.Conformance.Tests;

/// <summary>
/// A type test of a class of .NET's asks the value whether it is one (#3163). It asked whether the value was there, so a string
/// was a <c>StringBuilder</c>, <c>as</c> handed it back as one, and the first such arm of a <c>switch</c> took every value.
/// </summary>
public class ATypeTestAsksTheValueConformanceTests
{
    private const string Prelude = """
        public static class Held
        {
            public static object?[] All() =>
            [
                "x", 1, 2.5, true, null, new int[] { 1 }, new List<int> { 1 }, new Order("o"),
                new Dictionary<string, int> { ["a"] = 1 }, new SortedDictionary<string, int> { ["a"] = 1 }, new SortedList<string, int> { ["a"] = 1 },
                new HashSet<int> { 1 }, new SortedSet<int> { 1 }, new SortedSet<int> { 1, 2, 3 }.GetViewBetween(1, 2),
                new Queue<int>(), new Stack<int>(), new LinkedList<int>(), new LinkedListNode<int>(1),
                new System.Text.StringBuilder("x"),
                new System.Threading.CancellationTokenSource(), System.Threading.CancellationToken.None,
            ];
            public static string Each(Func<object?, bool> ask) => string.Join("", All().Select(value => ask(value) ? "1" : "0"));
        }
        public record Order(string Name);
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
        Same($"return Held.Each(o => o is {type}) + \"|\" + Held.Each(o => o is not {type}) + \"|\" + Held.All().OfType<{type}>().Count();");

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
