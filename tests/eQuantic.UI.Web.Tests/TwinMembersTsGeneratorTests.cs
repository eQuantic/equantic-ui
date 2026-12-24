using System.Runtime.CompilerServices;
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

    private static string Generate() => TwinMembersTsGenerator.Generate(Directory.GetFiles(SharedModules(), "*.ts")
        .Where(path => !path.EndsWith(".spec.ts", StringComparison.Ordinal))
        .Select(path => (Name: Path.GetFileNameWithoutExtension(path), Path: path))
        .Where(module => module.Name != Generated)
        .ToDictionary(module => module.Name, module => File.ReadAllText(module.Path)));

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
    /// The three ways a member is held, each on the type it was measured on: a value that is computed, the static field a
    /// twin once declared as a method, a method, and a property whose value is a delegate.
    /// </summary>
    [Fact]
    public void AMember_IsNamedInTheShapeCSharpGivesIt()
    {
        var generated = Generate();

        Members(generated, "EdgeInsets").Should().Contain("Reads<EdgeInsets, ").And.Contain("'horizontal'");
        Members(generated, "VectorPaint").Should().MatchRegex(@"Reads<typeof VectorPaint, [^>]*'none'");
        Members(generated, "EdgeInsets").Should().MatchRegex(@"Calls<typeof EdgeInsets, [^>]*'symmetric'");
        Members(generated, "Pressable").Should().MatchRegex(@"Holds<Pressable, [^>]*'onPressed'");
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
