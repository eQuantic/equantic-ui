using System.Reflection;
using System.Text;
using eQuantic.UI.Compiler;
using eQuantic.UI.Compiler.Services;
using eQuantic.UI.Conformance.Tests.Infrastructure;
using FluentAssertions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Xunit;

namespace eQuantic.UI.Conformance.Tests;

/// <summary>
/// The BCL half of the coverage denominator: for every public member of the surface a CLIENT
/// component may reasonably touch, a minimal probe is transpiled under an AUTHORITATIVE model and
/// the verdict recorded — <c>native</c> (a strategy mapped it to plain JS), <c>eq</c> (routed
/// through a `$eq$…` helper the served runtime has), <c>fenced:EQxxxx</c> (refused with a
/// diagnostic), or <c>invalid-probe</c> (the generated snippet itself doesn't compile — signature
/// outside the probe generator's reach, not evidence about coverage).
/// <para>
/// A fifth verdict, <c>missing:$eq$…</c>, is a call to a helper the runtime does not have, and no
/// baseline records it: the audit fails on it, the regeneration included. Every path a probe's
/// JavaScript names is resolved against the runtime the server serves (<see cref="RuntimePaths"/>),
/// which is why the audit lives in this suite, where the engine and the served bundle are. Read from
/// the text alone, nine members nobody had written were recorded as <c>eq</c> (#839, #3034).
/// </para>
/// <para>
/// The verdicts live in a COMMITTED baseline, so any change — a member gained, a mapping lost —
/// arrives as a reviewable diff instead of a discovery in someone's browser. The semantic
/// hardening is what makes "no diagnostic" trustworthy here: an unbound or untranslatable call
/// can no longer pass silently, so a clean transpile means a strategy genuinely answered.
/// Regenerate with EQ_UPDATE_BCL_BASELINE=1.
/// </para>
/// </summary>
public class BclSurfaceAuditTests
{
    // ---- The audited surface: closed instantiations a component actually uses -------------------

    private sealed record Receiver(Type Type, string Declaration, string Expression);

    private static readonly Receiver[] InstanceReceivers =
    [
        new(typeof(string), "string recvString = \"ab\";", "recvString"),
        new(typeof(int), "int recvInt = 3;", "recvInt"),
        new(typeof(double), "double recvDouble = 1.5;", "recvDouble"),
        new(typeof(bool), "bool recvBool = true;", "recvBool"),
        new(typeof(char), "char recvChar = 'a';", "recvChar"),
        new(typeof(long), "long recvLong = 3L;", "recvLong"),
        new(typeof(decimal), "decimal recvDecimal = 1.5m;", "recvDecimal"),
        new(typeof(List<int>), "List<int> recvList = new() { 1, 2 };", "recvList"),
        new(typeof(Dictionary<string, int>), "Dictionary<string, int> recvDict = new() { [\"a\"] = 1 };", "recvDict"),
        new(typeof(HashSet<int>), "HashSet<int> recvSet = new() { 1 };", "recvSet"),
        new(typeof(Queue<int>), "Queue<int> recvQueue = new();", "recvQueue"),
        new(typeof(Stack<int>), "Stack<int> recvStack = new();", "recvStack"),
        new(typeof(SortedSet<int>), "SortedSet<int> recvSortedSet = new();", "recvSortedSet"),
        new(typeof(SortedDictionary<string, int>), "SortedDictionary<string, int> recvSortedDict = new();", "recvSortedDict"),
        new(typeof(StringBuilder), "StringBuilder recvSb = new();", "recvSb"),
        new(typeof(Guid), "Guid recvGuid = Guid.NewGuid();", "recvGuid"),
        new(typeof(DateTime), "DateTime recvDateTime = new DateTime(2026, 1, 2);", "recvDateTime"),
        new(typeof(TimeSpan), "TimeSpan recvTimeSpan = TimeSpan.FromMinutes(90);", "recvTimeSpan"),
        new(typeof(DateOnly), "DateOnly recvDateOnly = new DateOnly(2026, 1, 2);", "recvDateOnly"),
        new(typeof(TimeOnly), "TimeOnly recvTimeOnly = new TimeOnly(10, 30);", "recvTimeOnly"),
        new(typeof(DateTimeOffset), "DateTimeOffset recvDto = new DateTimeOffset(new DateTime(2026, 1, 2), TimeSpan.Zero);", "recvDto"),
        new(typeof(int?), "int? recvNullable = 5;", "recvNullable"),
        new(typeof(int[]), "int[] recvArray = { 1, 2 };", "recvArray"),
        // The cancellation trio a write-once request is made with (#296): what the runtime's twin
        // carries crosses, and the rest is refused at the build.
        new(typeof(System.Threading.CancellationTokenSource),
            "CancellationTokenSource recvCts = new();", "recvCts"),
        new(typeof(System.Threading.CancellationToken),
            "CancellationToken recvToken = default;", "recvToken"),
        // A regular expression and what it answers (#1131): the twin reads a pattern as .NET reads it.
        new(typeof(System.Text.RegularExpressions.Regex), "Regex recvRegex = new(\"a(b)\");", "recvRegex"),
        new(typeof(System.Text.RegularExpressions.Match), "Match recvMatch = Regex.Match(\"ab\", \"a(b)\");", "recvMatch"),
        new(typeof(System.Text.RegularExpressions.Group), "Group recvGroup = Regex.Match(\"ab\", \"a(b)\").Groups[1];", "recvGroup"),
        new(typeof(System.Text.RegularExpressions.MatchCollection), "MatchCollection recvMatches = Regex.Matches(\"abab\", \"a(b)\");", "recvMatches"),
        new(typeof(System.Text.RegularExpressions.GroupCollection), "GroupCollection recvGroups = Regex.Match(\"ab\", \"a(b)\").Groups;", "recvGroups"),
    ];

