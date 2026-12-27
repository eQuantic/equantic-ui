using System.Text.Json;
using FluentAssertions;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// The build's half of <c>scripts/public-api.sh update</c> (#2615). The script names the projects it reads in
/// <c>EqReadApiOf</c>, and <c>Directory.Build.targets</c> has each of them compiled again and says RS0016 and RS0017
/// there as warnings. Without it an up-to-date project compiles nothing, no analyzer runs, and the script reports that
/// everything is declared. <c>scripts/check-release-folds.sh</c> holds the script against a stub of the build, so what
/// MSBuild itself answers is held here.
/// </summary>
public class PublicApiUpdateReadsAgainTests
{
    private static (string[] Again, string[] Warnings) Evaluate(string project, string? named)
    {
        var root = SdkProbe.RepoRoot();
        string[] arguments =
        [
            "msbuild", Path.Combine(root, "src", project, $"{project}.csproj"), "-nologo",
            "-getItem:CustomAdditionalCompileInputs", "-getProperty:WarningsNotAsErrors",
            .. named is null ? Array.Empty<string>() : [$"-p:EqReadApiOf={named}"],
        ];
        var (exitCode, output, error) = ChildProcess.Dotnet(arguments, TimeSpan.FromMinutes(3), root);
        exitCode.Should().Be(0, "MSBuild evaluates the project: {0}{1}", output, error);

        using var answer = JsonDocument.Parse(output);
        var again = answer.RootElement.GetProperty("Items").TryGetProperty("CustomAdditionalCompileInputs", out var items)
            ? items.EnumerateArray().Select(item => item.GetProperty("FullPath").GetString()!).ToArray()
            : [];
        var warnings = answer.RootElement.GetProperty("Properties").GetProperty("WarningsNotAsErrors").GetString()!
            .Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        return (again, warnings);
    }

    [Fact]
    public void AProjectTheScriptNames_IsCompiledAgain_AndGoesOnPastWhatIsUndeclared()
    {
        var (again, warnings) = Evaluate("eQuantic.UI.Primitives", "|eQuantic.UI.Charts|eQuantic.UI.Primitives|");

        again.Should().ContainSingle("a missing input is what makes MSBuild compile a project that is up to date")
            .Which.Should().Match(path => !File.Exists(path), "an input that exists would leave the project up to date");
        warnings.Should().Contain(["RS0016", "RS0017"], "as errors, no project that references this one would be read");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("|eQuantic.UI.Primitives.Other|eQuantic.UI.Charts|")]
    public void EveryOtherBuild_StillFailsOnWhatIsUndeclared(string? named)
    {
        var (again, warnings) = Evaluate("eQuantic.UI.Primitives", named);

        again.Should().BeEmpty();
        warnings.Should().NotContain("RS0016").And.NotContain("RS0017");
    }
}
