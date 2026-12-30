using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using FluentAssertions;

namespace eQuantic.UI.Conformance.Tests.Infrastructure;

/// <summary>
/// The heart of the conformance harness: evaluates a C# expression two ways — by transpiling it
/// to JS and running it under embedded Bun (or Node fallback), and by evaluating it directly in
/// .NET — and asserts the JSON results are identical. Divergence means the transpiler miscompiled
/// the construct.
/// <para>
/// A case whose C# the build refuses fails before either side runs, naming each refusal by its id
/// and text (<see cref="Transpiler"/>, #907), unless it says the refusal is what it pins
/// (<see cref="AssertStatementsRefusedByTheBuild"/>).
/// </para>
/// </summary>
public static class ConformanceRunner
{
    // Runtime helpers the transpiler may emit; imported from the REAL bundled runtime.js (not a
    // re-implementation) so format/enum/etc. behavior is validated against what actually ships.
    // All runtime helpers (incl. CSS) are now emitted under the `$eq` namespace (global in the browser;
    // imported once here for the standalone harness JS). No individual named helpers remain.
    private static readonly string[] RuntimeHelpers = System.Array.Empty<string>();

    public static void AssertSameAsDotNet(string csharpExpression) =>
        AssertSameAsDotNet(csharpExpression, prelude: "");

    /// <summary>
    /// As <see cref="AssertSameAsDotNet(string,string)"/> but for a block of C# <b>statements</b>
    /// (control flow). The block must <c>return</c> a value; the transpiled block is wrapped in an
    /// IIFE to capture it, and the .NET side runs the same block as a script (top-level return).
    /// <para>
    /// Both sides run in the invariant culture, unless <paramref name="culture"/> names another: then
    /// the .NET side runs in it and the browser side installs it as a page boots in it, with the data
    /// the server writes for it (<see cref="CultureInstall"/>). With none named, the browser side
    /// installs nothing, which is the invariant culture there by the runtime's own rule, and never the
    /// host's locale (<c>CultureHarnessTests</c> proves it).
    /// </para>
    /// </summary>
    public static void AssertStatementsSameAsDotNet(string csharpStatements, string prelude = "", string? culture = null)
    {
        var (jsBlock, actual, expected) = RunStatements(csharpStatements, prelude, culture);

        actual.Should().Be(
            expected,
            $"C# block `{csharpStatements}` (transpiled to JS `{jsBlock}`) must behave identically to .NET"
            + (culture is null ? "" : $" in {culture}"));
    }

    /// <summary>
    /// As <see cref="AssertSameAsDotNetExceptTheHostsNewline"/>, for a block of statements whose .NET
    /// answer holds the host's newline: an exception's message is the usual one, since
    /// <c>ArgumentOutOfRangeException</c> writes its actual value after <c>Environment.NewLine</c>.
    /// </summary>
    public static void AssertStatementsSameAsDotNetExceptTheHostsNewline(string csharpStatements, string why, string prelude = "",
        string? culture = null)
    {
        var (jsBlock, actual, expected) = RunStatements(csharpStatements, prelude, culture);
        if (actual == expected) return;

        Folded(actual).Should().Be(Folded(expected),
            $"C# block `{csharpStatements}` (transpiled to JS `{jsBlock}`) differs from .NET by MORE than the "
            + $"host's newline, which is the only difference this overload excuses: {why}");
    }

    /// <summary>
    /// A divergence kept on purpose, listed with its reason: the browser answers <paramref name="browser"/> and
    /// .NET answers otherwise. It fails when either side moves, so the browser's answer never drifts unseen, and a
    /// row leaves the list the day .NET answers as the browser does.
    /// </summary>
    public static void AssertStatementsDivergeAsListed(string csharpStatements, string browser, string reason)
    {
        var (jsBlock, actual, expected) = RunStatements(csharpStatements, "");
        var listed = DotNetEvaluator.ToJson(browser);
        actual.Should().Be(listed, $"the browser's answer to `{csharpStatements}` (transpiled to JS `{jsBlock}`) is listed: {reason}");
        expected.Should().NotBe(listed, $".NET now answers `{csharpStatements}` as the browser does, so the row leaves the list: {reason}");
    }

