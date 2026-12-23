using System.Text.RegularExpressions;
using eQuantic.UI.Tests;
using FluentAssertions;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// The product starts a program through <c>BusyProgram</c>, which asks again while Linux answers that the program is still
/// open for writing. The SDKs' task waited for that and eqc did not, since eqc starts bun by itself, and a healthy pull
/// request left the merge queue on it (#2805). What starts <c>dotnet</c>, a program no build writes, is the list below.
/// </summary>
public class EveryProgramJustWrittenStartsOnceLetGoTests
{
    /// <summary>The files of <c>src/</c> that start a program no build writes, each with the program.</summary>
    private static readonly Dictionary<string, string> StartsWhatNoBuildWrites = new()
    {
        ["src/eQuantic.UI.Design/DesignSession.cs"] = "dotnet, which runs the Photon renderer (PhotonRendererProcess)",
        ["src/eQuantic.UI.Server/HotReload/RunningCompiler.cs"] = "dotnet, which runs eqc and MSBuild",
    };

    [Fact]
    public void NoSourceOfTheProduct_StartsAProgramAroundIt()
    {
        var root = SdkProbe.RepoRoot();
        var around = Directory.EnumerateFiles(Path.Combine(root, "src"), "*.cs", SearchOption.AllDirectories)
            .Select(file => Path.GetRelativePath(root, file).Replace('\\', '/'))
            .Where(file => !Regex.IsMatch(file, "/(bin|obj|node_modules)/"))
            .Where(file => Starts(File.ReadAllText(Path.Combine(root, file))) > 0)
            .Order(StringComparer.Ordinal)
            .ToList();

        around.Should().Equal(StartsWhatNoBuildWrites.Keys.Order(StringComparer.Ordinal),
            "a program a build may have just written starts through BusyProgram.StartedOnceLetGo (src/Shared), and a file that "
            + "starts one no build writes is listed here with the program");
    }

    /// <summary>The places <paramref name="source"/> starts a process outside a call of <c>BusyProgram</c>: a
    /// <c>Process.Start</c>, or a <c>Start()</c> of a <c>Process</c> the file creates.</summary>
    private static int Starts(string source)
    {
        var root = CSharpSyntaxTree.ParseText(source).GetRoot();
        var processes = root.DescendantNodes().OfType<VariableDeclaratorSyntax>()
            .Where(declared => declared.Initializer?.Value is ObjectCreationExpressionSyntax { Type: IdentifierNameSyntax { Identifier.ValueText: "Process" } })
            .Select(declared => declared.Identifier.ValueText)
            .ToHashSet();
        return root.DescendantNodes().OfType<InvocationExpressionSyntax>().Count(call =>
            call.Expression is MemberAccessExpressionSyntax { Name.Identifier.ValueText: "Start" } start
            && (start.Expression.ToString() is "Process" or "System.Diagnostics.Process" || processes.Contains(start.Expression.ToString()))
            && !call.Ancestors().OfType<InvocationExpressionSyntax>()
                .Any(outer => outer.Expression.ToString() == "BusyProgram.StartedOnceLetGo"));
    }

    [Theory]
    [InlineData("var p = Process.Start(info);", 1)]
    [InlineData("var p = BusyProgram.StartedOnceLetGo(() => Process.Start(info));", 0)]
    [InlineData("var p = new Process { StartInfo = info }; p.Start();", 1)]
    [InlineData("clock.Start(); // Process.Start(info)", 0)]
    public void AStartIsFound_WhateverItsShape(string source, int starts) => Starts(source).Should().Be(starts);
}
