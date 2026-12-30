using eQuantic.UI.Conformance.Tests.Infrastructure;
using eQuantic.UI.Tests;
using Xunit;

namespace eQuantic.UI.Conformance.Tests;

/// <summary>
/// What C# and .NET call without a name answers in the browser as it does in .NET, over the types whose member a
/// <c>[ServerOnly]</c> would keep out: the same cases <c>AServerOnlyMemberNobodyNamesTests</c> refuses with the mark on (#3278). A
/// case the browser answers otherwise says why in <see cref="MembersNobodyNames"/>, and is an issue of its own.
/// </summary>
public class MembersNobodyNamesConformanceTests
{
    public static TheoryData<int> Families => [.. Enumerable.Range(0, Asked.Length)];

    private static readonly MembersNobodyNames.Family[] Asked =
        [.. MembersNobodyNames.All.Where(family => family.Cases.Any(one => one.Unanswered is null)), MembersNobodyNames.Beside];

    [SkippableTheory]
    [MemberData(nameof(Families))]
    public void EachAnswersAsDotNetDoes(int family)
    {
        var asked = Asked[family];

        ModuleGraph.AssertSameAsDotNet($"{MembersNobodyNames.Usings}\n{asked.Free}", typeAnnotations: true,
            [.. asked.Cases.Where(one => one.Unanswered is null).Select(one => (one.Name, one.Statements))]);
    }
}