    /// <summary>
    /// What a block answers in the browser and what it answers on .NET, as JSON, for a test that holds the two to an exact
    /// value: where the platform's own library may be a digit off, neither side is the other's measure.
    /// </summary>
    public static (string Browser, string DotNet) AnswersOf(string csharpStatements, string prelude = "")
    {
        var (_, actual, expected) = RunStatements(csharpStatements, prelude);
        return (actual, expected);
    }

    private static (string JsBlock, string Actual, string Expected) RunStatements(string csharpStatements, string prelude,
        string? culture = null)
    {
        var jsBlock = Transpiler.TranspileStatements(csharpStatements, prelude);
        var types = Transpiler.EmitDeclaredRecordTypes(prelude);
        // Top-level undefined canonicalizes to null: the transpiled world treats them as ONE
        // (the `== null` doctrine), and C#'s side of a guarded chain answers null.
        var install = culture is null ? "" : CultureInstall(culture);
        var program = $"{BuildHelperImport(jsBlock + types)}{install}{types}{Log(jsBlock)}";

        return (jsBlock, JsExecutor.Run(program), DotNetEvaluator.EvaluateToJson(csharpStatements, prelude,
            culture is null ? null : System.Globalization.CultureInfo.GetCultureInfo(culture)));
    }

    /// <summary>
    /// The lines that put the browser side in a culture the way boot does for a page the server
    /// rendered in it: the culture installed with the format data the server writes for it
    /// (<see cref="eQuantic.UI.Web.CultureFormatBridge"/>), imported from the served bundle, and with the
    /// <paramref name="strings"/> the build wrote for the culture, by catalogue key, when the case reads any.
    /// </summary>
    public static string CultureInstall(string culture, IReadOnlyDictionary<string, string>? strings = null)
    {
        var url = RuntimeJsUrl()
            ?? throw new InvalidOperationException("Could not locate the bundled runtime.js.");
        var name = System.Text.Json.JsonSerializer.Serialize(culture);
        var data = eQuantic.UI.Web.CultureFormatBridge.SerializeJson(
            System.Globalization.CultureInfo.GetCultureInfo(culture));
        return $"import {{ installCulture as $installCulture }} from '{url}';\n"
            + $"$installCulture({name}, {name}, {System.Text.Json.JsonSerializer.Serialize(strings ?? new Dictionary<string, string>())}, {data});\n";
    }

    /// <summary>
    /// For the expressions whose .NET answer is the HOST's newline.
    ///
    /// <para>
    /// `Environment.NewLine` is `\r\n` on Windows and `\n` everywhere else, and the browser has no
    /// environment at all — so the SDK decided its newline is `\n`, in both the tail strategy
    /// ("the eqc world's NewLine") and the `StringBuilder` twin ("Unix Environment.NewLine,
    /// matching the server/runtime"). That decision was written down twice and was true until
    /// somebody hosts the server on Windows.
    /// </para>
    ///
    /// <para>
    /// So these compare with `\r\n` folded to `\n` on BOTH sides, and assert that the difference
    /// is ONLY that: a translation defect still fails, because the folded strings must match
    /// exactly and the raw ones must differ only where a newline is.
    /// </para>
    ///
    /// <para>
    /// This does NOT make the divergence go away, and the test says so rather than the suite going
    /// quiet. WHERE it shows was measured rather than assumed: a browser folds CR LF in markup before
    /// the DOM exists — text, `pre`, `textarea` and attributes all parse to LF — so a Windows-hosted
    /// server's SSR pass hydrates clean. What differs is DATA: a string built with `AppendLine` on the
    /// server and carried to the client in a payload holds `\r\n` where the browser's same code makes
    /// `\n`. The product answer under discussion is the SDK normalising its own strings to `\n` (the
    /// transport owns the wire's format); it is open, and docs/ARCHITECTURE-AUDIT.md section 7 carries
    /// the measurement.
    /// </para>
    /// </summary>
    public static void AssertSameAsDotNetExceptTheHostsNewline(string csharpExpression, string why)
    {
        var js = Transpiler.TranspileExpression(csharpExpression, "");
        var program = $"{BuildHelperImport(js)}{Print(js)}";

        var actual = JsExecutor.Run(program);
        var expected = DotNetEvaluator.EvaluateToJson(csharpExpression, "");
        if (actual == expected) return;

        Folded(actual).Should().Be(Folded(expected),
            $"C# `{csharpExpression}` (transpiled to JS `{js}`) differs from .NET by MORE than the "
            + $"host's newline, which is the only difference this overload excuses: {why}");
    }

