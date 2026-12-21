using System.Reflection;
using System.Text;
using System.Text.Json;
using eQuantic.UI.Compiler;
using eQuantic.UI.Compiler.Services;
using eQuantic.UI.Conformance.Tests.Infrastructure;
using eQuantic.UI.Primitives;
using eQuantic.UI.Web;
using FluentAssertions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Xunit;

namespace eQuantic.UI.Conformance.Tests;

/// <summary>
/// Every public instance member of <see cref="ColorToken"/> answers in the browser as it answers on .NET (#2464,
/// <c>design.md</c> decision 11). The members are read off the type by reflection and a reader is written for each,
/// from its signature, so a member added later is asked without anyone remembering to. Each is read on a token that
/// steps up at <see cref="ContrastLevel.More"/>, on one that steps up in one mode only, on one that does not, and on
/// the shapes the middle level makes (#2480): both pairs, a Medium pair alone, a step at More alone, and a More pair
/// that is back at Standard:
/// built in the browser by the code eqc writes, and revived from the theme's JSON the server writes, which is where
/// the twin met it first (<c>token.MoreLight</c> read <c>undefined</c> there, and <c>DiffersAtMore</c> and
/// <c>Resolve</c> answered nothing at all).
/// </summary>
public class ColorTokenMembersConformanceTests
{
    /// <summary>The tokens each member is read on, as C# writes them, and the name the reader calls each by. A token
    /// that states only a Medium pair is the one the wire does not carry whole: it is written as its More pair, the fewest
    /// legs that say what it paints (design.md decision 5), so a token revived from the theme's JSON paints the same
    /// legs and states one pair fewer, and a <c>WithMore</c> asked of it moves the Medium leg too. That is decision 3's
    /// stated corner, so the revived reading of it is its six legs, where the browser-built one reads every member.</summary>
    private static readonly (string Name, string Expression)[] Tokens =
    [
        ("Steps", "new ColorToken(Color.FromRgb(0x1B, 0x5E, 0x4B), Color.FromRgb(0x9C, 0xCB, 0xAB)).WithMore(Color.FromRgb(0x0B, 0x3A, 0x2E), Color.FromRgb(0xC8, 0xF0, 0xD4))"),
        ("StepsInTheLightOnly", "new ColorToken(Color.FromRgba(0x20, 0x40, 0x60, 0xC0), Color.FromRgb(0xE0, 0xE0, 0xE0)).WithMore(Color.FromRgb(0x00, 0x10, 0x20), Color.FromRgb(0xE0, 0xE0, 0xE0))"),
        ("Flat", "new ColorToken(Color.FromRgb(0xFF, 0xFF, 0xFF), Color.FromRgb(0x1C, 0x17, 0x15))"),
        ("StepsTwice", "new ColorToken(Color.FromRgb(0x1B, 0x5E, 0x4B), Color.FromRgb(0x9C, 0xCB, 0xAB)).WithMedium(Color.FromRgb(0x14, 0x4C, 0x3C), Color.FromRgb(0xB4, 0xDC, 0xC0)).WithMore(Color.FromRgb(0x0B, 0x3A, 0x2E), Color.FromRgb(0xC8, 0xF0, 0xD4))"),
        ("MediumOnly", "new ColorToken(Color.FromRgb(0x5F, 0x6B, 0x7A), Color.FromRgb(0xAC, 0xB7, 0xC5)).WithMedium(Color.FromRgb(0x47, 0x52, 0x61), Color.FromRgb(0xC5, 0xD1, 0xDF))"),
        ("StepsAtMoreAlone", "new ColorToken(Color.FromRgb(0x5F, 0x6B, 0x7A), Color.FromRgb(0xAC, 0xB7, 0xC5)).WithMedium(Color.FromRgb(0x5F, 0x6B, 0x7A), Color.FromRgb(0xAC, 0xB7, 0xC5)).WithMore(Color.FromRgb(0x2A, 0x30, 0x38), Color.FromRgb(0xE8, 0xEE, 0xF4))"),
        ("MoreBackAtStandard", "new ColorToken(Color.FromRgb(0x5F, 0x6B, 0x7A), Color.FromRgb(0xAC, 0xB7, 0xC5)).WithMedium(Color.FromRgb(0x47, 0x52, 0x61), Color.FromRgb(0xC5, 0xD1, 0xDF)).WithMore(Color.FromRgb(0x5F, 0x6B, 0x7A), Color.FromRgb(0xAC, 0xB7, 0xC5))"),
    ];

