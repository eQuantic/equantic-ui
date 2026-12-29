using System.Globalization;
using System.Text.RegularExpressions;
using eQuantic.UI.Compiler.Tests.ReferencedProjects;
using eQuantic.UI.Tests;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Compiler.Tests;

/// <summary>
/// C# calls <c>Equals</c> for <c>==</c> over two records, <c>GetAwaiter</c> for an <c>await</c> and <c>Slice</c> for a range, and .NET
/// calls <c>GetEnumerator</c> on a sequence handed to it, <c>CompareTo</c> on what it orders and <c>ToString</c> on what it
/// formats. The build asked the names a file holds, so a <c>[ServerOnly]</c> member reached one of these ways was refused by
/// nothing: no module holds it, and the browser threw, or answered without it (#3278). Each case of
/// <see cref="MembersNobodyNames"/> is refused where it stands, once, in the app's own source and over a referenced project.
/// </summary>
public class AServerOnlyMemberNobodyNamesTests
{
    public static TheoryData<int, bool> Families
    {
        get
        {
            var all = new TheoryData<int, bool>();
            for (var i = 0; i < MembersNobodyNames.All.Length; i++) { all.Add(i, false); all.Add(i, true); }
            return all;
        }
    }

    [Theory]
    [MemberData(nameof(Families))]
    public void ACallNobodyNames_IsRefusedWhereItIsMade(int family, bool inAProject)
    {
        var asked = MembersNobodyNames.All[family];

        var told = Told(asked.Marked, asked.Cases, inAProject);

        var missed = asked.Cases.Where((_, i) => told[i].Count(line => line.Contains("EQ2010") && line.Contains(asked.Name)) != 1)
            .Select(one => $"{one.Name}: {string.Join(" && ", told[Array.IndexOf(asked.Cases, one)])}");
        string.Join("\n", missed).Should().BeEmpty($"each reaches {asked.Name}, and says so once");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void WhatReachesNoneOfThem_Builds(bool inAProject)
    {
        var told = Told(MembersNobodyNames.OthersMarked + MembersNobodyNames.Beside.Marked, MembersNobodyNames.Beside.Cases, inAProject);

        string.Join("\n", told.SelectMany((lines, i) => lines.Select(line => $"{MembersNobodyNames.Beside.Cases[i].Name}: {line}"))).Should().BeEmpty();
    }

    /// <summary>What the build says of each case, each written on a line of its own.</summary>
    private static List<string>[] Told(string types, MembersNobodyNames.Case[] cases, bool inAProject)
    {
        var body = string.Join("\n", cases.Select((one, i) => $"public static object? Case{i}() {{ {one.Statements} }}"));
        var files = new[] { ("Model/Cases.cs", $"{MembersNobodyNames.Usings} using Held;\npublic static class Cases {{\n{body}\n}}"),
            ("Screens/Home.cs", "using eQuantic.UI.Primitives; using static eQuantic.UI.Components.UI;\nnamespace App.Screens;\npublic sealed class Home : StatelessComponent { "
                + $"public object?[] Go() => [{string.Join(", ", cases.Select((_, i) => $"Cases.Case{i}()"))}]; "
                + "public override VisualNode Build(ComponentContext context) => Text(\"drawn\", TypeRole.BodyM); }") };
        var held = ("Model/Held.cs", $"{MembersNobodyNames.Usings}\nnamespace Held;\n{types}");
        using var solution = inAProject
            ? new Solution().Library("Pack", files: held).App("App", references: ["Pack"], files: files)
            : new Solution().App("App", files: [held, .. files]);

        var errors = solution.Build().Errors.Split('\n');

        return cases.Select((_, i) => errors.Where(line => Regex.Match(line, @"Cases\.cs\((\d+),") is { Success: true } at
            && int.Parse(at.Groups[1].Value, CultureInfo.InvariantCulture) == i + 3).ToList()).ToArray();
    }
}