    /// <summary>
    /// A JSON-encoded answer with the host's `\r\n` folded to the SDK's `\n`.
    /// <para>
    /// PUBLIC so it can be tested directly, and it has to be: the caller returns early when the two
    /// sides agree, which they do everywhere but Windows. On any other machine the folding never
    /// runs, and a suite that only ran the two conformance cases would be claiming a comparison it
    /// had never exercised.
    /// </para>
    /// </summary>
    public static string Folded(string jsonEncoded) => jsonEncoded.Replace("\\r\\n", "\\n");

    /// <summary>
    /// For the handful of values .NET itself does not compute identically on every platform.
    ///
    /// <para>
    /// The contract of this suite is "the twin behaves identically to .NET", and that sentence has
    /// a hidden assumption: that ".NET" is one answer. For most of the surface it is. For a few
    /// numeric functions it is the platform's libm wearing a .NET name, and the answers differ in
    /// the last bit — <c>double.RootN(27.0, 3)</c> is exactly <c>3</c> on macOS and
    /// <c>3.0000000000000004</c> on Linux, measured on both.
    /// </para>
    ///
    /// <para>
    /// The twin is not the thing that is wrong there. 27's cube root IS 3, and 3 is representable,
    /// so the JS answer is exact and one platform's .NET is a bit off it. Rewriting the twin to
    /// reproduce a libm's error on one OS and be wrong on the other is not a contract worth having.
    /// </para>
    ///
    /// <para>
    /// So these compare within ONE ULP and each says which platform difference it is fencing.
    /// A ULP, not an epsilon: a tolerance in decimals would quietly admit a real translation bug of
    /// the kind this suite exists to catch, where "the adjacent double" cannot.
    /// </para>
    /// </summary>
    /// <param name="csharpStatements">The C# to run on both sides, as statements.</param>
    /// <param name="prelude">Declarations the statements need, transpiled alongside them.</param>
    /// <param name="why">The measured difference, named. It goes into the failure message, because
    /// the next person here needs to know whether they are looking at a new platform gap or at the
    /// one already known.</param>
    public static void AssertStatementsWithinAnUlpOfDotNet(
        string csharpStatements, string why, string prelude = "")
    {
        var jsBlock = Transpiler.TranspileStatements(csharpStatements, prelude);
        var types = Transpiler.EmitDeclaredRecordTypes(prelude);
        var program = $"{BuildHelperImport(jsBlock + types)}{types}{Log(jsBlock)}";

        var actual = JsExecutor.Run(program);
        var expected = DotNetEvaluator.EvaluateToJson(csharpStatements, prelude);
        if (actual == expected) return;

        double.TryParse(actual, System.Globalization.NumberStyles.Float,
            System.Globalization.CultureInfo.InvariantCulture, out var actualValue)
            .Should().BeTrue($"`{csharpStatements}` answered `{actual}`, which is not a number — "
                + "this overload is for a numeric difference of one bit, and that is not one");
        double.TryParse(expected, System.Globalization.NumberStyles.Float,
            System.Globalization.CultureInfo.InvariantCulture, out var expectedValue)
            .Should().BeTrue($"`{csharpStatements}` answered `{expected}` on .NET, which is not a number");

        UlpsBetween(actualValue, expectedValue).Should().BeLessThanOrEqualTo(1,
            $"C# block `{csharpStatements}` (transpiled to JS `{jsBlock}`) answered {actual} where "
            + $".NET answered {expected}. One bit is the known platform difference: {why}. More than "
            + "one is a translation defect, and this overload is not the place to make it pass");
    }