    /// <summary>The token the wire carries as the legs it paints, not as the pairs it states.</summary>
    private const string CarriedAsItsLegs = "MediumOnly";

    /// <summary>The members read: every public instance property and method <see cref="ColorToken"/> declares.</summary>
    private static IEnumerable<MemberInfo> Members()
    {
        const BindingFlags flags = BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly;
        var type = typeof(ColorToken);
        return type.GetProperties(flags).Cast<MemberInfo>()
            .Concat(type.GetMethods(flags).Where(method => !method.IsSpecialName));
    }

    [SkippableTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void ATokenBuiltInTheBrowser_AnswersEveryMemberAsDotNetDoes(bool typeAnnotations)
    {
        Skip.IfNot(JsExecutor.IsAvailable, "No JS engine available.");
        ModuleGraph.AssertSameAsDotNet(Source(), typeAnnotations,
            [.. Tokens.Select(token => ($"a token built in the browser, {token.Name}", $"return TokenReader.Read(Samples.{token.Name}());"))]);
    }

    [Fact]
    public void ATokenRevivedFromTheThemesJson_AnswersEveryMemberAsDotNetDoes()
    {
        JsExecutor.RequireBun().Should().NotBeNullOrEmpty();
        var source = Source();
        var held = DotNet(source);
        var theme = PhotonTheme.Instance.With(values: [held]);
        var json = ThemeBridge.SerializeJson(theme, record => JsonSerializer.Serialize(record, record.GetType(), Server.Json.EqJson.Options));
        json.Should().Contain("\"Held\":", "the theme carries the record whose tokens the browser revives");
        var expected = (string)held.GetType().Assembly.GetType("Wire")!.GetMethod("Read")!.Invoke(null, [theme])!;

        var actual = InTheBrowser(source, json);

        var lines = expected.Split('\n');
        lines.Length.Should().BeGreaterThan((Tokens.Length - 1) * Members().Count(), "every member is read on every token the wire carries whole");
        var diverging = lines.Zip(actual.Split('\n'))
            .Where(pair => pair.First != pair.Second)
            .Select(pair => $".NET {pair.First}\n  browser {pair.Second}")
            .ToList();
        actual.Split('\n').Should().HaveCount(lines.Length);
        string.Join("\n", diverging).Should().BeEmpty("a token the theme's JSON carried answers every member as .NET does");
    }

    /// <summary>
    /// The C# both sides run: the tokens, a record that holds one of each, and a reader that reads every member of
    /// <see cref="ColorToken"/> on a token, one line a member and its arguments.
    /// </summary>
    private static string Source()
    {
        var reads = new StringBuilder();
        foreach (var member in Members()) Read(member, reads);
        var tokens = string.Concat(Tokens.Select(token => $"    public static ColorToken {token.Name}() => {token.Expression};\n"));
        var held = string.Join(", ", Tokens.Select(token => $"ColorToken {token.Name}"));
        var made = string.Join(", ", Tokens.Select(token => $"Samples.{token.Name}()"));
        var wire = string.Join(" + \"\\n\" + ", Tokens.Select(token => token.Name == CarriedAsItsLegs
            ? $"\"{token.Name}\\n\" + TokenReader.Legs(held.{token.Name})"
            : $"\"{token.Name}\\n\" + TokenReader.Read(held.{token.Name})"));
        return $$"""
            using System.Collections.Generic;
            using eQuantic.UI.Primitives;

            public static class Samples
            {
            {{tokens}}
                public static ColorToken Other() => new ColorToken(Color.FromRgb(0x50, 0x60, 0x70), Color.FromRgb(0x05, 0x06, 0x07)).WithMore(Color.FromRgb(0x00, 0x00, 0x00), Color.FromRgb(0xFF, 0xFF, 0xFF));
            }

            public sealed record Held({{held}})
            {
                public static Held Make() => new({{made}});
            }

            public static class Wire
            {
                public static string Read(IAppTheme theme)
                {
                    var held = theme.Value<Held>();
                    return {{wire}};
                }
            }

            public static class TokenReader
            {
                private static string C(Color c) => c.R + "," + c.G + "," + c.B + "," + c.A;

                private static string T(ColorToken t) => C(t.Light) + " " + C(t.Dark) + " " + C(t.MoreLight) + " " + C(t.MoreDark) + " " + C(t.MediumLight) + " " + C(t.MediumDark) + " " + (t.DiffersAtMore ? "steps" : "flat") + " " + (t.DiffersAtMedium ? "middle" : "same");

                private static string B(bool value) => value ? "true" : "false";

                /// <summary>An answer, or that the member threw: one member's failure names that member alone.</summary>
                private static string Try(System.Func<string> read)
                {
                    try { return read(); }
                    catch (System.Exception) { return "threw"; }
                }

                /// <summary>A token equal to <paramref name="t"/>, built anew from what it answers.</summary>
                private static ColorToken Copy(ColorToken t) => new ColorToken(t.Light, t.Dark).WithMore(t.MoreLight, t.MoreDark).WithMedium(t.MediumLight, t.MediumDark);

                /// <summary>A token that paints as <paramref name="t"/> does at Standard and at More, and not at Medium: an
                /// equality that reads the four older legs alone finds the two equal.</summary>
                private static ColorToken OffAtMedium(ColorToken t) => new ColorToken(t.Light, t.Dark).WithMore(t.MoreLight, t.MoreDark).WithMedium(t.MediumLight, Color.FromRgb(1, 2, 3));

                /// <summary>What a token paints: its six legs and both flags, with no member asked of it.</summary>
                public static string Legs(ColorToken token) => T(token);

                public static string Read(ColorToken token)
                {
                    var lines = new List<string>();
            {{reads}}
                    return string.Join("\n", lines);
                }
            }
            """;
    }

    /// <summary>The statements that read <paramref name="member"/> on <c>token</c>, each answer a line.</summary>
    private static void Read(MemberInfo member, StringBuilder into)
    {
        if (member is PropertyInfo property)
        {
            into.Append($"        lines.Add(\"{property.Name} \" + Try(() => {Describe(property.PropertyType, $"token.{property.Name}")}));\n");
            return;
        }
        var method = (MethodInfo)member;
        var parameters = method.GetParameters();
        if (parameters.Any(parameter => parameter.IsOut))
        {
            // Deconstruct, reached as C# reaches it: a deconstruction binds it, and every part is read after it. Called
            // by its name with out arguments, eqc wrote `token.deconstruct()` and dropped them (reported, not fixed here).
            var parts = parameters.Select((parameter, i) => $"part{i}").ToList();
            var described = string.Join(" + \" \" + ", parameters.Select((parameter, i) =>
                Describe(parameter.ParameterType.GetElementType()!, parts[i])));
            into.Append($"        lines.Add(\"{method.Name} \" + Try(() => {{ var ({string.Join(", ", parts)}) = token; return {described}; }}));\n");
            return;
        }
        // GetHashCode's number is the process's own: .NET's contract is that equal values hash alike, which is what is read.
        if (method.GetBaseDefinition().DeclaringType == typeof(object) && method.ReturnType == typeof(int))
        {
            into.Append($"        lines.Add(\"{method.Name} \" + Try(() => B(token.{method.Name}() == Copy(token).{method.Name}())));\n");
            return;
        }
        foreach (var arguments in Arguments(parameters))
            into.Append($"        lines.Add(\"{method.Name}({string.Join(", ", arguments.Select(argument => argument.Label))}) \" + "
                + $"Try(() => {Describe(method.ReturnType, $"token.{method.Name}({string.Join(", ", arguments.Select(argument => argument.Expression))})")}));\n");
    }

    /// <summary>Every combination of the arguments each parameter is read with.</summary>
    private static IEnumerable<(string Label, string Expression)[]> Arguments(ParameterInfo[] parameters)
    {
        IEnumerable<(string Label, string Expression)[]> combinations = [[]];
        foreach (var parameter in parameters)
        {
            var values = ArgumentsOf(parameter.ParameterType, parameter.Position);
            combinations = combinations.SelectMany(prefix => values.Select(value => (Label: value.Label, value.Expression)).Select(value => prefix.Append(value).ToArray()));
        }
        return combinations;
    }

    /// <summary>The arguments a parameter of <paramref name="type"/> is read with.</summary>
    private static (string Label, string Expression)[] ArgumentsOf(Type type, int position)
    {
        if (type.IsEnum)
            return [.. Enum.GetNames(type).Select(name => (name, $"{type.Name}.{name}"))];
        if (type == typeof(Color))
            return position == 0
                ? [("rgba(200,100,50,128)", "Color.FromRgba(200, 100, 50, 128)"), ("its light", "token.Light")]
                : [("rgba(10,220,90,255)", "Color.FromRgba(10, 220, 90, 255)"), ("its dark", "token.Dark")];
        if (type == typeof(float))
            return [("0.38", "0.38f"), ("1", "1f")];
        if (type == typeof(ColorToken))
            return [("an equal token", "Copy(token)"), ("a token off at Medium alone", "OffAtMedium(token)"), ("another token", "Samples.Other()")];
        if (type == typeof(object))
            return [("an equal token", "(object)Copy(token)"), ("a token off at Medium alone", "(object)OffAtMedium(token)"), ("another token", "(object)Samples.Other()"), ("a string", "(object)\"text\""), ("a point", "(object)new Point(1f, 2f)")];
        throw new InvalidOperationException(
            $"ColorToken has a member that takes a {type}, and this test has no argument for it: add the values it is read with.");
    }

    /// <summary>The text an answer of <paramref name="type"/> is compared as.</summary>
    private static string Describe(Type type, string expression) =>
        type == typeof(Color) ? $"C({expression})"
        : type == typeof(ColorToken) ? $"T({expression})"
        : type == typeof(bool) ? $"B({expression})"
        : type == typeof(string) ? expression
        : throw new InvalidOperationException(
            $"ColorToken has a member that answers a {type}, and this test has no reading for it: add how it is compared.");

    /// <summary>The source compiled by .NET into this process, which shares its vocabulary, and the record it declares
    /// made: the theme's value the server writes.</summary>
    private static object DotNet(string source)
    {
        var tree = CSharpSyntaxTree.ParseText(source, ParseDefaults.Options);
        var references = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
            .Split(Path.PathSeparator)
            .Where(file => file.EndsWith(".dll", StringComparison.OrdinalIgnoreCase))
            .Select(file => (MetadataReference)TestReferences.Of(file))
            .Append(TestReferences.Of(typeof(VisualNode).Assembly.Location));
        var compilation = CSharpCompilation.Create($"ColorTokenMembers{Guid.NewGuid():N}", [tree], references,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
        using var image = new MemoryStream();
        var emitted = compilation.Emit(image);
        emitted.Diagnostics.Where(d => d.Severity == DiagnosticSeverity.Error).Select(d => d.ToString())
            .Should().BeEmpty("the reader is C# that compiles");
        var assembly = Assembly.Load(image.ToArray());
        return assembly.GetType("Held")!.GetMethod("Make")!.Invoke(null, null)!;
    }

    /// <summary>What the reader the build writes answers in the embedded Bun, under the theme the JSON describes, as
    /// the boot hands a page the theme the server wrote.</summary>
    private static string InTheBrowser(string source, string themeJson)
    {
        var runtime = ConformanceRunner.RuntimeJsUrl() ?? throw new InvalidOperationException("No served runtime.js.");
        var folder = Directory.CreateTempSubdirectory("eq-color-token-").FullName;
        try
        {
            var path = Path.Combine(folder, "Probe.cs");
            File.WriteAllText(path, source);
            var compiler = new ComponentCompiler();
            compiler.SetProjectCompilation(ProjectCompilationHelper.CreateCompilationFromSources(
                [path], [typeof(VisualNode).Assembly.Location], "ColorTokenMembers"));
            // A static class that holds no state is a module for each of its methods (#2196): `Wire.Read` is `Wire$read`.
            var modules = compiler.CompileSource(source, path).ToList();
            Refusal.Of(modules).Select(refusal => refusal.ToString()).Should().BeEmpty("the build accepts every module of the reader");
            foreach (var module in modules.Where(module => module.TypeScript.Length > 0))
                File.WriteAllText(Path.Combine(folder, module.ComponentName + ".ts"),
                    module.TypeScript.Replace("\"@equantic/runtime\"", $"\"{runtime}\""));
            var program = $$"""
                import { Wire$read } from '{{new Uri(Path.Combine(folder, "Wire$read.ts")).AbsoluteUri}}';
                import { materializeTheme } from '{{runtime}}';
                console.log('=' + JSON.stringify(Wire$read(materializeTheme({{themeJson}}))));
                """;
            var output = JsExecutor.Run(program, timeoutMs: 120_000).Split('\n');
            var answer = output.FirstOrDefault(line => line.StartsWith('='))
                ?? throw new InvalidOperationException($"The reader answered nothing:\n{string.Join('\n', output)}");
            return JsonSerializer.Deserialize<string>(answer.TrimEnd('\r')[1..])!;
        }
        finally
        {
            try { Directory.Delete(folder, recursive: true); } catch { /* best effort */ }
        }
    }
}
