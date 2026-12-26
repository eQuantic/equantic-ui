using eQuantic.UI.Primitives;
using FluentAssertions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// The person's settings as one record (#499): a shell that leaves one out does not compile, and a type
/// scale that is not above 0 is refused, naming the member.
/// </summary>
public class SystemSettingsTests
{
    private static readonly string[] Members = ["Mode", "Contrast", "ReducedMotion", "TypeScale"];

    private static readonly Dictionary<string, string> Stated = new()
    {
        ["Mode"] = "Mode = ThemeMode.Light",
        ["Contrast"] = "Contrast = ContrastLevel.Standard",
        ["ReducedMotion"] = "ReducedMotion = false",
        ["TypeScale"] = "TypeScale = TypeScale.None",
    };

    /// <summary>The errors of a shell's code that builds the record stating <paramref name="stated"/>,
    /// compiled against the real assembly, as a shell's would be.</summary>
    private static List<Diagnostic> Errors(IEnumerable<string> stated)
    {
        var source = $$"""
            using eQuantic.UI.Primitives;
            public static class Shell
            {
                public static SystemSettings Read() => new SystemSettings { {{string.Join(", ", stated.Select(member => Stated[member]))}} };
            }
            """;
        var references = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
            .Split(Path.PathSeparator)
            .Append(typeof(SystemSettings).Assembly.Location)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Select(path => TestReferences.Of(path));
        var compilation = CSharpCompilation.Create("Shell", [CSharpSyntaxTree.ParseText(source)], references,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
        return compilation.GetDiagnostics().Where(d => d.Severity == DiagnosticSeverity.Error).ToList();
    }

    [Fact]
    public void ARecordThatStatesAllFour_Compiles()
    {
        Errors(Members).Should().BeEmpty("the four members are all a shell states");
    }

    [Theory]
    [InlineData("Mode")]
    [InlineData("Contrast")]
    [InlineData("ReducedMotion")]
    [InlineData("TypeScale")]
    public void ARecordThatLeavesOneOut_DoesNotCompile_NamingIt(string left)
    {
        var errors = Errors(Members.Where(member => member != left));

        errors.Should().ContainSingle().Which.Id.Should().Be("CS9035",
            "a required member a shell does not state is a build error, where a comment asked each shell to remember");
        errors[0].GetMessage().Should().Contain($"SystemSettings.{left}");
    }

    [Theory]
    [InlineData(0f)]
    [InlineData(-1f)]
    [InlineData(float.NaN)]
    [InlineData(float.PositiveInfinity)]
    public void ATypeScaleThatIsNotAFiniteNumberAboveZero_IsRefused_NamingTheFactor(float scale)
    {
        var build = () => new SystemSettings
        {
            Mode = ThemeMode.Light, Contrast = ContrastLevel.Standard, ReducedMotion = false, TypeScale = TypeScale.Proportional(scale),
        };

        build.Should().Throw<ArgumentOutOfRangeException>().Which.ParamName.Should().Be("factor");
    }

    [Fact]
    public void TwoRecordsThatStateTheSame_AreEqual_AndOneMemberApart_AreNot()
    {
        var light = new SystemSettings { Mode = ThemeMode.Light, Contrast = ContrastLevel.Standard, ReducedMotion = false, TypeScale = TypeScale.Proportional(1.3f) };

        (light with { }).Should().Be(light, "a host asks for nothing when it is handed what it holds");
        (light with { ReducedMotion = true }).Should().NotBe(light);
        (light with { TypeScale = TypeScale.None }).Should().NotBe(light);
    }
}