    /// <summary>
    /// How many representable doubles lie between two values — 0 is identical, 1 is adjacent.
    /// Sign-magnitude bits ordered so that the comparison means what it says across zero.
    /// <para>
    /// PUBLIC so it can be tested directly, and it has to be: the caller above returns early when
    /// the two sides agree, which they do on macOS for the one case that uses it. On this machine
    /// the tolerance path never runs, so a suite that only ran the conformance case would be
    /// claiming a comparison it had never exercised.
    /// </para>
    /// </summary>
    public static long UlpsBetween(double a, double b)
    {
        if (double.IsNaN(a) || double.IsNaN(b)) return a.Equals(b) ? 0 : long.MaxValue;
        var left = Ordered(a);
        var right = Ordered(b);
        // UNSIGNED, then saturated. The obvious `Math.Abs(left - right)` reads fine and is wrong at
        // both ends of the domain: it THREW on (-2.0, 2.0), where the difference is exactly
        // long.MinValue and has no positive counterpart, and it wrapped (-double.MaxValue,
        // double.MaxValue) to about nine quadrillion — a small number for the widest pair there is,
        // which is the failure that would have quietly passed a tolerance. Measured both. Found in
        // review.
        var distance = left > right
            ? (ulong)left - (ulong)right
            : (ulong)right - (ulong)left;
        return distance > long.MaxValue ? long.MaxValue : (long)distance;

        static long Ordered(double value)
        {
            var bits = BitConverter.DoubleToInt64Bits(value);
            return bits < 0 ? long.MinValue - bits : bits;
        }
    }

    /// <summary>
    /// As <see cref="AssertSameAsDotNet(string)"/>, for the expressions whose .NET value contains
    /// <c>Environment.NewLine</c> — <c>StringBuilder.AppendLine</c> and the no-argument
    /// <c>ReplaceLineEndings</c>.
    /// <para>
    /// The twin's newline is <c>\n</c> on EVERY host, and deliberately: a browser has no host
    /// newline, and an app whose output changed with the machine that transpiled it would be a
    /// different app per build box. .NET's is the host's, so the .NET side is normalized before
    /// comparing — the twin's side is left exactly as it came, because a stray <c>\r</c> THERE
    /// would be a real translation bug and must still fail.
    /// </para>
    /// <para>
    /// On Unix this normalization changes nothing, which is why the two sides agreed by accident
    /// for as long as the suite only ever ran on macOS. The first Windows leg failed both cases.
    /// </para>
    /// </summary>
    public static void AssertSameAsDotNetIgnoringHostNewline(string csharpExpression)
    {
        var js = Transpiler.TranspileExpression(csharpExpression, prelude: "");
        var program = $"{BuildHelperImport(js)}{Print(js)}";

        var actual = JsExecutor.Run(program);
        var expected = DotNetEvaluator.EvaluateToJson(csharpExpression, prelude: "")
            .Replace("\\r\\n", "\\n");

        actual.Should().Be(
            expected,
            $"C# `{csharpExpression}` (transpiled to JS `{js}`) must behave identically to .NET, "
            + "up to the host's newline — the twin always writes \\n");
    }