    private static readonly Type[] StaticSurfaces =
    [
        typeof(Math), typeof(MathF), typeof(Convert), typeof(Guid), typeof(DateTime),
        typeof(TimeSpan), typeof(DateOnly), typeof(TimeOnly), typeof(string), typeof(int),
        typeof(double), typeof(bool), typeof(char), typeof(long), typeof(decimal), typeof(Array),
        typeof(System.Threading.CancellationToken), typeof(System.Threading.CancellationTokenSource),
        typeof(System.Text.RegularExpressions.Regex),
    ];

    /// <summary>LINQ over a materialized list — the shape client code overwhelmingly uses.</summary>
    private static readonly Type LinqSurface = typeof(System.Linq.Enumerable);

    // ---- Canonical argument values per parameter type -------------------------------------------

    private static string? ArgumentFor(Type parameter, Type? receiverElement)
    {
        if (parameter.IsByRef) return null; // out/ref probes stay out of the audit's v1 reach
        if (parameter.IsGenericParameter) return receiverElement == typeof(int) ? "1" : null;

        var type = Nullable.GetUnderlyingType(parameter) ?? parameter;
        if (type == typeof(int) || type == typeof(short) || type == typeof(byte) || type == typeof(uint)) return "1";
        if (type == typeof(long)) return "1L";
        if (type == typeof(double)) return "1.5";
        if (type == typeof(float)) return "1.5f";
        if (type == typeof(decimal)) return "1.5m";
        if (type == typeof(bool)) return "true";
        if (type == typeof(char)) return "'a'";
        if (type == typeof(string)) return "\"a\"";
        // Typed as object, or overload resolution picks the string overload beside it and the probe
        // named `(Object)` measures `(String)` (found in review, #421).
        if (type == typeof(object)) return "(object)\"a\"";
        if (type == typeof(StringComparison)) return "StringComparison.Ordinal";
        if (type == typeof(MidpointRounding)) return "MidpointRounding.ToEven";
        if (type == typeof(Guid)) return "Guid.NewGuid()";
        if (type == typeof(DateTime)) return "new DateTime(2026, 1, 2)";
        if (type == typeof(TimeSpan)) return "TimeSpan.FromMinutes(1)";
        if (type == typeof(DateOnly)) return "new DateOnly(2026, 1, 2)";
        if (type == typeof(TimeOnly)) return "new TimeOnly(10, 30)";
        if (type == typeof(System.Threading.CancellationToken)) return "CancellationToken.None";
        if (type == typeof(Action)) return "() => { }";
        if (type == typeof(int[])) return "new[] { 1 }";
        if (type == typeof(string[])) return "new[] { \"a\" }";
        if (type == typeof(char[])) return "new[] { 'a' }";
        if (type == typeof(IEnumerable<int>) || type == typeof(List<int>)) return "new List<int> { 1 }";
        if (type == typeof(IEnumerable<string>)) return "new List<string> { \"a\" }";

        if (type.IsGenericType)
        {
            var definition = type.GetGenericTypeDefinition();
            var args = type.GetGenericArguments();
            if (definition == typeof(Func<,>) && args.All(CanSpeak))
                return $"__x => {ArgumentFor(args[1], receiverElement) ?? "default"}";
            if (definition == typeof(Func<,,>) && args.All(CanSpeak))
                return $"(__x, __y) => {ArgumentFor(args[2], receiverElement) ?? "default"}";
            if (definition == typeof(Action<>) && CanSpeak(args[0]))
                return "__x => { }";
            if (definition == typeof(IEnumerable<>) && args[0].IsGenericParameter && receiverElement == typeof(int))
                return "new List<int> { 1 }";
        }

        return null;
    }

