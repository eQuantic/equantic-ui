using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using FluentAssertions;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// The process has one UI dispatcher, and a host a test mounts leaves it armed. A session of the code editor hands a
/// provider's answer over on it, so a test that gives an editor a provider beside such a test reads the editor before the
/// answer reached it: one put a pull request that had nothing to do with it out of the merge queue (#3143).
/// </summary>
public sealed partial class AnswersReachTheirTestTests
{
    [Fact]
    public void AClassThatNeedsTheProcessDispatcher_RunsWithNoOtherBesideIt()
    {
        var types = typeof(AnswersReachTheirTestTests).Assembly.GetTypes().Where(type => !type.IsNested).ToList();
        // A provider the suite shares is named by the tests that use it, and not by its contract.
        var shared = types.Where(type => type.GetInterfaces().Any(contract => Contract().IsMatch(contract.Name))).Select(type => type.Name).ToHashSet();
        var needing = Directory.EnumerateFiles(Here(), "*.cs").Where(file => Path.GetFileNameWithoutExtension(file) != nameof(AnswersReachTheirTestTests))
            .Select(File.ReadAllText)
            .Where(source => Contract().IsMatch(source) || Sets().IsMatch(source) || Words().Matches(source).Any(word => shared.Contains(word.Value)))
            .SelectMany(source => Classes().Matches(source).Select(name => name.Groups[1].Value)).ToHashSet();

        var tests = types.Where(type => needing.Contains(type.Name) && type.GetMethods().Any(method => method.IsDefined(typeof(FactAttribute), true))).ToList();
        tests.Should().HaveCountGreaterThan(20, "a guard that reads no test passes over anything");

        // Joined, so the failure names every one of them: an empty list's names its first alone.
        string.Join(", ", tests.Where(type => !type.GetCustomAttributesData().Any(attribute => attribute.AttributeType == typeof(CollectionAttribute)
                && attribute.ConstructorArguments is [{ Value: ProcessDispatcherCollection.Name }])).Select(type => type.Name).Order())
            .Should().BeEmpty("[Collection(ProcessDispatcherCollection.Name)] keeps every other test away while each of them runs");
    }

    [GeneratedRegex(@"\bICode\w+Provider\b")]
    private static partial Regex Contract();

    [GeneratedRegex(@"\bUiDispatcher\.Current\s*=[^=]")]
    private static partial Regex Sets();

    [GeneratedRegex(@"\w+")]
    private static partial Regex Words();

    [GeneratedRegex(@"\bclass (\w+)")]
    private static partial Regex Classes();

    private static string Here([CallerFilePath] string path = "") => Path.GetDirectoryName(path)!;
}