    /// <summary>
    /// As above, but with a C# <paramref name="prelude"/> of type declarations (e.g. an enum) made
    /// available to both the transpiler's semantic model and the .NET evaluator.
    /// </summary>
    public static void AssertSameAsDotNet(string csharpExpression, string prelude)
    {
        var js = Transpiler.TranspileExpression(csharpExpression, prelude);
        var types = Transpiler.EmitDeclaredRecordTypes(prelude);
        var program = $"{BuildHelperImport(js + types)}{types}{Print(js)}";

        var actual = JsExecutor.Run(program);
        var expected = DotNetEvaluator.EvaluateToJson(csharpExpression, prelude);

        actual.Should().Be(
            expected,
            $"C# `{csharpExpression}` (transpiled to JS `{js}`) must behave identically to .NET");
    }

    /// <summary>
    /// For a case written FOR a fence: the build refuses <paramref name="csharpStatements"/> with
    /// <paramref name="id"/>, and nothing runs on either side. Every other case fails where the build
    /// refuses its C# (<see cref="Translation.Accepted"/>), so this is how a case says the refusal is
    /// what it pins.
    /// <para>
    /// The C# compiles, since a case the C# compiler refuses says nothing of a fence. The refusal comes
    /// from the case's OWN C#, the converter's over the text the case would run, and every refusal
    /// carries the id, the prelude's included, so a case pins the fence it names and no other: a case
    /// whose prelude alone met the fence would otherwise go on passing after the fence lifted for the
    /// case itself. When the fence lifts, the case fails, saying so: it becomes a comparison with .NET
    /// like its neighbours.
    /// </para>
    /// </summary>
    public static void AssertStatementsRefusedByTheBuild(string csharpStatements, string id, string prelude = "") =>
        AssertRefused($"C# block `{csharpStatements}`", id,
            Transpiler.TranslateStatements(csharpStatements, prelude), Transpiler.TranslateDeclaredRecordTypes(prelude));

    /// <summary>As <see cref="AssertStatementsRefusedByTheBuild"/>, for a case written as an expression.</summary>
    public static void AssertRefusedByTheBuild(string csharpExpression, string id, string prelude = "") =>
        AssertRefused($"C# `{csharpExpression}`", id,
            Transpiler.TranslateExpression(csharpExpression, prelude), Transpiler.TranslateDeclaredRecordTypes(prelude));

    private static void AssertRefused(string what, string id, Translation translation, Translation types)
    {
        translation.CSharpErrors.Should().BeEmpty(
            $"{what} is C# that compiles: a case the C# compiler refuses says nothing of a fence");

        // The case's own refusals, apart from its prelude's: the build's verdict on the declarations,
        // and the converter's over the prelude's records as the harness writes them.
        translation.OwnRefusals.Should().NotBeEmpty(
            $"{what} is written for {id}, and the build accepts the case's own C#: the fence has lifted, so "
            + $"the case is compared with .NET like its neighbours now (the JavaScript it writes: `{translation.Js}`)");
        var prelude = translation.PreludeRefusals.Concat(types.Refusals);
        translation.OwnRefusals.Concat(prelude).Where(refusal => refusal.Id != id)
            .Select(refusal => refusal.ToString()).Distinct().Should().BeEmpty(
                $"{what} pins {id}, and a refusal for any other reason, its prelude's included, is not the "
                + "fence it names");
    }

    /// <summary>
    /// As <see cref="AssertStatementsSameAsDotNet"/> for a case written against the VOCABULARY: both
    /// sides read <c>using eQuantic.UI.Primitives;</c>, and the program imports from the served
    /// bundle every runtime export the translation names (a vocabulary value type's companion, such
    /// as <c>Color</c>), the way a page imports them from <c>@equantic/runtime</c>. A
    /// <paramref name="culture"/> puts both sides in it, as <see cref="AssertStatementsSameAsDotNet"/> does.
    /// </summary>
    public static void AssertVocabularyStatementsSameAsDotNet(string csharpStatements, string? culture = null,
        string prelude = VocabularyPrelude)
    {
        var (jsBlock, actual, expected) = RunVocabularyStatements(csharpStatements, culture, prelude);

        actual.Should().Be(
            expected,
            $"C# block `{csharpStatements}` (transpiled to JS `{jsBlock}`) must behave identically to .NET"
            + (culture is null ? "" : $" in {culture}"));
    }

