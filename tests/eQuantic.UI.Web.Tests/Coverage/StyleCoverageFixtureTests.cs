using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using eQuantic.UI.Compiler.CodeGen;
using eQuantic.UI.Primitives;
using eQuantic.UI.Server.Json;
using eQuantic.UI.Tests;
using FluentAssertions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace eQuantic.UI.Web.Tests.Coverage;

/// <summary>
/// The web's twin draws every style probe as the server does (#2527). Hydration adopts the server's markup by its
/// classes, so the two producers must agree member by member, not only both draw something.
/// <para>
/// For each probe of <see cref="StyleCoverageTests"/>, the fixture holds the member it changes, the value the probe
/// gives it in the form the browser receives it (what <see cref="EqJson"/> writes, with the hydration spec eqc writes
/// for its type), and the server's lowered tree of what the member changes: the staged box at rest, whose classes
/// carry every state's rule too, or the staged node; and the box it is asked of, where the suite asks it of another
/// than the stage's. <c>style-coverage.spec.ts</c> builds the stage from the twin's own
/// types, lays each value over it by its member, lowers it and compares. A probe present on one side only fails the
/// guard on the other. Written with <c>EQ_UPDATE_STYLE_COVERAGE=1</c>.
/// </para>
/// </summary>
public class StyleCoverageFixtureTests
{
    private static readonly IAppTheme Theme = PhotonTheme.Instance;

    [Fact]
    public void EveryProbe_IsPinnedForTheTwin()
    {
        var vocabulary = Vocabulary();
        var exported = File.ReadAllText(Path.Combine(RuntimeShared(), "runtime-exports.ts"));
        var specs = new SortedDictionary<string, string>(StringComparer.Ordinal);
        var refusals = new List<string>();

        string SpecOf(string key, ITypeSymbol type, string path)
        {
            if (specs.TryGetValue(key, out var known)) return key;
            var runtime = new HashSet<string>(StringComparer.Ordinal);
            var inSource = new HashSet<string>(StringComparer.Ordinal);
            var spec = HydrationSpec.Of(type, inSource, runtime) ?? "null";
            foreach (var name in runtime.Concat(inSource).Where(name => !Regex.IsMatch(exported, $@"\b{Regex.Escape(name)}\b")))
                refusals.Add($"{path}: the browser holds no twin of {name}, so a value of its type has no form there");
            specs[key] = spec;
            return key;
        }

        var baseline = StyleCoverageBaseline.Read(Path.Combine(Path.GetDirectoryName(RuntimeShared())!, "..", "..", "..",
            "tests", "eQuantic.UI.Web.Tests", "Coverage", "style-coverage.web.baseline.txt"));
        var stage = StyleStage.Default;
        var box = vocabulary.GetTypeByMetadataName(typeof(BoxStyle).FullName!)!;
        var stageJson = new JsonObject
        {
            ["box"] = new JsonObject { ["spec"] = SpecOf("BoxStyle", box, "BoxStyle"), ["value"] = Wire(stage.Box, typeof(BoxStyle), "BoxStyle", refusals) },
        };
        var nodes = new JsonObject();
        foreach (var root in StyleSurface.Instance.Nodes.Where(stage.Stages))
        {
            var recipe = stage.Recipe(root);
            var constructor = Constructor(vocabulary, root);
            var arguments = new JsonArray();
            for (var i = 0; i < recipe.Parameters.Count; i++)
                arguments.Add(new JsonObject
                {
                    ["spec"] = SpecOf($"{root.Name}#{i}", constructor.Parameters[i].Type, root.Name),
                    ["value"] = Wire(recipe.Arguments[i], recipe.Parameters[i].ParameterType, root.Name, refusals),
                });
            nodes[root.Name] = arguments;
        }
        stageJson["nodes"] = nodes;

        var probes = new SortedDictionary<string, JsonObject>(StringComparer.Ordinal);
        foreach (var (path, reference, sample) in StyleCoverageSuite.Probes())
        {
            var probe = reference.With(path, sample);
            var first = path.Steps[0];
            var entry = new JsonObject { ["root"] = path.Root.Name };
            var value = probe.Get(path with { Steps = [first with { Each = false, Kind = null }], Value = null });
            if (path.Root == typeof(BoxStyle))
            {
                var member = typeof(BoxStyle).GetProperty(first.Member)!;
                entry["member"] = Camel(first.Member);
                entry["spec"] = SpecOf($"BoxStyle.{Camel(first.Member)}", ((IPropertySymbol)box.GetMembers(first.Member).Single()).Type, path.Name);
                entry["value"] = Wire(value, member.PropertyType, path.Name, refusals);
                // A probe asked of another box than the suite's (a state's size needs one that states both its sides,
                // #2569) carries that box, which the twin lays the value over.
                object elsewhere = reference.Box;
                member.SetValue(elsewhere, member.GetValue(stage.Box));
                if (!elsewhere.Equals(stage.Box))
                    entry["box"] = Wire(reference.Box, typeof(BoxStyle), path.Name, refusals);
            }
            else
            {
                var index = stage.Recipe(path.Root).Parameters.ToList().FindIndex(parameter => parameter.Name == first.Member);
                index.Should().BeGreaterThanOrEqualTo(0, $"{path.Name}: a staged node's member is a parameter of its constructor");
                entry["member"] = first.Member;
                entry["index"] = index;
                entry["spec"] = $"{path.Root.Name}#{index}";
                entry["value"] = Wire(value, stage.Recipe(path.Root).Parameters[index].ParameterType, path.Name, refusals);
            }
            // A value the wire carries short (a kind written as its abstract record) has no form in the browser: a defect of
            // the web, which its baseline lists with the issue that closes it, and which the twin's spec holds as diverging.
            if (StyleCoverageTests.TwinLosses(path) is { Count: > 0 } lost)
            {
                entry["lost"] = string.Join("; ", lost);
                if (!baseline.Entries.Any(line => StyleCoverageBaseline.KindOf(line.Value) == "fence"
                                                  && StyleCoverageBaseline.Covers(line.Key, path.Name)))
                    refusals.Add($"{path.Name}: the browser receives no whole form of it ({entry["lost"]}); "
                                 + "write its fence in style-coverage.web.baseline.txt with the issue that closes it");
            }
            entry["tree"] = Canonical(WebRealizer.Lower(probe.Subject(path.Root, StageMedium.Screen), Theme, TypeScale.None, new StyleSink()).Render());
            probes[path.Name] = entry;
        }

        refusals.Should().BeEmpty("every sample the suite asks the web about crosses to the browser, where its twin lowers it");
        probes.Should().HaveCountGreaterThan(100, "the probes are the suite's");

        var text = new StringBuilder("{\n\"stage\": ").Append(Compact(stageJson)).Append(",\n\"specs\": {\n")
            .AppendJoin(",\n", specs.Select(pair => $"{JsonSerializer.Serialize(pair.Key)}: {JsonSerializer.Serialize(pair.Value)}"))
            .Append("\n},\n\"probes\": {\n")
            .AppendJoin(",\n", probes.Select(pair => $"{JsonSerializer.Serialize(pair.Key)}: {Compact(pair.Value)}"))
            .Append("\n}\n}\n").ToString();
        var fixture = Path.Combine(RuntimeShared(), "style-coverage.fixture.json");
        if (Environment.GetEnvironmentVariable("EQ_UPDATE_STYLE_COVERAGE") == "1")
        {
            File.WriteAllText(fixture, text);
            return;
        }

        File.ReadAllText(fixture).Replace("\r\n", "\n").Should().Be(text,
            "the twin replays exactly the probes the server draws; regenerate with EQ_UPDATE_STYLE_COVERAGE=1 and read the diff");
    }

