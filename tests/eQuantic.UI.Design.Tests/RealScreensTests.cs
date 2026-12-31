using System.Reflection;
using System.Text.Json;
using System.Text.RegularExpressions;
using eQuantic.UI.Compiler.CodeGen;
using eQuantic.UI.Design;
using FluentAssertions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace eQuantic.UI.Design.Tests;

/// <summary>
/// The design host, asked about every node of every REAL screen in the dashboard sample.
/// <para>
/// This exists because of a bug the hand-written probes could not have found. They are declarative —
/// children pass through a named argument — and the fault only appeared where a construction is a
/// call's ONLY argument, which is how imperative code adds children and therefore how most of a real
/// screen is written. A probe inherits the assumptions of whoever wrote it; a real screen does not.
/// </para>
/// <para>
/// The check is a CROSS-EXAMINATION, not a smoke test. The compiler stamps each node with a label at
/// emission time, and the host resolves the component from the span afterwards. Two independent
/// paths to the same answer: when they disagree, one of them is wrong, and neither can hide it.
/// </para>
/// </summary>
public class RealScreensTests
{
    /// <summary>
    /// The sample as the build of this project leaves it, in the configuration this project was built in: its csproj
    /// builds the sample first. The sweep used to look for a Debug build and pass where there was none, so on CI, which
    /// tests in Release, it passed having read no screen, and a screen the host could not answer for reached main (#3259).
    /// </summary>
    internal static (string Dir, string Refs, string Generated) Sample()
    {
        var here = new DirectoryInfo(AppContext.BaseDirectory);
        while (here is not null && !Directory.Exists(Path.Combine(here.FullName, "src", "eQuantic.UI.Runtime")))
            here = here.Parent;
        here.Should().NotBeNull("the tests run inside the repository");

        var configuration = typeof(RealScreensTests).Assembly.GetCustomAttribute<AssemblyConfigurationAttribute>()!.Configuration;
        var dir = Path.Combine(here!.FullName, "samples", "DefaultUIDashboard");
        var built = Path.Combine(dir, "obj", configuration, "net10.0");
        var refs = Path.Combine(built, "equantic.refs.txt");
        File.Exists(refs).Should().BeTrue($"the build of this project builds the sample, which writes {refs}");
        return (dir, refs, Path.Combine(built, "generated"));
    }

    /// <summary>The files of the sample the host compiles to nothing, each with why. A new one fails the sweep, since none of its
    /// nodes would be asked about, and so does one that compiles again and is still listed.</summary>
    private static readonly Dictionary<string, string> CompiledToNothing = new()
    {
        ["SampleRepository.cs"] = "[ServerOnly], so no module holds it",
        ["FilesScreen.cs"] = "names an icon of a pack, whose sources the host is not handed",
        ["SheetGoldens.cs"] = "names a type of a source library, whose sources the host is not handed",
    };

    /// <summary>`path|line:col|line:col`, then the label the compiler stamped beside it.</summary>
    private static readonly Regex Stamp = new(@"""([^""]+\|\d+:\d+\|\d+:\d+)"", ""([^""]+)""", RegexOptions.Compiled);

    /// <summary>A stamp's text as a value: the module writes a path as a string literal, so on Windows each of its backslashes
    /// is two, and no stamp there was the screen's until the sweep read it as the module does (#3259).</summary>
    private static string AsTheModuleHoldsIt(string written) => JsonSerializer.Deserialize<string>($"\"{written}\"")!;

    [Fact]
    public void EveryNodeOfEveryScreen_ResolvesToTheComponentThatWasStamped()
    {
        var (dir, refs, generated) = Sample();

        var session = Sessions.AnyPath();
        session.Initialize(dir, refs, generated);

        var screens = Directory.GetFiles(Path.Combine(dir, "Screens"), "*.cs");
        screens.Should().NotBeEmpty();

        var disagreements = new List<string>();
        var nothing = new List<string>();
        var unread = new List<string>();
        var checkedNodes = 0;
        var screensWithNodes = 0;

        foreach (var screen in screens)
        {
            var text = File.ReadAllText(screen);
            var compiled = session.Compile(screen, text);
            if (!compiled.Success)
            {
                nothing.Add(Path.GetFileName(screen));
                continue;
            }

            var stamps = Stamp.Matches(compiled.Js)
                .Select(m => (Origin: AsTheModuleHoldsIt(m.Groups[1].Value), Label: m.Groups[2].Value))
                .Where(s => s.Origin.StartsWith(screen, StringComparison.OrdinalIgnoreCase))
                .DistinctBy(s => s.Origin)
                .ToArray();

            if (stamps.Length > 0) screensWithNodes++;

            // The host answers for a file when ONE of its types compiles, so what it answered with is held to the whole of it:
            // every node the file constructs is among the stamps, whatever the type around it is.
            var stamped = stamps.Select(stamp => stamp.Origin).ToHashSet(StringComparer.OrdinalIgnoreCase);
            var model = session.Open(screen, text, $"{screen}|0:0|0:1")!.Model;
            unread.AddRange(model.SyntaxTree.GetRoot().DescendantNodes().OfType<ExpressionSyntax>()
                .Where(node => node is BaseObjectCreationExpressionSyntax or InvocationExpressionSyntax
                    && model.GetTypeInfo(node).Type.IsVisualNode())
                .Select(node => node.GetLocation().GetLineSpan().Span)
                .Select(span => $"{screen}|{span.Start.Line}:{span.Start.Character}|{span.End.Line}:{span.End.Character}")
                .Where(origin => !stamped.Contains(origin)));

            foreach (var (origin, label) in stamps)
            {
                checkedNodes++;
                var node = session.Inspect(screen, text, origin);
                var where = $"{Path.GetFileName(screen)} {origin.Split('|')[1]} ({label})";

                if (node is null)
                {
                    disagreements.Add($"{where}: the host resolved nothing at all");
                    continue;
                }

                // `Void` is the signature of the tie-break bug: the span matched an argument, the
                // walk up found the CALL that takes it, and a call that adds a child returns void.
                if (node.Component == "Void")
                {
                    disagreements.Add($"{where}: resolved to Void — the span matched a call, not the node");
                    continue;
                }

                // A label of the form `Method()` names a helper whose static return type really is
                // the abstract node, so only the concrete ones are compared.
                var expected = label.Split(" · ")[0];
                if (!expected.EndsWith("()", StringComparison.Ordinal) && node.Component != expected)
                {
                    disagreements.Add($"{where}: the compiler stamped {expected}, the host resolved {node.Component}");
                }
            }
        }

        nothing.Should().BeEquivalentTo(CompiledToNothing.Keys, "a screen the host cannot compile is one the sweep does not read");
        unread.Should().BeEmpty("a node of a module that was not built is one the sweep does not ask about, as {0} here, the first at\n{1}",
            unread.Count, string.Join("\n", unread.Take(25)));
        checkedNodes.Should().BeGreaterThan(200,
            "the sweep is only worth having if it covers the real screens, not a handful of nodes");
        screensWithNodes.Should().BeGreaterThan(4);

        disagreements.Should().BeEmpty(
            "the compiler's label and the host's resolution are two independent answers to the same "
            + "question, and they have to agree:\n" + string.Join("\n", disagreements.Take(25)));
    }
}