    private static bool CanSpeak(Type type) =>
        type.IsGenericParameter
        || type == typeof(int) || type == typeof(bool) || type == typeof(string)
        || type == typeof(double) || type == typeof(char) || type == typeof(long)
        || type == typeof(decimal) || type == typeof(object);

    // ---- Probe generation -----------------------------------------------------------------------

    private sealed record Probe(string Id, string Statement);

    private static bool LeftOut(MemberInfo member) =>
        member.GetCustomAttribute<ObsoleteAttribute>() is not null
        || member.Name.StartsWith("op_", StringComparison.Ordinal)
        || member.Name is "GetHashCode" or "GetType" or "GetTypeCode" or "Deconstruct"
            or "GetEnumerator" or "CopyTo" or "TryFormat" or "GetPinnableReference";

    private static bool Speakable(Type type) =>
        !type.IsByRef && !type.IsPointer && !type.IsByRefLike
        && type != typeof(IntPtr) && type != typeof(UIntPtr);

    private static IEnumerable<Probe> InstanceProbes(Receiver receiver)
    {
        var element = receiver.Type.IsGenericType ? receiver.Type.GetGenericArguments().FirstOrDefault() : null;

        foreach (var property in receiver.Type.GetProperties(BindingFlags.Public | BindingFlags.Instance)
                     .Where(p => !LeftOut(p) && p.GetIndexParameters().Length == 0 && p.CanRead && Speakable(p.PropertyType))
                     .OrderBy(p => p.Name, StringComparer.Ordinal))
        {
            yield return new Probe($"{Label(receiver.Type)}.{property.Name}",
                $"var __r = {receiver.Expression}.{property.Name};");
        }

        foreach (var method in receiver.Type.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
                     .Where(m => !LeftOut(m) && !m.IsSpecialName && !m.IsGenericMethodDefinition && Speakable(m.ReturnType))
                     .OrderBy(m => m.Name, StringComparer.Ordinal).ThenBy(m => m.GetParameters().Length))
        {
            if (BuildCall(receiver.Expression, method, element) is { } call)
                yield return new Probe($"{Label(receiver.Type)}.{Signature(method)}", call);
        }
    }

    private static IEnumerable<Probe> StaticProbes(Type surface)
    {
        foreach (var property in surface.GetProperties(BindingFlags.Public | BindingFlags.Static)
                     .Where(p => !LeftOut(p) && p.CanRead && Speakable(p.PropertyType))
                     .OrderBy(p => p.Name, StringComparer.Ordinal))
        {
            yield return new Probe($"{surface.Name}.{property.Name}",
                $"var __r = {SpeakType(surface)}.{property.Name};");
        }

        foreach (var field in surface.GetFields(BindingFlags.Public | BindingFlags.Static)
                     .Where(f => !LeftOut(f) && Speakable(f.FieldType))
                     .OrderBy(f => f.Name, StringComparer.Ordinal))
        {
            yield return new Probe($"{surface.Name}.{field.Name}",
                $"var __r = {SpeakType(surface)}.{field.Name};");
        }

        // One probe per name AND ARITY, from the first overload of that arity the generator can
        // SPEAK. By name alone only the shortest overload was ever probed: `char.IsLetter(s, i)` and
        // its siblings handed the regex the whole string and answered false on the web, while the
        // audit graded `char.IsLetter(c)` native. And a group whose first overload takes what no
        // probe can write (an IFormatProvider) took its speakable siblings down with it —
        // `Convert.ToInt32(string, fromBase)` sat behind `(object, IFormatProvider)`.
        foreach (var overloads in surface.GetMethods(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly)
                     .Where(m => !LeftOut(m) && !m.IsSpecialName && !m.IsGenericMethodDefinition
                         && Speakable(m.ReturnType) && m.ReturnType != typeof(void))
                     .OrderBy(m => m.Name, StringComparer.Ordinal).ThenBy(m => m.GetParameters().Length)
                     .GroupBy(m => (m.Name, m.GetParameters().Length)))
        {
            var probe = overloads
                .Select(m => BuildCall(SpeakType(surface), m, null) is { } call
                    ? new Probe($"{surface.Name}.{Signature(m)}", call)
                    : null)
                .FirstOrDefault(p => p is not null);
            if (probe is not null) yield return probe;
        }
    }