    /// <summary>
    /// As <see cref="AssertVocabularyStatementsSameAsDotNet"/>, for a block whose .NET answer holds the
    /// host's newline, as <see cref="AssertStatementsSameAsDotNetExceptTheHostsNewline"/> does for one
    /// that names no vocabulary: an <c>ArgumentOutOfRangeException</c>'s message writes its actual value
    /// after <c>Environment.NewLine</c>, which is <c>\r\n</c> on Windows.
    /// </summary>
    public static void AssertVocabularyStatementsSameAsDotNetExceptTheHostsNewline(string csharpStatements, string why,
        string? culture = null)
    {
        var (jsBlock, actual, expected) = RunVocabularyStatements(csharpStatements, culture);
        if (actual == expected) return;

        Folded(actual).Should().Be(Folded(expected),
            $"C# block `{csharpStatements}` (transpiled to JS `{jsBlock}`) differs from .NET by MORE than the "
            + $"host's newline, which is the only difference this overload excuses: {why}");
    }

    /// <summary>What a vocabulary case is in scope of: the vocabulary, as a page that names it.</summary>
    public const string VocabularyPrelude = "using eQuantic.UI.Primitives;";

    private static (string JsBlock, string Actual, string Expected) RunVocabularyStatements(string csharpStatements,
        string? culture = null, string prelude = VocabularyPrelude)
    {
        var jsBlock = Transpiler.TranspileStatements(csharpStatements, prelude);
        var install = culture is null ? "" : CultureInstall(culture);
        var program = ImportOfWhatItNames(jsBlock) + install + Log(jsBlock);
        return (jsBlock, JsExecutor.Run(program), DotNetEvaluator.EvaluateToJson(csharpStatements, prelude,
            culture is null ? null : System.Globalization.CultureInfo.GetCultureInfo(culture)));
    }

    /// <summary>
    /// The import a page's module would have for <paramref name="js"/>: every export of the served bundle
    /// it names, <c>$eq</c> first where it reads the namespace, or nothing where it names none.
    /// </summary>
    internal static string ImportOfWhatItNames(string js)
    {
        var url = RuntimeJsUrl()
            ?? throw new InvalidOperationException("Could not locate the bundled runtime.js.");
        var named = RuntimeExports.Value
            .Where(name => name != "$eq" && Regex.IsMatch(js, $@"(?<![\w$.]){Regex.Escape(name)}\b"))
            .ToList();
        if (js.Contains("$eq.")) named.Insert(0, "$eq");
        return named.Count == 0 ? "" : $"import {{ {string.Join(", ", named)} }} from '{url}';\n";
    }

    /// <summary>The names the served bundle exports, read from the bundle itself rather than listed.</summary>
    public static readonly Lazy<IReadOnlyList<string>> RuntimeExports = new(() =>
    {
        var url = RuntimeJsUrl()
            ?? throw new InvalidOperationException("Could not locate the bundled runtime.js.");
        var json = JsExecutor.Run($"import * as runtime from '{url}';\nconsole.log(JSON.stringify(Object.keys(runtime)));");
        return System.Text.Json.JsonSerializer.Deserialize<List<string>>(json)!;
    });

    /// <summary>What <c>typeof</c> answers for each named export of the served bundle.</summary>
    public static IReadOnlyDictionary<string, string> RuntimeExportKinds(IEnumerable<string> names)
    {
        var url = RuntimeJsUrl()
            ?? throw new InvalidOperationException("Could not locate the bundled runtime.js.");
        var list = string.Join(", ", names.Select(name => $"'{name}'"));
        var json = JsExecutor.Run($"import * as runtime from '{url}';\n"
            + $"console.log(JSON.stringify(Object.fromEntries([{list}].map(name => [name, typeof runtime[name]]))));");
        return System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, string>>(json)!;
    }

