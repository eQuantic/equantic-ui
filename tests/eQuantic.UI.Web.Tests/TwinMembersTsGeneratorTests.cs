using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using eQuantic.UI.Web.Build;
using FluentAssertions;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// Pins the runtime's <c>twin-members.generated.ts</c> byte-for-byte to the C# generator, so a member added to a
/// vocabulary type reaches the file that names it on the twin, and the runtime's type check, which every build of the
/// runtime's proof runs, fails until the twin has it (#2202). Refresh with <c>EQ_UPDATE_TWIN_MEMBERS_TS=1</c>.
/// </summary>
public class TwinMembersTsGeneratorTests
{
    private const string Generated = "twin-members.generated";

    private static string SharedModules([CallerFilePath] string sourcePath = "") =>
        Path.GetFullPath(Path.Combine(Path.GetDirectoryName(sourcePath)!, "..", "..", "src", "eQuantic.UI.Runtime", "src", "shared"));

    /// <summary>Where the runtime declares its hand-written twins, from <c>src/shared</c>: the vocabulary beside it, the
    /// devices' own, the navigator and the components' bases.</summary>
    private static readonly string[] Folders = [".", "devices", "../router", "../core"];

    private static Dictionary<string, string> Modules() => Folders
        .SelectMany(folder => Directory.GetFiles(Path.Combine(SharedModules(), folder), "*.ts"))
        .Where(path => !path.EndsWith(".spec.ts", StringComparison.Ordinal))
        .Select(path => (Name: Path.ChangeExtension(Path.GetRelativePath(SharedModules(), Path.GetFullPath(path)), null).Replace('\\', '/'), Path: path))
        .Where(module => module.Name != Generated)
        .ToDictionary(module => module.Name, module => File.ReadAllText(module.Path));

    private static string Generate() => TwinMembersTsGenerator.Generate(Modules());

    [Fact]
    public void GeneratedModule_MatchesCommittedFile()
    {
        var generated = Generate();
        var path = Path.Combine(SharedModules(), Generated + ".ts");

        if (Environment.GetEnvironmentVariable("EQ_UPDATE_TWIN_MEMBERS_TS") == "1")
        {
            File.WriteAllText(path, generated);
            return;
        }

        File.Exists(path).Should().BeTrue(
            $"the runtime's type check reads the twins' members at {path} — run once with EQ_UPDATE_TWIN_MEMBERS_TS=1");
        File.ReadAllText(path).Should().Be(generated,
            "the members mirror the C# vocabulary and are regenerated, never edited "
            + "(EQ_UPDATE_TWIN_MEMBERS_TS=1 dotnet test eQuantic.UI.Web.Tests)");
    }

    /// <summary>
    /// The ways a member is held, each on the type it was measured on: a value that is computed, the static field a twin
    /// once declared as a method, a method, and a property whose value is a delegate; and, of a value and of a delegate,
    /// whether C# may hold null, since a twin that leaves any other undefined answers what C# never does.
    /// </summary>
    [Fact]
    public void AMember_IsNamedInTheShapeCSharpGivesIt()
    {
        var generated = Generate();

        Members(generated, "ResolvedInsets").Should().Contain("Reads<ResolvedInsets, ").And.Contain("'horizontal'");
        Members(generated, "VectorPaint").Should().MatchRegex(@"Reads<typeof VectorPaint, [^>]*'none'");
        Members(generated, "EdgeInsets").Should().MatchRegex(@"Calls<typeof EdgeInsets, [^>]*'symmetric'");
        Members(generated, "Pressable").Should().MatchRegex(@"MayHold<Pressable, [^>]*'onPressed'");
        Members(generated, "Shortcut").Should().MatchRegex(@" Holds<Shortcut, [^>]*'onPressed'");
        Members(generated, "BoxStyle").Should().MatchRegex(@" Reads<BoxStyle, [^>]*'cursor'[^>]*'width'")
            .And.MatchRegex(@"MayRead<BoxStyle, [^>]*'background'");
    }

    /// <summary>The design system's module writes a table of constants named as the class <c>Space</c> is, and comes first
    /// by name: the twin is the class, whose members a page reads off a distance.</summary>
    [Fact]
    public void AType_WhoseNameATableOfConstantsShares_IsTheClass()
    {
        var generated = Generate();

        Members(generated, "Space").Should().Contain("'isLiteral'").And.Contain("'step'");
        Regex.Match(generated, @"import type \{[^}]*\bSpace\b[^}]*\} from '([^']+)'").Groups[1].Value.Should().Be("./value-types");
    }

    [Fact]
    public void ATypeWithTwoTwins_IsRefused()
    {
        var generate = () => TwinMembersTsGenerator.Generate(new Dictionary<string, string>
        {
            ["one"] = "export class Space {",
            ["two"] = "export class Space {",
        });

        generate.Should().Throw<InvalidOperationException>().WithMessage("Space has a twin in each of one and two*");
    }

    /// <summary>The nested types of a node, which a page names through no module and only a design host sets.</summary>
    private static readonly HashSet<string> SetByADesignHost = [nameof(Primitives.VisualNode.DesignOrigin)];

    /// <summary>
    /// A type whose twin the generator does not find is a type it holds nothing of, in silence: <c>AppLifecycleRelay</c>
    /// and the components' bases sat outside the folder it read. So each one it finds no twin of is a module eqc writes,
    /// which its C# decides, or a type the runtime owes no twin, named with its reason where the exports are checked
    /// (<c>NO_TWIN_OWED</c> of <c>primitives-exports.spec.ts</c>).
    /// </summary>
    [Fact]
    public void AType_WithNoHandWrittenTwin_IsOneEqcWrites_OrIsOwedNone()
    {
        var written = Directory.GetFiles(Path.Combine(SharedModules(), "components"), "*.ts")
            .Select(path => Path.GetFileNameWithoutExtension(path).Split('$')[0]).ToHashSet(StringComparer.Ordinal);
        var exports = File.ReadAllText(Path.Combine(SharedModules(), "primitives-exports.spec.ts"));
        var list = Regex.Match(exports, @"const NO_TWIN_OWED = new Set\(\[(.*?)^\]\);", RegexOptions.Singleline | RegexOptions.Multiline);
        list.Success.Should().BeTrue("the types owed no twin are listed there");
        var owedNone = Regex.Matches(list.Groups[1].Value, @"^\s*'(\w+)',", RegexOptions.Multiline)
            .Select(name => name.Groups[1].Value).ToHashSet(StringComparer.Ordinal);
        owedNone.Should().NotBeEmpty();

        TwinMembersTsGenerator.WithoutATwin(Modules())
            .Where(name => !written.Contains(name) && !owedNone.Contains(name) && !SetByADesignHost.Contains(name))
            .Should().BeEmpty("a page that names one finds nothing in the runtime: write its twin in a folder the generator reads, "
                + "mark it [ServerOnly], or list it in NO_TWIN_OWED with the reason");
    }

    /// <summary>A member marked <c>[ServerOnly]</c> is refused where a page reads it (EQ2010), so no twin owes it.</summary>
    [Fact]
    public void AServerOnlyMember_IsNotOwed() =>
        Members(Generate(), "UploadedFile").Should().NotContain("'openReadAsync'").And.Contain("'name'");

    private static string Members(string generated, string type)
    {
        var start = generated.IndexOf($"export type {type}Members = [", StringComparison.Ordinal);
        start.Should().BePositive($"{type} has a twin");
        return generated[start..generated.IndexOf("];", start, StringComparison.Ordinal)];
    }
}