    private static IEnumerable<Probe> LinqProbes()
    {
        // The first SPEAKABLE overload of each arity, as for the static surfaces: `Max(selector)`
        // sat behind `Max(IComparer)` and `ToDictionary(keySelector)` behind
        // `ToDictionary(IEqualityComparer)`, so neither was ever probed.
        foreach (var overloads in LinqSurface.GetMethods(BindingFlags.Public | BindingFlags.Static)
                     .Where(m => !LeftOut(m) && m.GetParameters().Length is >= 1 and <= 3)
                     .OrderBy(m => m.Name, StringComparer.Ordinal).ThenBy(m => m.GetParameters().Length)
                     .GroupBy(m => (m.Name, m.GetParameters().Length)))
        {
            var probe = overloads.Select(LinqProbe).FirstOrDefault(p => p is not null);
            if (probe is not null) yield return probe;
        }
    }

    private static Probe? LinqProbe(MethodInfo method)
    {
        var parameters = method.GetParameters().Skip(1).ToArray();
        var args = parameters.Select(p => ArgumentFor(p.ParameterType, typeof(int))).ToArray();
        if (args.Any(a => a is null)) return null;

        var receiverIsInts = method.GetParameters()[0].ParameterType.Name.Contains("IEnumerable");
        if (!receiverIsInts) return null;

        return new Probe($"Enumerable.{method.Name}/{parameters.Length}",
            $"var __r = recvList.{method.Name}({string.Join(", ", args)});");
    }

    private static string? BuildCall(string receiver, MethodInfo method, Type? element)
    {
        var args = method.GetParameters()
            .Select(p => p.IsOptional && ArgumentFor(p.ParameterType, element) is null
                ? "SKIP_OPTIONAL"
                : ArgumentFor(p.ParameterType, element))
            .ToList();
        while (args.Count > 0 && args[^1] == "SKIP_OPTIONAL") args.RemoveAt(args.Count - 1);
        if (args.Any(a => a is null or "SKIP_OPTIONAL")) return null;

        var call = $"{receiver}.{method.Name}({string.Join(", ", args)})";
        return method.ReturnType == typeof(void) ? call + ";" : $"var __r = {call};";
    }

    private static string Label(Type type) => type switch
    {
        _ when type == typeof(int?) => "Nullable<int>",
        _ when type == typeof(int[]) => "int[]",
        _ when type.IsGenericType =>
            $"{type.Name[..type.Name.IndexOf('`')]}<{string.Join(",", type.GetGenericArguments().Select(a => a.Name))}>",
        _ => type.Name,
    };

    private static string SpeakType(Type type) => type switch
    {
        _ when type == typeof(string) => "string",
        _ when type == typeof(int) => "int",
        _ when type == typeof(double) => "double",
        _ when type == typeof(bool) => "bool",
        _ when type == typeof(char) => "char",
        _ when type == typeof(long) => "long",
        _ => type.Name,
    };

    private static string Signature(MethodInfo method) =>
        $"{method.Name}({string.Join(",", method.GetParameters().Select(p => Label(Simplify(p.ParameterType))))})";

    private static Type Simplify(Type type) => Nullable.GetUnderlyingType(type) ?? type;

    // ---- The audit ------------------------------------------------------------------------------

    private const int ChunkSize = 40;