    /// <summary>The names of <paramref name="bases"/> whose class in the served bundle does not stand over the class it is given
    /// beside.</summary>
    public static IReadOnlyList<string> RuntimeExportsThatStandOverNo(IReadOnlyDictionary<string, string> bases)
    {
        var url = RuntimeJsUrl()
            ?? throw new InvalidOperationException("Could not locate the bundled runtime.js.");
        var list = string.Join(", ", bases.Select(pair => $"['{pair.Key}', '{pair.Value}']"));
        var json = JsExecutor.Run($"import * as runtime from '{url}';\n"
            + $"console.log(JSON.stringify([{list}].filter(([name, base]) => !(runtime[name].prototype instanceof runtime[base])).map(pair => pair.join(' : '))));");
        return System.Text.Json.JsonSerializer.Deserialize<List<string>>(json)!;
    }

    /// <summary>
    /// The line that runs the block and prints its result.
    /// <para>
    /// A block that AWAITS cannot run inside a plain arrow — `await` there is a SyntaxError and bun
    /// exits before printing anything, which reads as a translation failure and is not one. So the
    /// awaiting shape gets an async IIFE and prints from inside it, rather than a top-level await:
    /// the harness writes a bare script, and top-level await needs a module.
    /// </para>
    /// <para>
    /// Conditional ON PURPOSE. Every non-awaiting case keeps the shape it had, so a thousand green
    /// conformance cases are not quietly re-run through a new one.
    /// </para>
    /// </summary>
    private static string Log(string jsBlock) =>
        Regex.IsMatch(jsBlock, @"\bawait\b")
            ? $"(async () => {{ const $r = await (async () => {jsBlock})(); {Print("$r")}; }})()"
            : Print($"(() => {jsBlock})()");

    /// <summary>
    /// The statement that prints a JS value as the harness compares it: <c>JSON.stringify</c>, with
    /// <c>undefined</c> at the top as null (the transpiled world treats them as one, the <c>== null</c>
    /// doctrine), and a BigInt as its digits in a string, as the runtime's own
    /// <c>BigInt.prototype.toJSON</c> writes one. A case that imports nothing from the runtime has no
    /// such <c>toJSON</c>, and <c>return 5L;</c> threw "JSON.stringify cannot serialize BigInt" for it;
    /// where the runtime is imported, its <c>toJSON</c> runs first and the replacer meets a string. The
    /// .NET side writes a long the same way (<see cref="RuntimeJson"/>, #596).
    /// <para>
    /// PUBLIC so the harness's own checks can print a value no translation produced, and prove that a
    /// long written as a JS number fails.
    /// </para>
    /// </summary>
    public static string Print(string value) =>
        $"console.log(JSON.stringify(((v) => v === undefined ? null : v)({value}), (k, v) => typeof v === 'bigint' ? v.toString() : v))";

    /// <summary>
    /// If the emitted JS references runtime helpers (e.g. `format`), import exactly those from the
    /// real bundled runtime.js. Helper-free output (the common case) gets no import at all.
    /// </summary>
    private static string BuildHelperImport(string js)
    {
        var used = RuntimeHelpers.Where(h => Regex.IsMatch(js, $@"\b{h}[(.]")).ToList();
        // A type test against a scalar the runtime holds as a class of its own (a decimal, a date)
        // names the class, which a module imports and this program has to as well.
        used.AddRange(Regex.Matches(js, @"\binstanceof (Decimal|DateTime|DateOnly|TimeOnly|TimeSpan|DateTimeOffset)\b")
            .Select(match => match.Groups[1].Value).Distinct());
        // A regular expression and what it answers are classes of the runtime's too, in a module of their own a page
        // imports where it names one (#1131).
        used.AddRange(Regex.Matches(js, @"(?<![\w$.])Regex(?:Match|Group|Capture|MatchCollection|GroupCollection)?\b")
            .Select(match => match.Value).Distinct());
        // The `$eq` namespace is a browser global; the standalone harness JS imports it explicitly.
        if (js.Contains("$eq.")) used.Insert(0, "$eq");
        if (used.Count == 0) return string.Empty;

        var runtimeUrl = RuntimeJsUrl()
            ?? throw new InvalidOperationException("Could not locate the bundled runtime.js for helper import.");
        return $"import {{ {string.Join(", ", used)} }} from '{runtimeUrl}';\n";
    }

