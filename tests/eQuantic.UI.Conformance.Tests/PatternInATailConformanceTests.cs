using eQuantic.UI.Conformance.Tests.Infrastructure;
using Xunit;

namespace eQuantic.UI.Conformance.Tests;

/// <summary>
/// A pattern written inside the tail of a <c>?.</c>, or beside what a write evaluated first, tests the value it is written
/// over, as it does anywhere else. A property pattern read its member off a name nothing declares there (#3061).
/// </summary>
public class PatternInATailConformanceTests
{
    private const string Declarations = """
        record P(int Id, string Name);
        record Counter { public int N; public int Reads; public string Text { get { Reads++; return "ab"; } } }
        record Filled { public static string[] Words = ["a", "bb"]; public bool? One = Words?.Any(w => w is { Length: 1 }); }
        """;

    private const string Words = "string[] xs = [\"a\", \"bb\", \"ccc\"]; ";

    private const string People = "P[] ps = [new P(1, \"a\"), new P(2, \"bb\")]; ";

    /// <summary>A tail that runs, since one that does not answers null whatever is in it.</summary>
    [SkippableTheory]
    [InlineData(Words + "return xs?.Any(x => x is { Length: 1 });")]
    [InlineData(Words + "return string.Join(\",\", xs?.Select(x => x switch { { Length: 1 } => \"one\", _ => \"more\" }) ?? []);")]
    [InlineData(Words + "return string.Join(\",\", xs?.Select(x => { switch (x) { case { Length: 1 }: return \"one\"; default: return \"more\"; } }) ?? []);")]
    [InlineData("string s = \"abc\"; var t = \"b\"; return s?.Substring(t is { Length: 1 } ? 1 : 0);")]
    [InlineData(Words + "return string.Join(\",\", xs?.Select(x => x is { Length: var n } ? n : -1) ?? []);")]
    [InlineData(People + "return ps?.Count(p => p is { Id: 2, Name: \"bb\" });")]
    [InlineData(People + "return ps?.Count(p => p is { Name.Length: 2 });")]
    [InlineData(People + "return ps?.Count(p => p is { Name: { Length: 2 } });")]
    [InlineData("object[] os = [\"a\", 3]; return os?.Count(o => o is string { Length: 1 });")]
    [InlineData(Words + "return xs?.Count(x => x is not { Length: 1 or 2 });")]
    [InlineData(Words + "return xs?.Count(x => (x, 1) is ({ Length: 2 }, 1));")]
    [InlineData("List<List<int>> xs = [[1], [1, 2]]; return xs?.Count(x => x is { Count: 2 });")]
    [InlineData("List<Dictionary<string, int>> xs = [new() { [\"a\"] = 1 }]; return xs?.Count(x => x is { Count: 1 });")]
    // A tail in a tail, an index, a call after the pattern, and an assignment behind the guard.
    [InlineData(People + "return ps?.Count(p => p.Name?.Substring(p is { Id: 2 } ? 1 : 0) is { Length: 1 });")]
    [InlineData(Words + "var t = \"b\"; return xs?[t is { Length: 1 } ? 1 : 0];")]
    [InlineData(Words + "return xs?.Where(x => x is { Length: > 1 }).Select(x => x is { Length: 2 } ? \"two\" : \"three\").Last();")]
    [InlineData("var c = new Counter(); var t = \"b\"; c?.N = t is { Length: 1 } ? 5 : 1; return c.N;")]
    // A member whose read runs the app's code is read once for the pattern.
    [InlineData("Counter[] cs = [new Counter()]; var n = cs?.Count(c => c is { Text: \"a\" or \"ab\" }); return n + \"|\" + cs[0].Reads;")]
    // In a field's initializer, where no statement holds it.
    [InlineData("return new Filled().One;")]
    // The patterns that read no member by a name, which were right without the fix.
    [InlineData("int[] xs = [1, 2]; return xs?.Any(x => x is > 1);")]
    [InlineData(Words + "return xs?.Any(x => x is { });")]
    [InlineData(People + "return ps?.Count(p => p is (2, _));")]
    [InlineData("(int, string)[] ps = [(1, \"a\"), (2, \"b\")]; return ps?.Count(p => p is (2, \"b\"));")]
    [InlineData("int[][] xs = [[1, 2, 3], [3]]; return string.Join(\",\", xs?.Select(x => x is [_, .. var rest] ? rest.Length : -1) ?? []);")]
    [InlineData(People + "return string.Join(\",\", ps?.Select(p => { var (i, n) = p; return i + n; }) ?? []);")]
    // Beside what a write evaluated first.
    [InlineData("int[] n = [0, 0]; var i = 0; var s = \"a\"; n[i++] += s is { Length: 1 } ? 5 : 0; return n[0] + \"|\" + i;")]
    [InlineData("var n = new string[1]; var i = 0; var s = \"a\"; n[i++] ??= s is { Length: 1 } ? \"y\" : \"n\"; return n[0] + i;")]
    [InlineData("var c = new Counter(); var asked = 0; Counter Get() { asked++; return c; } var s = \"a\"; "
        + "Get().N += s is { Length: 1 } ? 5 : 0; return c.N + \"|\" + asked;")]
    public void APatternInATail_TestsTheValueItIsWrittenOver(string statements) => AssertSame(statements);

    /// <summary>A tail that does not run. A value the compiler lost is written by a name JavaScript refuses, so these fail then
    /// too, where a name it allows would answer null as .NET does.</summary>
    [SkippableTheory]
    [InlineData("string[]? xs = null; return xs?.Any(x => x is { Length: 1 });")]
    [InlineData("P[]? ps = null; return ps?.Count(p => p is { Name.Length: 2 });")]
    public void APatternInATailThatDoesNotRun_IsNull(string statements) => AssertSame(statements);

    private static void AssertSame(string statements)
    {
        Skip.IfNot(JsExecutor.IsAvailable, "No JS engine available.");
        ConformanceRunner.AssertStatementsSameAsDotNet(statements, Declarations);
    }
}
