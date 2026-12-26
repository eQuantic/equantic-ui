using System.Text.RegularExpressions;
using eQuantic.UI.Tests;
using FluentAssertions;
using Microsoft.CodeAnalysis;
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
    /// <summary>The files of <c>src/</c> that start a program no build writes, each with the places it does and the
    /// program: one more place in a file listed here is as new as one in a file that is not.</summary>
    private static readonly Dictionary<string, (int Starts, string Program)> StartsWhatNoBuildWrites = new()
    {
        ["src/eQuantic.UI.Design/DesignSession.cs"] = (1, "dotnet, which runs the Photon renderer (PhotonRendererProcess)"),
        ["src/eQuantic.UI.Server/HotReload/RunningCompiler.cs"] = (2, "dotnet, which runs eqc and MSBuild"),
    };

    [Fact]
    public void NoSourceOfTheProduct_StartsAProgramAroundIt()
    {
        var root = SdkProbe.RepoRoot();
        var around = Directory.EnumerateFiles(Path.Combine(root, "src"), "*.cs", SearchOption.AllDirectories)
            .Select(file => Path.GetRelativePath(root, file).Replace('\\', '/'))
            .Where(file => !Regex.IsMatch(file, "/(bin|obj|node_modules)/"))
            .Select(file => (File: file, Starts: Starts(File.ReadAllText(Path.Combine(root, file)))))
            .Where(found => found.Starts > 0)
            .OrderBy(found => found.File, StringComparer.Ordinal)
            .ToList();

        around.Should().Equal(
            StartsWhatNoBuildWrites.Select(listed => (listed.Key, listed.Value.Starts)).OrderBy(listed => listed.Key, StringComparer.Ordinal),
            "a program a build may have just written starts through BusyProgram.StartedOnceLetGo (src/Shared), and a file that "
            + "starts one no build writes is listed here with the program and how many places start it");
    }

    /// <summary>The places <paramref name="source"/> starts a process outside a call of <c>BusyProgram</c>: a
    /// <c>Process.Start</c>, or a <c>Start()</c> of a <c>Process</c> it creates, declares or is handed.</summary>
    private static int Starts(string source)
    {
        var root = CSharpSyntaxTree.ParseText(source).GetRoot();
        var processes = root.DescendantNodes().Select(DeclaredProcess).OfType<string>().ToHashSet();
        return root.DescendantNodes().OfType<InvocationExpressionSyntax>().Count(call =>
            StartedOn(call) is { } on
            && (on is TypeSyntax type && NamesAProcess(type) || on.ToString() == "System.Diagnostics.Process"
                || CreatesAProcess(on) || processes.Contains(on.ToString().Split('.')[^1]))
            && !call.Ancestors().OfType<InvocationExpressionSyntax>()
                .Any(outer => outer.Expression.ToString() == "BusyProgram.StartedOnceLetGo"));
    }

    /// <summary>What <paramref name="call"/> calls <c>Start</c> on, as <c>on.Start()</c> or <c>on?.Start()</c>.</summary>
    private static ExpressionSyntax? StartedOn(InvocationExpressionSyntax call) => call.Expression switch
    {
        MemberAccessExpressionSyntax { Name.Identifier.ValueText: "Start" } access => access.Expression,
        MemberBindingExpressionSyntax { Name.Identifier.ValueText: "Start" } =>
            call.FirstAncestorOrSelf<ConditionalAccessExpressionSyntax>()?.Expression,
        _ => null,
    };

    /// <summary>The name <paramref name="node"/> gives a process: a variable or a field, a property, a parameter.</summary>
    private static string? DeclaredProcess(SyntaxNode node) => node switch
    {
        VariableDeclaratorSyntax { Parent: VariableDeclarationSyntax of } one
            when NamesAProcess(of.Type) || one.Initializer?.Value is { } value && CreatesAProcess(value) => one.Identifier.ValueText,
        PropertyDeclarationSyntax property when NamesAProcess(property.Type) => property.Identifier.ValueText,
        ParameterSyntax { Type: { } type } parameter when NamesAProcess(type) => parameter.Identifier.ValueText,
        _ => null,
    };

    private static bool CreatesAProcess(ExpressionSyntax value) => value switch
    {
        ParenthesizedExpressionSyntax inner => CreatesAProcess(inner.Expression),
        ObjectCreationExpressionSyntax creation => NamesAProcess(creation.Type),
        _ => false,
    };

    private static bool NamesAProcess(TypeSyntax type) => type switch
    {
        NullableTypeSyntax nullable => NamesAProcess(nullable.ElementType),
        IdentifierNameSyntax name => name.Identifier.ValueText == "Process",
        QualifiedNameSyntax qualified => qualified.Right.Identifier.ValueText == "Process",
        _ => false,
    };

    [Theory]
    [InlineData("var p = Process.Start(info);", 1)]
    [InlineData("var p = BusyProgram.StartedOnceLetGo(() => Process.Start(info));", 0)]
    [InlineData("var p = new Process { StartInfo = info }; p.Start();", 1)]
    [InlineData("Process p = new() { StartInfo = info }; p.Start();", 1)]
    [InlineData("var p = new System.Diagnostics.Process(); p.Start();", 1)]
    [InlineData("System.Diagnostics.Process.Start(info);", 1)]
    [InlineData("new Process { StartInfo = info }.Start();", 1)]
    [InlineData("void Run(Process p) => p.Start();", 1)]
    [InlineData("class Kept { Process? _p; void Run() { _p = Made(); _p?.Start(); this._p.Start(); } }", 2)]
    [InlineData("void Run(Process p) => BusyProgram.StartedOnceLetGo(() => p.Start());", 0)]
    [InlineData("clock.Start(); // Process.Start(info)", 0)]
    public void AStartIsFound_WhateverItsShape(string source, int starts) => Starts(source).Should().Be(starts);
}