    /// <summary>What importing the served bundle prints for <c>typeof $eq</c> — "object" when it
    /// loads. PUBLIC for the harness's own check: when the bundle cannot load, every case that
    /// imports a helper fails with it, and hundreds of unrelated failures are the worst way to say
    /// one thing.</summary>
    public static string ImportTheRuntimeBundle()
    {
        var url = RuntimeJsUrl()
            ?? throw new InvalidOperationException("Could not locate the bundled runtime.js.");
        return JsExecutor.Run($"import {{ $eq }} from '{url}';\nconsole.log(typeof $eq);").Trim();
    }

    /// <summary>The runtime the Server serves, as ONE module: the core and every name an entry of its set exports, which
    /// is what the harness imports helpers and the code editor's twins from (#2196). A page imports each name from the module
    /// of the set that exports it, as the manifest says; the harness has no import map, so a module of its own re-exports them
    /// all, written from the manifest of the set this tree's Server build just wrote, never a committed copy (#273).</summary>
    internal static string? RuntimeJsUrl() => AllOfTheRuntime.Value;

    private static readonly Lazy<string?> AllOfTheRuntime = new(() =>
    {
        var root = RepoRoot.Find();
        if (root == null) return null;
        var folder = Path.Combine(root, "src", "eQuantic.UI.Server", "wwwroot", "runtime");
        var core = Path.Combine(folder, "runtime.js");
        if (!File.Exists(core)) return null;
        using var manifest = System.Text.Json.JsonDocument.Parse(File.ReadAllText(Path.Combine(folder, "runtime.modules.json")));
        var coreNames = manifest.RootElement.GetProperty("core").EnumerateArray().Select(name => name.GetString()!).ToHashSet();
        var text = new System.Text.StringBuilder($"export * from '{new Uri(core).AbsoluteUri}';\n");
        // What each entry EXPORTS as a value, from the bundler's own record: the manifest also places a type, which the
        // entry has no export of, and a module never imports one at run time.
        using var metafile = System.Text.Json.JsonDocument.Parse(File.ReadAllText(Path.Combine(folder, "runtime.meta.json")));
        var outputs = metafile.RootElement.GetProperty("outputs");
        foreach (var entry in manifest.RootElement.GetProperty("entries").EnumerateObject()
                     .Where(pair => !coreNames.Contains(pair.Name))
                     .GroupBy(pair => pair.Value.GetString()!).OrderBy(group => group.Key, StringComparer.Ordinal))
        {
            var file = Path.Combine(folder, entry.Key + ".js");
            if (!File.Exists(file) || !outputs.TryGetProperty($"./{entry.Key}.js", out var output)) continue;
            var exported = output.GetProperty("exports").EnumerateArray().Select(name => name.GetString()!).ToHashSet();
            var names = entry.Select(pair => pair.Name).Where(exported.Contains).Order(StringComparer.Ordinal).ToList();
            if (names.Count > 0) text.Append($"export {{ {string.Join(", ", names)} }} from '{new Uri(file).AbsoluteUri}';\n");
        }
        var shim = Path.Combine(Path.GetTempPath(), $"eq-conformance-runtime-{manifest.RootElement.GetProperty("set").GetString()}.js");
        File.WriteAllText(shim, text.ToString());
        return new Uri(shim).AbsoluteUri;
    });
}
