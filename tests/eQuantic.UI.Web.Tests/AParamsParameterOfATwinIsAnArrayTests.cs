using System.Text.RegularExpressions;
using FluentAssertions;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// eqc hands every <c>params</c> parameter of the SDK's the array it is in C# (#2852), so a hand-written twin takes one. A twin
/// written with JavaScript's rest parameter, the form such a parameter had before, is handed the array as its first value, and
/// nothing says so: <c>Brush.Linear(line, from, to)</c> would be a gradient of one stop, whose colour is an array. So no member
/// of a class and no exported function of the modules that hold twins (<c>core</c>, <c>dom</c>, <c>router</c>, <c>shared</c> and the
/// class builder) takes a rest parameter.
/// </summary>
public partial class AParamsParameterOfATwinIsAnArrayTests
{
    [Fact]
    public void NoTwinTakesARestParameter()
    {
        var runtime = Path.Combine(SdkProbe.RepoRoot(), "src", "eQuantic.UI.Runtime", "src");
        var files = new[] { "core", "dom", "router", "shared" }
            .SelectMany(folder => Directory.EnumerateFiles(Path.Combine(runtime, folder), "*.ts", SearchOption.AllDirectories))
            .Append(Path.Combine(runtime, "utils", "class-builder.ts"))
            .Where(file => !file.EndsWith(".spec.ts", StringComparison.Ordinal) && !IsASpecsHelper(file)).ToList();
        files.Should().Contain(file => file.EndsWith("vocabulary.ts", StringComparison.Ordinal), "the mirrors of the vocabulary are read");

        files.SelectMany(file => RestParameters(File.ReadAllText(file)).Select(member => $"{Path.GetFileName(file)}: {member}"))
            .Should().BeEmpty("eqc hands a params parameter over as one array, so the twin takes an array: `stops: readonly GradientStop[]`");
    }

    [Theory]
    [InlineData("  static linear(line: GradientLine, ...stops: GradientStop[]): LinearGradient {", "linear")]
    [InlineData("  constructor(\n    readonly name: string,\n    ...files: FontFile[]\n  ) {", "constructor")]
    [InlineData("  static of<T>(make: () => T, ...records: object[]): ThemeValues {", "of")]
    [InlineData("export function joinClasses(...classes: Classes[]): string {", "joinClasses")]
    [InlineData("  static of(make: (read: (x: number) => void) => object, ...records: object[]): ThemeValues {", "of")]
    [InlineData("  static readonly of = (...records: object[]): ThemeValues => new ThemeValues(records);", "of")]
    [InlineData("  static linear(line: GradientLine, stops: readonly GradientStop[]): LinearGradient {", null)]
    [InlineData("  find<T extends object>(type: abstract new (...args: never[]) => T): T | null {", null)]
    [InlineData("    return this.with(...records);", null)]
    [InlineData("function fill(text: string, ...holes: string[]): string {", null)]
    public void ARestParameterIsReadInAMembersOwnList(string source, string? member) =>
        RestParameters(source).Should().Equal(member is null ? [] : [member]);

    /// <summary>What the specs share (<c>shared/test-keyboard.ts</c>, <c>dom/listener-stage.ts</c>), which mirrors nothing and no
    /// compiled code calls.</summary>
    private static bool IsASpecsHelper(string file) =>
        Path.GetFileName(file) is "listener-stage.ts" || Path.GetFileName(file).StartsWith("test-", StringComparison.Ordinal);

    private static IEnumerable<string> RestParameters(string source) =>
        List().Matches(source).Where(match => HasARest(source, match.Index + match.Length)).Select(match => match.Groups[1].Value);

    /// <summary>Whether the list that opens before <paramref name="start"/> holds a typed rest parameter of its own: one in a
    /// delegate's list, inside another parenthesis, is the delegate's.</summary>
    private static bool HasARest(string source, int start)
    {
        for (int at = start, depth = 0; at < source.Length; at++)
        {
            if (source[at] == '(') depth++;
            else if (source[at] == ')' && depth-- == 0) return false;
            else if (depth == 0 && Rest().IsMatch(source, at)) return true;
        }
        return false;
    }

    /// <summary>A member of a class, a method, a constructor or an arrow held in a field, or an exported function, up to the
    /// parenthesis its list opens with. A function that is not exported is called by the module that holds it alone.</summary>
    [GeneratedRegex(@"^(?: +(?:(?:static|readonly|private|protected|public|override|async|abstract) )*|export (?:async )?function )([\w$]+)(?:<[^(\n]*>)?(?: = )?\(", RegexOptions.Multiline)]
    private static partial Regex List();

    /// <summary>A rest parameter with its type, which a spread argument has not.</summary>
    [GeneratedRegex(@"\G\.\.\.\w+\??: ")]
    private static partial Regex Rest();
}