    [SkippableFact]
    public void TheBclSurfaceVerdicts_MatchTheCommittedBaseline()
    {
        Skip.IfNot(JsExecutor.IsAvailable, "No JS engine available.");

        var probes = InstanceReceivers.SelectMany(InstanceProbes)
            .Concat(StaticSurfaces.SelectMany(StaticProbes))
            .Concat(LinqProbes())
            .GroupBy(p => p.Id).Select(g => g.First())
            .OrderBy(p => p.Id, StringComparer.Ordinal)
            .ToArray();

        var verdicts = new SortedDictionary<string, string>(StringComparer.Ordinal);
        var named = new Dictionary<string, IReadOnlyList<string>>(StringComparer.Ordinal);
        foreach (var chunk in probes.Chunk(ChunkSize))
            AuditChunk(chunk, verdicts, named);

        // Before the regeneration, which would otherwise record the call to nothing as the member's verdict.
        foreach (var (id, verdict) in Missing(named)) verdicts[id] = verdict;
        var missing = verdicts.Where(v => v.Value.StartsWith("missing:", StringComparison.Ordinal)).ToArray();
        Assert.True(missing.Length == 0,
            "eqc writes a call to a member the served runtime does not have, a TypeError on the page. Give the twin the "
            + "member, or leave the .NET member unclaimed so the build refuses it (EQ2004):\n  "
            + string.Join("\n  ", missing.Select(m => $"{m.Key}: {m.Value["missing:".Length..]}")));

        var report = new StringBuilder();
        report.AppendLine("# eqc BCL surface audit — the coverage DENOMINATOR, one verdict per probed member.");
        report.AppendLine("# native = a strategy mapped it to plain JS · eq = routed through a `$eq$…` helper the runtime has");
        report.AppendLine("# fenced:EQxxxx = refused with that diagnostic · invalid-probe = the probe itself doesn't compile");
        report.AppendLine($"# totals: {string.Join(" · ", verdicts.Values.GroupBy(v => v.Split(':')[0]).OrderBy(g => g.Key).Select(g => $"{g.Key}={g.Count()}"))}");
        foreach (var (id, verdict) in verdicts)
            report.AppendLine($"{verdict,-14} {id}");

        var baselinePath = NullArgumentSurface.AuditRecordPath();
        if (Environment.GetEnvironmentVariable("EQ_UPDATE_BCL_BASELINE") == "1")
        {
            File.WriteAllText(baselinePath, report.ToString());
            return;
        }

        Assert.True(File.Exists(baselinePath),
            "No committed baseline — run once with EQ_UPDATE_BCL_BASELINE=1 and commit the file.");
        var committed = File.ReadAllText(baselinePath).Replace("\r\n", "\n");
        var current = report.ToString().Replace("\r\n", "\n");
        if (committed != current)
        {
            var committedLines = committed.Split('\n').ToHashSet();
            var currentLines = current.Split('\n').ToHashSet();
            var gained = currentLines.Except(committedLines).Where(l => l.Length > 0 && !l.StartsWith('#')).ToArray();
            var lost = committedLines.Except(currentLines).Where(l => l.Length > 0 && !l.StartsWith('#')).ToArray();
            Assert.Fail("BCL surface verdicts moved — review and regenerate (EQ_UPDATE_BCL_BASELINE=1):\n"
                + "  now:      " + string.Join("\n  now:      ", gained.Take(20))
                + "\n  before:   " + string.Join("\n  before:   ", lost.Take(20)));
        }
    }

    /// <summary>The verdict of each probe whose JavaScript names a path the served runtime has nothing at.</summary>
    /// <param name="named">The paths of the runtime each probe's JavaScript names, by the probe's id.</param>
    private static IEnumerable<(string Id, string Verdict)> Missing(IReadOnlyDictionary<string, IReadOnlyList<string>> named)
    {
        var missing = RuntimePaths.Missing(named.Values.SelectMany(paths => paths));
        return named
            .Select(probe => (Id: probe.Key, Paths: string.Join(",", probe.Value.Where(missing.Contains))))
            .Where(probe => probe.Paths.Length > 0)
            .Select(probe => (probe.Id, $"missing:{probe.Paths}"));
    }

    /// <summary>
    /// The instrument against itself, since a tree with nothing missing passes whether or not it looks: a
    /// probe that names one member the runtime has and one it lacks is graded by the one it lacks, and a
    /// probe whose every path resolves is not graded here.
    /// </summary>
    [SkippableFact]
    public void AProbeThatNamesAMemberTheRuntimeLacks_IsGradedMissing()
    {
        Skip.IfNot(JsExecutor.IsAvailable, "No JS engine available.");

        Missing(new Dictionary<string, IReadOnlyList<string>>
            {
                ["DateTime.Compare(DateTime,DateTime)"] = RuntimePaths.In("$eq$time$dateTime.compare(this.a, $eq$time$dateTime.now());"),
                ["DateTime.Lacked()"] = RuntimePaths.In("$eq$time$dateTime.noTwinCarriesThis($eq$time$dateTime.now().ticks);"),
            })
            .Should().Equal(("DateTime.Lacked()", "missing:$eq$time$dateTime.noTwinCarriesThis"));
    }