    /// <summary>A value as the wire carries it to the browser: what <see cref="EqJson"/> writes for its declared type.</summary>
    private static JsonNode? Wire(object? value, Type declared, string path, List<string> refusals)
    {
        try
        {
            return JsonSerializer.SerializeToNode(value, declared, EqJson.Options);
        }
        catch (Exception refused) when (refused is NotSupportedException or JsonException or InvalidOperationException)
        {
            refusals.Add($"{path}: a {declared.Name} does not cross the wire ({refused.Message})");
            return null;
        }
    }

    /// <summary>A lowered node as the twin's spec reads it: attributes and event names sorted, the class list as a sorted
    /// set, the server's note to hydration that it could not measure left out.</summary>
    private static JsonObject Canonical(HtmlNode node)
    {
        var attributes = new JsonObject();
        foreach (var (name, value) in node.Attributes.OrderBy(pair => pair.Key, StringComparer.Ordinal))
            if (value is not null && name != "data-" + WebLoweringVisitor.UnmeasuredMark)
                attributes[name] = name == "class"
                    ? string.Join(' ', value.Split(' ', StringSplitOptions.RemoveEmptyEntries).Order(StringComparer.Ordinal))
                    : value;
        var result = new JsonObject { ["tag"] = node.Tag };
        if (node.Key is not null) result["key"] = node.Key;
        if (node.TextContent is not null) result["text"] = node.TextContent;
        result["attrs"] = attributes;
        result["events"] = new JsonArray(node.Events.Keys.Order(StringComparer.Ordinal).Select(name => (JsonNode)name!).ToArray());
        result["children"] = new JsonArray(node.Children.Select(child => (JsonNode)Canonical(child)).ToArray());
        return result;
    }

    private static string Compact(JsonNode node) => node.ToJsonString();

    private static string Camel(string name) => char.ToLowerInvariant(name[0]) + name[1..];

    private static IMethodSymbol Constructor(Compilation vocabulary, Type node) =>
        vocabulary.GetTypeByMetadataName(node.FullName!)!.InstanceConstructors
            .Where(constructor => constructor.DeclaredAccessibility == Accessibility.Public)
            .MaxBy(constructor => constructor.Parameters.Length)!;

    /// <summary>The vocabulary as eqc reads it: a compilation that references its assembly.</summary>
    private static Compilation Vocabulary()
    {
        var platform = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
            .Split(Path.PathSeparator)
            .Where(path => path.EndsWith(".dll", StringComparison.OrdinalIgnoreCase)
                           && !Path.GetFileName(path).StartsWith("eQuantic.", StringComparison.OrdinalIgnoreCase))
            .Select(path => (MetadataReference)TestReferences.Of(path));
        return CSharpCompilation.Create("style-coverage", [], platform.Append(TestReferences.Of(typeof(BoxStyle).Assembly)),
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
    }

    private static string RuntimeShared([CallerFilePath] string source = "") =>
        Path.GetFullPath(Path.Combine(Path.GetDirectoryName(source)!, "..", "..", "..", "src", "eQuantic.UI.Runtime", "src", "shared"));
}