    private static void AuditChunk(Probe[] chunk, SortedDictionary<string, string> verdicts,
        Dictionary<string, IReadOnlyList<string>> named)
    {
        // Receivers are FIELDS, initialized once at class level: a per-probe local declaration
        // would put every receiver's own emission (decimal → $eq$num$dec, DateTime → $eq$time$…)
        // inside every probe body and poison the per-member verdict.
        var body = new StringBuilder();
        foreach (var receiver in InstanceReceivers)
            body.AppendLine("    private " + receiver.Declaration);
        for (var i = 0; i < chunk.Length; i++)
        {
            body.AppendLine($"    public void __probe_{i}()");
            body.AppendLine("    {");
            body.AppendLine("        " + chunk[i].Statement);
            body.AppendLine("    }");
        }

        var source = "using System;\nusing System.Collections.Generic;\nusing System.Linq;\nusing System.Text;\n"
            + "using System.Text.RegularExpressions;\nusing System.Threading;\nusing eQuantic.UI.Primitives;\n\n"
            + "public sealed class Probe : StatelessComponent\n{\n"
            + "    public override VisualNode Build(ComponentContext context) => new Box();\n"
            + body
            + "}\n";

        var tree = CSharpSyntaxTree.ParseText(source, ParseDefaults.Options, path: "Probe.cs");
        var references = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
            .Split(Path.PathSeparator)
            .Where(p => p.EndsWith(".dll", StringComparison.OrdinalIgnoreCase))
            .Select(p => (MetadataReference)TestReferences.Of(p))
            .Append(TestReferences.Of(typeof(eQuantic.UI.Primitives.VisualNode).Assembly.Location));
        var compilation = CSharpCompilation.Create("Probe", [tree], references,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary,
                nullableContextOptions: NullableContextOptions.Enable));

        // A probe whose C# does not COMPILE says nothing about eqc — record it as such by line.
        var sourceLines = source.Split('\n');
        var probeOfLine = new int[sourceLines.Length + 2];
        for (int line = 0, current = -1; line < sourceLines.Length; line++)
        {
            var match = System.Text.RegularExpressions.Regex.Match(sourceLines[line], @"__probe_(\d+)\(\)");
            if (match.Success) current = int.Parse(match.Groups[1].Value);
            probeOfLine[line + 1] = current;
        }

        var invalid = new HashSet<int>();
        foreach (var diagnostic in compilation.GetDiagnostics().Where(d => d.Severity == DiagnosticSeverity.Error))
        {
            var line = diagnostic.Location.GetLineSpan().StartLinePosition.Line + 1;
            if (line >= 1 && line < probeOfLine.Length && probeOfLine[line] >= 0)
                invalid.Add(probeOfLine[line]);
        }

        var compiler = new ComponentCompiler();
        compiler.SetProjectCompilation(compilation);
        var result = compiler.CompileSource(source, "Probe.cs").Single();

        var failing = new Dictionary<int, string>();
        foreach (var error in result.Errors.Where(e => e.Code.StartsWith("EQ", StringComparison.Ordinal)))
        {
            if (error.Line >= 1 && error.Line < probeOfLine.Length && probeOfLine[error.Line] >= 0)
                failing.TryAdd(probeOfLine[error.Line], error.Code);
        }

        // The runtime's functions, detected per probe: the emitted method bodies appear in declaration order.
        var emitted = result.TypeScript;
        for (var i = 0; i < chunk.Length; i++)
        {
            string verdict;
            if (invalid.Contains(i)) verdict = "invalid-probe";
            else if (failing.TryGetValue(i, out var code)) verdict = $"fenced:{code}";
            else
            {
                // A body the module does not hold is no evidence: read as empty text, it graded native.
                var start = emitted.IndexOf($"__probe_{i}()", StringComparison.Ordinal);
                Assert.True(start >= 0, $"eqc reported nothing for {chunk[i].Id} and wrote no body for it.");
                var end = emitted.IndexOf($"__probe_{i + 1}()", StringComparison.Ordinal);
                var paths = RuntimePaths.In(end < 0 ? emitted[start..] : emitted[start..end]);
                if (paths.Count > 0) named[chunk[i].Id] = paths;
                verdict = paths.Count > 0 ? "eq" : "native";
            }

            verdicts[chunk[i].Id] = verdict;
        }
    }
}
